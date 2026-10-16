using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.ViewModels;

namespace Pixicon.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        DragDrop.SetAllowDrop(PreviewViewport, true);
        PreviewViewport.AddHandler(DragDrop.DragOverEvent, Preview_DragOver);
        PreviewViewport.AddHandler(DragDrop.DropEvent, Preview_Drop);
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(MainWindowViewModel.PreviewImage) or nameof(MainWindowViewModel.HasImage) or nameof(MainWindowViewModel.PreserveAlpha))
                Dispatcher.UIThread.Post(UpdatePreviewSize);
        };
        Opened += (_, _) => UpdatePreviewSize();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && MaximizeIcon is not null)
        {
            var maximized = WindowState == WindowState.Maximized;
            MaximizeIcon.Data = Geometry.Parse(maximized
                ? "M 3,1 L 11,1 L 11,9 L 3,9 Z M 1,3 L 1,11 L 9,11 L 9,9"
                : "M 1,1 L 11,1 L 11,11 L 1,11 Z");
        }
    }

    private async void ChooseImage_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Wybierz obraz",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Obrazy") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif", "*.tif", "*.tiff"] }
            ]
        });
        if (files.Count > 0) await _viewModel.LoadImageAsync(files[0].TryGetLocalPath() ?? files[0].Path.LocalPath);
    }

    private async void Preview_Drop(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.TryGetFiles()?.FirstOrDefault() is { } file)
            await _viewModel.LoadImageAsync(file.TryGetLocalPath() ?? file.Path.LocalPath);
    }

    private static void Preview_DragOver(object? sender, DragEventArgs e) =>
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;

    private void PreviewViewport_SizeChanged(object? sender, SizeChangedEventArgs e) => UpdatePreviewSize();

    private void UpdatePreviewSize()
    {
        if (_viewModel.PreviewImage is not { } image || PreviewViewport.Bounds.Width <= 0 || PreviewViewport.Bounds.Height <= 0)
        {
            PreviewCanvas.Width = double.NaN;
            PreviewCanvas.Height = double.NaN;
            return;
        }

        // The preview canvas follows the source ratio, so a square image has no dotted side gutters.
        var ratio = (double)image.PixelSize.Width / image.PixelSize.Height;
        var maxWidth = Math.Max(80, PreviewViewport.Bounds.Width - 30);
        var maxHeight = Math.Max(80, PreviewViewport.Bounds.Height - 30);
        var width = Math.Min(maxWidth, maxHeight * ratio);
        var height = width / ratio;
        if (height > maxHeight)
        {
            height = maxHeight;
            width = height * ratio;
        }

        PreviewCanvas.Width = width;
        PreviewCanvas.Height = height;
        PreviewCanvas.Background = _viewModel.PreserveAlpha ? CreateCheckerboard() : Brushes.White;
    }

    private static IBrush CreateCheckerboard()
    {
        var visual = new DrawingGroup();
        using (var context = visual.Open())
        {
            context.DrawRectangle(new SolidColorBrush(Color.Parse("#F4F7FB")), null, new Rect(0, 0, 32, 32));
            context.DrawRectangle(new SolidColorBrush(Color.Parse("#E8EDF4")), null, new Rect(0, 0, 16, 16));
            context.DrawRectangle(new SolidColorBrush(Color.Parse("#E8EDF4")), null, new Rect(16, 16, 16, 16));
        }
        return new DrawingBrush(visual) { TileMode = TileMode.Tile, DestinationRect = new RelativeRect(0, 0, 32, 32, RelativeUnit.Absolute) };
    }

    private void PreviewImageControl_OnPointerPressed(object? sender, PointerPressedEventArgs e) { }

    private void RemoveImage_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.RemoveImage();
        UpdatePreviewSize();
    }

    private async void SaveIcon_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SourcePath is not { } source) return;
        var format = _viewModel.SelectedFormat;
        if (format == "ICO" && _viewModel.SelectedSize > 256)
        {
            format = "PNG";
            _viewModel.SelectedFormat = "PNG";
            _viewModel.StatusMessage = "Rozmiar powyżej 256 px wymaga formatu PNG.";
        }

        var extension = format.ToLowerInvariant();
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Zapisz ikonę",
            SuggestedFileName = $"{Path.GetFileNameWithoutExtension(source)}-{_viewModel.SelectedSize}.{extension}",
            DefaultExtension = extension,
            FileTypeChoices = [new FilePickerFileType(format) { Patterns = [$"*.{extension}"] }]
        });
        if (file is null) return;

        try
        {
            var path = file.TryGetLocalPath() ?? file.Path.LocalPath;
            await IconExportService.SaveAsync(source, path, _viewModel.SelectedSize, _viewModel.PreserveAlpha);
            _viewModel.StatusMessage = $"Zapisano: {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Nie udało się zapisać ikony: {ex.Message}";
        }
    }

    private void MinimizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow_Click(object? sender, RoutedEventArgs e) => Close();
}
