using System.Text.Json;
using System.Text.RegularExpressions;
namespace Feedback.Core;
public sealed class TextFeatures
{
    private readonly string[] vocabulary;
    public TextFeatures(string vocabularyPath)
    {
        vocabulary = JsonSerializer.Deserialize<string[]>(File.ReadAllText(vocabularyPath))
            ?? throw new InvalidDataException("Словарь отсутствует.");
        if (vocabulary.Length != ModelSchema.FeatureCount || vocabulary.Any(string.IsNullOrWhiteSpace)
            || vocabulary.Distinct(StringComparer.Ordinal).Count() != vocabulary.Length)
            throw new InvalidDataException("Словарь не соответствует подготовленной модели.");
    }
    public PreparedText Prepare(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Введите отзыв.");
        var words = Regex.Matches(text.ToLowerInvariant().Replace('ё','е'), "[a-zа-я]+")
            .Select(m => m.Value).ToArray();
        var vector = new float[vocabulary.Length];
        var known = new List<string>();
        for (int i = 0; i < vocabulary.Length; i++)
        {
            if (!words.Contains(vocabulary[i])) continue;
            vector[i] = 1;
            known.Add(vocabulary[i]);
        }
        if (known.Count == 0) throw new ArgumentException("Нет знакомых модели слов.");
        return new PreparedText { Normalized = string.Join(" ", words), Words = words,
            Features = vector, KnownWords = known.ToArray() };
    }
}
