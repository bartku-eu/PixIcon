using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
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
        AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel);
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

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Dispose();
        base.OnClosed(e);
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
            AllowMultiple = true,
            FileTypeFilter =
            [
                new FilePickerFileType(_viewModel.ImageFileTypeName) { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif", "*.tif", "*.tiff"] }
            ]
        });

        if (files.Count == 0) return;

        var paths = files
            .Select(file => file.TryGetLocalPath() ?? file.Path.LocalPath)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .ToArray();

        if (paths.Length == 1)
            await _viewModel.LoadImageAsync(paths[0]);
        else if (paths.Length > 1)
            await _viewModel.LoadFilesAsync(paths);
    }

    private async void ChooseFolder_Click(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = _viewModel.FolderPickerTitle,
            AllowMultiple = false
        });

        if (folders.Count == 0) return;

        var path = folders[0].TryGetLocalPath() ?? folders[0].Path.LocalPath;
        await _viewModel.LoadFolderAsync(path);
    }

    private async void Preview_Drop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is null) return;

        var paths = files
            .Select(file => file.TryGetLocalPath() ?? file.Path.LocalPath)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .ToArray();

        if (paths.Length == 0) return;

        if (paths.Length == 1 && Directory.Exists(paths[0]))
            await _viewModel.LoadFolderAsync(paths[0]);
        else if (paths.Length == 1)
            await _viewModel.LoadImageAsync(paths[0]);
        else
            await _viewModel.LoadFilesAsync(paths);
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

    private void WindowContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(WindowContent, WindowState == WindowState.Maximized ? 0 : 9);

    private void PreviewImageContent_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(PreviewImageContent, 8);

    private void DropContentClip_SizeChanged(object? sender, SizeChangedEventArgs e) => ApplyRoundedClip(DropContentClip, 8);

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
        MainWindowFrame.CornerRadius = new CornerRadius(maximized ? 0 : 10);
        ApplyRoundedClip(WindowContent, maximized ? 0 : 9);
        ApplyRoundedClip(PreviewImageContent, 8);
        ApplyRoundedClip(DropContentClip, 8);
        RoundedWindowRegion.Apply(this, maximized ? 0 : 10);
        ResizeWest.IsVisible = !maximized;
        ResizeEast.IsVisible = !maximized;
        ResizeNorth.IsVisible = !maximized;
        ResizeSouth.IsVisible = !maximized;
        ResizeNorthWest.IsVisible = !maximized;
        ResizeNorthEast.IsVisible = !maximized;
        ResizeSouthWest.IsVisible = !maximized;
        ResizeSouthEast.IsVisible = !maximized;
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

    private async void PreviewSizes_Click(object? sender, RoutedEventArgs e)
    {
        var source = _viewModel.PreviewSourcePath;
        if (source is null) return;

        var icoSizes = _viewModel.SelectedIcoSizes;
        var pngSizes = _viewModel.SelectedPngSizes;
        if (icoSizes.Count == 0 && pngSizes.Count == 0)
        {
            _viewModel.SetStatus("status.noSizes");
            return;
        }

        var previewViewModel = new SizePreviewViewModel(
            source, icoSizes, pngSizes, _viewModel.PreserveAlpha, _viewModel.TrimTransparentMargins);
        try
        {
            var previewWindow = new SizePreviewWindow { DataContext = previewViewModel };
            await previewWindow.ShowDialog(this);
        }
        finally
        {
            previewViewModel.Dispose();
        }
    }

    private async void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.V || !e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;

        e.Handled = true;
        if (_viewModel.IsExporting)
            return;

        await PasteFromClipboardAsync();
    }

    private async Task PasteFromClipboardAsync()
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
        {
            _viewModel.SetStatus("status.clipboardEmpty");
            return;
        }

        string? path = null;
        try
        {
            using var bitmap = await clipboard.TryGetBitmapAsync();
            if (bitmap is null)
            {
                _viewModel.SetStatus("status.clipboardEmpty");
                return;
            }

            path = ClipboardFileService.CreateTempPath(DateTime.Now);
            using (var stream = File.Create(path))
                bitmap.Save(stream, PngBitmapEncoderOptions.Default);

            await _viewModel.LoadPastedImageAsync(path);
            path = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException)
        {
            if (path is not null)
            {
                try { File.Delete(path); }
                catch (Exception deleteEx) when (deleteEx is IOException or UnauthorizedAccessException) { }
            }

            _viewModel.SetStatus("status.clipboardFailed", ex.Message);
        }
    }

    private void ClearQueue_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.ClearBatch();
        UpdatePreviewSize();
    }

    private void CancelExport_Click(object? sender, RoutedEventArgs e) => _viewModel.CancelExport();

    private async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        _viewModel.ResetPendingSettings();
        var settingsWindow = new SettingsWindow { DataContext = _viewModel };
        await settingsWindow.ShowDialog<bool>(this);
    }

    private async void SaveIcon_Click(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.IsBatchMode)
        {
            await ExportPackageAsync();
            return;
        }

        if (_viewModel.SourcePath is not { } source) return;

        var icoSizes = _viewModel.SelectedIcoSizes;
        var pngSizes = _viewModel.SelectedPngSizes;
        if (icoSizes.Count == 0 && pngSizes.Count == 0)
        {
            _viewModel.SetStatus("status.noSizes");
            return;
        }

        try
        {
            // A single file can hold only one format, so mixed output becomes a package folder.
            switch (IconExportService.GetSingleSaveMode(icoSizes.Count, pngSizes.Count))
            {
                case SingleSaveMode.IcoFile:
                    await SaveSingleIcoAsync(source, icoSizes);
                    break;
                case SingleSaveMode.PngFile:
                    await SaveSinglePngAsync(source, pngSizes[0]);
                    break;
                default:
                    await ExportSinglePackageAsync(source, icoSizes, pngSizes);
                    break;
            }
        }
        catch (Exception ex)
        {
            _viewModel.SetStatus("status.saveFailed", ex.Message);
        }
    }

    private async Task SaveSingleIcoAsync(string source, IReadOnlyList<int> icoSizes)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = _viewModel.SaveDialogTitle,
            SuggestedFileName = $"{Path.GetFileNameWithoutExtension(source)}.ico",
            DefaultExtension = "ico",
            FileTypeChoices =
            [
                new FilePickerFileType(_viewModel.IcoFileTypeName) { Patterns = ["*.ico"] }
            ]
        });
        if (file is null) return;

        var path = file.TryGetLocalPath() ?? file.Path.LocalPath;
        if (Path.GetExtension(path).ToLowerInvariant() != ".ico")
            path = Path.ChangeExtension(path, ".ico");

        await IconExportService.SaveIcoAsync(source, path, icoSizes, _viewModel.PreserveAlpha, _viewModel.TrimTransparentMargins);
        _viewModel.SetStatus("status.saved", Path.GetFileName(path));
    }

    private async Task SaveSinglePngAsync(string source, int size)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = _viewModel.SaveDialogTitle,
            SuggestedFileName = $"{Path.GetFileNameWithoutExtension(source)}.png",
            DefaultExtension = "png",
            FileTypeChoices =
            [
                new FilePickerFileType(_viewModel.PngFileTypeName) { Patterns = ["*.png"] }
            ]
        });
        if (file is null) return;

        var path = file.TryGetLocalPath() ?? file.Path.LocalPath;
        if (Path.GetExtension(path).ToLowerInvariant() != ".png")
            path = Path.ChangeExtension(path, ".png");

        await IconExportService.SavePngAsync(source, path, size, _viewModel.PreserveAlpha, _viewModel.TrimTransparentMargins);
        _viewModel.SetStatus("status.saved", Path.GetFileName(path));
    }

    private async Task ExportSinglePackageAsync(string source, IReadOnlyList<int> icoSizes, IReadOnlyList<int> pngSizes)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = _viewModel.ExportFolderTitle,
            AllowMultiple = false
        });
        if (folders.Count == 0) return;

        var root = folders[0].TryGetLocalPath() ?? folders[0].Path.LocalPath;
        var options = new BatchExportOptions(
            root, icoSizes, pngSizes, _viewModel.PreserveAlpha, _viewModel.TrimTransparentMargins);
        var summary = await Task.Run(() => BatchExportService.Export(new[] { source }, options));
        var outcome = summary.Items.FirstOrDefault();

        if (outcome is null || !outcome.Success)
        {
            _viewModel.SetStatus("status.saveFailed", outcome?.Error ?? "Unknown error");
            return;
        }

        var folderName = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        _viewModel.SetStatus("status.savedSinglePackage", string.IsNullOrEmpty(folderName) ? root : folderName);
    }

    private async void EditSizes_Click(object? sender, RoutedEventArgs e)
    {
        var editorViewModel = new SizeEditorViewModel(_viewModel.SelectedIcoSizes, _viewModel.SelectedPngSizes);
        var editorWindow = new SizeEditorWindow { DataContext = editorViewModel };
        await editorWindow.ShowDialog(this);
        if (editorWindow.Confirmed)
            _viewModel.ApplySelectedSizes(editorViewModel.SelectedIcoSizes, editorViewModel.SelectedPngSizes);
    }

    private async Task ExportPackageAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = _viewModel.ExportFolderTitle,
            AllowMultiple = false
        });

        if (folders.Count == 0) return;

        var path = folders[0].TryGetLocalPath() ?? folders[0].Path.LocalPath;
        await _viewModel.ExportBatchAsync(path);
    }

    private void MinimizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeWindow_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseWindow_Click(object? sender, RoutedEventArgs e) => Close();

    private void ResizeWest_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.West, e);
    private void ResizeEast_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.East, e);
    private void ResizeNorth_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.North, e);
    private void ResizeSouth_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.South, e);
    private void ResizeNorthWest_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.NorthWest, e);
    private void ResizeNorthEast_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.NorthEast, e);
    private void ResizeSouthWest_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.SouthWest, e);
    private void ResizeSouthEast_PointerPressed(object? sender, PointerPressedEventArgs e) => BeginResize(WindowEdge.SouthEast, e);

    private void BeginResize(WindowEdge edge, PointerPressedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
            return;

        BeginResizeDrag(edge, e);
    }
}
