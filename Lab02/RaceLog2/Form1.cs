public class Form1 : Screen
{
    readonly TextBox driver = new() { Width = 160 }, time = new() { Width = 70 }, query = new() { Width = 210 };
    readonly ComboBox car = Choice(RaceRules.Cars), track = Choice(RaceRules.Tracks);
    readonly ComboBox filter = Choice(["Все трассы", ..RaceRules.Tracks]);
    readonly Label count = Caption("");
    readonly BindingSource source = new();
    readonly RaceRepository repo;
    List<RaceResult> allResults = [];
    string search = "", selectedTrack = "Все трассы";
    bool rendering;


    public Form1()
    {
        Header("02   Журнал заездов   /   SQLite");
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RaceLogLab2","races.db");
        repo = new RaceRepository(path);
        Row(Caption("Пилот"),driver,Caption("Авто"),car,Caption("Трасса"),track,Caption("Секунды"),time);
        Row(Btn("Добавить",() => { repo.Add(ReadInput(0)); Reload("Добавлено"); }),
            Btn("Сохранить правку",() => { repo.Update(ReadInput(Selected().Id)); Reload("Правка сохранена"); }),
            Btn("Удалить",DeleteSelected),Btn("Очистить поля",ClearInput));
        Row(Caption("Поиск пилота"),query,filter,Btn("Найти",Apply),Btn("Сброс поиска",() =>
            { query.Clear(); filter.SelectedIndex = 0; Apply(); }));
        Table();
        grid.DataSource = source;
        grid.SelectionChanged += (_,_) =>
        {
            if (rendering || grid.SelectedRows.Count == 0) return;
            var r = Selected();
            driver.Text = r.Driver;
            time.Text = r.LapSeconds.ToString();
            car.SelectedItem = r.Car;
            track.SelectedItem = r.Track;
        };
        Row(Btn("В JSON",() => SaveCopy(false)),Btn("В XML",() => SaveCopy(true)),
            Btn("Из JSON",() => Restore(false)),Btn("Из XML",() => Restore(true)),count);
        Row(status);
        Row(Caption(path));
        Shown += (_,_) => Guard(() => { repo.Initialize(); Reload("Журнал открыт"); });
    }
    void Guard(Action action)
    {
        try { action(); }
        catch (Exception ex) { status.Text = "Ошибка: " + ex.Message; }
    }
    Button Btn(string text,Action action) => ActionButton(text,(_,_) => Guard(action));
    RaceResult Selected() => grid.SelectedRows.Count == 1 && grid.SelectedRows[0].DataBoundItem is RaceResult r
        ? r : throw new InvalidOperationException("Выберите заезд.");
    RaceResult ReadInput(long id)
    {
        if (!int.TryParse(time.Text,out int seconds)) throw new ArgumentException("Введите целое число секунд.");
        return new RaceResult { Id=id, Driver=driver.Text.Trim(), Car=car.Text, Track=track.Text, LapSeconds=seconds };
    }
    void ClearInput()
    {
        grid.ClearSelection();
        driver.Clear();
        time.Clear();
        car.SelectedIndex = track.SelectedIndex = 0;
    }
    void Reload(string message)
    {
        allResults = repo.GetAll();
        Render();
        status.Text = message;
    }
    void Apply()
    {
        search = query.Text;
        selectedTrack = filter.Text;
        Render();
        status.Text = "Поиск завершён";
    }
    void Render()
    {
        rendering = true;
        try
        {
            source.DataSource = RaceQuery.Apply(allResults,search,selectedTrack);
            ClearInput();
            count.Text = $"Показано: {source.Count}. Всего: {allResults.Count}";
        }
        finally { rendering = false; }
    }
    bool Confirm(string text) => MessageBox.Show(this,text,"Журнал",MessageBoxButtons.YesNo,
        MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    void DeleteSelected()
    {
        var r = Selected();
        if (!Confirm($"Удалить заезд №{r.Id} ({r.Driver})?")) return;
        repo.Delete(r.Id);
        Reload("Заезд удалён");
    }
    void SaveCopy(bool xml)
    {
        using var dialog = new SaveFileDialog { Filter = xml ? "XML|*.xml" : "JSON|*.json", FileName = "Заезды" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        if (!Path.GetExtension(dialog.FileName).Equals(xml ? ".xml" : ".json",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Проверьте расширение файла.");
        if (xml) RaceTransfer.SaveXml(dialog.FileName,repo.GetAll());
        else RaceTransfer.SaveJson(dialog.FileName,repo.GetAll());
        status.Text = "Сохранён полный журнал";
    }
    void Restore(bool xml)
    {
        using var dialog = new OpenFileDialog { Filter = xml ? "XML|*.xml" : "JSON|*.json" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        var rows = xml ? RaceTransfer.LoadXml(dialog.FileName) : RaceTransfer.LoadJson(dialog.FileName);
        if (!Confirm($"Заменить весь журнал? В копии записей: {rows.Count}.")) return;
        repo.ReplaceAll(rows);
        Reload("Журнал восстановлен");
    }
}
