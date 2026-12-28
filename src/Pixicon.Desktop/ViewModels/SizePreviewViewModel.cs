using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Pixicon.Desktop.Infrastructure;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.Settings;
using SkiaSharp;

namespace Pixicon.Desktop.ViewModels;

public enum SizePreviewFormat
{
    Ico,
    Png,
    IcoAndPng
}

public static class SizePreviewBackgrounds
{
    public const string Checker = "checker";
    public const string Light = "light";
    public const string Dark = "dark";

    private static readonly IBrush CheckerBrush = CreateCheckerBrush();
    private static readonly IBrush LightBrush = new SolidColorBrush(Color.Parse("#F7F4EC"));
    private static readonly IBrush DarkBrush = new SolidColorBrush(Color.Parse("#231A3B"));

    public static IBrush GetBrush(string id) => id switch
    {
        Light => LightBrush,
        Dark => DarkBrush,
        _ => CheckerBrush
    };

    private static IBrush CreateCheckerBrush()
    {
        var light = new SolidColorBrush(Color.Parse("#F5F2FA"));
        var dark = new SolidColorBrush(Color.Parse("#D9D2E8"));
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing
        {
            Brush = dark,
            Geometry = new RectangleGeometry(new Rect(0, 0, 24, 24))
        });
        group.Children.Add(new GeometryDrawing
        {
            Brush = light,
            Geometry = new RectangleGeometry(new Rect(0, 0, 12, 12))
        });
        group.Children.Add(new GeometryDrawing
        {
            Brush = light,
            Geometry = new RectangleGeometry(new Rect(12, 12, 12, 12))
        });

        return new DrawingBrush
        {
            Drawing = group,
            TileMode = TileMode.Tile,
            SourceRect = new RelativeRect(0, 0, 24, 24, RelativeUnit.Absolute),
            DestinationRect = new RelativeRect(0, 0, 24, 24, RelativeUnit.Absolute)
        };
    }
}

public sealed class SizePreviewItem : ObservableObject, IDisposable
{
    private Bitmap? _image;
    private IBrush _backgroundBrush;

    public SizePreviewItem(int size, SizePreviewFormat format, IBrush backgroundBrush)
    {
        Size = size;
        Format = format;
        _backgroundBrush = backgroundBrush;
    }

    public int Size { get; }
    public SizePreviewFormat Format { get; }
    public string Label => $"{Size} px";

    public string FormatLabel => Format switch
    {
        SizePreviewFormat.Ico => "ICO",
        SizePreviewFormat.Png => "PNG",
        _ => "ICO + PNG"
    };

    public Bitmap? Image
    {
        get => _image;
        set => SetProperty(ref _image, value);
    }

    public IBrush BackgroundBrush
    {
        get => _backgroundBrush;
        set => SetProperty(ref _backgroundBrush, value);
    }

    public void Dispose()
    {
        Image?.Dispose();
        Image = null;
    }
}

public sealed class SizePreviewViewModel : ObservableObject, IDisposable
{
    private readonly string _sourcePath;
    private readonly bool _preserveAlpha;
    private readonly bool _trimTransparentMargins;
    private readonly LocalizationService _localization = LocalizationService.Instance;
    private readonly CancellationTokenSource _cancellation = new();
    private readonly HashSet<int> _icoSizes;
    private readonly HashSet<int> _pngSizes;
    private string _selectedBackgroundId = SizePreviewBackgrounds.Checker;
    private string? _errorMessage;
    private bool _isLoading;
    private bool _loaded;
    private bool _disposed;

    public SizePreviewViewModel(
        string sourcePath,
        IReadOnlyList<int> icoSizes,
        IReadOnlyList<int> pngSizes,
        bool preserveAlpha,
        bool trimTransparentMargins)
    {
        _sourcePath = sourcePath;
        _preserveAlpha = preserveAlpha;
        _trimTransparentMargins = trimTransparentMargins;
        _icoSizes = icoSizes.Where(size => size > 0 && size <= IconExportService.MaxIcoSize).ToHashSet();
        _pngSizes = pngSizes.Where(size => size > 0).ToHashSet();

        var sizes = _icoSizes.Union(_pngSizes).OrderBy(size => size).ToArray();
        var brush = SizePreviewBackgrounds.GetBrush(_selectedBackgroundId);
        foreach (var size in sizes)
        {
            var format = _icoSizes.Contains(size) && _pngSizes.Contains(size)
                ? SizePreviewFormat.IcoAndPng
                : _icoSizes.Contains(size)
                    ? SizePreviewFormat.Ico
                    : SizePreviewFormat.Png;
            Items.Add(new SizePreviewItem(size, format, brush));
        }
    }

