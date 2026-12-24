using PilotNotes.Core;

public class Form1 : Screen
{
    readonly TextBox draft = new() { Width = 580, PlaceholderText = "Новая заметка" };
    readonly TextBox query = new() { Width = 430, PlaceholderText = "Поиск по тексту" };
    readonly ListBox list = new() { IntegralHeight = false, HorizontalScrollbar = true };
    readonly Label count = Caption("");
    readonly NotesViewModel vm;
    public Form1()
    {
        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PilotNotes.WinForms","notes.json");
        vm = new NotesViewModel(new JsonNoteStore(path));
        Header("03   Заметки пилота");
        Row(draft,BindButton("Добавить",vm.AddCommand));
        Row(query,BindButton("Найти",vm.SearchCommand),BindButton("Сброс",vm.ResetSearchCommand));
        FillArea(list);
        Row(BindButton("Удалить",vm.DeleteCommand),BindButton("Сохранить",vm.SaveCommand),
            BindButton("Загрузить",vm.LoadCommand),count);
        Row(status);
        Row(Caption(path));
        draft.TextChanged += (_,_) => vm.Draft = draft.Text;
        query.TextChanged += (_,_) => vm.Query = query.Text;
        list.SelectedIndexChanged += (_,_) => vm.SelectedNote = list.SelectedItem as Note;
        vm.PropertyChanged += (_,e) =>
        {
            if (e.PropertyName == nameof(vm.CountText)) RenderNotes();
            if (e.PropertyName == nameof(vm.Draft)) draft.Text = vm.Draft;
            if (e.PropertyName == nameof(vm.Query)) query.Text = vm.Query;
            status.Text = vm.Status + "   ·   " + vm.SaveState;
        };
        RenderNotes();
    }
    void RenderNotes()
    {
        list.DataSource = vm.VisibleNotes.ToList();
        list.SelectedIndex = -1;
        count.Text = vm.CountText;
        status.Text = vm.Status + "   ·   " + vm.SaveState;
    }
    Button BindButton(string title,RelayCommand command)
    {
        var button = ActionButton(title,(_,_) => command.Execute(null));
        button.Enabled = command.CanExecute(null);
        command.CanExecuteChanged += (_,_) => button.Enabled = command.CanExecute(null);
        return button;
    }
}
