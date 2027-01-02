using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UIFramework;

/// <summary>
/// Fields side by side on one line. A cell with a weight of 0 is as wide as its field (a button); the others share
/// what is left by their weights. When the line is too narrow for a field's control at its natural width (a colour
/// box with its swatch, a dropdown's longest choice), the fields go on as many
/// lines as they need instead of running into each other or out of the window, in the order they had. Cells of the
/// same weight keep one width then, the same number on every line, so they stay lined up. A label longer than its
/// cell still ends in an ellipsis: it does not count. A switch's long label wraps beside the switch first. Nor does the text a field holds: a long value in a text box
/// scrolls and a paragraph wraps, so typing never moves the fields to other lines. A line the user put together stays
/// one line for longer: its switches' labels wrap at every word, and a field too wide for an equal share takes what it
/// needs from the others.
/// </summary>
public sealed class FieldRow : Grid
{
    private const double Gap = 8;
    private readonly double[] _weights;
    private readonly FrameworkElement[] _cells;
    private readonly Func<FrameworkElement, FrameworkElement> _sizedBy;
    private readonly bool _together;
    private Placement _placed;

    private sealed class Placement
    {
        public readonly List<int[]> Lines = [];
        // Per cell.
        public double[] Widths;
        // Per line; the gap is the room over it.
        public double[] Heights, Gaps;
        // Per cell, the width it cannot do without, where they stay on one line by it; else null.
        public double[] Needs;
    }

    /// <param name="weights">Per cell, its share of the width; 0: as wide as its field.</param>
    /// <param name="cells">The fields, in the order they read.</param>
    /// <param name="sizedBy">For a cell, the part whose natural width it needs (its control without the label and
    /// the help under it); null: the control of a labelled field, else the cell itself.</param>
    /// <param name="together">Whether the user put the line together: it stays one line as long as its fields fit beside
    /// each other at all, their widths no longer equal if need be.</param>
    internal FieldRow(double[] weights, FrameworkElement[] cells, Func<FrameworkElement, FrameworkElement> sizedBy = null, bool together = false)
    {
        _together = together;
        _weights = weights;
        _cells = cells;
        _sizedBy = sizedBy ?? Ui.ControlOf;
        foreach (FrameworkElement cell in cells)
            Children.Add(cell);
    }

    /// <summary>How many lines the fields take at the width they were last laid out for.</summary>
    public int LineCount => _placed?.Lines.Count ?? 1;

    /// <summary>The line a cell was last laid out on, counted from 0.</summary>
    public int LineOf(FrameworkElement cell)
    {
        int index = Array.IndexOf(_cells, cell);
        if (_placed == null || index < 0)
            return 0;
        return _placed.Lines.FindIndex(l => l.Contains(index));
    }

    /// <summary>The empty room the measured row has at its upper edge, or at its lower one: the least of the cells on
    /// that line.</summary>
    internal double Room(bool below)
    {
        if (_placed == null)
            return 0;
        int line = below ? Array.FindLastIndex(_placed.Heights, h => h > 0) : Array.FindIndex(_placed.Heights, h => h > 0);
        return line < 0 ? 0 : Room(_placed.Lines[line], below);
    }

    private double Room(int[] line, bool below) =>
        line.Select(i => _cells[i]).Where(FieldStack.Shows).Select(cell => FieldStack.Room(cell, below)).DefaultIfEmpty(0).Min();

