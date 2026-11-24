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
    private readonly MainWindowViewModel _viewModel;
    private bool _shapeRefreshQueued;

    public MainWindow()
    {
        _viewModel = new MainWindowViewModel();
        InitializeComponent();
        ConfigureWindowSurface();
        DataContext = _viewModel;
        DragDrop.SetAllowDrop(PreviewViewport, true);
        PreviewViewport.AddHandler(DragDrop.DragOverEvent, Preview_DragOver);
        PreviewViewport.AddHandler(DragDrop.DropEvent, Preview_Drop);
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(MainWindowViewModel.PreviewImage) or nameof(MainWindowViewModel.HasImage) or nameof(MainWindowViewModel.PreserveAlpha))
                Dispatcher.UIThread.Post(UpdatePreviewSize);
        };
        Opened += (_, _) =>
        {
            UpdateWindowShape();
            UpdatePreviewSize();
        };
        // The native rounded region is sized in physical pixels: rebuild it after a
        // DPI change or when the window lands on another monitor.
        ScalingChanged += (_, _) => QueueWindowShapeRefresh();
        PositionChanged += (_, _) => QueueWindowShapeRefresh();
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
            UpdateWindowShape();
        }
    }

    private async void ChooseImage_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = _viewModel.ImagePickerTitle,
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(_viewModel.ImageFileTypeName) { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif", "*.tif", "*.tiff"] }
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

    private void PreviewHost_SizeChanged(object? sender, SizeChangedEventArgs e) => UpdatePreviewSize();

    private void Window_SizeChanged(object? sender, SizeChangedEventArgs e) => UpdateWindowShape();

    private void ConfigureWindowSurface()
    {
        if (OperatingSystem.IsWindows())
        {
            TransparencyLevelHint = [WindowTransparencyLevel.None];
            return;
        }

        Background = Brushes.Transparent;
    }

    private void WindowContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(WindowContent, WindowState == WindowState.Maximized ? 0 : 19);

    private void PreviewImageContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(PreviewImageContent, 16);

    private void DropContentClip_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(DropContentClip, 16);

    private void QueueWindowShapeRefresh()
    {
        if (_shapeRefreshQueued)
            return;

        _shapeRefreshQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _shapeRefreshQueued = false;
            UpdateWindowShape();
        }, DispatcherPriority.Loaded);
    }

    private void UpdateWindowShape()
    {
        var maximized = WindowState == WindowState.Maximized;
        MainWindowFrame.CornerRadius = new CornerRadius(maximized ? 0 : 20);
        ApplyRoundedClip(WindowContent, maximized ? 0 : 19);
        ApplyRoundedClip(PreviewImageContent, 16);
        ApplyRoundedClip(DropContentClip, 16);
        RoundedWindowRegion.Apply(this, maximized ? 0 : 20);
    }

    private static void ApplyRoundedClip(Control control, double radius)
    {
        var width = control.Bounds.Width;
        var height = control.Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        var safeRadius = Math.Min(radius, Math.Min(width, height) / 2);
        control.Clip = new RectangleGeometry(new Rect(0, 0, width, height), safeRadius, safeRadius);
    }

    private void UpdatePreviewSize()
    {
        if (_viewModel.PreviewImage is not { } image || PreviewHost.Bounds.Width <= 0 || PreviewHost.Bounds.Height <= 0)
        {
            PreviewViewport.Width = double.NaN;
            PreviewViewport.Height = double.NaN;
            PreviewViewport.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            PreviewViewport.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
            return;
        }

        // Resize the whole drop area to the image ratio, so square images have a square preview frame.
        var ratio = (double)image.PixelSize.Width / image.PixelSize.Height;
        var maxWidth = Math.Max(1, PreviewHost.Bounds.Width - 40);
        var maxHeight = Math.Max(1, PreviewHost.Bounds.Height - 40);
        var width = Math.Min(maxWidth, maxHeight * ratio);
        var height = width / ratio;
        if (height > maxHeight)
        {
            height = maxHeight;
            width = height * ratio;
        }

        PreviewViewport.Width = width;
        PreviewViewport.Height = height;
        PreviewViewport.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;
        PreviewViewport.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
    }

    private void RemoveImage_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.RemoveImage();
        UpdatePreviewSize();
    }

    private async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.ResetPendingSettings();
        var settingsWindow = new SettingsWindow { DataContext = _viewModel };
        await settingsWindow.ShowDialog<bool>(this);
    }

    private async void SaveIcon_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SourcePath is not { } source) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Zapisz ikonę",
            SuggestedFileName = $"{Path.GetFileNameWithoutExtension(source)}-{_viewModel.SelectedSize}.ico",
            DefaultExtension = "ico",
            FileTypeChoices = [new FilePickerFileType("Ikona ICO") { Patterns = ["*.ico"] }]
        });
        if (file is null) return;

        try
        {
            var path = file.TryGetLocalPath() ?? file.Path.LocalPath;
            await IconExportService.SaveAsync(source, path, _viewModel.SelectedSize, _viewModel.PreserveAlpha);
            _viewModel.SetStatus("status.saved", Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            _viewModel.SetStatus("status.saveFailed", ex.Message);
        }
    }

    private void MinimizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow_Click(object? sender, RoutedEventArgs e) => Close();

    private void ResizeWest_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResizeDrag(WindowEdge.West, e);
    private void ResizeEast_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResizeDrag(WindowEdge.East, e);
    private void ResizeNorth_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResizeDrag(WindowEdge.North, e);
    private void ResizeSouth_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResizeDrag(WindowEdge.South, e);
}
