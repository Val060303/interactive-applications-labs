using System.Diagnostics;
namespace Feedback.Core;
public sealed class AnalysisService : IDisposable
{
    private readonly string assets;
    private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
    private TextFeatures? features;
    private IScorer? onnx;
    private IScorer? mlNet;
    private bool disposed;
    public AnalysisService(string assetsFolder) => assets = assetsFolder;
    private IScorer GetScorer(EngineKind kind)
    {
        string path = Path.Combine(assets, "Sentiment.onnx");
        if (kind == EngineKind.OnnxRuntime) return onnx ??= new OnnxScorer(path);
        return mlNet ??= new MlNetScorer(path);
    }
    public async Task<List<PredictionRecord>> AnalyzeAsync(string[] texts, EngineKind kind,
        bool observationMode, IProgress<WorkProgress>? progress, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (texts is not { Length: > 0 }) throw new ArgumentException("Пустой набор отзывов.");
        await gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await Task.Run(async () =>
            {
                features ??= new TextFeatures(Path.Combine(assets, "Vocabulary.json"));
                var scorer = GetScorer(kind);
                var rows = new List<PredictionRecord>();
                foreach (string text in texts)
                {
                    token.ThrowIfCancellationRequested();
                    var input = features.Prepare(text);
                    token.ThrowIfCancellationRequested();
                    var watch = Stopwatch.StartNew();
                    float p = scorer.Predict(input.Features);
                    watch.Stop();
                    token.ThrowIfCancellationRequested();
                    if (!float.IsFinite(p) || p < 0 || p > 1) throw new InvalidDataException("Неверная вероятность.");
                    rows.Add(new PredictionRecord {
                        Text = text, Normalized = input.Normalized, KnownWords = string.Join(", ", input.KnownWords),
                        Engine = kind == EngineKind.MlNet ? "ML.NET" : "ONNX Runtime",
                        Label = p >= .5f ? "Позитив" : "Негатив", PositiveProbability = p,
                        InferenceMilliseconds = watch.Elapsed.TotalMilliseconds
                    });
                    progress?.Report(new WorkProgress { Done = rows.Count, Total = texts.Length });
                    if (observationMode) await Task.Delay(100, token);
                }
                token.ThrowIfCancellationRequested();
                return rows;
            }, token).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }
    // Вызывать только после завершения ожидаемой операции.
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        onnx?.Dispose(); mlNet?.Dispose(); gate.Dispose();
    }
}