    /// <summary>Puts the cells on as few lines as their fields' natural widths allow in the width on offer, and
    /// measures each for the width it gets there.</summary>
    protected override Size MeasureOverride(Size available)
    {
        int n = _cells.Length;
        double width = available.Width;
        var placed = new Placement { Widths = new double[n] };
        if (_together && n > 1 && !double.IsInfinity(width))
        {
            double[] needs = _cells.Select(c => Natural(c, true)).ToArray();
            if (needs.Sum() + Gap * (n - 1) <= width)
                placed.Needs = needs;
        }
        double[] least = placed.Needs ?? _cells.Select(c => Natural(c, false)).ToArray();

        if (placed.Needs != null || double.IsInfinity(width) || n <= 1 || Fits(Enumerable.Range(0, n).ToArray(), least, width))
            placed.Lines.Add(Enumerable.Range(0, n).ToArray());
        else if (_weights.All(w => w > 0 && Math.Abs(w - _weights[0]) < 1e-9))
        {
            // Cells alike: as many to a line as the widest field allows, spread evenly over the lines (four
            // colours go two and two, not three and one).
            double widest = least.Max();
            int per = n - 1;
            while (per > 1 && (width - (per - 1) * Gap) / per < widest - 0.5)
                per--;
            int lines = (n + per - 1) / per;
            per = (n + lines - 1) / lines;
            for (int start = 0; start < n; start += per)
                placed.Lines.Add(Enumerable.Range(start, Math.Min(per, n - start)).ToArray());
        }
        else
        {
            // A button beside fields: a new line where the next cell no longer fits.
            var line = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (line.Count > 0 && !Fits(line.Concat([i]).ToArray(), least, width))
                {
                    placed.Lines.Add(line.ToArray());
                    line.Clear();
                }
                line.Add(i);
            }
            placed.Lines.Add(line.ToArray());
        }

