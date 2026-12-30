using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using Pixicon.Desktop.Infrastructure;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.Settings;

namespace Pixicon.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject, IDisposable
{
    private static readonly int[] SupportedSizes = [16, 24, 32, 48, 64, 128, 256, 512, 1024];

    private readonly UserPreferences _preferences;
    private readonly LocalizationService _localization;
    private readonly List<IconSizeChoice> _icoChoices;
    private readonly List<IconSizeChoice> _pngChoices;
    private readonly ObservableCollection<BatchItemViewModel> _batchItems = [];
    private Bitmap? _previewImage;
    private string? _sourcePath;
    private string _statusKey = string.Empty;
    private object?[] _statusArguments = [];
    private string _pendingTheme = "System";
    private string _pendingLanguage = "en-US";
    private BatchItemViewModel? _selectedBatchItem;
    private CancellationTokenSource? _batchLoadCts;
    private CancellationTokenSource? _exportCts;
    private bool _isExporting;
    private int _exportProgress;
    private int _exportTotal;
    private string _exportProgressText = string.Empty;
    private int _previewRequest;
    private string _selectedPresetId = SizePresets.CustomId;
    private string? _temporarySingleSourcePath;
    private bool _applyingPreset;
    private bool _disposed;

    public MainWindowViewModel()
    {
        _preferences = PreferencesStore.Load();
        _localization = LocalizationService.Instance;
        _localization.SetLanguage(_preferences.Language);
        _localization.LanguageChanged += Localization_LanguageChanged;
        _preferences.Language = _localization.CurrentLanguage;
        _preferences.Theme = _preferences.Theme is "Light" or "Dark" ? _preferences.Theme : "System";
        _pendingTheme = _preferences.Theme;
        _pendingLanguage = _preferences.Language;

        (_icoChoices, _pngChoices) = BuildSizeChoices();
        _selectedPresetId = SizePresets.Resolve(SelectedIcoSizes, SelectedPngSizes);
        foreach (var choice in _icoChoices.Concat(_pngChoices))
            choice.PropertyChanged += SizeChoice_PropertyChanged;
        SyncPreferences();

        ThemeManager.Apply(_preferences.Theme);
    }

    public IReadOnlyList<IconSizeChoice> IcoSizeChoices => _icoChoices;
    public IReadOnlyList<IconSizeChoice> PngSizeChoices => _pngChoices;

    public IReadOnlyList<int> SelectedIcoSizes => _icoChoices
        .Where(choice => choice.IsSelected)
        .Select(choice => choice.Value)
        .OrderBy(size => size)
        .ToArray();

    public IReadOnlyList<int> SelectedPngSizes => _pngChoices
        .Where(choice => choice.IsSelected)
        .Select(choice => choice.Value)
        .OrderBy(size => size)
        .ToArray();

    public IReadOnlyList<int> SelectedSizes => SelectedIcoSizes
        .Union(SelectedPngSizes)
        .OrderBy(size => size)
        .ToArray();

    public IReadOnlyList<ChoiceOption> ThemeOptions =>
    [
        new("System", T("theme.system")),
        new("Light", T("theme.light")),
        new("Dark", T("theme.dark"))
    ];

    public IReadOnlyList<ChoiceOption> LanguageOptions => _localization.Languages
        .Select(language => new ChoiceOption(language.Code, language.DisplayName))
        .ToArray();

    public ObservableCollection<BatchItemViewModel> BatchItems => _batchItems;

    public BatchItemViewModel? SelectedBatchItem
    {
        get => _selectedBatchItem;
        set
        {
            if (!SetProperty(ref _selectedBatchItem, value)) return;
            OnPropertyChanged(nameof(PreviewSourcePath));
            OnPropertyChanged(nameof(CanPreviewSizes));
            if (value is not null)
                _ = ShowPreviewAsync(value.SourcePath);
        }
    }

    public Bitmap? PreviewImage
    {
        get => _previewImage;
        private set
        {
            if (!SetProperty(ref _previewImage, value)) return;
            OnPropertyChanged(nameof(HasImage));
            OnPropertyChanged(nameof(CanExport));
            OnPropertyChanged(nameof(CanPreviewSizes));
            OnPropertyChanged(nameof(ShowDropOverlay));
            OnPropertyChanged(nameof(ShowPreviewUnavailable));
        }
    }

