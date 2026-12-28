using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.ViewModels;

namespace Pixicon.Desktop;

public partial class SizePreviewWindow : Window
{
    private bool _shapeRefreshQueued;

    public SizePreviewWindow()
    {
        InitializeComponent();
        ConfigureWindowSurface();
        Opened += async (_, _) =>
        {
            ApplyRoundedClip(PreviewWindowContent, 8);
            RoundedWindowRegion.Apply(this, 9);
            if (DataContext is SizePreviewViewModel viewModel)
                await viewModel.LoadAsync();
        };
        Closed += (_, _) =>
        {
            if (DataContext is SizePreviewViewModel viewModel)
                viewModel.Dispose();
        };
        ScalingChanged += (_, _) => QueueWindowShapeRefresh();
        PositionChanged += (_, _) => QueueWindowShapeRefresh();
    }

    private void QueueWindowShapeRefresh()
    {
        if (_shapeRefreshQueued)
            return;

        _shapeRefreshQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _shapeRefreshQueued = false;
            ApplyRoundedClip(PreviewWindowContent, 8);
            RoundedWindowRegion.Apply(this, 9);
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

    private void PreviewWindowContent_SizeChanged(object? sender, SizeChangedEventArgs e) =>
        ApplyRoundedClip(PreviewWindowContent, 8);

    private static void ApplyRoundedClip(Control control, double radius)
    {
        var width = control.Bounds.Width;
        var height = control.Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        var safeRadius = Math.Min(radius, Math.Min(width, height) / 2);
        control.Clip = new RectangleGeometry(new Rect(0, 0, width, height), safeRadius, safeRadius);
    }

    private void CloseWindow_Click(object? sender, RoutedEventArgs e) => Close();
}
