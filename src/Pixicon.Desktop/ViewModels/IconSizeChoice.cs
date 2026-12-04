using Pixicon.Desktop.Infrastructure;

namespace Pixicon.Desktop.ViewModels;

public sealed class IconSizeChoice : ObservableObject
{
    private bool _isSelected;

    public IconSizeChoice(int value, bool isSelected)
    {
        Value = value;
        _isSelected = isSelected;
    }

    public int Value { get; }
    public string Label => $"{Value} px";
    public string ToolTip => $"{Value} × {Value} px";

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
