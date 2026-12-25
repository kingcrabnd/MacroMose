namespace MacroMose.App.Core.Models;

public enum CrosshairShape
{
    Dot,
    Plus,
    Circle,
    CircleCenter,
    Cross
}

public sealed class CrosshairSettings
{
    public bool IsEnabled { get; set; }

    public int Size { get; set; } = 8;

    public CrosshairShape Shape { get; set; } = CrosshairShape.Dot;

    public string ColorHex { get; set; } = "#FF2D2D";

    public int OffsetX { get; set; }

    public int OffsetY { get; set; }

    public CrosshairSettings Clone() => new()
    {
        IsEnabled = IsEnabled,
        Size = Math.Clamp(Size, 2, 40),
        Shape = Shape,
        ColorHex = string.IsNullOrWhiteSpace(ColorHex) ? "#FF2D2D" : ColorHex,
        OffsetX = OffsetX,
        OffsetY = OffsetY
    };
}