        // Alike cells on more than one line all get the width of a cell on a full line.
        int slots = placed.Lines.Count > 1 && placed.Lines.All(l => l.All(i => _weights[i] > 0)) ? placed.Lines.Max(l => l.Length) : 0;
        placed.Heights = new double[placed.Lines.Count];
        placed.Gaps = new double[placed.Lines.Count];
        double used = 0, height = 0;
        int[] above = null;
        for (int l = 0; l < placed.Lines.Count; l++)
        {
            int[] cells = placed.Lines[l];
            if (placed.Needs != null)
                ShareByNeed(placed.Needs, width, placed.Widths);
            else
                Share(cells, least, width, slots, placed.Widths);
            double lineWidth = 0, lineHeight = 0;
            foreach (int i in cells)
            {
                _cells[i].Measure(new Size(placed.Widths[i], double.PositiveInfinity));
                lineWidth += _cells[i].DesiredSize.Width;
                lineHeight = Math.Max(lineHeight, _cells[i].DesiredSize.Height);
            }
            lineWidth += Gap * (cells.Length - 1);
            used = Math.Max(used, lineWidth);
            placed.Heights[l] = lineHeight;
            if (lineHeight > 0)
            {
                // Apart as rows of their own would be.
                if (above != null)
                    placed.Gaps[l] = FieldStack.Missing(Room(above, true), Room(cells, false));
                above = cells;
            }
            height += placed.Gaps[l] + lineHeight;
        }
        _placed = placed;
        return new Size(double.IsInfinity(width) ? used : Math.Min(used, width), height);
    }

    /// <summary>Places the cells on the lines measuring chose, sharing the width out again for the width the row
    /// got.</summary>
    protected override Size ArrangeOverride(Size final)
    {
        Placement placed = _placed;
        if (placed == null)
            return final;
        int slots = placed.Lines.Count > 1 && placed.Lines.All(l => l.All(i => _weights[i] > 0)) ? placed.Lines.Max(l => l.Length) : 0;
        double y = 0;
        for (int l = 0; l < placed.Lines.Count; l++)
        {
            int[] cells = placed.Lines[l];
            // Laid out again for the width the row got, which a parent may make wider than it was measured at.
            double[] widths = (double[])placed.Widths.Clone();
            if (placed.Needs != null)
                ShareByNeed(placed.Needs, final.Width, widths);
            else if (!double.IsInfinity(final.Width))
                Share(cells, AutoWidths(placed, cells), final.Width, slots, widths);
            y += placed.Gaps[l];
            double x = 0;
            foreach (int i in cells)
            {
                _cells[i].Arrange(new Rect(x, y, Math.Max(0, widths[i]), placed.Heights[l]));
                x += widths[i] + Gap;
            }
            y += placed.Heights[l];
        }
        return final;
    }

    /// <summary>For a line, the widths its auto cells were given, so arranging keeps them.</summary>
    private double[] AutoWidths(Placement placed, int[] cells)
    {
        double[] widths = new double[_cells.Length];
        foreach (int i in cells)
            widths[i] = _weights[i] <= 0 ? placed.Widths[i] : 0;
        return widths;
    }

    /// <summary>Whether the cells fit side by side in the width: every one at least as wide as its field needs.</summary>
    private bool Fits(int[] cells, double[] least, double width)
    {
        double[] widths = new double[_cells.Length];
        Share(cells, least, width, 0, widths);
        double total = Gap * (cells.Length - 1);
        foreach (int i in cells)
        {
            if (widths[i] < least[i] - 0.5)
                return false;
            total += widths[i];
        }
        return total <= width + 0.5;
    }

    /// <summary>The widths of one line's cells, as a grid would give them: a cell of weight 0 its field's width,
    /// the others what is left by their weights. <paramref name="slots"/> above 0: that many equal cells to the
    /// line, whatever this line holds.</summary>
    private void Share(int[] cells, double[] least, double width, int slots, double[] widths)
    {
        if (slots > 0)
        {
            double each = Math.Max(0, (width - Gap * (slots - 1)) / slots);
            foreach (int i in cells)
                widths[i] = each;
            return;
        }
        double fixedWidth = Gap * (cells.Length - 1), stars = 0;
        foreach (int i in cells)
        {
            if (_weights[i] <= 0)
                fixedWidth += least[i];
            else
                stars += _weights[i];
        }
        double left = double.IsInfinity(width) ? 0 : Math.Max(0, width - fixedWidth);
        foreach (int i in cells)
            widths[i] = _weights[i] <= 0 ? least[i]
                : double.IsInfinity(width) ? least[i] : left * _weights[i] / stars;
    }

    /// <summary>The widths of all cells on one line, where an equal share is too little for some: those get what they
    /// need, and the others share the rest by their weights.</summary>
    private void ShareByNeed(double[] needs, double width, double[] widths)
    {
        var equal = Enumerable.Range(0, _cells.Length).Where(i => _weights[i] > 0).ToList();
        double left = width - Gap * (_cells.Length - 1);
        for (int i = 0; i < widths.Length; i++)
        {
            widths[i] = needs[i];
            left -= _weights[i] > 0 ? 0 : needs[i];
        }
        while (equal.Count > 0)
        {
            double share = Math.Max(0, left) / equal.Sum(i => _weights[i]);
            var wide = equal.Where(i => needs[i] > share * _weights[i]).ToList();
            if (wide.Count == 0)
            {
                equal.ForEach(i => widths[i] = share * _weights[i]);
                return;
            }
            left -= wide.Sum(i => needs[i]);
            equal.RemoveAll(wide.Contains);
        }
    }

    /// <summary>The width a cell's field needs at its natural size; 0 while the cell is hidden. Measuring at no
    /// limit leaves the field and the panels around it measured for that, so they are marked to be measured
    /// again for the width they get. <paramref name="together"/>: the least it can do with, to stay beside the others.</summary>
    private double Natural(FrameworkElement cell, bool together)
    {
        if (cell.Visibility == Visibility.Collapsed)
            return 0;
        FrameworkElement target = _sizedBy(cell) ?? cell;
        if (target.Visibility == Visibility.Collapsed)
            return 0;
        target.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double natural = Math.Max(0, target.DesiredSize.Width - Give(target, together));
        for (DependencyObject d = target; d != null && !ReferenceEquals(d, this); d = VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d))
        {
            (d as UIElement)?.InvalidateMeasure();
            if (ReferenceEquals(d, cell))
                break;
        }
        return natural;
    }

    /// <summary>The least width a text box or a text that wraps or ends in an ellipsis keeps.</summary>
    private const double LeastText = 40;

    /// <summary>The same where the fields of a line stay together: a field gives the others no more than leaves room for a
    /// number of seven digits.</summary>
    private const double LeastTextTogether = 70;

    /// <summary>The least width a switch's label keeps before the switch goes on a line of its own; more where its
    /// longest word is wider. A shorter label keeps its own width.</summary>
    private const double LeastLabel = 120;

    /// <summary>How much of an element's natural width is only the text it holds: what its text boxes, masked
    /// ones too, and its texts that wrap or end in an ellipsis, are wider than they need be, and what a switch's
    /// label is wider than <see cref="LeastLabel"/>, or than its longest word where the line stays together
    /// (<paramref name="together"/>). A box of a fixed width (a colour's) gives nothing, and neither
    /// does a button or a dropdown, which show their text whole.</summary>
    private static double Give(DependencyObject node, bool together, bool label = false)
    {
        if (node is UIElement shown && shown.Visibility == Visibility.Collapsed)
            return 0;
        if (node is TextBox or PasswordBox)
            return together ? OfBox((FrameworkElement)node) : Excess((FrameworkElement)node, LeastText);
        if (node is TextBlock text)
            return text.TextWrapping == TextWrapping.NoWrap && text.TextTrimming == TextTrimming.None ? 0
                : label ? LabelExcess(text, together) : Excess(text, together ? LeastTextTogether : LeastText);
        if (node is CheckBox)
            label = true;
        else if (node is Control && !(node is UserControl))
            return 0;
        int n = VisualTreeHelper.GetChildrenCount(node);
        // One under the other they do not add up: the widest need of them is the stack's. So it is where they can go
        // on lines of their own (the boxes of a multi field, chips), and where they stand in one place (a box's hint).
        if (node is StackPanel { Orientation: Orientation.Vertical } || (together && node is WrapPanel or Grid { ColumnDefinitions.Count: 0 }))
        {
            var stack = (Panel)node;
            double need = 0;
            for (int i = 0; i < n; i++)
                if (VisualTreeHelper.GetChild(node, i) is UIElement child)
                    need = Math.Max(need, child.DesiredSize.Width - Give(child, together, label));
            double over = stack.DesiredSize.Width - stack.Margin.Left - stack.Margin.Right - need;
            return together ? over : Math.Max(0, over);
        }
        double give = 0;
        for (int i = 0; i < n; i++)
            give += Give(VisualTreeHelper.GetChild(node, i), together, label);
        return give;
    }

    /// <summary>What a switch's label is wider than it need be. It wraps between words, so the longest one stays
    /// whole.</summary>
    private static double LabelExcess(TextBlock text, bool together)
    {
        double natural = text.DesiredSize.Width - text.Margin.Left - text.Margin.Right;
        if (!together && natural <= LeastLabel)
            return 0;
        double least = together ? 0 : LeastLabel;
        foreach (string word in (text.Text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
        {
            var alone = new TextBlock { Text = word, FontFamily = text.FontFamily, FontSize = text.FontSize, FontWeight = text.FontWeight, FontStyle = text.FontStyle, FontStretch = text.FontStretch };
            alone.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            least = Math.Max(least, alone.DesiredSize.Width);
        }
        // On a line that stays together the cell may get no more than this, and a word a hair too wide for it would break
        // inside: a little more than the word, for a label of one word more than its own width.
        return together ? natural - Math.Ceiling(least) - 1 : Math.Max(0, natural - least);
    }

    /// <summary>What a text box is wider than the room it keeps on a line that stays together, whatever it holds: below 0
    /// where its text is shorter than that, so that typing moves nothing.</summary>
    private static double OfBox(FrameworkElement box) =>
        double.IsNaN(box.Width) ? box.DesiredSize.Width - box.Margin.Left - box.Margin.Right - Math.Max(box.MinWidth, LeastTextTogether) : 0;

    private static double Excess(FrameworkElement text, double least) =>
        double.IsNaN(text.Width)
            ? Math.Max(0, text.DesiredSize.Width - text.Margin.Left - text.Margin.Right - Math.Max(text.MinWidth, least))
            : 0;
}