    public string? SourcePath { get => _sourcePath; private set => SetProperty(ref _sourcePath, value); }
    public string? PreviewSourcePath => IsBatchMode ? _selectedBatchItem?.SourcePath ?? SourcePath : SourcePath;
    public string FileName => SourcePath is null ? T("file.none") : Path.GetFileName(SourcePath);
    public string StatusMessage => HasStatusMessage ? Format(_statusKey, _statusArguments) : string.Empty;
    public string AppName => "Pixicon";
    public string BrandTagline => T("app.tagline");
    public string SettingsTitle => T("settings.title");
    public string PresetLabel => T("settings.preset");
    public string SelectedSizesTitle => T("settings.selectedSizes");
    public string SelectedIcoSizesText => SizesSummary(SelectedIcoSizes);
    public string SelectedPngSizesText => SizesSummary(SelectedPngSizes);
    public string EditSizesText => T("button.editSizes");
    public string EditSizesHint => T("settings.editSizesHint");
    public IReadOnlyList<ChoiceOption> PresetOptions => SizePresets.BuiltIn
        .Select(preset => new ChoiceOption(preset.Id, T(preset.LabelKey)))
        .Append(new ChoiceOption(SizePresets.CustomId, T("preset.custom")))
        .ToArray();

    public ChoiceOption SelectedPresetOption
    {
        get => PresetOptions.FirstOrDefault(option => option.Value == _selectedPresetId)
            ?? PresetOptions[^1];
        set
        {
            if (value is null || value.Value == _selectedPresetId) return;
            if (value.Value == SizePresets.CustomId)
            {
                _selectedPresetId = SizePresets.CustomId;
                OnPropertyChanged();
                return;
            }

            ApplyPreset(value.Value);
        }
    }

    public string IconPreviewTitle => T("settings.iconPreview");
    public string IconPreviewHint => T("settings.iconPreviewHint");
    public string PreviewSizesText => T("button.previewSizes");
    public string PreserveAlphaTitle => T("settings.preserveAlpha");
    public string AlphaHint => T("settings.alphaHint");
    public string TrimTransparentMarginsTitle => T("settings.trimMargins");
    public string TrimTransparentMarginsHint => T("settings.trimMarginsHint");
    public string AppearanceTitle => T("settings.appearance");
    public string ThemeLabel => T("settings.theme");
    public string LanguageLabel => T("settings.language");
    public string SettingsWindowTitle => T("settings.windowTitle");
    public string SettingsDescription => T("settings.description");
    public string SettingsSaveText => T("settings.save");
    public string CancelText => T("settings.cancel");
    public string AboutTitle => T("about.title");
    public string SaveButtonText => IsBatchMode ? T("button.exportPackage") : T("button.save");
    public string SaveHintText => IsBatchMode ? T("button.exportHint") : T("button.saveHint");
    public string ChooseImageText => T("button.choose");
    public string ChooseFolderText => T("button.chooseFolder");
    public string ChangeImageText => T("button.change");
    public string RemoveImageText => IsBatchMode ? T("button.removeFromQueue") : T("button.remove");
    public string ClearQueueText => T("button.clearQueue");
    public string CancelExportText => T("button.cancelExport");
    public string MinimizeText => T("button.minimize");
    public string MaximizeText => T("button.maximize");
    public string CloseText => T("button.close");
    public string DropTitle => T("preview.dropTitle");
    public string DropHint => T("preview.dropHint");
    public string PreviewUnavailableText => T("preview.unavailable");
    public string SupportedFormatsText => T("preview.formats");
    public string ImagePickerTitle => T("picker.imageTitle");
    public string FolderPickerTitle => T("picker.folderTitle");
    public string ExportFolderTitle => T("picker.exportFolderTitle");
    public string ImageFileTypeName => T("picker.images");
    public string IcoFileTypeName => T("picker.ico");
    public string PngFileTypeName => T("picker.png");
    public string SaveDialogTitle => T("picker.saveTitle");
    public string QueueTitle => T("batch.title");
    public string QueueCountText => Format("batch.count", BatchItems.Count);
    public string AboutTagline => T("about.tagline");
    public string AboutDescription => T("about.description");
    public string AboutVersionLabel => T("about.version");
    public string AboutVersionValue => BuildMetadata.Phase;
    public string AboutBuildLabel => T("about.build");
    public string AboutBuildValue => BuildMetadata.BuildId;
    public string AboutCreatorLabel => T("about.creator");
    public string AboutCreatorName => "BARTKU.EU";
    public string AboutWebsiteLabel => T("about.linkWebsite");
    public string AboutWebsiteAccessibleName => Format("about.linkWebsiteAccessible", [WebsiteUrl]);
    public string AboutGitHubLabel => T("about.linkGithub");
    public string AboutGitHubAccessibleName => Format("about.linkGithubAccessible", [GitHubUrl]);
    public string AboutFacebookLabel => T("about.linkFacebook");
    public string AboutXLabel => T("about.linkX");
    public string AboutComingSoon => T("about.comingSoon");
    public string WebsiteUrl => "https://bartku.eu";
    public string GitHubUrl => "https://github.bartku.eu";
    public string CopyrightText => Format("about.copyright", [DateTime.Now.Year]);
    public string BuildVersionText => BuildMetadata.Display;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(_statusKey);
    public bool HasImage => PreviewImage is not null;
    public bool IsBatchMode => _batchItems.Count > 0;
    public bool HasBatchItems => IsBatchMode;
    public bool ShowDropOverlay => !HasImage && !IsBatchMode;
    public bool ShowPreviewUnavailable => IsBatchMode && !HasImage;

