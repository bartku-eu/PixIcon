using Pixicon.Desktop.Infrastructure;
using Pixicon.Desktop.Services;

namespace Pixicon.Desktop.ViewModels;

public sealed class IconSizeChoice : ObservableObject
{
    private bool _isSelected;
    private IconSizeFormat _format;

    public IconSizeChoice(int value, bool isSelected, IconSizeFormat format)
    {
        Value = value;
        _isSelected = isSelected;
        _format = SupportsIco ? format : IconSizeFormat.Png;
    }

    public int Value { get; }
    public string Label => $"{Value} px";
    public string ToolTip => $"{Value} × {Value} px";
    public bool SupportsIco => Value <= IconExportService.MaxIcoSize;
    public string GroupName => $"size-format-{Value}";

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public IconSizeFormat Format
    {
        get => _format;
        set
        {
            var normalized = SupportsIco ? value : IconSizeFormat.Png;
            if (!SetProperty(ref _format, normalized)) return;
            OnPropertyChanged(nameof(IsIcoSelected));
            OnPropertyChanged(nameof(IsIcoPngSelected));
            OnPropertyChanged(nameof(IsPngSelected));
        }
    }

    public bool IsIcoSelected
    {
        get => Format == IconSizeFormat.Ico;
        set
        {
            if (value)
                Format = IconSizeFormat.Ico;
            else if (Format == IconSizeFormat.Ico)
                OnPropertyChanged();
        }
    }

    public bool IsIcoPngSelected
    {
        get => Format == IconSizeFormat.IcoAndPng;
        set
        {
            if (value)
                Format = IconSizeFormat.IcoAndPng;
            else if (Format == IconSizeFormat.IcoAndPng)
                OnPropertyChanged();
        }
    }

    public bool IsPngSelected
    {
        get => Format == IconSizeFormat.Png;
        set
        {
            if (value)
                Format = IconSizeFormat.Png;
            else if (Format == IconSizeFormat.Png)
                OnPropertyChanged();
        }
    }
}
