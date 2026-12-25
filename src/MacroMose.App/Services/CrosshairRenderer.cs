using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MacroMose.App.Core.Models;

namespace MacroMose.App.Services;

/// <summary>
/// Shared vector drawing logic for both the click-through screen overlay and the in-app preview canvas.
/// </summary>
public static class CrosshairRenderer
{
    public static void Draw(Canvas canvas, CrosshairShape shape, double size, string colorHex, double offsetX = 0, double offsetY = 0)
    {
        if (canvas.ActualWidth <= 0 || canvas.ActualHeight <= 0)
        {
            return;
        }

        canvas.Children.Clear();

        double x = (canvas.ActualWidth / 2.0) + offsetX;
        double y = (canvas.ActualHeight / 2.0) + offsetY;
        double clampedSize = Math.Clamp(size, 2, 40);
        SolidColorBrush brush = ParseBrush(colorHex);

        switch (shape)
        {
            case CrosshairShape.Plus:
                DrawPlus(canvas, x, y, clampedSize, brush);
                break;

            case CrosshairShape.Circle:
                DrawCircle(canvas, x, y, clampedSize, brush);
                break;

            case CrosshairShape.CircleCenter:
                DrawCircle(canvas, x, y, clampedSize, brush);
                DrawDot(canvas, x, y, Math.Max(2, clampedSize / 3.0), brush);
                break;

            case CrosshairShape.Cross:
                DrawCross(canvas, x, y, clampedSize, brush);
                break;

            default:
                DrawDot(canvas, x, y, clampedSize, brush);
                break;
        }
    }

    private static SolidColorBrush ParseBrush(string colorHex)
    {
        try
        {
            if (ColorConverter.ConvertFromString(colorHex) is Color color)
            {
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                return brush;
            }
        }
        catch
        {
            // Fallback to default vibrant red.
        }

        var fallback = new SolidColorBrush(Color.FromRgb(255, 45, 45));
        fallback.Freeze();
        return fallback;
    }

    private static void DrawDot(Canvas canvas, double x, double y, double size, Brush brush)
    {
        var dot = new Ellipse
        {
            Width = size,
            Height = size,
            Fill = brush
        };

        Canvas.SetLeft(dot, x - (size / 2.0));
        Canvas.SetTop(dot, y - (size / 2.0));
        canvas.Children.Add(dot);
    }

    private static void DrawPlus(Canvas canvas, double x, double y, double size, Brush brush)
    {
        double thickness = Math.Max(1, size / 5.0);
        AddLine(canvas, x - size, y, x + size, y, thickness, brush);
        AddLine(canvas, x, y - size, x, y + size, thickness, brush);
    }

    private static void DrawCircle(Canvas canvas, double x, double y, double size, Brush brush)
    {
        var circle = new Ellipse
        {
            Width = size * 2.0,
            Height = size * 2.0,
            Stroke = brush,
            StrokeThickness = Math.Max(1, size / 8.0),
            Fill = Brushes.Transparent
        };

        Canvas.SetLeft(circle, x - size);
        Canvas.SetTop(circle, y - size);
        canvas.Children.Add(circle);
    }

    private static void DrawCross(Canvas canvas, double x, double y, double size, Brush brush)
    {
        double thickness = Math.Max(1, size / 5.0);
        AddLine(canvas, x - size, y - size, x + size, y + size, thickness, brush);
        AddLine(canvas, x - size, y + size, x + size, y - size, thickness, brush);
    }

    private static void AddLine(Canvas canvas, double x1, double y1, double x2, double y2, double thickness, Brush brush)
    {
        canvas.Children.Add(new Line
        {
            X1 = x1,
            Y1 = y1,
            X2 = x2,
            Y2 = y2,
            Stroke = brush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        });
    }
}
