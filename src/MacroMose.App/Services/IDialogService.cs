namespace MacroMose.App.Services;

public interface IDialogService
{
    void ShowWarning(string title, string message);

    void ShowError(string title, string message);

    bool Confirm(string title, string message);
}