    public bool CanExport =>
        !IsExporting
        && (SelectedIcoSizes.Count > 0 || SelectedPngSizes.Count > 0)
        && (IsBatchMode || HasImage);

    public bool CanPreviewSizes =>
        !IsExporting
        && HasImage
        && (SelectedIcoSizes.Count > 0 || SelectedPngSizes.Count > 0);

    public bool IsExporting
    {
        get => _isExporting;
        private set
        {
            if (!SetProperty(ref _isExporting, value)) return;
            OnPropertyChanged(nameof(CanExport));
            OnPropertyChanged(nameof(CanPreviewSizes));
        }
    }

    public int ExportProgress
    {
        get => _exportProgress;
        private set => SetProperty(ref _exportProgress, value);
    }

    public int ExportTotal
    {
        get => _exportTotal;
        private set => SetProperty(ref _exportTotal, value);
    }

    public string ExportProgressText
    {
        get => _exportProgressText;
        private set => SetProperty(ref _exportProgressText, value);
    }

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

    public int FallbackSize => SelectedSizes.FirstOrDefault(256);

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

    public bool TrimTransparentMargins
    {
        get => _preferences.TrimTransparentMargins;
        set
        {
            if (_preferences.TrimTransparentMargins == value) return;
            _preferences.TrimTransparentMargins = value;
            OnPropertyChanged();
            PreferencesStore.Save(_preferences);
        }
    }

    public async Task LoadImageAsync(string path)
    {
        if (IsExporting) return;
        if (!IconExportService.IsSupportedImage(path))
        {
            SetStatus("status.unsupported");
            return;
        }

        ClearBatchCore();
        if (await ShowPreviewAsync(path))
            SetStatus("status.loaded");
    }

    public async Task LoadFilesAsync(IEnumerable<string> paths)
    {
        if (IsExporting) return;

        var files = paths
            .Where(IconExportService.IsSupportedImage)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (files.Length == 0)
        {
            SetStatus("status.unsupported");
            return;
        }

        if (files.Length == 1)
        {
            await LoadImageAsync(files[0]);
            return;
        }

        LoadBatch(files);
        SetStatus("status.batchLoaded", files.Length);
    }

