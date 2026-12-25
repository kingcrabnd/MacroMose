namespace MacroMose.App.Core.Models;

public sealed class AppSettings
{
    public HotkeyGesture RecordHotkey { get; set; } = HotkeyGesture.DefaultRecord;

    public HotkeyGesture PlayHotkey { get; set; } = HotkeyGesture.DefaultPlay;

    public HotkeyGesture EmergencyStopHotkey { get; set; } = HotkeyGesture.DefaultEmergencyStop;

    /// <summary>Off by default for clean G HUB-style key + click combo recording.</summary>
    public bool RecordMouseMoves { get; set; }

    public int MinimumMoveIntervalMs { get; set; } = 12;

    public bool RecordKeyboard { get; set; } = true;

    public bool AutoSave { get; set; } = true;

    public bool StartListeningOnLaunch { get; set; }

    public CrosshairSettings Crosshair { get; set; } = new();
}
