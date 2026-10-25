using System.Reflection;
using Avalonia.Media.Imaging;
using Pixicon.Desktop.Infrastructure;
using Pixicon.Desktop.Settings;

namespace Pixicon.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private static readonly IconSizeOption[] SupportedSizes = [.. new[] { 16, 24, 32, 48, 64, 128, 256, 512, 1024 }.Select(size => new IconSizeOption(size))];
    private readonly UserPreferences _preferences;
    private readonly LocalizationService _localization;
    private Bitmap? _previewImage;
    private string? _sourcePath;
    private string _statusKey = string.Empty;
    private object?[] _statusArguments = [];
    private IconSizeOption _selectedSizeOption;
    private string _pendingTheme = "System";
    private string _pendingLanguage = "en-US";

    public MainWindowViewModel()
    {
        _preferences = PreferencesStore.Load();
        _selectedSizeOption = SupportedSizes.FirstOrDefault(size => size.Value == _preferences.IconSize) ?? SupportedSizes[6];
        _localization = LocalizationService.Instance;
        _localization.SetLanguage(_preferences.Language);
        _localization.LanguageChanged += Localization_LanguageChanged;
        _preferences.Language = _localization.CurrentLanguage;
        _preferences.Theme = _preferences.Theme is "Light" or "Dark" ? _preferences.Theme : "System";
        _preferences.IconSize = _selectedSizeOption.Value;
        _pendingTheme = _preferences.Theme;
        _pendingLanguage = _preferences.Language;
        ThemeManager.Apply(_preferences.Theme);
    }

    public IReadOnlyList<IconSizeOption> Sizes => SupportedSizes;
    public IReadOnlyList<ChoiceOption> ThemeOptions =>
    [
        new("System", T("theme.system")),
        new("Light", T("theme.light")),
        new("Dark", T("theme.dark"))
    ];
    public IReadOnlyList<ChoiceOption> LanguageOptions => _localization.Languages
        .Select(language => new ChoiceOption(language.Code, language.DisplayName))
        .ToArray();

    public Bitmap? PreviewImage
    {
        get => _previewImage;
        private set
        {
            if (SetProperty(ref _previewImage, value))
                OnPropertyChanged(nameof(HasImage));
        }
    }

    public string? SourcePath { get => _sourcePath; private set => SetProperty(ref _sourcePath, value); }
    public string FileName => SourcePath is null ? T("file.none") : Path.GetFileName(SourcePath);
    public string StatusMessage => HasStatusMessage ? Format(_statusKey, _statusArguments) : string.Empty;
    public string AppName => "Pixicon";
    public string BrandTagline => T("app.tagline");
    public string SettingsTitle => T("settings.title");
    public string IconSizeLabel => T("settings.iconSize");
    public string IconPreviewTitle => T("settings.iconPreview");
    public string IconPreviewHint => T("settings.iconPreviewHint");
    public string PreserveAlphaTitle => T("settings.preserveAlpha");
    public string AlphaHint => T("settings.alphaHint");
    public string AppearanceTitle => T("settings.appearance");
    public string ThemeLabel => T("settings.theme");
    public string LanguageLabel => T("settings.language");
    public string SettingsWindowTitle => T("settings.windowTitle");
    public string SettingsDescription => T("settings.description");
    public string SettingsSaveText => T("settings.save");
    public string CancelText => T("settings.cancel");
    public string AboutTitle => T("about.title");
    public string SaveButtonText => T("button.save");
    public string SaveHintText => T("button.saveHint");
    public string ChooseImageText => T("button.choose");
    public string ChangeImageText => T("button.change");
    public string RemoveImageText => T("button.remove");
    public string MinimizeText => T("button.minimize");
    public string MaximizeText => T("button.maximize");
    public string CloseText => T("button.close");
    public string DropTitle => T("preview.dropTitle");
    public string DropHint => T("preview.dropHint");
    public string SupportedFormatsText => T("preview.formats");
    public string ImagePickerTitle => T("picker.imageTitle");
    public string ImageFileTypeName => T("picker.images");
    public string CopyrightText => Format("about.copyright", [DateTime.Now.Year]);
    public string BuildVersionText => Format("about.version", [GetVersion()]);
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(_statusKey);
    public ChoiceOption PendingThemeOption
    {
        get => ThemeOptions.FirstOrDefault(option => option.Value == _pendingTheme) ?? ThemeOptions[0];
        set
        {
            if (value is null || value.Value == _pendingTheme) return;
            _pendingTheme = value.Value;
            OnPropertyChanged();
        }
    }

    public ChoiceOption PendingLanguageOption
    {
        get => LanguageOptions.FirstOrDefault(option => option.Value == _pendingLanguage)
            ?? LanguageOptions.FirstOrDefault()
            ?? new ChoiceOption("en-US", "English (US)");
        set
        {
            if (value is null || value.Value == _pendingLanguage) return;
            _pendingLanguage = value.Value;
            OnPropertyChanged();
        }
    }

    public IconSizeOption SelectedSizeOption
    {
        get => _selectedSizeOption;
        set
        {
            if (value is null || !SetProperty(ref _selectedSizeOption, value)) return;
            _preferences.IconSize = value.Value;
            PreferencesStore.Save(_preferences);
            OnPropertyChanged(nameof(SelectedSize));
        }
    }

    public void ResetPendingSettings()
    {
        _pendingTheme = _preferences.Theme;
        _pendingLanguage = _preferences.Language;
        OnPropertyChanged(nameof(PendingThemeOption));
        OnPropertyChanged(nameof(PendingLanguageOption));
    }

    public void ApplySettings()
    {
        _preferences.Theme = _pendingTheme;
        _preferences.Language = _pendingLanguage;
        ThemeManager.Apply(_preferences.Theme);
        _localization.SetLanguage(_preferences.Language);
        PreferencesStore.Save(_preferences);
    }

    public int SelectedSize => SelectedSizeOption.Value;
    public bool PreserveAlpha
    {
        get => _preferences.PreserveAlpha;
        set
        {
            if (_preferences.PreserveAlpha == value) return;
            _preferences.PreserveAlpha = value;
            OnPropertyChanged();
            PreferencesStore.Save(_preferences);
        }
    }

    public bool HasImage => PreviewImage is not null;

    public async Task LoadImageAsync(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp" or ".bmp" or ".gif" or ".tif" or ".tiff"))
        {
            SetStatus("status.unsupported");
            return;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var bitmap = new Bitmap(stream);
            var previous = PreviewImage;
            PreviewImage = bitmap;
            SourcePath = path;
            OnPropertyChanged(nameof(FileName));
            SetStatus("status.loaded");
            previous?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            SetStatus("status.loadFailed", ex.Message);
        }
    }

    public void RemoveImage()
    {
        PreviewImage?.Dispose();
        PreviewImage = null;
        SourcePath = null;
        OnPropertyChanged(nameof(FileName));
        SetStatus("status.removed");
    }

    public void SetStatus(string key, params object?[] arguments)
    {
        _statusKey = key;
        _statusArguments = arguments;
        OnPropertyChanged(nameof(HasStatusMessage));
        OnPropertyChanged(nameof(StatusMessage));
    }

    private string T(string key) => _localization.Get(key);
    private string Format(string key, object?[] args) => _localization.Get(key, args);

    private static string GetVersion()
    {
        var version = typeof(MainWindowViewModel).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return string.IsNullOrWhiteSpace(version)
            ? typeof(MainWindowViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"
            : version.Split('+', 2)[0];
    }

    private void Localization_LanguageChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(LanguageOptions));
        OnPropertyChanged(nameof(ThemeOptions));
        OnPropertyChanged(nameof(PendingThemeOption));
        OnPropertyChanged(nameof(PendingLanguageOption));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(BrandTagline));
        OnPropertyChanged(nameof(SettingsTitle));
        OnPropertyChanged(nameof(IconSizeLabel));
        OnPropertyChanged(nameof(IconPreviewTitle));
        OnPropertyChanged(nameof(IconPreviewHint));
        OnPropertyChanged(nameof(PreserveAlphaTitle));
        OnPropertyChanged(nameof(AlphaHint));
        OnPropertyChanged(nameof(AppearanceTitle));
        OnPropertyChanged(nameof(ThemeLabel));
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(SettingsWindowTitle));
        OnPropertyChanged(nameof(SettingsDescription));
        OnPropertyChanged(nameof(SettingsSaveText));
        OnPropertyChanged(nameof(CancelText));
        OnPropertyChanged(nameof(AboutTitle));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(SaveHintText));
        OnPropertyChanged(nameof(ChooseImageText));
        OnPropertyChanged(nameof(ChangeImageText));
        OnPropertyChanged(nameof(RemoveImageText));
        OnPropertyChanged(nameof(MinimizeText));
        OnPropertyChanged(nameof(MaximizeText));
        OnPropertyChanged(nameof(CloseText));
        OnPropertyChanged(nameof(DropTitle));
        OnPropertyChanged(nameof(DropHint));
        OnPropertyChanged(nameof(SupportedFormatsText));
        OnPropertyChanged(nameof(ImagePickerTitle));
        OnPropertyChanged(nameof(ImageFileTypeName));
        OnPropertyChanged(nameof(CopyrightText));
        OnPropertyChanged(nameof(BuildVersionText));
    }
}

public sealed record IconSizeOption(int Value)
{
    public string Label => $"{Value} × {Value} px";
    public override string ToString() => Label;
}

public sealed record ChoiceOption(string Value, string Label)
{
    public override string ToString() => Label;
}
