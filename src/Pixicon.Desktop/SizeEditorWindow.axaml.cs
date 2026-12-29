using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.ViewModels;

namespace Pixicon.Desktop;

public partial class SizeEditorWindow : Window
{
    private bool _shapeRefreshQueued;

    public SizeEditorWindow()
    {
        InitializeComponent();
        ConfigureWindowSurface();
        Opened += (_, _) =>
        {
            ApplyRoundedClip(SizeEditorContent, 7);
            RoundedWindowRegion.Apply(this, 8);
        };
        ScalingChanged += (_, _) => QueueWindowShapeRefresh();
        PositionChanged += (_, _) => QueueWindowShapeRefresh();
    }

    public bool Confirmed { get; private set; }

    private void QueueWindowShapeRefresh()
    {
        if (_shapeRefreshQueued)
            return;

        _shapeRefreshQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _shapeRefreshQueued = false;
            ApplyRoundedClip(SizeEditorContent, 7);
            RoundedWindowRegion.Apply(this, 8);
        }, DispatcherPriority.Loaded);
    }

    private void ConfigureWindowSurface()
    {
        if (OperatingSystem.IsWindows())
        {
            TransparencyLevelHint = [WindowTransparencyLevel.None];
            return;
        }

        Background = Brushes.Transparent;
    }

    private void SizeEditorContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(SizeEditorContent, 7);

    private static void ApplyRoundedClip(Control control, double radius)
    {
        var width = control.Bounds.Width;
        var height = control.Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        var safeRadius = Math.Min(radius, Math.Min(width, height) / 2);
        control.Clip = new RectangleGeometry(new Rect(0, 0, width, height), safeRadius, safeRadius);
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SizeEditorViewModel)
            Confirmed = true;
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        Confirmed = false;
        Close();
    }

    private void CloseWindow_Click(object? sender, RoutedEventArgs e)
    {
        Confirmed = false;
        Close();
    }
}
