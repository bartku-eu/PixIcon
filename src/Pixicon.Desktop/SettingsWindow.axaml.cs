using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.ViewModels;

namespace Pixicon.Desktop;

public partial class SettingsWindow : Window
{
    private static readonly Uri WebsiteUri = new("https://bartku.eu");
    private static readonly Uri GitHubUri = new("https://github.bartku.eu");

    public SettingsWindow()
    {
        InitializeComponent();
        ConfigureWindowSurface();
        Opened += (_, _) =>
        {
            ApplyRoundedClip(SettingsContent, 7);
            RoundedWindowRegion.Apply(this, 8);
        };
        ScalingChanged += (_, _) => QueueWindowShapeRefresh();
        PositionChanged += (_, _) => QueueWindowShapeRefresh();
    }

    private bool _shapeRefreshQueued;

    private void QueueWindowShapeRefresh()
    {
        if (_shapeRefreshQueued)
            return;

        _shapeRefreshQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _shapeRefreshQueued = false;
            ApplyRoundedClip(SettingsContent, 7);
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

    private void SettingsContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(SettingsContent, 7);

    private static void ApplyRoundedClip(Control control, double radius)
    {
        var width = control.Bounds.Width;
        var height = control.Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        var safeRadius = Math.Min(radius, Math.Min(width, height) / 2);
        control.Clip = new RectangleGeometry(new Rect(0, 0, width, height), safeRadius, safeRadius);
    }

    private void Website_Click(object? sender, RoutedEventArgs e) => OpenUri(WebsiteUri);

    private void GitHub_Click(object? sender, RoutedEventArgs e) => OpenUri(GitHubUri);

    private void OpenUri(Uri uri)
    {
        var launcher = TopLevel.GetTopLevel(this)?.Launcher;
        if (launcher is not null)
            _ = launcher.LaunchUriAsync(uri);
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.ApplySettings();

        Close(true);
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.ResetPendingSettings();

        Close(false);
    }

    private void CloseWindow_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
            viewModel.ResetPendingSettings();

        Close(false);
    }
}
