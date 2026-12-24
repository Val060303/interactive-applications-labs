using Microsoft.Data.Sqlite;

public sealed class RaceRepository(string path)
{
    readonly string connection = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString();
    SqliteConnection Open()
    {
        var db = new SqliteConnection(connection);
        db.Open();
        return db;
    }
    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS RaceResults(
            Id INTEGER PRIMARY KEY, Driver TEXT NOT NULL, Car TEXT NOT NULL,
            Track TEXT NOT NULL, LapSeconds INTEGER NOT NULL)";
        cmd.ExecuteNonQuery();
    }
    public List<RaceResult> GetAll()
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT Id,Driver,Car,Track,LapSeconds FROM RaceResults ORDER BY Id";
        using var reader = cmd.ExecuteReader();
        var rows = new List<RaceResult>();
        while (reader.Read())
            rows.Add(new RaceResult { Id = reader.GetInt64(0), Driver = reader.GetString(1),
                Car = reader.GetString(2), Track = reader.GetString(3), LapSeconds = reader.GetInt32(4) });
        RaceRules.ValidateImport(rows);
        return rows;
    }
    static void Write(SqliteConnection db, RaceResult row, string sql, SqliteTransaction? tx = null)
    {
        RaceRules.Validate(row);
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        if (sql.Contains("$id")) cmd.Parameters.AddWithValue("$id",row.Id);
        cmd.Parameters.AddWithValue("$driver",row.Driver);
        cmd.Parameters.AddWithValue("$car",row.Car);
        cmd.Parameters.AddWithValue("$track",row.Track);
        cmd.Parameters.AddWithValue("$time",row.LapSeconds);
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Запись не найдена.");
    }
    public long Add(RaceResult row)
    {
        using var db = Open();
        Write(db,row,"INSERT INTO RaceResults(Driver,Car,Track,LapSeconds) VALUES($driver,$car,$track,$time)");
        using var id = db.CreateCommand();
        id.CommandText = "SELECT last_insert_rowid()";
        return (long)id.ExecuteScalar()!;
    }
    public void Update(RaceResult row)
    {
        using var db = Open();
        Write(db,row,"UPDATE RaceResults SET Driver=$driver,Car=$car,Track=$track,LapSeconds=$time WHERE Id=$id");
    }
    public void Delete(long id)
    {
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM RaceResults WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id",id);
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Запись не найдена.");
    }
    public void ReplaceAll(List<RaceResult> rows)
    {
        RaceRules.ValidateImport(rows);
        using var db = Open();
        using var tx = db.BeginTransaction();
        using var clear = db.CreateCommand();
        clear.Transaction = tx;
        clear.CommandText = "DELETE FROM RaceResults";
        clear.ExecuteNonQuery();
        foreach (var row in rows)
            Write(db,row,"INSERT INTO RaceResults(Id,Driver,Car,Track,LapSeconds) VALUES($id,$driver,$car,$track,$time)",tx);
        tx.Commit();
    }
}
