using System.Collections.ObjectModel;
using System.Windows.Input;
using Pixicon.Desktop.Infrastructure;
using Pixicon.Desktop.Services;
using Pixicon.Desktop.Settings;

namespace Pixicon.Desktop.ViewModels;

public enum SizeEditorFormat
{
    Ico,
    Png
}

public sealed class SizeEditorItemViewModel : ObservableObject
{
    private string _formatLabel = string.Empty;
    private bool _isActiveSelected;
    private bool _isSoftSelected;

    public SizeEditorItemViewModel(int value, Action<SizeEditorItemViewModel> toggle)
    {
        Value = value;
        ToggleCommand = new RelayCommand(() => toggle(this));
    }

    public int Value { get; }
    public string Label => $"{Value} px";
    public string ToolTip => $"{Value} × {Value} px";
    public ICommand ToggleCommand { get; }

    public string FormatLabel
    {
        get => _formatLabel;
        private set => SetProperty(ref _formatLabel, value);
    }

    public bool IsActiveSelected
    {
        get => _isActiveSelected;
        private set => SetProperty(ref _isActiveSelected, value);
    }

    public bool IsSoftSelected
    {
        get => _isSoftSelected;
        private set => SetProperty(ref _isSoftSelected, value);
    }

    public void Update(bool activeSelected, bool softSelected, string formatLabel)
    {
        IsActiveSelected = activeSelected;
        IsSoftSelected = softSelected;
        FormatLabel = formatLabel;
    }
}

public sealed class SizeEditorViewModel : ObservableObject
{
    private static readonly int[] SupportedSizes = [16, 24, 32, 48, 64, 128, 256, 512, 1024];

    private readonly HashSet<int> _icoSizes;
    private readonly HashSet<int> _pngSizes;
    private readonly LocalizationService _localization = LocalizationService.Instance;
    private readonly List<SizeEditorItemViewModel> _allItems = [];
    private readonly ObservableCollection<SizeEditorItemViewModel> _items = [];
    private SizeEditorFormat _activeFormat = SizeEditorFormat.Ico;

    public SizeEditorViewModel(IReadOnlyList<int> icoSizes, IReadOnlyList<int> pngSizes)
    {
        _icoSizes = icoSizes
            .Where(size => size <= IconExportService.MaxIcoSize && SupportedSizes.Contains(size))
            .ToHashSet();
        _pngSizes = pngSizes
            .Where(SupportedSizes.Contains)
            .ToHashSet();

        foreach (var size in SupportedSizes)
            _allItems.Add(new SizeEditorItemViewModel(size, ToggleSize));

        SelectIcoTabCommand = new RelayCommand(SelectIcoTab);
        SelectPngTabCommand = new RelayCommand(SelectPngTab);
        SelectAllCommand = new RelayCommand(SelectAllActive);
        RefreshItems();
    }

    public ObservableCollection<SizeEditorItemViewModel> Items => _items;
    public ICommand SelectIcoTabCommand { get; }
    public ICommand SelectPngTabCommand { get; }
    public ICommand SelectAllCommand { get; }

    public bool IsIcoTab => _activeFormat == SizeEditorFormat.Ico;
    public bool IsPngTab => _activeFormat == SizeEditorFormat.Png;
    public string WindowTitle => T("sizeEditor.title");
    public string Heading => T("sizeEditor.heading");
    public string Subtitle => T("sizeEditor.subtitle");
    public string TabIcoText => Format("sizeEditor.tabIco", _icoSizes.Count);
    public string TabPngText => Format("sizeEditor.tabPng", _pngSizes.Count);
    public string AllText => T("button.allSizes");
    public string SaveText => T("sizeEditor.save");
    public string CancelText => T("settings.cancel");
    public string CloseText => T("button.close");

    public IReadOnlyList<int> SelectedIcoSizes => _icoSizes.OrderBy(size => size).ToArray();
    public IReadOnlyList<int> SelectedPngSizes => _pngSizes.OrderBy(size => size).ToArray();

    public void SelectIcoTab() => SetActiveFormat(SizeEditorFormat.Ico);
    public void SelectPngTab() => SetActiveFormat(SizeEditorFormat.Png);

    public void SelectAllActive()
    {
        var target = _activeFormat == SizeEditorFormat.Ico ? _icoSizes : _pngSizes;
        foreach (var size in SupportedSizes)
        {
            if (_activeFormat == SizeEditorFormat.Ico && size > IconExportService.MaxIcoSize)
                continue;
            target.Add(size);
        }

        RefreshItems();
        NotifySizesChanged();
    }

    public void ToggleSize(SizeEditorItemViewModel item)
    {
        var isIco = _activeFormat == SizeEditorFormat.Ico;
        if (isIco && item.Value > IconExportService.MaxIcoSize)
            return;

        var target = isIco ? _icoSizes : _pngSizes;
        if (!target.Remove(item.Value))
            target.Add(item.Value);

        RefreshItems();
        NotifySizesChanged();
    }

    private void SetActiveFormat(SizeEditorFormat format)
    {
        if (_activeFormat == format) return;
        _activeFormat = format;
        OnPropertyChanged(nameof(IsIcoTab));
        OnPropertyChanged(nameof(IsPngTab));
        RefreshItems();
    }

    private void RefreshItems()
    {
        foreach (var item in _allItems)
        {
            var inIco = _icoSizes.Contains(item.Value);
            var inPng = _pngSizes.Contains(item.Value);
            var activeSelected = _activeFormat == SizeEditorFormat.Ico ? inIco : inPng;
            var softSelected = !activeSelected && (inIco || inPng);
            var formatLabel = inIco && inPng
                ? "ICO + PNG"
                : inIco
                    ? "ICO"
                    : inPng
                        ? "PNG"
                        : string.Empty;
            item.Update(activeSelected, softSelected, formatLabel);
        }

        var visibleItems = _activeFormat == SizeEditorFormat.Ico
            ? _allItems.Where(item => item.Value <= IconExportService.MaxIcoSize).ToArray()
            : _allItems.ToArray();

        if (_items.SequenceEqual(visibleItems))
            return;

        _items.Clear();
        foreach (var item in visibleItems)
            _items.Add(item);
    }

    private void NotifySizesChanged()
    {
        OnPropertyChanged(nameof(SelectedIcoSizes));
        OnPropertyChanged(nameof(SelectedPngSizes));
        OnPropertyChanged(nameof(TabIcoText));
        OnPropertyChanged(nameof(TabPngText));
    }

    private string T(string key) => _localization.Get(key);
    private string Format(string key, params object?[] args) => _localization.Get(key, args);
}
