using System.Text.Json;
using System.Xml.Serialization;

public static class RaceQuery
{
    public static List<RaceResult> Apply(IEnumerable<RaceResult> rows, string query, string track) =>
        rows.Where(r => r.Driver.Contains(query.Trim(),StringComparison.OrdinalIgnoreCase)
            && (track == "Все трассы" || r.Track == track)).OrderBy(r => r.Id).ToList();
}

public static class RaceTransfer
{
    static readonly XmlSerializer Xml = new(typeof(List<RaceResult>));
    static bool IsXml(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".xml" => true, ".json" => false, _ => throw new InvalidDataException("Выберите .json или .xml")
    };
    public static List<RaceResult> Read(string path) => IsXml(path) ? LoadXml(path) : LoadJson(path);
    public static List<RaceResult> LoadXml(string path)
    {
        using var file = File.OpenRead(path);
        var rows = Xml.Deserialize(file) as List<RaceResult>;
        RaceRules.ValidateImport(rows);
        return rows!;
    }
    public static List<RaceResult> LoadJson(string path)
    {
        using var file = File.OpenRead(path);
        var rows = JsonSerializer.Deserialize<List<RaceResult>>(file);
        RaceRules.ValidateImport(rows);
        return rows!;
    }
    public static void SaveXml(string path,List<RaceResult> rows) => Save(path,rows,true);
    public static void SaveJson(string path,List<RaceResult> rows) => Save(path,rows,false);
    static void Save(string path,List<RaceResult> rows,bool xml)
    {
        RaceRules.ValidateImport(rows);
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var file = File.Create(temp))
            {
                if (xml) Xml.Serialize(file,rows);
                else JsonSerializer.Serialize(file,rows,new JsonSerializerOptions { WriteIndented = true });
            }
            File.Move(temp,path,true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
