using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace UIFramework;

/// <summary>
/// Fields from top to bottom, with the same room between any two of them. A field comes with margins of its own or
/// without (a switch has some, a labelled box none), so the panel adds only what is missing. A hidden field takes no
/// room, and neither does the gap beside it. What is no field (a heading, a text a host's page puts there) keeps the
/// distance its margins give it, except beside a field, where the gap holds too.
/// </summary>
internal class FieldStack : StackPanel
{
    /// <summary>The room between two fields, more than a label has to its own box.</summary>
    internal const double Gap = 8;

    private static readonly DependencyProperty IsFieldProperty =
        DependencyProperty.RegisterAttached("IsField", typeof(bool), typeof(FieldStack), new PropertyMetadata(false));

    private static readonly DependencyProperty IsUnderProperty =
        DependencyProperty.RegisterAttached("IsUnder", typeof(bool), typeof(FieldStack), new PropertyMetadata(false));

    private static readonly DependencyProperty IsColumnsProperty =
        DependencyProperty.RegisterAttached("IsColumns", typeof(bool), typeof(FieldStack), new PropertyMetadata(false));

    // Per child, the room added over it; as measured last.
    private double[] _over = [];

    /// <summary>The room over a field that is the first thing in the panel.</summary>
    protected virtual double Above => 0;

    /// <summary>How far down the child at <paramref name="index"/> stands where the panel is <paramref name="spare"/>
    /// taller than its content.</summary>
    protected virtual double Down(int index, double spare) => 0;

    /// <summary>Marks what a page's fields are drawn into the panel as. Labelled fields and rows of fields are known
    /// without it.</summary>
    internal static void MarkField(UIElement element) => element.SetValue(IsFieldProperty, true);

    /// <summary>Marks what belongs to the field above it (a button's help, its answer): it keeps its own distance to that
    /// one, and the next field its gap to both.</summary>
    internal static void MarkUnder(UIElement element)
    {
        MarkField(element);
        element.SetValue(IsUnderProperty, true);
    }

    /// <summary>Marks a grid of sections side by side (<see cref="Ui.Columns"/>).</summary>
    internal static void MarkColumns(Grid grid) => grid.SetValue(IsColumnsProperty, true);

    private static bool IsField(UIElement child) =>
        child is FieldRow || (bool)child.GetValue(IsFieldProperty) || (child is FrameworkElement element && Ui.IsLabeled(element))
        || (child is FieldStack inner && inner.InternalChildren.Cast<UIElement>().FirstOrDefault(Shows) is UIElement first && IsField(first));

    /// <summary>Whether a measured element takes up room.</summary>
    internal static bool Shows(UIElement element) => element.DesiredSize.Height > 0;

    /// <summary>What is still missing between two fields to <see cref="Gap"/>, given the room one leaves below it and the
    /// other above it.</summary>
    internal static double Missing(double below, double above) => Math.Max(0, Gap - below - above);

    /// <summary>The empty room a measured element has at its upper edge, or at its lower one: its margin, and the margin
    /// of what stands there inside it.</summary>
    internal static double Room(UIElement element, bool below)
    {
        if (element is not FrameworkElement part)
            return 0;
        double own = below ? part.Margin.Bottom : part.Margin.Top;
        switch (part)
        {
            case FieldRow row:
                return own + row.Room(below);
            case StackPanel { Orientation: Orientation.Vertical } stack:
                return own + OuterRoom(stack, below);
            // Sections one under the other in a column.
            case DockPanel column when Equals(column.Tag, SchemaPage.ColumnTag):
                return own + OuterRoom(column, below);
            case Grid columns when (bool)columns.GetValue(IsColumnsProperty):
                {
                    // Too narrow for them, the columns stand one under the other.
                    if (columns.RowDefinitions.Count > 0)
                        return own + OuterRoom(columns, below);
                    // Beside each other they start together, and the tallest one ends the line.
                    var shown = columns.Children.Cast<UIElement>().Where(Shows).ToList();
                    if (shown.Count == 0)
                        return own;
                    return own + (below ? Room(shown.OrderByDescending(cell => cell.DesiredSize.Height).First(), true) : shown.Min(cell => Room(cell, false)));
                }
            // Chips and check boxes, several to a line and all alike.
            case WrapPanel wrap:
                return own + wrap.Children.Cast<UIElement>().Where(Shows).Select(child => Room(child, below)).DefaultIfEmpty(0).Min();
            // One that only holds something, to hide it with its field.
            case Border { Child: UIElement held, Background: null } holder when holder.Padding == default && holder.BorderThickness == default:
                return own + (Shows(held) ? Room(held, below) : 0);
            default:
                return own;
        }
    }

    /// <summary>The room at the upper or the lower edge of a panel whose children stand one under the other.</summary>
    private static double OuterRoom(Panel panel, bool below)
    {
        var shown = panel.Children.Cast<UIElement>().Where(Shows).ToList();
        return shown.Count == 0 ? 0 : Room(below ? shown[shown.Count - 1] : shown[0], below);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Size size = base.MeasureOverride(constraint);
        _over = new double[InternalChildren.Count];
        UIElement last = null;
        for (int i = 0; i < _over.Length; i++)
        {
            UIElement child = InternalChildren[i];
            if (!Shows(child))
                continue;
            if (last == null)
                _over[i] = Above > 0 && IsField(child) ? Math.Max(0, Above - Room(child, false)) : 0;
            else if (!(bool)child.GetValue(IsUnderProperty) && (IsField(child) || IsField(last)))
                _over[i] = Missing(Room(last, true), Room(child, false));
            last = child;
        }
        return new Size(size.Width, size.Height + _over.Sum());
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        double spare = arrangeSize.Height - _over.Sum() - InternalChildren.Cast<UIElement>().Sum(child => child.DesiredSize.Height);
        double y = 0;
        for (int i = 0; i < InternalChildren.Count; i++)
        {
            UIElement child = InternalChildren[i];
            y += i < _over.Length ? _over[i] : 0;
            child.Arrange(new Rect(0, y + Down(i, spare), Math.Max(arrangeSize.Width, child.DesiredSize.Width), child.DesiredSize.Height));
            y += child.DesiredSize.Height;
        }
        return arrangeSize;
    }
}
