using Avalonia.Controls;
using Avalonia.Interactivity;
using Pixicon.Desktop.ViewModels;

namespace Pixicon.Desktop;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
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
