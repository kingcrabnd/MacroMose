namespace MacroMose.App.Interop;

/// <summary>
/// Converts between Win32 physical screen coordinates and center-relative coordinates
/// where (0, 0) is the center of the primary screen (matching CrosshairOverlayWindow).
/// </summary>
internal static class ScreenCoordinateHelper
{
    public static (int CenterX, int CenterY) GetPrimaryScreenCenter()
    {
        int width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        int height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        return (width / 2, height / 2);
    }

    public static (int OffsetX, int OffsetY) ToCenterRelative(int screenX, int screenY)
    {
        (int cx, int cy) = GetPrimaryScreenCenter();
        return (screenX - cx, screenY - cy);
    }

    public static (int ScreenX, int ScreenY) ToScreenAbsolute(int offsetX, int offsetY)
    {
        (int cx, int cy) = GetPrimaryScreenCenter();
        return (cx + offsetX, cy + offsetY);
    }
}
