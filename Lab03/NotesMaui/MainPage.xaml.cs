using PilotNotes.Core;
namespace NotesMaui;
public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        BindingContext = new NotesViewModel(new JsonNoteStore(Path.Combine(FileSystem.AppDataDirectory,"notes.json")));
    }
}