    public async Task LoadFolderAsync(string path)
    {
        if (IsExporting) return;

        try
        {
            var files = await Task.Run(() => BatchExportService.FindImages(path));
            if (files.Count == 0)
            {
                SetStatus("status.folderEmpty");
                return;
            }

            LoadBatch(files);
            SetStatus("status.folderLoaded", files.Count);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            SetStatus("status.folderFailed", ex.Message);
        }
    }

    public void RemoveImage()
    {
        if (IsExporting) return;

        if (IsBatchMode)
        {
            RemoveSelectedBatchItem();
            return;
        }

        _previewRequest++;
        PreviewImage?.Dispose();
        PreviewImage = null;
        SourcePath = null;
        CleanupTemporarySingleSource();
        OnPropertyChanged(nameof(FileName));
        SetStatus("status.removed");
    }

    public void ClearBatch()
    {
        if (IsExporting) return;

        _batchLoadCts?.Cancel();
        ClearBatchCore();
        SetStatus("status.queueCleared");
    }

    public async Task LoadPastedImageAsync(string path)
    {
        if (IsExporting)
        {
            TryDeleteFile(path);
            return;
        }

        if (!IconExportService.IsSupportedImage(path))
        {
            TryDeleteFile(path);
            SetStatus("status.unsupported");
            return;
        }

        if (IsBatchMode)
        {
            var item = new BatchItemViewModel(path, isTemporary: true);
            item.SetState(BatchItemState.Pending, null, T("batch.status.pending"));
            _batchItems.Add(item);
            OnBatchStateChanged();
            SelectedBatchItem = item;
            var token = _batchLoadCts?.Token ?? CancellationToken.None;
            _ = LoadThumbnailsAsync([item], token);
            SetStatus("status.pastedQueued");
            return;
        }

        ClearBatchCore();
        if (await ShowPreviewAsync(path))
        {
            _temporarySingleSourcePath = path;
            SetStatus("status.pasted");
        }
        else
        {
            TryDeleteFile(path);
        }
    }

