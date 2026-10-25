using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Pixicon.Desktop.ViewModels;

namespace Pixicon.Desktop;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        Opened += (_, _) => ApplyRoundedClip();
    }

    private void SettingsContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip();

    private void ApplyRoundedClip()
    {
        var width = SettingsContent.Bounds.Width;
        var height = SettingsContent.Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        var radius = Math.Min(17, Math.Min(width, height) / 2);
        SettingsContent.Clip = new RectangleGeometry(new Rect(0, 0, width, height), radius, radius);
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
