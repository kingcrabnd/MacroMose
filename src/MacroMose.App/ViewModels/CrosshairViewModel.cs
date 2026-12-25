using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroMose.App.Core.Abstractions;
using MacroMose.App.Core.Models;

namespace MacroMose.App.ViewModels;

public sealed partial class CrosshairViewModel : ObservableObject
{
    private readonly ICrosshairOverlayService _overlayService;
    private bool _isLoading;

    public IReadOnlyList<CrosshairShape> Shapes { get; } = Enum.GetValues<CrosshairShape>();

    public IReadOnlyList<string> ColorPresets { get; } =
    [
        "#FF2D2D", // Đỏ
        "#22C55E", // Xanh lá
        "#06B6D4", // Xanh ngọc
        "#FACC15", // Vàng
        "#FFFFFF"  // Trắng
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleButtonText))]
    private bool _isEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SizeDisplayText))]
    private int _size = 8;

    [ObservableProperty]
    private CrosshairShape _shape = CrosshairShape.Dot;

    [ObservableProperty]
    private string _colorHex = "#FF2D2D";

    [ObservableProperty]
    private int _offsetX;

    [ObservableProperty]
    private int _offsetY;

    public string SizeDisplayText => $"{Size} px";

    public string ToggleButtonText => IsEnabled
        ? "● Đang bật — Tắt tâm ngắm"
        : "○ Đang tắt — Bật tâm ngắm";

    public event EventHandler? PreviewChanged;

    public CrosshairViewModel(ICrosshairOverlayService overlayService)
    {
        ArgumentNullException.ThrowIfNull(overlayService);
        _overlayService = overlayService;
    }

    public void LoadFrom(CrosshairSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _isLoading = true;
        try
        {
            IsEnabled = settings.IsEnabled;
            Size = Math.Clamp(settings.Size, 2, 40);
            Shape = settings.Shape;
            ColorHex = string.IsNullOrWhiteSpace(settings.ColorHex) ? "#FF2D2D" : settings.ColorHex;
            OffsetX = settings.OffsetX;
            OffsetY = settings.OffsetY;
        }
        finally
        {
            _isLoading = false;
        }

        ApplyToOverlay();
    }

    public CrosshairSettings ToSettings() => new()
    {
        IsEnabled = IsEnabled,
        Size = Math.Clamp(Size, 2, 40),
        Shape = Shape,
        ColorHex = ColorHex,
        OffsetX = OffsetX,
        OffsetY = OffsetY
    };

    [RelayCommand]
    private void ToggleEnabled() => IsEnabled = !IsEnabled;

    [RelayCommand]
    private void SelectColor(string? colorHex)
    {
        if (!string.IsNullOrWhiteSpace(colorHex))
        {
            ColorHex = colorHex;
        }
    }

    [RelayCommand]
    private void MoveUp() => OffsetY--;

    [RelayCommand]
    private void MoveDown() => OffsetY++;

    [RelayCommand]
    private void MoveLeft() => OffsetX--;

    [RelayCommand]
    private void MoveRight() => OffsetX++;

    [RelayCommand]
    private void ResetPosition()
    {
        OffsetX = 0;
        OffsetY = 0;
    }

    partial void OnIsEnabledChanged(bool value) => ApplyToOverlay();

    partial void OnSizeChanged(int value)
    {
        int clamped = Math.Clamp(value, 2, 40);
        if (clamped != value)
        {
            Size = clamped;
            return;
        }

        ApplyToOverlay();
    }

    partial void OnShapeChanged(CrosshairShape value) => ApplyToOverlay();

    partial void OnColorHexChanged(string value) => ApplyToOverlay();

    partial void OnOffsetXChanged(int value) => ApplyToOverlay();

    partial void OnOffsetYChanged(int value) => ApplyToOverlay();

    private void ApplyToOverlay()
    {
        if (_isLoading)
        {
            return;
        }

        _overlayService.Apply(ToSettings());
        PreviewChanged?.Invoke(this, EventArgs.Empty);
    }
}