    public async Task ExportBatchAsync(string destinationRoot)
    {
        if (IsExporting) return;
        if (_batchItems.Count == 0) return;

        var icoSizes = SelectedIcoSizes;
        var pngSizes = SelectedPngSizes;
        if (icoSizes.Count == 0 && pngSizes.Count == 0)
        {
            SetStatus("status.noSizes");
            return;
        }

        var items = _batchItems.ToArray();
        foreach (var item in items)
            item.SetState(BatchItemState.Pending, null, T("batch.status.pending"));

        var options = new BatchExportOptions(
            destinationRoot, icoSizes, pngSizes, PreserveAlpha, TrimTransparentMargins);
        _exportCts?.Dispose();
        _exportCts = new CancellationTokenSource();
        var token = _exportCts.Token;

        IsExporting = true;
        ExportTotal = items.Length;
        ExportProgress = 0;
        ExportProgressText = Format("batch.progress", 0, items.Length);

        var progress = new Progress<BatchProgress>(update =>
        {
            ExportProgress = update.Completed;
            ExportProgressText = Format("batch.progress", update.Completed, update.Total);

            if (update.Index < 0 || update.Index >= items.Length) return;
            var item = items[update.Index];
            item.SetState(
                update.Success ? BatchItemState.Succeeded : BatchItemState.Failed,
                update.Error,
                T(update.Success ? "batch.status.succeeded" : "batch.status.failed"));
        });

        try
        {
            var summary = await Task.Run(
                () => BatchExportService.Export(items.Select(item => item.SourcePath).ToArray(), options, progress, token),
                token);

            foreach (var outcome in summary.Items)
            {
                if (outcome.Index < 0 || outcome.Index >= items.Length) continue;
                items[outcome.Index].SetState(
                    outcome.Success ? BatchItemState.Succeeded : BatchItemState.Failed,
                    outcome.Error,
                    T(outcome.Success ? "batch.status.succeeded" : "batch.status.failed"));
            }

            var folderName = Path.GetFileName(destinationRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (summary.Failed == 0)
                SetStatus("status.batchDone", summary.Succeeded, string.IsNullOrEmpty(folderName) ? destinationRoot : folderName);
            else
                SetStatus("status.batchDoneWithErrors", summary.Succeeded, summary.Total, summary.Failed);
        }
        catch (OperationCanceledException)
        {
            SetStatus("status.batchCancelled", ExportProgress, items.Length);
        }
        catch (Exception ex)
        {
            SetStatus("status.batchFailed", ex.Message);
        }
        finally
        {
            IsExporting = false;
            _exportCts?.Dispose();
            _exportCts = null;
        }
    }

    public void CancelExport() => _exportCts?.Cancel();

    public void SelectAllIcoSizes()
    {
        foreach (var choice in _icoChoices)
            choice.IsSelected = true;
    }

    public void SelectAllPngSizes()
    {
        foreach (var choice in _pngChoices)
            choice.IsSelected = true;
    }

    public void ApplyPreset(string presetId)
    {
        var preset = SizePresets.BuiltIn.FirstOrDefault(item => item.Id == presetId);
        if (preset is null)
        {
            if (_selectedPresetId == SizePresets.CustomId) return;
            _selectedPresetId = SizePresets.CustomId;
            OnPropertyChanged(nameof(SelectedPresetOption));
            return;
        }

        _selectedPresetId = preset.Id;
        ApplySizeSets(preset.IcoSizes.ToHashSet(), preset.PngSizes.ToHashSet());
        OnPropertyChanged(nameof(SelectedPresetOption));
    }

    public void ApplySelectedSizes(IReadOnlyList<int> icoSizes, IReadOnlyList<int> pngSizes)
    {
        var ico = icoSizes
            .Where(size => size <= IconExportService.MaxIcoSize)
            .ToHashSet();
        var png = pngSizes.ToHashSet();
        ApplySizeSets(ico, png);
    }

    private void ApplySizeSets(HashSet<int> icoSizes, HashSet<int> pngSizes)
    {
        _applyingPreset = true;
        try
        {
            foreach (var choice in _icoChoices)
                choice.IsSelected = icoSizes.Contains(choice.Value);
            foreach (var choice in _pngChoices)
                choice.IsSelected = pngSizes.Contains(choice.Value);
        }
        finally
        {
            _applyingPreset = false;
        }

        SyncPreferences();
        PreferencesStore.Save(_preferences);
        NotifySelectionChanged();
        UpdatePresetFromSelection();
    }

    public void SetStatus(string key, params object?[] arguments)
    {
        _statusKey = key;
        _statusArguments = arguments;
        OnPropertyChanged(nameof(HasStatusMessage));
        OnPropertyChanged(nameof(StatusMessage));
    }

    private void LoadBatch(IReadOnlyList<string> paths)
    {
        _batchLoadCts?.Cancel();
        _batchLoadCts?.Dispose();
        _batchLoadCts = new CancellationTokenSource();
        var token = _batchLoadCts.Token;

        ClearBatchCore();
        foreach (var path in paths)
            _batchItems.Add(new BatchItemViewModel(path));

        foreach (var item in _batchItems)
            item.SetState(BatchItemState.Pending, null, T("batch.status.pending"));

        OnBatchStateChanged();
        SelectedBatchItem = _batchItems[0];

        _ = LoadThumbnailsAsync(_batchItems.ToArray(), token);
    }

    private void ClearBatchCore()
    {
        _previewRequest++;
        _selectedBatchItem = null;
        foreach (var item in _batchItems)
            item.Dispose();
        _batchItems.Clear();

        PreviewImage?.Dispose();
        PreviewImage = null;
        SourcePath = null;
        CleanupTemporarySingleSource();

        OnPropertyChanged(nameof(SelectedBatchItem));
        OnPropertyChanged(nameof(PreviewSourcePath));
        OnPropertyChanged(nameof(FileName));
        OnBatchStateChanged();
    }

    private void RemoveSelectedBatchItem()
    {
        if (_selectedBatchItem is null) return;

        var index = _batchItems.IndexOf(_selectedBatchItem);
        if (index < 0) return;

        _selectedBatchItem.Dispose();
        _batchItems.RemoveAt(index);

        if (_batchItems.Count == 0)
        {
            ClearBatchCore();
            SetStatus("status.queueCleared");
            return;
        }

        _selectedBatchItem = null;
        OnPropertyChanged(nameof(SelectedBatchItem));
        SelectedBatchItem = _batchItems[Math.Min(index, _batchItems.Count - 1)];
        OnBatchStateChanged();
        SetStatus("status.queueRemoved");
    }

    private async Task LoadThumbnailsAsync(IReadOnlyList<BatchItemViewModel> items, CancellationToken cancellationToken)
    {
        foreach (var item in items)
        {
            if (cancellationToken.IsCancellationRequested) return;

            Bitmap? thumbnail = null;
            try
            {
                thumbnail = await Task.Run(() => DecodeThumbnail(item.SourcePath), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
                // A thumbnail is cosmetic; the export path reports real decoding errors.
            }

            if (cancellationToken.IsCancellationRequested || !_batchItems.Contains(item))
            {
                thumbnail?.Dispose();
                return;
            }

            item.Thumbnail = thumbnail;
        }
    }

    private static Bitmap? DecodeThumbnail(string path)
    {
        using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Bitmap.DecodeToWidth(stream, 72);
    }

    private async Task<bool> ShowPreviewAsync(string path)
    {
        var request = ++_previewRequest;
        try
        {
            await using var stream = new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bitmap = new Bitmap(stream);
            if (request != _previewRequest)
            {
                bitmap.Dispose();
                return false;
            }

            var previous = PreviewImage;
            PreviewImage = bitmap;
            SourcePath = path;
            OnPropertyChanged(nameof(FileName));
            previous?.Dispose();
            if (!IsBatchMode)
                CleanupTemporarySingleSource();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            if (request == _previewRequest)
            {
                if (IsBatchMode)
                {
                    PreviewImage?.Dispose();
                    PreviewImage = null;
                    SourcePath = path;
                    OnPropertyChanged(nameof(FileName));
                }

                SetStatus("status.loadFailed", ex.Message);
            }

            return false;
        }
    }

    private void OnBatchStateChanged()
    {
        OnPropertyChanged(nameof(IsBatchMode));
        OnPropertyChanged(nameof(HasBatchItems));
        OnPropertyChanged(nameof(ShowDropOverlay));
        OnPropertyChanged(nameof(ShowPreviewUnavailable));
        OnPropertyChanged(nameof(CanExport));
        OnPropertyChanged(nameof(SaveButtonText));
        OnPropertyChanged(nameof(SaveHintText));
        OnPropertyChanged(nameof(RemoveImageText));
        OnPropertyChanged(nameof(QueueCountText));
        OnPropertyChanged(nameof(PreviewSourcePath));
        OnPropertyChanged(nameof(CanPreviewSizes));
    }

    private (List<IconSizeChoice> Ico, List<IconSizeChoice> Png) BuildSizeChoices()
    {
        var preferred = (_preferences.IconSizes ?? [])
            .Where(SupportedSizes.Contains)
            .Distinct()
            .ToHashSet();

        if (preferred.Count == 0 && SupportedSizes.Contains(_preferences.IconSize))
            preferred.Add(_preferences.IconSize);

        if (preferred.Count == 0)
            preferred.Add(256);

        var ico = new HashSet<int>();
        var png = new HashSet<int>();

        if (_preferences.IcoSizes is not null || _preferences.PngSizes is not null)
        {
            foreach (var size in _preferences.IcoSizes ?? [])
            {
                if (size <= IconExportService.MaxIcoSize && SupportedSizes.Contains(size))
                    ico.Add(size);
            }

            foreach (var size in _preferences.PngSizes ?? [])
            {
                if (SupportedSizes.Contains(size))
                    png.Add(size);
            }
        }
        else if (_preferences.SizeFormats is { } stored)
        {
            foreach (var size in preferred)
            {
                var format = stored.TryGetValue(size, out var raw) &&
                             Enum.TryParse<IconSizeFormat>(raw, ignoreCase: true, out var parsed)
                    ? parsed
                    : IconSizeFormat.IcoAndPng;

                if (format is IconSizeFormat.Ico or IconSizeFormat.IcoAndPng && size <= IconExportService.MaxIcoSize)
                    ico.Add(size);
                if (format is IconSizeFormat.Png or IconSizeFormat.IcoAndPng)
                    png.Add(size);
            }
        }
        else
        {
            foreach (var size in preferred)
            {
                if (_preferences.ExportIco && size <= IconExportService.MaxIcoSize)
                    ico.Add(size);
                if (_preferences.ExportPng)
                    png.Add(size);
            }
        }

        return (
            SupportedSizes
                .Where(size => size <= IconExportService.MaxIcoSize)
                .Select(size => new IconSizeChoice(size, ico.Contains(size)))
                .ToList(),
            SupportedSizes
                .Select(size => new IconSizeChoice(size, png.Contains(size)))
                .ToList());
    }

    private void SizeChoice_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IconSizeChoice.IsSelected) || _applyingPreset) return;

