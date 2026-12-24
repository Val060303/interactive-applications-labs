using System.Text.Json;
namespace Feedback.Core;
public sealed class HistoryStore
{
    private readonly string path;
    public HistoryStore(string historyPath) => path = historyPath;
    public static void Validate(List<PredictionRecord>? rows)
    {
        if (rows is null) throw new InvalidDataException("В истории отсутствует список.");
        foreach (PredictionRecord? row in rows)
        {
            if (row is null || string.IsNullOrWhiteSpace(row.Text)
                || (row.Engine != "ONNX Runtime" && row.Engine != "ML.NET")
                || !float.IsFinite(row.PositiveProbability)
                || row.PositiveProbability < 0 || row.PositiveProbability > 1
                || !double.IsFinite(row.InferenceMilliseconds) || row.InferenceMilliseconds < 0
                || row.Label != (row.PositiveProbability >= 0.5f ? "Позитив" : "Негатив"))
                throw new InvalidDataException("В истории есть неверная запись.");
        }
    }
    public async Task<List<PredictionRecord>> LoadAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            await using var stream = File.OpenRead(path);
            var rows = await JsonSerializer.DeserializeAsync<List<PredictionRecord>>(stream, cancellationToken: token);
            Validate(rows);
            return rows!;
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
    }
    public async Task SaveAsync(List<PredictionRecord> snapshot, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Validate(snapshot);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            await using (var stream = File.Create(temp))
                await JsonSerializer.SerializeAsync(stream, snapshot, cancellationToken: token);
            token.ThrowIfCancellationRequested();
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