    public ObservableCollection<SizePreviewItem> Items { get; } = [];

    public IReadOnlyList<ChoiceOption> BackgroundOptions =>
    [
        new(SizePreviewBackgrounds.Checker, T("preview.bg.checker")),
        new(SizePreviewBackgrounds.Light, T("preview.bg.light")),
        new(SizePreviewBackgrounds.Dark, T("preview.bg.dark"))
    ];

    public ChoiceOption SelectedBackgroundOption
    {
        get => BackgroundOptions.FirstOrDefault(option => option.Value == _selectedBackgroundId)
            ?? BackgroundOptions[0];
        set
        {
            if (value is null || value.Value == _selectedBackgroundId) return;
            _selectedBackgroundId = value.Value;
            var brush = SizePreviewBackgrounds.GetBrush(_selectedBackgroundId);
            foreach (var item in Items)
                item.BackgroundBrush = brush;
            OnPropertyChanged();
        }
    }

    public string WindowTitle => T("preview.title");
    public string Subtitle => Format("preview.subtitle", Path.GetFileName(_sourcePath));
    public string BackgroundLabel => T("preview.background");
    public string CloseText => T("button.close");
    public string LoadingText => T("preview.loading");
    public string EmptyText => T("preview.empty");
    public string ErrorMessage
    {
        get => _errorMessage ?? string.Empty;
        private set
        {
            if (_errorMessage == value) return;
            _errorMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowError));
            OnPropertyChanged(nameof(ShowItems));
            OnPropertyChanged(nameof(ShowEmpty));
            OnPropertyChanged(nameof(HasError));
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (_isLoading == value) return;
            _isLoading = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowLoading));
            OnPropertyChanged(nameof(ShowItems));
            OnPropertyChanged(nameof(ShowEmpty));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(_errorMessage);
    public bool ShowLoading => IsLoading;
    public bool ShowError => !IsLoading && HasError;
    public bool ShowItems => !IsLoading && !HasError && Items.Count > 0;
    public bool ShowEmpty => !IsLoading && !HasError && Items.Count == 0;

    public async Task LoadAsync()
    {
        if (_loaded || _disposed) return;
        _loaded = true;

        if (Items.Count == 0)
        {
            OnPropertyChanged(nameof(ShowEmpty));
            return;
        }

        IsLoading = true;
        try
        {
            var sizes = Items.Select(item => item.Size).ToArray();
            var rendered = await Task.Run(() => RenderSizes(sizes), _cancellation.Token);
            if (_disposed) return;

            for (var index = 0; index < Items.Count; index++)
            {
                using var stream = new MemoryStream(rendered[index]);
                Items[index].Image = new Bitmap(stream);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ErrorMessage = Format("preview.error", ex.Message);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private byte[][] RenderSizes(int[] sizes)
    {
        using var source = IconExportService.Decode(_sourcePath);
        var contentBounds = _trimTransparentMargins ? IconExportService.GetContentBounds(source) : null;
        var result = new byte[sizes.Length][];

        for (var index = 0; index < sizes.Length; index++)
        {
            _cancellation.Token.ThrowIfCancellationRequested();
            using var bitmap = IconExportService.Render(source, sizes[index], _preserveAlpha, contentBounds);
            using var image = SKImage.FromBitmap(bitmap);
            using var png = image.Encode(SKEncodedImageFormat.Png, 100)
                ?? throw new InvalidOperationException("Could not encode the preview image.");
            result[index] = png.ToArray();
        }

        return result;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cancellation.Cancel();
        foreach (var item in Items)
            item.Dispose();
        Items.Clear();
        _cancellation.Dispose();
    }

    private string T(string key) => _localization.Get(key);
    private string Format(string key, params object?[] args) => _localization.Get(key, args);
}
