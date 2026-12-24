using System.Windows;
using Microsoft.Win32;

namespace MacroMose.App.Services;

public sealed class WpfDialogService : IDialogService
{
    public void ShowInfo(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowWarning(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowError(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public string? ShowOpenJsonDialog(string title)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = "File JSON (*.json)|*.json|Tất cả file (*.*)|*.*",
            CheckFileExists = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowSaveJsonDialog(string title, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = "File JSON (*.json)|*.json",
            DefaultExt = ".json",
            FileName = defaultFileName
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
