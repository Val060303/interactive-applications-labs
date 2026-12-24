using System.Diagnostics;

public class Form1 : Screen
{
    readonly TextBox path = new() { Width = 620 };
    readonly ComboBox filter = Choice(["Все трассы", ..RaceRules.Tracks]);
    readonly Label count = Caption(""), elapsed = Caption(""), loaded = Caption("Таблица пока пуста");
    readonly CheckBox slow = new() { Text = "Задержка 50 мс на строку", AutoSize = true };
    readonly ProgressBar bar = new() { Width = 470 };
    readonly Button cancel;
    readonly Control[] locked;
    List<RaceResult> allRows = [];
    CancellationTokenSource? active;
    int clicks;

    public Form1()
    {
        Header("04   Загрузчик заездов");
        path.Text = Path.Combine(AppContext.BaseDirectory,"Данные","Заезды.db");
        var browse = ActionButton("Выбрать базу",(_,_) =>
        {
            using var file = new OpenFileDialog { Filter = "База SQLite|*.db;*.sqlite;*.sqlite3|Все файлы|*.*" };
            if (file.ShowDialog() == DialogResult.OK) path.Text = file.FileName;
        });
        var load = ActionButton("Загрузить",async (_,_) => await RunAsync(null));
        var export = ActionButton("Экспорт JSON",async (_,_) =>
        {
            if (active != null) return;
            using var file = new SaveFileDialog { Filter = "JSON|*.json", FileName = "Заезды.json" };
            if (file.ShowDialog() == DialogResult.OK) await RunAsync(file.FileName);
        });
        cancel = ActionButton("Отмена",(_,_) => CancelWork());
        cancel.Enabled = false;
        locked = [path,browse,load,export,slow,filter];
        Row(path,browse);
        Row(load,export,cancel,slow);
        Row(loaded);
        Row(Caption("Трасса"),filter,count);
        filter.SelectedIndexChanged += (_,_) => Render();
        Table();
        Render();
        var ping = ActionButton("Проверить отклик · 0",(sender,_) =>
            ((Button)sender!).Text = $"Проверить отклик · {++clicks}");
        Row(bar,ping);
        Row(status);
        Row(elapsed);
        status.Text = "Выберите базу или загрузите учебный журнал";
        FormClosing += (_,e) =>
        {
            if (active == null) return;
            e.Cancel = true;
            CancelWork();
            status.Text = "Дождитесь отмены и закройте окно ещё раз.";
        };
    }
    void CancelWork()
    {
        if (active == null || active.IsCancellationRequested) return;
        cancel.Enabled = false;
        status.Text = "Отмена запрошена…";
        active.Cancel();
    }
    void Render()
    {
        var visible = allRows.Where(r => filter.SelectedIndex == 0 || r.Track == filter.Text).ToList();
        grid.DataSource = visible;
        count.Text = $"Показано: {visible.Count}. Всего: {allRows.Count}";
    }
    async Task RunAsync(string? target)
    {
        if (active != null) return;
        string source = path.Text.Trim();
        bool delay = slow.Checked;
        using var current = new CancellationTokenSource();
        active = current;
        foreach (var control in locked) control.Enabled = false;
        cancel.Enabled = true;
        bar.Value = 0;
        elapsed.Text = "";
        status.Text = "Открытие базы…";
        var timer = Stopwatch.StartNew();
        var progress = new Progress<WorkProgress>(p =>
        {
            if (active != current || current.IsCancellationRequested) return;
            bar.Style = p.Total > 0 ? ProgressBarStyle.Continuous : ProgressBarStyle.Marquee;
            if (p.Total > 0) bar.Value = (int)(100L*p.Done/p.Total);
            status.Text = p.Total > 0 ? $"{p.Stage} · {p.Done} из {p.Total}" : p.Stage;
        });
        try
        {
            if (target == null)
            {
                var rows = await RaceTransfer.LoadAsync(source,delay,progress,current.Token);
                current.Token.ThrowIfCancellationRequested();
                allRows = rows;
                loaded.Text = "В таблице: " + Path.GetFileName(source);
                Render();
                status.Text = $"Загружено записей: {rows.Count}";
            }
            else
            {
                int saved = await RaceTransfer.ExportAsync(source,target,delay,progress,current.Token);
                status.Text = $"Сохранено записей: {saved} · {target}";
            }
            bar.Value = 100;
        }
        catch (OperationCanceledException) { status.Text = "Операция отменена. Данные не изменены."; }
        catch (Exception ex) { status.Text = "Ошибка: " + ex.Message; }
        finally
        {
            active = null;
            bar.Style = ProgressBarStyle.Continuous;
            cancel.Enabled = false;
            foreach (var control in locked) control.Enabled = true;
            elapsed.Text = $"Время: {timer.Elapsed.TotalMilliseconds:F1} мс · " + (delay ? "задержка 50 мс" : "без задержки");
        }
    }
}
