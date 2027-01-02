using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UIFramework;

/// <summary>
/// A label and what stands beside it (a switch's track, the square of a check box, a pill), from left to right. All of it
/// is level with the label's first line: where the label wraps, its further lines go below and nothing else moves. The
/// label gets the width the others leave.
/// </summary>
internal sealed class FirstLinePanel : Panel
{
    /// <summary>Which child is the label, counted from 0.</summary>
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(int), typeof(FirstLinePanel), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public int Label
    {
        get => (int)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    // The height of the line all children are level with; as measured last.
    private double _line;

    protected override Size MeasureOverride(Size available)
    {
        double left = available.Width, width = 0;
        foreach (UIElement child in InternalChildren.Cast<UIElement>().OrderBy(IsLabel))
        {
            child.Measure(new Size(IsLabel(child) ? Math.Max(0, left) : double.PositiveInfinity, double.PositiveInfinity));
            left -= child.DesiredSize.Width;
            width += child.DesiredSize.Width;
        }
        _line = InternalChildren.Cast<UIElement>().Select(LineOf).DefaultIfEmpty(0).Max();
        return new Size(Math.Min(width, available.Width), Needed(_line));
    }

    protected override Size ArrangeOverride(Size final)
    {
        // In a place higher than it needs, the whole stands in the middle of it.
        double top = Math.Max(0, (final.Height - Needed(_line)) / 2), x = 0;
        double others = InternalChildren.Cast<UIElement>().Where(child => !IsLabel(child)).Sum(child => child.DesiredSize.Width);
        foreach (UIElement child in InternalChildren)
        {
            double width = IsLabel(child) ? Math.Max(0, final.Width - others) : child.DesiredSize.Width;
            child.Arrange(new Rect(x, top + Down(child, _line), width, child.DesiredSize.Height));
            x += width;
        }
        return final;
    }

    private bool IsLabel(UIElement child) => InternalChildren.IndexOf(child) == Label;

    private static double Down(UIElement child, double line) => (line - LineOf(child)) / 2;

    private double Needed(double line) => InternalChildren.Cast<UIElement>().Select(child => Down(child, line) + child.DesiredSize.Height).DefaultIfEmpty(0).Max();

    /// <summary>The height of a measured element's first line; of one without text, its own.</summary>
    private static double LineOf(UIElement element)
    {
        DependencyObject inner = element;
        while (inner is ContentPresenter && VisualTreeHelper.GetChildrenCount(inner) == 1)
            inner = VisualTreeHelper.GetChild(inner, 0);
        double height = element.DesiredSize.Height;
        if (inner is FirstLinePanel panel)
            return panel._line;
        if (inner is not TextBlock text)
            return height;
        double line = double.IsNaN(text.LineHeight) ? text.FontFamily.LineSpacing * text.FontSize : text.LineHeight;
        // A symbol from another font makes a single line higher.
        return height < 1.5 * line ? height : line;
    }
}
