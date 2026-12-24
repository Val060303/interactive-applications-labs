using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace PilotNotes.Core;

public class RelayCommand(Action execute,Func<bool> allowed) : ICommand
{
    public bool CanExecute(object? parameter) => allowed();
    public void Execute(object? parameter) { if (allowed()) execute(); }
    public event EventHandler? CanExecuteChanged;
    public void Refresh() => CanExecuteChanged?.Invoke(this,EventArgs.Empty);
}

public sealed class NotesViewModel : INotifyPropertyChanged
{
    readonly INoteStore store;
    List<Note> allNotes = [];
    string draft = "", query = "", status = "";
    Note? selected;
    bool dirty;
    public event PropertyChangedEventHandler? PropertyChanged;
    void Changed([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));
    public ObservableCollection<Note> VisibleNotes { get; } = new();
    public string Draft { get => draft; set { draft = value ?? ""; Changed(); AddCommand.Refresh(); } }
    public string Query { get => query; set { query = value ?? ""; Changed(); } }
    public Note? SelectedNote { get => selected; set { selected = value; Changed(); DeleteCommand.Refresh(); } }
    public string Status { get => status; private set { status = value; Changed(); } }
    public bool IsDirty
    {
        get => dirty;
        private set { dirty = value; Changed(); Changed(nameof(SaveState)); LoadCommand.Refresh(); }
    }
    public string CountText => $"Показано: {VisibleNotes.Count}. Всего: {allNotes.Count}";
    public string SaveState => IsDirty ? "Есть изменения. Сохраните журнал." : "Нет несохранённых изменений";
    public RelayCommand AddCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand SearchCommand { get; }
    public RelayCommand ResetSearchCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand LoadCommand { get; }

    public NotesViewModel(INoteStore store)
    {
        this.store = store;
        AddCommand = new(Add,() => !string.IsNullOrWhiteSpace(Draft));
        DeleteCommand = new(Delete,() => SelectedNote != null);
        SearchCommand = new(() => RebuildVisible("Поиск завершён"),() => true);
        ResetSearchCommand = new(() => { Query = ""; RebuildVisible("Поиск сброшен"); },() => true);
        SaveCommand = new(Save,() => true);
        LoadCommand = new(Load,() => !IsDirty);
        Load();
    }
    void RebuildVisible(string message)
    {
        SelectedNote = null;
        VisibleNotes.Clear();
        foreach (var n in NoteRules.Find(allNotes,Query)) VisibleNotes.Add(n);
        Changed(nameof(CountText));
        Status = message;
    }
    public void Add()
    {
        try
        {
            allNotes.Add(new Note { Id = NoteRules.NextId(allNotes), Text = NoteRules.CleanText(Draft) });
            Draft = "";
            IsDirty = true;
            RebuildVisible("Заметка добавлена");
        }
        catch (Exception ex) { Status = ex.Message; }
    }
    public void Delete()
    {
        if (SelectedNote == null || !VisibleNotes.Contains(SelectedNote)) return;
        allNotes.RemoveAll(n => n.Id == SelectedNote.Id);
        IsDirty = true;
        RebuildVisible("Заметка удалена");
    }
    public void Save()
    {
        try { store.Save(allNotes.ToList()); IsDirty = false; Status = "Все заметки сохранены"; }
        catch (Exception ex) { Status = "Ошибка записи: " + ex.Message; }
    }
    public void Load()
    {
        if (IsDirty) { Status = "Сначала сохраните изменения"; return; }
        try
        {
            allNotes = NoteRules.ValidateCopy(store.Load());
            RebuildVisible("Журнал загружен");
        }
        catch (Exception ex) { Status = "Ошибка чтения: " + ex.Message; }
    }
}
