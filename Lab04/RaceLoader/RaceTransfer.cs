using Microsoft.Data.Sqlite;
using System.Text.Json;

public record WorkProgress(string Stage,int Done,int Total);

public static class RaceTransfer
{
    public static Task<List<RaceResult>> LoadAsync(string path,bool slowMode,IProgress<WorkProgress>? progress,
        CancellationToken token) => Task.Run(async () =>
    {
        token.ThrowIfCancellationRequested();
        if (!File.Exists(path)) throw new FileNotFoundException("Укажите существующую базу.");
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        db.Open();
        using var tx = db.BeginTransaction(deferred:true);
        using var count = db.CreateCommand();
        count.Transaction = tx;
        count.CommandText = "SELECT COUNT(*) FROM RaceResults";
        int total = Convert.ToInt32(count.ExecuteScalar());
        progress?.Report(new("Чтение",0,total));
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "SELECT Id,Driver,Car,Track,LapSeconds FROM RaceResults ORDER BY Id";
        using var reader = cmd.ExecuteReader();
        var rows = new List<RaceResult>();
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            var row = new RaceResult { Id=reader.GetInt64(0), Driver=reader.GetString(1),
                Car=reader.GetString(2), Track=reader.GetString(3), LapSeconds=reader.GetInt32(4) };
            RaceRules.Validate(row);
            if (row.Id <= 0 || (rows.Count > 0 && row.Id <= rows[^1].Id)) throw new InvalidDataException("Неверный Id.");
            if (slowMode) await Task.Delay(50,token);
            rows.Add(row);
            progress?.Report(new("Чтение",rows.Count,total));
        }
        token.ThrowIfCancellationRequested();
        return rows;
    },token);

    public static async Task<int> ExportAsync(string path,string target,bool slowMode,
        IProgress<WorkProgress>? progress,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        target = Path.GetFullPath(target);
        if (target.Equals(Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase))
            throw new IOException("Нельзя заменять исходную базу.");
        var rows = await LoadAsync(path,slowMode,progress,token).ConfigureAwait(false);
        var temp = Path.Combine(Path.GetDirectoryName(target)!,Path.GetRandomFileName());
        bool created = false;
        try
        {
            progress?.Report(new("Запись копии",0,0));
            await using (var stream = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,
                8192,FileOptions.Asynchronous))
            {
                created = true;
                await JsonSerializer.SerializeAsync(stream,rows,new JsonSerializerOptions { WriteIndented = true },token);
                await stream.FlushAsync(token);
            }
            token.ThrowIfCancellationRequested();
            File.Move(temp,target,true);
            created = false;
            return rows.Count;
        }
        finally
        {
            if (created)
            {
                try { File.Delete(temp); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
