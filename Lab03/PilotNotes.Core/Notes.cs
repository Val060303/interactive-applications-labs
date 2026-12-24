using System.Text.Json;
namespace PilotNotes.Core;

public sealed class Note
{
    public long Id { get; set; }
    public string Text { get; set; } = "";
    public override string ToString() => Text;
}

public static class NoteRules
{
    public static string CleanText(string text) => string.IsNullOrWhiteSpace(text)
        ? throw new ArgumentException("Введите заметку.") : text.Trim();
    public static long NextId(IEnumerable<Note> notes) => checked(notes.Select(n => n.Id).DefaultIfEmpty().Max()+1);
    public static List<Note> Find(IEnumerable<Note> notes,string query) =>
        notes.Where(n => n.Text.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
    public static List<Note> ValidateCopy(IEnumerable<Note>? notes)
    {
        if (notes == null) throw new InvalidDataException("Список отсутствует.");
        var ids = new HashSet<long>();
        var result = new List<Note>();
        foreach (var n in notes)
        {
            if (n == null || n.Id <= 0 || !ids.Add(n.Id)) throw new InvalidDataException("Неверный или повторный Id.");
            result.Add(new Note { Id = n.Id, Text = CleanText(n.Text) });
        }
        return result;
    }
}

public interface INoteStore
{
    List<Note> Load();
    void Save(List<Note> notes);
}

public class JsonNoteStore(string path) : INoteStore
{
    public List<Note> Load()
    {
        try { return NoteRules.ValidateCopy(JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(path))); }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
    }
    public void Save(List<Note> notes)
    {
        var copy = NoteRules.ValidateCopy(notes);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp,JsonSerializer.Serialize(copy,new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp,path,true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