        SyncPreferences();
        PreferencesStore.Save(_preferences);
        NotifySelectionChanged();
        UpdatePresetFromSelection();
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedSizes));
        OnPropertyChanged(nameof(SelectedIcoSizes));
        OnPropertyChanged(nameof(SelectedPngSizes));
        OnPropertyChanged(nameof(SelectedIcoSizesText));
        OnPropertyChanged(nameof(SelectedPngSizesText));
        OnPropertyChanged(nameof(CanExport));
        OnPropertyChanged(nameof(CanPreviewSizes));
    }

    private void UpdatePresetFromSelection()
    {
        var resolved = SizePresets.Resolve(SelectedIcoSizes, SelectedPngSizes);
        if (resolved == _selectedPresetId) return;
        _selectedPresetId = resolved;
        OnPropertyChanged(nameof(SelectedPresetOption));
    }

    private void CleanupTemporarySingleSource()
    {
        if (_temporarySingleSourcePath is null) return;
        TryDeleteFile(_temporarySingleSourcePath);
        _temporarySingleSourcePath = null;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Temporary clipboard files are best-effort cleanup.
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _batchLoadCts?.Cancel();
        _batchLoadCts?.Dispose();
        _batchLoadCts = null;
        _exportCts?.Cancel();
        _exportCts?.Dispose();
        _exportCts = null;

        _previewRequest++;
        _selectedBatchItem = null;
        foreach (var item in _batchItems)
            item.Dispose();
        _batchItems.Clear();

        PreviewImage?.Dispose();
        PreviewImage = null;
        SourcePath = null;
        CleanupTemporarySingleSource();
        _localization.LanguageChanged -= Localization_LanguageChanged;
    }

    private void SyncPreferences()
    {
        var icoSizes = SelectedIcoSizes;
        var pngSizes = SelectedPngSizes;
        var union = icoSizes.Union(pngSizes).OrderBy(size => size).ToArray();

        _preferences.IcoSizes = icoSizes.ToList();
        _preferences.PngSizes = pngSizes.ToList();
        _preferences.IconSizes = union.ToList();
        if (union.Length > 0)
            _preferences.IconSize = union[0];

        _preferences.ExportIco = icoSizes.Count > 0;
        _preferences.ExportPng = pngSizes.Count > 0;

        var icoSet = icoSizes.ToHashSet();
        var pngSet = pngSizes.ToHashSet();
        _preferences.SizeFormats = union.ToDictionary(
            size => size,
            size => icoSet.Contains(size) && pngSet.Contains(size)
                ? nameof(IconSizeFormat.IcoAndPng)
                : icoSet.Contains(size)
                    ? nameof(IconSizeFormat.Ico)
                    : nameof(IconSizeFormat.Png));
    }

    private string T(string key) => _localization.Get(key);
    private string Format(string key, params object?[] args) => _localization.Get(key, args);

    private string SizesSummary(IReadOnlyList<int> sizes) =>
        sizes.Count == 0
            ? T("settings.noSizesSelected")
            : string.Join(", ", sizes) + " px";

    private string StatusTextFor(BatchItemState state) => state switch
    {
        BatchItemState.Exporting => T("batch.status.exporting"),
        BatchItemState.Succeeded => T("batch.status.succeeded"),
        BatchItemState.Failed => T("batch.status.failed"),
        _ => T("batch.status.pending")
    };

    private void Localization_LanguageChanged(object? sender, EventArgs e)
    {
        foreach (var item in _batchItems)
            item.SetState(item.State, item.Error, StatusTextFor(item.State));

        OnPropertyChanged(nameof(LanguageOptions));
        OnPropertyChanged(nameof(ThemeOptions));
        OnPropertyChanged(nameof(PendingThemeOption));
        OnPropertyChanged(nameof(PendingLanguageOption));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(BrandTagline));
        OnPropertyChanged(nameof(SettingsTitle));
        OnPropertyChanged(nameof(PresetLabel));
        OnPropertyChanged(nameof(SelectedSizesTitle));
        OnPropertyChanged(nameof(SelectedIcoSizesText));
        OnPropertyChanged(nameof(SelectedPngSizesText));
        OnPropertyChanged(nameof(EditSizesText));
        OnPropertyChanged(nameof(EditSizesHint));
        OnPropertyChanged(nameof(PresetOptions));
        OnPropertyChanged(nameof(SelectedPresetOption));
        OnPropertyChanged(nameof(IconPreviewTitle));
        OnPropertyChanged(nameof(IconPreviewHint));
        OnPropertyChanged(nameof(PreviewSizesText));
        OnPropertyChanged(nameof(PreserveAlphaTitle));
        OnPropertyChanged(nameof(AlphaHint));
        OnPropertyChanged(nameof(TrimTransparentMarginsTitle));
        OnPropertyChanged(nameof(TrimTransparentMarginsHint));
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
        OnPropertyChanged(nameof(ChooseFolderText));
        OnPropertyChanged(nameof(ChangeImageText));
        OnPropertyChanged(nameof(RemoveImageText));
        OnPropertyChanged(nameof(ClearQueueText));
        OnPropertyChanged(nameof(CancelExportText));
        OnPropertyChanged(nameof(MinimizeText));
        OnPropertyChanged(nameof(MaximizeText));
        OnPropertyChanged(nameof(CloseText));
        OnPropertyChanged(nameof(DropTitle));
        OnPropertyChanged(nameof(DropHint));
        OnPropertyChanged(nameof(PreviewUnavailableText));
        OnPropertyChanged(nameof(SupportedFormatsText));
        OnPropertyChanged(nameof(ImagePickerTitle));
        OnPropertyChanged(nameof(FolderPickerTitle));
        OnPropertyChanged(nameof(ExportFolderTitle));
        OnPropertyChanged(nameof(ImageFileTypeName));
        OnPropertyChanged(nameof(IcoFileTypeName));
        OnPropertyChanged(nameof(PngFileTypeName));
        OnPropertyChanged(nameof(SaveDialogTitle));
        OnPropertyChanged(nameof(QueueTitle));
        OnPropertyChanged(nameof(QueueCountText));
        OnPropertyChanged(nameof(AboutTagline));
        OnPropertyChanged(nameof(AboutDescription));
        OnPropertyChanged(nameof(AboutVersionLabel));
        OnPropertyChanged(nameof(AboutVersionValue));
        OnPropertyChanged(nameof(AboutBuildLabel));
        OnPropertyChanged(nameof(AboutBuildValue));
        OnPropertyChanged(nameof(AboutCreatorLabel));
        OnPropertyChanged(nameof(AboutCreatorName));
        OnPropertyChanged(nameof(AboutWebsiteLabel));
        OnPropertyChanged(nameof(AboutWebsiteAccessibleName));
        OnPropertyChanged(nameof(AboutGitHubLabel));
        OnPropertyChanged(nameof(AboutGitHubAccessibleName));
        OnPropertyChanged(nameof(AboutFacebookLabel));
        OnPropertyChanged(nameof(AboutXLabel));
        OnPropertyChanged(nameof(AboutComingSoon));
        OnPropertyChanged(nameof(CopyrightText));
        OnPropertyChanged(nameof(BuildVersionText));
    }
}

public sealed record ChoiceOption(string Value, string Label)
{
    public override string ToString() => Label;
}
