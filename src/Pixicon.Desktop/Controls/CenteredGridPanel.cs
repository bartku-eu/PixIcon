using Avalonia;
using Avalonia.Controls;

namespace Pixicon.Desktop.Controls;

/// <summary>
/// Fixed-column grid that centers each partial row so a lone size chip does not
/// leave an awkward empty cell on one side.
/// </summary>
public sealed class CenteredGridPanel : Panel
{
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<CenteredGridPanel, int>(nameof(Columns), 3);

    public static readonly StyledProperty<double> ColumnSpacingProperty =
        AvaloniaProperty.Register<CenteredGridPanel, double>(nameof(ColumnSpacing), 10d);

    public static readonly StyledProperty<double> RowSpacingProperty =
        AvaloniaProperty.Register<CenteredGridPanel, double>(nameof(RowSpacing), 10d);

    static CenteredGridPanel()
    {
        AffectsMeasure<CenteredGridPanel>(ColumnsProperty, ColumnSpacingProperty, RowSpacingProperty);
    }

    public int Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    public double ColumnSpacing
    {
        get => GetValue(ColumnSpacingProperty);
        set => SetValue(ColumnSpacingProperty, value);
    }

    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = Children.Count;
        if (count == 0)
            return default;

        var columns = Math.Max(1, Columns);
        var spacingX = Math.Max(0, ColumnSpacing);
        var spacingY = Math.Max(0, RowSpacing);
        var width = double.IsInfinity(availableSize.Width) ? 0 : Math.Max(0, availableSize.Width);
        var cellWidth = Math.Max(0, (width - spacingX * (columns - 1)) / columns);

        var rowHeight = 0.0;
        foreach (var child in Children)
        {
            child.Measure(new Size(cellWidth, double.PositiveInfinity));
            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
        }

        var rows = (int)Math.Ceiling(count / (double)columns);
        var height = rows * rowHeight + Math.Max(0, rows - 1) * spacingY;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var count = Children.Count;
        if (count == 0)
            return finalSize;

        var columns = Math.Max(1, Columns);
        var spacingX = Math.Max(0, ColumnSpacing);
        var spacingY = Math.Max(0, RowSpacing);
        var cellWidth = Math.Max(0, (finalSize.Width - spacingX * (columns - 1)) / columns);

        var rowHeight = 0.0;
        foreach (var child in Children)
            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);

        var y = 0.0;
        for (var rowStart = 0; rowStart < count; rowStart += columns)
        {
            var itemsInRow = Math.Min(columns, count - rowStart);
            var rowWidth = itemsInRow * cellWidth + Math.Max(0, itemsInRow - 1) * spacingX;
            var startX = Math.Max(0, (finalSize.Width - rowWidth) / 2);

            for (var column = 0; column < itemsInRow; column++)
            {
                var child = Children[rowStart + column];
                child.Arrange(new Rect(startX + column * (cellWidth + spacingX), y, cellWidth, rowHeight));
            }

            y += rowHeight + spacingY;
        }

        return finalSize;
    }
}
