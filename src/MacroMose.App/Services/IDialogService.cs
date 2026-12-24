namespace MacroMose.App.Services;

public interface IDialogService
{
    void ShowInfo(string title, string message);

    void ShowWarning(string title, string message);

    void ShowError(string title, string message);

    bool Confirm(string title, string message);

    string? ShowOpenJsonDialog(string title);

    string? ShowSaveJsonDialog(string title, string defaultFileName);
}
