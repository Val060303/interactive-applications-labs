extern alias one;
extern alias two;
extern alias four;
using PilotNotes.Core;
using TrainingTrack7;
using System.Text.Json;
using Backup = two::RaceTransfer;
using Loader = four::RaceTransfer;

class Tests
{
    static int passed;
    static void Check(bool ok,string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine($"OK {++passed} · {name}");
    }
    static void Reject(Action action,string name)
    {
        try { action(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or JsonException or InvalidOperationException)
        { Check(true,name); return; }
        throw new Exception("Приняты неверные данные: "+name);
    }
    [STAThread]
    static void Main()
    {
        var temp = Directory.CreateTempSubdirectory("RaceTests");
        try
        {
            using (var form = new one::Form1())
            {
                form.Opacity = 0;
                form.Show();
                var controls = form.Controls[0].Controls.OfType<FlowLayoutPanel>().SelectMany(p => p.Controls.Cast<Control>()).ToList();
                var fields = controls.OfType<TextBox>().ToList();
                var buttons = controls.OfType<Button>().ToList();
                var list = form.Controls[0].Controls.OfType<ListBox>().Single();
                foreach (string value in new[] {"29","601","94.5","быстро","30","600"})
                {
                    fields[0].Text = " Анна ";
                    fields[1].Text = value;
                    buttons[0].PerformClick();
                    Check(list.Items.Count == (value == "600" ? 2 : value == "30" ? 1 : 0),"ЛР1 · "+value);
                }
                list.SelectedIndex = 0;
                buttons[1].PerformClick();
                Check(list.Items.Count == 1 && (string)list.Items[0]! == "Анна | Street | Учебный овал | 600 с","Удаление по выбору");
                form.Close();
            }
            SynchronizationContext.SetSynchronizationContext(null);
            var db = new two::RaceRepository(Path.Combine(temp.FullName,"test.db"));
            db.Initialize();
            var rows = Backup.Read("Lab02/Данные/Заезды.json");
            db.ReplaceAll(rows);
            db.ReplaceAll(Backup.Read("Lab02/Данные/Заезды.xml"));
            Check(db.GetAll().Count == 6,"Замена без дублей");
            foreach (string ext in new[] { "xml", "json" })
            {
                string copy = Path.Combine(temp.FullName,"test."+ext);
                if (ext == "xml") Backup.SaveXml(copy,db.GetAll());
                else Backup.SaveJson(copy,db.GetAll());
                Check(Backup.Read(copy).Count == 6,"Чтение копии "+ext);
            }
            var row = two::RaceQuery.Apply(db.GetAll(),"АНН","Спринт").Single();
            Check(row.Id == 3,"Фильтр");
            row.LapSeconds = 72;
            db.Update(row);
            Check(db.GetAll()[2].LapSeconds == 72,"Правка по Id");
            db.Delete(db.Add(row));
            Check(db.GetAll().Count == 6,"Добавление и удаление");
            foreach (var f in new[] {"Ошибка времени","Повтор Id","Повреждённая копия"})
                Reject(() => db.ReplaceAll(Backup.Read($"Lab02/Данные/{f}.json")),f);
            Check(db.GetAll().Count == 6,"Журнал сохранён");
            var store = new JsonNoteStore(Path.Combine(temp.FullName,"notes.json"));
            var vm = new NotesViewModel(store);
            foreach (var n in new JsonNoteStore("Lab03/Данные/Заметки.json").Load())
            { vm.Draft = n.Text; vm.Add(); }
            vm.Query = "ОВАЛ";
            vm.SearchCommand.Execute(null);
            vm.Load();
            Check(vm.VisibleNotes.Count == 2 && vm.IsDirty,"Поиск и защита изменений");
            vm.Save();
            Check(store.Load().Count == 3,"Сохранение всего списка");
            vm.Draft = vm.VisibleNotes[0].Text;
            vm.Add();
            vm.SelectedNote = vm.VisibleNotes.Last();
            vm.Delete();
            Check(vm.VisibleNotes.Count == 2 && vm.VisibleNotes.First().Id == 1,"Повтор текста");
            foreach (var f in new[] {"Пустой текст","Повтор Id","Повреждённая копия"})
                Reject(() => new JsonNoteStore($"Lab03/Данные/{f}.json").Load(),f);
            TestLoader(temp.FullName).GetAwaiter().GetResult();
            var state = new RunState(3);
            state.Tick(1);
            Check(state.Collect(1) && !state.Collect(1) && !state.Finish(),"Ранний финиш");
            Check(state.Collect(2) && state.Collect(3) && state.Finish() && !state.Finish(),"Финиш один раз");
            Check(ProgressRules.AfterCompletion(1,1) == 2 && ProgressRules.BetterTime(7,9) == 7,"Доступ и рекорд");
            Console.WriteLine($"Пройдено: {passed}");
        }
        finally { temp.Delete(true); }
    }
    static async Task TestLoader(string folder)
    {
        const string data = "Lab04/Данные/";
        var rows = await Loader.LoadAsync(data+"Заезды.db",false,null,default);
        Check(rows.Count == 120 && rows.Count(r => r.Track == "Спринт") == 40,"120 заездов");
        Check((await Loader.LoadAsync(data+"Пустой журнал.db",false,null,default)).Count == 0,"Пустая база");
        string target = Path.Combine(folder,"export.json");
        await Loader.ExportAsync(data+"Шесть заездов.db",target,false,null,default);
        Check(Backup.Read(target).Count == 6,"Экспорт и совместимость с ЛР2");
        using var cts = new CancellationTokenSource(150);
        try { await Loader.ExportAsync(data+"Заезды.db",target,true,null,cts.Token); throw new Exception("Нет отмены"); }
        catch (OperationCanceledException) { Check(Backup.Read(target).Count == 6,"Отмена сохранила копию"); }
        try { await Loader.LoadAsync(data+"Нечитаемая база.db",false,null,default); throw new Exception("Повреждение пропущено"); }
        catch (Microsoft.Data.Sqlite.SqliteException) { Check(true,"Отказ при повреждении"); }
    }
}
