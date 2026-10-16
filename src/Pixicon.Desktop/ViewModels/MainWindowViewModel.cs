using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Pixicon.Desktop.Infrastructure;

namespace Pixicon.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private static readonly IconSizeOption[] SupportedSizes = new[] { 16, 24, 32, 48, 64, 128, 256, 512, 1024 }.Select(size => new IconSizeOption(size)).ToArray();
    private Bitmap? _previewImage;
    private string? _sourcePath;
    private string _fileName = "Nie wybrano pliku";
    private string _dimensions = "Upuść obraz w polu podglądu";
    private string _statusMessage = "Gotowy do pracy";
    private IconSizeOption _selectedSizeOption = SupportedSizes[6];
    private bool _preserveAlpha = true;
    private string _selectedFormat = "ICO";

    public IReadOnlyList<IconSizeOption> Sizes => SupportedSizes;
    public IReadOnlyList<string> Formats { get; } = ["ICO", "PNG"];
    public Bitmap? PreviewImage { get => _previewImage; private set => SetProperty(ref _previewImage, value); }
    public string? SourcePath { get => _sourcePath; private set => SetProperty(ref _sourcePath, value); }
    public string FileName { get => _fileName; private set => SetProperty(ref _fileName, value); }
    public string Dimensions { get => _dimensions; private set => SetProperty(ref _dimensions, value); }
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }
    public IconSizeOption SelectedSizeOption { get => _selectedSizeOption; set { if (SetProperty(ref _selectedSizeOption, value)) { OnPropertyChanged(nameof(SelectedSize)); OnPropertyChanged(nameof(IsIcoAvailable)); } } }
    public int SelectedSize => SelectedSizeOption.Value;
    public bool PreserveAlpha { get => _preserveAlpha; set => SetProperty(ref _preserveAlpha, value); }
    public string SelectedFormat { get => _selectedFormat; set => SetProperty(ref _selectedFormat, value); }
    public bool IsIcoAvailable => SelectedSize <= 256;
    public bool HasImage => PreviewImage is not null;

    public async Task LoadImageAsync(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp" or ".bmp" or ".gif" or ".tif" or ".tiff"))
        {
            StatusMessage = "Ten format obrazu nie jest obsługiwany.";
            return;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var bitmap = new Bitmap(stream);
            var previous = PreviewImage;
            PreviewImage = bitmap;
            SourcePath = path;
            FileName = Path.GetFileName(path);
            Dimensions = $"{bitmap.PixelSize.Width} × {bitmap.PixelSize.Height} px";
            StatusMessage = "Obraz wczytany. Możesz dostosować ustawienia.";
            previous?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            StatusMessage = $"Nie udało się otworzyć obrazu: {ex.Message}";
        }
    }

    public void RemoveImage()
    {
        PreviewImage?.Dispose();
        PreviewImage = null;
        SourcePath = null;
        FileName = "Nie wybrano pliku";
        Dimensions = "Upuść obraz w polu podglądu";
        StatusMessage = "Obraz usunięty";
    }
}

public sealed record IconSizeOption(int Value)
{
    public string Label => $"{Value} × {Value} px";
    public override string ToString() => Label;
}
