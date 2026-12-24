public class RaceResult
{
    public long Id { get; set; }
    public string Driver { get; set; } = "";
    public string Car { get; set; } = "";
    public string Track { get; set; } = "";
    public int LapSeconds { get; set; }
}

public static class RaceRules
{
    public static readonly string[] Cars = ["Street","Sport","Prototype"];
    public static readonly string[] Tracks = ["Учебный овал","Городское кольцо","Спринт"];
    public static void Validate(RaceResult row)
    {
        if (row == null || string.IsNullOrWhiteSpace(row.Driver)) throw new ArgumentException("Введите имя пилота.");
        row.Driver = row.Driver.Trim();
        if (!Cars.Contains(row.Car)) throw new ArgumentException("Неизвестный автомобиль.");
        if (!Tracks.Contains(row.Track)) throw new ArgumentException("Неизвестная трасса.");
        if (row.LapSeconds is < 30 or > 600) throw new ArgumentException("Введите время от 30 до 600 секунд.");
    }
    public static void ValidateImport(List<RaceResult>? rows)
    {
        if (rows == null) throw new InvalidDataException("Нет списка заездов.");
        var ids = new HashSet<long>();
        foreach (var row in rows)
        {
            Validate(row);
            if (row.Id <= 0 || !ids.Add(row.Id)) throw new InvalidDataException("Повтор или недопустимый Id.");
        }
    }
}
