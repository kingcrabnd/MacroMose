using System.IO;

namespace MacroMose.App.Infrastructure;

public static class AppPaths
{
    public static string DataRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MacroMose");

    public static string MacrosDirectory { get; } = Path.Combine(DataRoot, "macros");

    public static string LogsDirectory { get; } = Path.Combine(DataRoot, "logs");

    public static string SettingsFilePath { get; } = Path.Combine(DataRoot, "settings.json");
}
