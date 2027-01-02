using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Ellipse = System.Windows.Shapes.Ellipse;
using Hyperlink = System.Windows.Documents.Hyperlink;
using InlineCollection = System.Windows.Documents.InlineCollection;
using Run = System.Windows.Documents.Run;
using TextElement = System.Windows.Documents.TextElement;

namespace UIFramework;

/// <summary>
/// The furniture every page is built from: headings, notes, rows, pills, buttons, links and the control
/// templates that give text boxes, switches and combos the window's look. Everything here reads the theme
/// at call time, so a page built after a theme switch comes out in the other palette.
/// </summary>
public static class Ui
{
    /// <summary>The column a page's content goes in, with the page's margins.</summary>
    public static StackPanel PageStack() => new PagePanel { Margin = new Thickness(16, 2, 16, 20) };

    /// <summary>A page's content under a vertical scrollbar that shows when needed; never a horizontal one.</summary>
    public static ScrollViewer Scroll(UIElement content)
    {
        return new ScrollViewer
        {
            Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }

    /// <summary>A small heading over a group of fields; <paramref name="first"/>, the page's first, has less room
    /// above.</summary>
    public static TextBlock Section(string text, bool first = false)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Theme.MutedFg,
            Margin = new Thickness(0, first ? 12 : 20, 0, 7)
        };
    }

    /// <summary>Grey text that wraps, for an explanation on a page.</summary>
    public static TextBlock Note(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 12,
            Foreground = Theme.MutedFg,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0)
        };
    }

    /// <summary>A label in the small grey type of a field's label, <paramref name="top"/> pixels below what stands
    /// above it.</summary>
    public static TextBlock SmallLabel(string text, double top)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 11,
            Foreground = Theme.SubFg,
            Margin = new Thickness(0, top, 0, 4)
        };
    }

    /// <summary>A control with its label above it, cut with an ellipsis where it is too long; the label is also the
    /// control's name for a screen reader.</summary>
    public static FrameworkElement Labeled(string label, FrameworkElement control)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = Theme.SubFg,
            Margin = new Thickness(0, 0, 0, 4),
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        panel.Children.Add(control);
        AutomationProperties.SetName(control, label);
        LabeledControls.Add(panel, control);
        return panel;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, FrameworkElement> LabeledControls =
        new();

    /// <summary>The control of a field made with <see cref="Labeled"/>, without its label; any other element itself.</summary>
    internal static FrameworkElement ControlOf(FrameworkElement field) =>
        field != null && LabeledControls.TryGetValue(field, out FrameworkElement control) ? control : field;

    /// <summary>Whether an element is a field made with <see cref="Labeled"/>.</summary>
    internal static bool IsLabeled(FrameworkElement field) => LabeledControls.TryGetValue(field, out _);

    /// <summary>Drops a switch down by the height of the labels beside it, so a Row of fields and switches
    /// lines up along one baseline instead of stepping.</summary>
    public static FrameworkElement Held(FrameworkElement control)
    {
        control.Margin = new Thickness(0, 17, 0, 0);
        control.VerticalAlignment = VerticalAlignment.Top;
        return control;
    }

    /// <summary>Fields side by side, sharing the width equally; too narrow for them, they go on more lines
    /// (<see cref="FieldRow"/>).</summary>
    public static Grid Row(params FrameworkElement[] cells) => Row(cells.Select(c => 1.0).ToArray(), cells);

    /// <summary>Fields side by side, sharing the width by their weights; a weight of 0 sizes a cell to its field (a
    /// button beside a dropdown). Too narrow for them, they go on more lines (<see cref="FieldRow"/>).</summary>
    public static Grid Row(double[] weights, params FrameworkElement[] cells) => new FieldRow(weights, cells);

    /// <param name="weights">Per cell, its share of the width; 0: as wide as its field.</param>
    /// <param name="cells">The fields, in the order they read.</param>
    /// <param name="sizedBy">For a cell, the part whose natural width it needs.</param>
    /// <param name="together">Whether the line stays one as long as its fields fit beside each other at all.</param>
    internal static Grid Row(double[] weights, FrameworkElement[] cells, Func<FrameworkElement, FrameworkElement> sizedBy, bool together = false) =>
        new FieldRow(weights, cells, sizedBy, together);

    /// <summary>Sections side by side, each in a column of the same width. In a window too narrow for that
    /// (less than <paramref name="least"/> per column) they go under each other instead, and back beside each
    /// other once there is room.</summary>
    public static Grid Columns(FrameworkElement[] cells, double least = 180, double gap = 16)
    {
        var grid = new Grid();
        FieldStack.MarkColumns(grid);
        foreach (FrameworkElement cell in cells)
            grid.Children.Add(cell);
        bool? stacked = null;
        void Arrange(bool under)
        {
            if (stacked == under)
                return;
            stacked = under;
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            for (int i = 0; i < cells.Length; i++)
            {
                if (under)
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                else
                {
                    if (i > 0)
                        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gap) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                }
                Grid.SetRow(cells[i], under ? i : 0);
                Grid.SetColumn(cells[i], under ? 0 : i * 2);
            }
        }
        Arrange(false);
        grid.SizeChanged += (s, e) =>
        {
            if (e.WidthChanged)
                Arrange(e.NewSize.Width < cells.Length * least + (cells.Length - 1) * gap);
        };
        return grid;
    }

    /// <summary>The whole numbers from <paramref name="from"/> to <paramref name="to"/> as a dropdown's options, each
    /// labelled with its number.</summary>
    public static (int Value, string Label)[] Range(int from, int to)
    {
        var items = new (int, string)[to - from + 1];
        for (int i = 0; i < items.Length; i++)
            items[i] = (from + i, (from + i).ToString(System.Globalization.CultureInfo.InvariantCulture));
        return items;
    }

    /// <summary>A line across the window in a pill style's colours, for something the user should know
    /// before reading the page. Nothing of the window's own uses it: it is there for a page a host in code builds.</summary>
    public static Border Banner(string text, PillStyle style)
    {
        (Color background, Color foreground) = PillColours(style);
        return new Border
        {
            Background = new SolidColorBrush(background),
            Padding = new Thickness(14, 7, 14, 8),
            Child = new TextBlock { Text = text, FontSize = 12, Foreground = new SolidColorBrush(foreground), TextWrapping = TextWrapping.Wrap }
        };
    }

    /// <summary>A small rounded label in the given colours that only says something (a status, "Twitch only").</summary>
    public static Border Pill(string text, Color background, Color foreground) => Pill(text, background, foreground, null);

    /// <param name="text">What the pill says.</param>
    /// <param name="background">The pill's colour.</param>
    /// <param name="foreground">The text's colour.</param>
    /// <param name="press">What a click on the pill does; a pill with it is a button to the keyboard and to a screen
    /// reader too. Null: a pill that only says something.</param>
    public static Border Pill(string text, Color background, Color foreground, Action press)
    {
        Border pill = press != null ? new Pressable { Pressed = press } : new Border();
        pill.CornerRadius = new CornerRadius(10);
        pill.Padding = new Thickness(9, 2, 9, 3);
        pill.Margin = new Thickness(6, 0, 0, 0);
        pill.VerticalAlignment = VerticalAlignment.Center;
        pill.Child = new TextBlock { FontSize = 11 };
        SetPill(pill, text, background, foreground);
        return pill;
    }

    /// <summary>Changes what a pill says and its colours.</summary>
    public static void SetPill(Border pill, string text, Color background, Color foreground)
    {
        var label = (TextBlock)pill.Child;
        label.Text = text;
        label.Foreground = new SolidColorBrush(foreground);
        pill.Background = new SolidColorBrush(background);
    }

    /// <summary>A pill style's background and text colours in the theme in use.</summary>
    public static (Color Background, Color Foreground) PillColours(PillStyle style)
    {
        switch (style)
        {
            case PillStyle.Success:
                return (Theme.SuccessSoft, Theme.SuccessText);
            case PillStyle.Warning:
                return (Theme.WarningSoft, Theme.WarningText);
            case PillStyle.Accent:
                return (Theme.AccentSoft, Theme.AccentText);
            case PillStyle.Danger:
                return (Theme.DangerSoft, Theme.DangerText);
            case PillStyle.Muted:
                return (Theme.Surface, Theme.SubColor);
            default:
                return (Colors.Transparent, Theme.SubColor);
        }
    }

    /// <summary>A line of a command list: the command in the code font, what it does behind it in grey.</summary>
    public static TextBlock CommandRow(string command, string what)
    {
        var block = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 3, 0, 3)
        };
        block.Inlines.Add(new Run(command) { FontFamily = new FontFamily("Consolas"), Foreground = Theme.LabelFg });
        AddCoded(block.Inlines, $"  {what}", plain => new Run(plain) { Foreground = Theme.MutedFg });
        NameCoded(block);
        return block;
    }

    /// <summary>A link out of the window, an arrow behind its text: a click hands <paramref name="url"/> to
    /// <paramref name="open"/>. Its tooltip is <paramref name="tooltip"/>, or the address where that is null.</summary>
    public static TextBlock LinkText(string text, string url, string tooltip, Action<string> open)
    {
        var link = new Hyperlink { Foreground = new SolidColorBrush(Theme.AccentText), Cursor = Cursors.Hand };
        link.Inlines.Add(new Run(text));
        link.Inlines.Add(new Run($" {Icons.Open}") { FontFamily = Icons.Font, FontSize = 10 });
        link.Click += (s, e) => open(url);
        var block = new TextBlock { FontSize = 13, ToolTip = tooltip ?? url };
        block.Inlines.Add(link);
        AutomationProperties.SetName(block, text);
        return block;
    }

    /// <summary>A note whose http(s) addresses are links and whose placeholders and code stand apart
    /// (<see cref="AddHelpText"/>).</summary>
    public static TextBlock NoteWithLinks(string text, Action<string> open)
    {
        TextBlock note = Note("");
        AddLinked(note.Inlines, text, open, AddHelpText);
        NameCoded(note);
        return note;
    }

    /// <summary>A note on a page. One that begins with 💡 or ⚠️ stands out: a box with a bar and a symbol in the accent's
    /// colour or in amber instead of the emoji, and the first of several lines as its heading. Any other is the grey
    /// text of <see cref="NoteWithLinks"/>.</summary>
    public static FrameworkElement PageNote(string text, Action<string> open)
    {
        text = (text ?? "").TrimStart();
        bool warns = text.StartsWith("\u26A0", StringComparison.Ordinal);
        if (!warns && !text.StartsWith("\U0001F4A1", StringComparison.Ordinal))
            return NoteWithLinks(text, open);

        // The emoji takes one or two characters, and may be followed by the sign that asks for its coloured form.
        text = text.Substring(warns ? 1 : 2).TrimStart('\uFE0F', ' ');
        Color colour = warns ? Theme.WarningText : Theme.AccentText;
        var said = new TextBlock { FontSize = 12, Foreground = Theme.LabelFg, TextWrapping = TextWrapping.Wrap, LineHeight = 18 };
        int end = text.IndexOf('\n');
        if (end > 0)
        {
            AddCoded(said.Inlines, text.Substring(0, end).TrimEnd(), plain => new Run(plain) { FontWeight = FontWeights.SemiBold });
            said.Inlines.Add(new System.Windows.Documents.LineBreak());
            text = text.Substring(end + 1);
        }
        AddLinked(said.Inlines, text, open, AddHelpText);
        NameCoded(said);

        var symbol = new TextBlock
        {
            Text = warns ? "\uE7BA" : "\uE946",
            FontFamily = Icons.Font,
            FontSize = 14,
            Foreground = new SolidColorBrush(colour),
            Margin = new Thickness(0, 2, 10, 0)
        };
        DockPanel.SetDock(symbol, Dock.Left);
        var row = new DockPanel();
        row.Children.Add(symbol);
        row.Children.Add(said);
        return new Border
        {
            Background = new SolidColorBrush(Colours.Mix(colour, Theme.ContentBg, 0.9)),
            BorderBrush = new SolidColorBrush(colour),
            BorderThickness = new Thickness(3, 0, 0, 0),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(11, 8, 12, 9),
            Child = row
        };
    }

    /// <summary>A text whose http(s) addresses and <c>[words](https://…)</c> are links, each with its address as
    /// its tooltip; text in backticks shows as code, and the rest is plain text, in the block's own colour.</summary>
    public static TextBlock TextWithLinks(string text, Action<string> open)
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AddLinked(block.Inlines, text, open, (inlines, plain) => inlines.Add(new Run(plain)));
        NameCoded(block);
        return block;
    }

    /// <summary>Adds <paramref name="text"/> to <paramref name="inlines"/>, its links as links, what stands in backticks as
    /// code and the rest through <paramref name="plain"/>.</summary>
    private static void AddLinked(InlineCollection inlines, string text, Action<string> open, Action<InlineCollection, string> plain)
    {
        text ??= "";
        int at = 0;
        // An address is a link as it stands; "[words](https://...)" is one that reads as the words. What begins first
        // wins: an address in backticks is code.
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text,
            CodePattern + @"|\[(?<words>[^\[\]\r\n]+)\]\((?<to>https?://[^\s)]+)\)|https?://[^\s)\]>""']+"))
        {
            if (m.Index > at)
                plain(inlines, text.Substring(at, m.Index - at));
            if (m.Groups["code"].Success)
            {
                inlines.Add(CodeRun(m.Groups["code"].Value));
                at = m.Index + m.Length;
                continue;
            }
            bool worded = m.Groups["to"].Success;
            string url = worded ? m.Groups["to"].Value : m.Value.TrimEnd('.', ',', ';', ':');
            var link = new Hyperlink { Foreground = new SolidColorBrush(Theme.AccentText), Cursor = Cursors.Hand, ToolTip = url };
            if (worded)
                AddCoded(link.Inlines, m.Groups["words"].Value, words => new Run(words));
            else
                link.Inlines.Add(new Run(url));
            link.Click += (s, e) => open?.Invoke(url);
            inlines.Add(link);
            at = m.Index + (worded ? m.Length : url.Length);
        }
        if (at < text.Length)
            plain(inlines, text.Substring(at));
    }

    /// <summary>A link on a line of its own, the address as its tooltip (<see cref="LinkText"/>).</summary>
    public static TextBlock LinkLine(string text, string url, Action<string> open)
    {
        TextBlock line = LinkText(text, url, null, open);
        line.Margin = new Thickness(0, 3, 0, 3);
        return line;
    }

    /// <summary>Links that belong together on one line, " · " between them, each with its arrow and its address as
    /// its tooltip ("GitHub · Releases"); a line of one link has the address as the line's tooltip, as
    /// <see cref="LinkLine"/>. A link's name for a screen reader is its text, or its <c>Name</c> where it has
    /// one.</summary>
    public static TextBlock LinksLine(IEnumerable<(string Text, string Url, string Name)> links, Action<string> open)
    {
        var line = new TextBlock { FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 3) };
        var names = new List<string>();
        foreach ((string text, string url, string name) in links)
        {
            if (line.Inlines.Count > 0)
                line.Inlines.Add(new Run(" · ") { Foreground = Theme.MutedFg });
            var link = new Hyperlink { Foreground = new SolidColorBrush(Theme.AccentText), Cursor = Cursors.Hand, ToolTip = url };
            link.Inlines.Add(new Run(text));
            link.Inlines.Add(new Run($" {Icons.Open}") { FontFamily = Icons.Font, FontSize = 10 });
            link.Click += (s, e) => open(url);
            AutomationProperties.SetName(link, name ?? text);
            line.Inlines.Add(link);
            names.Add(name ?? text);
        }
        AutomationProperties.SetName(line, string.Join(" · ", names));
        if (names.Count == 1)
            line.ToolTip = ((Hyperlink)line.Inlines.FirstInline).ToolTip;
        return line;
    }

    /// <summary>A button with a text: <paramref name="primary"/> filled in the primary colour (Save), else
    /// outlined.</summary>
    public static Button TextButton(string text, bool primary)
    {
        return new Button
        {
            Content = text,
            Height = 28,
            MinWidth = 64,
            Margin = new Thickness(6, 0, 0, 0),
            Cursor = Cursors.Hand,
            Foreground = primary ? new SolidColorBrush(Theme.OnPrimary) : Theme.LabelFg,
            FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
            Template = primary
                ? ButtonTemplate(Theme.Primary, Theme.PrimaryHover, Theme.Primary, ControlRadius, new Thickness(14, 0, 14, 0))
                : ButtonTemplate(Colors.Transparent, Theme.Hover, Theme.LineStrong, ControlRadius, new Thickness(12, 0, 12, 0))
        };
    }

    /// <summary>A square button with a glyph; the tooltip is also its name for a screen reader. A null
    /// <paramref name="font"/> keeps the button's own.</summary>
    public static Button IconButton(string glyph, FontFamily font, string tooltip)
    {
        var button = new GlyphButton
        {
            Content = glyph,
            Width = 28,
            Height = 28,
            FontSize = 14,
            Cursor = Cursors.Hand,
            ToolTip = tooltip,
            Foreground = Theme.SubFg,
            Template = ButtonTemplate(Colors.Transparent, Theme.Hover, Theme.LineStrong, ControlRadius, new Thickness(0))
        };
        if (font != null)
            button.FontFamily = font;
        AutomationProperties.SetName(button, tooltip);
        return button;
    }

    /// <summary>A small button in the code font for a text to insert (a placeholder on the Messages page). It takes no
    /// focus, so the box being typed in keeps the cursor.</summary>
    public static Button ChipButton(string text, string tooltip)
    {
        var chip = new Button
        {
            Content = text,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 12,
            Height = 24,
            Margin = new Thickness(0, 0, 6, 6),
            Focusable = false,
            Cursor = Cursors.Hand,
            Foreground = Theme.LabelFg,
            ToolTip = tooltip,
            Template = ButtonTemplate(Colors.Transparent, Theme.Hover, Theme.LineStrong, ControlRadius, new Thickness(8, 0, 8, 0))
        };
        AutomationProperties.SetName(chip, Text.T("field.insert", text));
        return chip;
    }

    /// <summary>The theme's look on a text box: its colours (background, text, border and cursor) and the rounded frame
    /// of <see cref="InputTemplate"/>.</summary>
    public static void StyleColors(TextBox box)
    {
        box.Template = InputTemplate(typeof(TextBox));
        box.Background = new SolidColorBrush(Theme.InputBg);
        box.Foreground = new SolidColorBrush(Theme.InputFg);
        box.BorderBrush = new SolidColorBrush(Theme.InputBorder);
        box.CaretBrush = new SolidColorBrush(Theme.InputFg);
    }

    /// <summary>The look of a one-line setting box: the theme's input colours, its height and padding.</summary>
    public static void StyleInput(TextBox box)
    {
        StyleColors(box);
        box.Height = 28;
        box.Padding = new Thickness(4, 0, 4, 0);
        box.VerticalContentAlignment = VerticalAlignment.Center;
    }

    /// <summary>The same look for a PasswordBox, the masked field's front.</summary>
    public static void StyleInput(PasswordBox box)
    {
        box.Template = InputTemplate(typeof(PasswordBox));
        box.Background = new SolidColorBrush(Theme.InputBg);
        box.Foreground = new SolidColorBrush(Theme.InputFg);
        box.BorderBrush = new SolidColorBrush(Theme.InputBorder);
        box.CaretBrush = new SolidColorBrush(Theme.InputFg);
        box.Height = 28;
        box.Padding = new Thickness(4, 0, 4, 0);
        box.VerticalContentAlignment = VerticalAlignment.Center;
    }

    /// <summary>A box that does not take certain characters, typed or pasted: they are taken out as they come,
    /// and the cursor stays where it was.</summary>
    public static void Without(TextBox box, string forbidden)
    {
        if (string.IsNullOrEmpty(forbidden))
            return;
        box.PreviewTextInput += (s, e) => { if (e.Text.IndexOfAny(forbidden.ToCharArray()) >= 0) e.Handled = true; };
        box.TextChanged += (s, e) =>
        {
            string text = box.Text;
            if (text.IndexOfAny(forbidden.ToCharArray()) < 0)
                return;
            int caret = box.CaretIndex;
            int before = text.Substring(0, Math.Min(caret, text.Length)).Count(c => forbidden.IndexOf(c) >= 0);
            string clean = new(text.Where(c => forbidden.IndexOf(c) < 0).ToArray());
            box.Text = clean;
            box.CaretIndex = Math.Max(0, Math.Min(clean.Length, caret - before));
        };
    }

    /// <summary>Digits only, typed or pasted; with <paramref name="negative"/> a minus in front of them too.</summary>
    public static void DigitsOnly(TextBox box, bool negative = false)
    {
        bool Fits(string text) => !string.IsNullOrEmpty(text) && text.IndexOfAny(['.', ',']) < 0 && DecimalText(text, box.SelectionStart, negative);
        box.PreviewTextInput += (s, e) => e.Handled = !Fits(e.Text);
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.Space) e.Handled = true; };
        DataObject.AddPastingHandler(box, (s, e) =>
        {
            if (!e.DataObject.GetDataPresent(DataFormats.Text) || !Fits((string)e.DataObject.GetData(DataFormats.Text)))
                e.CancelCommand();
        });
    }

    /// <summary>Digits and a decimal mark (point or comma), and a leading minus once the field's setting allows
    /// negatives (its tag's Min, read when typing) or <paramref name="negative"/> says so (a list's cell, which
    /// has no setting). A paste that is not such a number is refused, not taken as 0.</summary>
    public static void DecimalsOnly(TextBox box, bool negative = false)
    {
        bool Negative() => negative || FieldBinding.AllowsNegative(FieldTag.Of(box.Tag));
        box.PreviewTextInput += (s, e) => e.Handled = !DecimalText(e.Text, box.SelectionStart, Negative());
        box.PreviewKeyDown += (s, e) => { if (e.Key == Key.Space) e.Handled = true; };
        DataObject.AddPastingHandler(box, (s, e) =>
        {
            if (!e.DataObject.GetDataPresent(DataFormats.Text) || !DecimalText(((string)e.DataObject.GetData(DataFormats.Text)).Trim(), box.SelectionStart, Negative()))
                e.CancelCommand();
        });
    }

    /// <summary>Whether the text may go into a decimal box at the given place: digits and marks, a minus only first.</summary>
    public static bool DecimalText(string text, int at, bool negative)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        for (int k = 0; k < text.Length; k++)
        {
            char c = text[k];
            if ((c >= '0' && c <= '9') || c == '.' || c == ',')
                continue;
            if (c == '-' && negative && at + k == 0)
                continue;
            return false;
        }
        return true;
    }

    /// <summary>The Tag of the grey hint inside an empty box, for tests.</summary>
    public const string HintTag = "uiframework.hint";

    /// <summary>A grey hint inside an empty box. Without a hint the box alone, in the same cell.</summary>
    public static Grid WithHint(TextBox box, string hint)
    {
        if (string.IsNullOrEmpty(hint))
        {
            var alone = new Grid();
            alone.Children.Add(box);
            return alone;
        }
        var text = new TextBlock
        {
            Text = hint,
            FontSize = 12,
            Foreground = Theme.MutedFg,
            Margin = new Thickness(7, 0, 7, 0),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            IsHitTestVisible = false,
            Tag = HintTag
        };
        var host = new Grid();
        host.Children.Add(box);
        host.Children.Add(text);
        text.Visibility = box.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        box.TextChanged += (s, e) => text.Visibility = box.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        return host;
    }

    /// <summary>A closed dropdown leaves the mouse wheel to the page. WPF steps through a dropdown's entries while it
    /// has the keyboard focus, open or not: scrolling the page with the pointer over a dropdown just used changed
    /// its value, unseen. Closed, the wheel now scrolls what the dropdown stands in; open, it scrolls the list as
    /// before. The arrow keys still step through the entries of a closed dropdown.</summary>
    public static ComboBox WheelToPage(ComboBox combo)
    {
        combo.PreviewMouseWheel += (sender, e) =>
        {
            if (combo.IsDropDownOpen || e.Handled)
                return;
            e.Handled = true;
            UIElement parent = VisualTreeHelper.GetParent(combo) as UIElement ?? combo.Parent as UIElement;
            parent?.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent });
        };
        return combo;
    }

    /// <summary>A dropdown in the theme's look that holds no setting (a filter on the Log page): the options as text,
    /// the first selected, <paramref name="name"/> its name for a screen reader.</summary>
    public static ComboBox PlainCombo(string name, params string[] options)
    {
        var combo = new ComboBox
        {
            Height = 28,
            VerticalContentAlignment = VerticalAlignment.Center,
            Template = ComboTemplate(),
            ItemContainerStyle = ComboItemStyle(),
            Foreground = new SolidColorBrush(Theme.InputFg)
        };
        foreach (string option in options)
            combo.Items.Add(option);
        if (options.Length > 0)
            combo.SelectedIndex = 0;
        AutomationProperties.SetName(combo, name);
        WheelToPage(combo);
        return combo;
    }

    /// <summary>Puts text into a box over what is selected there, or at its end with <paramref name="atEnd"/>; the box
    /// gets the focus, the cursor behind the text.</summary>
    public static void InsertAtCaret(TextBox box, string text, bool atEnd)
    {
        int start = atEnd ? box.Text.Length : Math.Min(box.SelectionStart, box.Text.Length);
        int length = atEnd ? 0 : Math.Min(box.SelectionLength, box.Text.Length - start);
        box.Text = box.Text.Remove(start, length).Insert(start, text);
        box.CaretIndex = start + text.Length;
        box.Focus();
    }

    /// <summary>Click, then drag while the button is held: the point is handed over as long as the mouse is
    /// captured.</summary>
    public static void Draggable(UIElement area, Action<Point> pick)
    {
        area.MouseLeftButtonDown += (s, e) =>
        {
            area.CaptureMouse();
            pick(e.GetPosition(area));
            e.Handled = true;
        };
        area.MouseMove += (s, e) =>
        {
            if (area.IsMouseCaptured)
                pick(e.GetPosition(area));
        };
        area.MouseLeftButtonUp += (s, e) =>
        {
            if (area.IsMouseCaptured)
                area.ReleaseMouseCapture();
        };
    }

    // ---- Templates ----------------------------------------------------------------------------------

    /// <summary>The corners of everything the user clicks or types into: buttons, boxes, dropdowns and their
    /// lists.</summary>
    internal const double ControlRadius = 4;

    /// <summary>How much of a control is left while it is disabled.</summary>
    internal const double DisabledOpacity = 0.5;

    /// <summary>Set on an element that is faded as a whole (a field its <c>requires</c> greys out): the disabled
    /// controls in it do not fade once more, or they could hardly be seen.</summary>
    internal static readonly DependencyProperty FadedProperty = DependencyProperty.RegisterAttached("Faded", typeof(bool), typeof(Ui),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Fades <paramref name="part"/> of a template while its control is disabled.</summary>
    private static void FadeWhileDisabled(ControlTemplate template, string part)
    {
        var disabled = new MultiTrigger();
        disabled.Conditions.Add(new System.Windows.Condition(UIElement.IsEnabledProperty, false));
        disabled.Conditions.Add(new System.Windows.Condition(FadedProperty, false));
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, DisabledOpacity, part));
        template.Triggers.Add(disabled);
    }

    /// <summary>A text box's look, or a PasswordBox's: a rounded frame in the box's own colours, its border in the accent
    /// under the mouse and while the box is typed in, faded while it is disabled.</summary>
    internal static ControlTemplate InputTemplate(Type box)
    {
        var face = new FrameworkElementFactory(typeof(Border), "Face");
        face.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        face.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        face.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        face.SetValue(Border.CornerRadiusProperty, new CornerRadius(ControlRadius));
        face.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        // The name WPF puts the text into. A pixel off the edges a scrollbar reaches, or its corners cover the frame's.
        var text = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
        text.SetValue(UIElement.FocusableProperty, false);
        text.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        text.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        text.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 1, 1, 1));
        face.AppendChild(text);
        var template = new ControlTemplate(box) { VisualTree = face };
        foreach (DependencyProperty state in new[] { UIElement.IsMouseOverProperty, UIElement.IsKeyboardFocusedProperty })
        {
            var lit = new Trigger { Property = state, Value = true };
            lit.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Theme.Accent), "Face"));
            template.Triggers.Add(lit);
        }
        FadeWhileDisabled(template, "Face");
        return template;
    }

    /// <summary>A button's look: a rounded face with a border, <paramref name="hover"/> under the mouse, a little
    /// faded while pressed and half faded while disabled.</summary>
    public static ControlTemplate ButtonTemplate(Color background, Color hover, Color border, double radius, Thickness padding)
    {
        var face = new FrameworkElementFactory(typeof(Border), "Face");
        face.SetValue(Border.BackgroundProperty, new SolidColorBrush(background));
        face.SetValue(Border.BorderBrushProperty, new SolidColorBrush(border));
        face.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        face.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
        face.SetValue(Border.PaddingProperty, padding);
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        face.AppendChild(content);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = face };
        var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        over.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(hover), "Face"));
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.8, "Face"));
        template.Triggers.Add(over);
        template.Triggers.Add(pressed);
        FadeWhileDisabled(template, "Face");
        return template;
    }

    /// <summary>A check box as a switch in the theme's colours: a track that turns the accent with the knob on the
    /// right when on, the label beside it wrapping in the width that is left.</summary>
    public static ControlTemplate SwitchTemplate()
    {
        var track = new FrameworkElementFactory(typeof(Border), "Track");
        track.SetValue(FrameworkElement.WidthProperty, 30.0);
        track.SetValue(FrameworkElement.HeightProperty, 18.0);
        track.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
        track.SetValue(Border.BackgroundProperty, new SolidColorBrush(Theme.ToggleOff));
        track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var knob = new FrameworkElementFactory(typeof(Ellipse), "Knob");
        knob.SetValue(FrameworkElement.WidthProperty, 14.0);
        knob.SetValue(FrameworkElement.HeightProperty, 14.0);
        knob.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 2, 0));
        knob.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        knob.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        knob.SetValue(System.Windows.Shapes.Shape.FillProperty, Brushes.White);
        track.AppendChild(knob);
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        // A dock, not a row: the label gets the width that is left and wraps in it. In a row it was measured without
        // a limit and cut at the window's edge with no "…" (long German and Spanish labels in a narrow window).
        var root = new FrameworkElementFactory(typeof(DockPanel));
        root.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        track.SetValue(DockPanel.DockProperty, Dock.Left);
        root.AppendChild(track);
        root.AppendChild(content);
        var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = root };
        var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        over.Setters.Add(new Setter(UIElement.OpacityProperty, 0.85, "Track"));
        var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        on.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Theme.Accent), "Track"));
        on.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right, "Knob"));
        template.Triggers.Add(over);
        template.Triggers.Add(on);
        return template;
    }

    /// <summary>A check box in the theme's colours, for one of several choices (a multi field): a small square that
    /// fills with the accent and shows a tick, the label beside it, wrapping in the width that is left. Without a label
    /// it is the square alone.</summary>
    public static ControlTemplate CheckTemplate()
    {
        var box = new FrameworkElementFactory(typeof(Border), "Box");
        box.SetValue(FrameworkElement.WidthProperty, 16.0);
        box.SetValue(FrameworkElement.HeightProperty, 16.0);
        box.SetValue(Border.CornerRadiusProperty, new CornerRadius(3));
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        box.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Theme.InputBorder));
        box.SetValue(Border.BackgroundProperty, new SolidColorBrush(Theme.InputBg));
        box.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var tick = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path), "Tick");
        tick.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M 3,7.5 L 6,10.5 L 11,4"));
        tick.SetValue(System.Windows.Shapes.Shape.StrokeProperty, new SolidColorBrush(Theme.OnAccent));
        tick.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 1.8);
        tick.SetValue(System.Windows.Shapes.Shape.StrokeStartLineCapProperty, PenLineCap.Round);
        tick.SetValue(System.Windows.Shapes.Shape.StrokeEndLineCapProperty, PenLineCap.Round);
        tick.SetValue(System.Windows.Shapes.Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        tick.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        box.AppendChild(tick);
        var content = new FrameworkElementFactory(typeof(ContentPresenter), "Label");
        content.SetValue(FrameworkElement.MarginProperty, new Thickness(7, 0, 0, 0));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var root = new FrameworkElementFactory(typeof(DockPanel), "Root");
        root.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        box.SetValue(DockPanel.DockProperty, Dock.Left);
        root.AppendChild(box);
        root.AppendChild(content);
        var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = root };
        var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        over.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Theme.Accent), "Box"));
        var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        on.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Theme.Accent), "Box"));
        on.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Theme.Accent), "Box"));
        on.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "Tick"));
        var alone = new Trigger { Property = ContentControl.HasContentProperty, Value = false };
        alone.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "Label"));
        template.Triggers.Add(over);
        template.Triggers.Add(on);
        template.Triggers.Add(alone);
        FadeWhileDisabled(template, "Root");
        return template;
    }

    /// <summary>The width and height of a slider's round thumb, in pixels.</summary>
    public const int SliderThumb = 18;

    /// <summary>A thin track with the accent up to a round thumb, in the theme's colours.</summary>
    public static ControlTemplate SliderTemplate()
    {
        string xaml =
            "<ControlTemplate TargetType=\"Slider\" xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
            "<Grid Background=\"Transparent\" VerticalAlignment=\"Center\" MinHeight=\"22\">" +
            $"<Border Height=\"4\" CornerRadius=\"2\" VerticalAlignment=\"Center\" Margin=\"{SliderThumb / 2},0\" Background=\"{Colours.ToHex(Theme.LineStrong)}\"/>" +
            "<Track x:Name=\"PART_Track\">" +
            "<Track.DecreaseRepeatButton><RepeatButton Command=\"Slider.DecreaseLarge\" Focusable=\"False\"><RepeatButton.Template><ControlTemplate TargetType=\"RepeatButton\">" +
            $"<Border Background=\"Transparent\"><Border Height=\"4\" CornerRadius=\"2\" VerticalAlignment=\"Center\" Margin=\"{SliderThumb / 2},0,0,0\" Background=\"{Colours.ToHex(Theme.Accent)}\"/></Border>" +
            "</ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>" +
            "<Track.IncreaseRepeatButton><RepeatButton Command=\"Slider.IncreaseLarge\" Focusable=\"False\"><RepeatButton.Template><ControlTemplate TargetType=\"RepeatButton\">" +
            "<Border Background=\"Transparent\"/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>" +
            $"<Track.Thumb><Thumb Width=\"{SliderThumb}\" Height=\"{SliderThumb}\" Cursor=\"Hand\"><Thumb.Template><ControlTemplate TargetType=\"Thumb\">" +
            $"<Ellipse x:Name=\"Dot\" Fill=\"{Colours.ToHex(Theme.ContentBg)}\" Stroke=\"{Colours.ToHex(Theme.Accent)}\" StrokeThickness=\"2\"/>" +
            $"<ControlTemplate.Triggers><Trigger Property=\"IsMouseOver\" Value=\"True\"><Setter TargetName=\"Dot\" Property=\"Fill\" Value=\"{Colours.ToHex(Theme.Accent)}\"/></Trigger>" +
            $"<Trigger Property=\"IsDragging\" Value=\"True\"><Setter TargetName=\"Dot\" Property=\"Fill\" Value=\"{Colours.ToHex(Theme.Accent)}\"/></Trigger></ControlTemplate.Triggers>" +
            "</ControlTemplate></Thumb.Template></Thumb></Track.Thumb>" +
            "</Track></Grid></ControlTemplate>";
        return (ControlTemplate)XamlReader.Parse(xaml);
    }

    /// <summary>A glow in the accent colour that fades out, on a field another field or the host just changed, so
    /// the eye finds what moved.</summary>
    public static void Flash(FrameworkElement control)
    {
        var glow = new System.Windows.Media.Effects.DropShadowEffect { Color = Theme.Accent, BlurRadius = 22, ShadowDepth = 0, Opacity = 1.0 };
        control.Effect = glow;
        var fade = new System.Windows.Media.Animation.DoubleAnimation(1.0, 0, TimeSpan.FromMilliseconds(1400)) { BeginTime = TimeSpan.FromMilliseconds(900) };
        fade.Completed += (sender, e) => { if (ReferenceEquals(control.Effect, glow)) control.Effect = null; };
        glow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, fade);
    }

    // ---- Tooltips ----------------------------------------------------------------------------------
    // A tooltip given as a string would stretch across the screen on one line. The windows registered here
    // swap it for a wrapping one of a fixed width the moment it opens, through a class handler on the opening
    // event (a direct event, so a handler on the window would never see it); elements of other windows in the
    // process are left alone.

    private static readonly HashSet<Window> TipWindows = [];
    private static bool _tipHandler;
    /// <summary>The width a tooltip's text wraps at, in pixels.</summary>
    public const double ToolTipWidth = 360;

    /// <summary>Makes a window's string tooltips open as wrapping ones (<see cref="Tip"/>), and an empty one not at
    /// all, for as long as the window is open.</summary>
    public static void WrapToolTips(Window window)
    {
        lock (TipWindows)
            TipWindows.Add(window);
        window.Closed += (sender, e) => { lock (TipWindows) TipWindows.Remove(window); };
        if (_tipHandler)
            return;
        _tipHandler = true;
        EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipService.ToolTipOpeningEvent, new ToolTipEventHandler(OnToolTipOpening));
    }

    /// <summary>Lets go of a window <see cref="WrapToolTips"/> took, as its closing does: for one that was never shown.</summary>
    internal static void UnwrapToolTips(Window window)
    {
        lock (TipWindows)
            TipWindows.Remove(window);
    }

    private static void OnToolTipOpening(object sender, ToolTipEventArgs e)
    {
        if (!(sender is FrameworkElement element) || !(element.ToolTip is string text) || !Owns(element))
            return;
        // An empty text opens no tooltip: it would be an empty box.
        if (string.IsNullOrWhiteSpace(text))
            e.Handled = true;
        else
        {
            SayTip(element, text);
            element.ToolTip = Tip(text);
        }
    }

    // What SayTip gave an element as its help.
    private static readonly DependencyProperty SaidTipProperty = DependencyProperty.RegisterAttached("SaidTip", typeof(string), typeof(Ui));

    /// <summary>A screen reader reads an element's tooltip as its help: one with code in it without the backticks, and
    /// without the characters that hold the code together once it has opened. Called again when the tooltip is another; a
    /// help text the element has of its own stays.</summary>
    internal static void SayTip(FrameworkElement element, string tip)
    {
        if (AutomationProperties.GetHelpText(element) is { Length: > 0 } own && own != element.GetValue(SaidTipProperty) as string)
            return;
        string said = CodeInText.IsMatch(tip ?? "") ? WithoutBackticks(tip) : null;
        element.SetValue(SaidTipProperty, said);
        if (said != null)
            AutomationProperties.SetHelpText(element, said);
        else
            element.ClearValue(AutomationProperties.HelpTextProperty);
    }

    private static bool Owns(DependencyObject node)
    {
        var window = Window.GetWindow(node);
        if (window != null)
            lock (TipWindows)
                return TipWindows.Contains(window);
        // Inside a popup: the popup's target says which window it belongs to.
        for (DependencyObject at = node; at != null; at = LogicalTreeHelper.GetParent(at) ?? (at is Visual ? VisualTreeHelper.GetParent(at) : null))
            if (at is Popup popup)
                return popup.PlacementTarget != null && Owns(popup.PlacementTarget);
        return false;
    }

    /// <summary>A tooltip of a fixed width that wraps its text; the placeholders and the code in it stand apart
    /// (<see cref="AddHelpText"/>).</summary>
    public static ToolTip Tip(string text)
    {
        return new ToolTip
        {
            Content = WithHelpText(new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = ToolTipWidth, FontSize = 12, Foreground = Theme.LabelFg }, text),
            MaxWidth = ToolTipWidth + 20,
            Background = new SolidColorBrush(Theme.PopupBg),
            BorderBrush = new SolidColorBrush(Theme.LineStrong),
            Padding = new Thickness(9, 6, 9, 7)
        };
    }

    // ---- Placeholders in help texts ----------------------------------------------------------------
    // "The currency's name in chat ({pointsName})." read as one tangle of brackets. A placeholder a help text
    // names is shown in the code font and the accent colour instead, with no syntax for the project to learn:
    // {name}, {/name} (the end of a part a message can wrap) and %name% (the percent style). {{ and }} are no
    // placeholders. Only the look changes: the text stays as written, and a screen reader hears it as before.
    // A block made of runs has an empty Text, so a text without a placeholder is set as its Text, as it was.

    /// <summary>The Tag of a placeholder's run in a help text.</summary>
    public const string PlaceholderTag = "uiframework.placeholder";

    private static readonly System.Text.RegularExpressions.Regex PlaceholderInText = new(
        CodePattern + @"|(?<!\{)\{/?[A-Za-z0-9_]+\}(?!\})|%[A-Za-z][A-Za-z0-9_]*%", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Adds a help text to a block's inlines, each placeholder in it as a run of its own in the code font
    /// and the accent colour, and what stands in backticks as code.</summary>
    public static void AddHelpText(System.Windows.Documents.InlineCollection inlines, string text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        int at = 0;
        foreach (System.Text.RegularExpressions.Match m in PlaceholderInText.Matches(text))
        {
            if (m.Index > at)
                inlines.Add(new Run(text.Substring(at, m.Index - at)));
            inlines.Add(m.Groups["code"].Success ? CodeRun(m.Groups["code"].Value)
                : new Run(m.Value) { FontFamily = new FontFamily("Consolas"), Foreground = new SolidColorBrush(Theme.AccentText), Tag = PlaceholderTag });
            at = m.Index + m.Length;
        }
        if (at < text.Length)
            inlines.Add(new Run(text.Substring(at)));
    }

    /// <summary>A note whose placeholders stand apart, as in a tooltip: a help text shown on the page.</summary>
    public static TextBlock HelpNote(string text) => WithHelpText(Note(""), text);

    private static TextBlock WithHelpText(TextBlock block, string text)
    {
        if (PlaceholderInText.IsMatch(text ?? ""))
        {
            AddHelpText(block.Inlines, text);
            NameCoded(block);
        }
        else
            block.Text = text;
        return block;
    }

    // ---- Code in texts -----------------------------------------------------------------------------
    // A command in a sentence ("with /streamerfriends link") read as words of it and broke after its slash. A project
    // writes it in backticks, as in Markdown: it shows without them, in the code font on a grey ground. A backtick
    // without a second one on its line stays as written.

    /// <summary>The Tag of a run that shows code.</summary>
    public const string CodeTag = "uiframework.code";

    // One after a letter opens none: "List`1" is the name of a type in an error text.
    private const string CodePattern = @"(?<![\w`])`(?=[^`\r\n]*[^`\s])(?<code>[^`\r\n]+)`";
    private static readonly System.Text.RegularExpressions.Regex CodeInText = new(CodePattern, System.Text.RegularExpressions.RegexOptions.Compiled);

    // Code up to this length stays on one line; anything longer may break at its spaces, or it would be cut in the
    // middle of a word in a narrow column.
    private const int CodeInOnePiece = 24;
    // The room at both ends of the code is a space a line may break at, held to the code by a joiner. With no-break spaces
    // the word before the code and the code were one piece to WPF, which cut it wherever the line ended.
    private const char NoBreakSpace = '\u00A0', WordJoiner = '\u2060', Room = '\u2005';

    private static Run CodeRun(string code)
    {
        code = code.Trim();
        // A line may end after a slash or a bracket: the joiner holds them to what follows.
        string shown = System.Text.RegularExpressions.Regex.Replace(code, @"(?<=[^\w\s\uD800-\uDFFF])(?=\S)", WordJoiner.ToString());
        if (code.Length <= CodeInOnePiece)
            shown = shown.Replace(' ', NoBreakSpace);
        // Half transparent, so that it suits a page, a coloured box and a tooltip alike.
        Color ground = Theme.SubColor;
        return new Run($"{Room}{WordJoiner}{shown}{WordJoiner}{Room}")
        {
            FontFamily = new FontFamily("Consolas"),
            Foreground = Theme.LabelFg,
            Background = new SolidColorBrush(Color.FromArgb(56, ground.R, ground.G, ground.B)),
            Tag = CodeTag
        };
    }

    /// <summary>A text as it reads, the backticks around its code left out: for the search and a screen reader.</summary>
    internal static string WithoutBackticks(string text) => CodeInText.Replace(text ?? "", m => m.Groups["code"].Value.Trim());

    /// <summary>Adds a text whose code stands apart, and nothing else in it; <paramref name="plain"/> makes the run for
    /// the rest.</summary>
    private static void AddCoded(InlineCollection inlines, string text, Func<string, Run> plain)
    {
        int at = 0;
        foreach (System.Text.RegularExpressions.Match m in CodeInText.Matches(text))
        {
            if (m.Index > at)
                inlines.Add(plain(text.Substring(at, m.Index - at)));
            inlines.Add(CodeRun(m.Groups["code"].Value));
            at = m.Index + m.Length;
        }
        if (at < text.Length)
            inlines.Add(plain(text.Substring(at)));
    }

    /// <summary>Gives a block a text whose code stands apart; the rest is plain.</summary>
    internal static TextBlock Coded(TextBlock block, string text)
    {
        if (CodeInText.IsMatch(text ?? ""))
        {
            block.Inlines.Clear();
            AddCoded(block.Inlines, text, plain => new Run(plain));
            NameCoded(block);
        }
        else
        {
            block.Text = text;
            block.ClearValue(AutomationProperties.NameProperty);
        }
        return block;
    }

    /// <summary>Names a block with code in it as it reads, without the characters that hold the code together; takes the
    /// name back from one that shows another text now, without any.</summary>
    internal static void NameCoded(TextBlock block)
    {
        bool coded = false;
        string Said(InlineCollection inlines) => string.Concat(inlines.Select(inline =>
        {
            if (inline is Run { Tag: CodeTag } code)
            {
                coded = true;
                return code.Text.Replace(WordJoiner.ToString(), "").Replace(NoBreakSpace, ' ').Trim();
            }
            return inline is Run run ? run.Text : inline is System.Windows.Documents.Span span ? Said(span.Inlines) : inline is System.Windows.Documents.LineBreak ? "\n" : "";
        }));
        string said = Said(block.Inlines);
        if (coded)
            AutomationProperties.SetName(block, said);
        else
            block.ClearValue(AutomationProperties.NameProperty);
    }

    /// <summary>A dropdown's look in the theme's colours: a flat box with a chevron, its entries in a popup under
    /// it.</summary>
    public static ControlTemplate ComboTemplate()
    {
        var face = new FrameworkElementFactory(typeof(Border), "Face");
        face.SetValue(Border.BackgroundProperty, new SolidColorBrush(Theme.InputBg));
        face.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Theme.InputBorder));
        face.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        face.SetValue(Border.CornerRadiusProperty, new CornerRadius(ControlRadius));
        var chevron = new FrameworkElementFactory(typeof(TextBlock));
        chevron.SetValue(TextBlock.TextProperty, Icons.ChevronDown);
        chevron.SetValue(TextBlock.FontFamilyProperty, Icons.Font);
        chevron.SetValue(TextBlock.FontSizeProperty, 9.0);
        chevron.SetValue(TextBlock.ForegroundProperty, Theme.SubFg);
        chevron.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        chevron.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        chevron.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 9, 0));
        face.AppendChild(chevron);
        var toggleTemplate = new ControlTemplate(typeof(ToggleButton)) { VisualTree = face };
        var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        over.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Theme.Accent), "Face"));
        toggleTemplate.Triggers.Add(over);

        var toggle = new FrameworkElementFactory(typeof(ToggleButton));
        toggle.SetValue(Control.TemplateProperty, toggleTemplate);
        toggle.SetValue(UIElement.FocusableProperty, false);
        toggle.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        toggle.SetBinding(ToggleButton.IsCheckedProperty, new Binding("IsDropDownOpen") { RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });

        var shown = new FrameworkElementFactory(typeof(ContentPresenter));
        shown.SetBinding(ContentPresenter.ContentProperty, new Binding("SelectionBoxItem") { RelativeSource = RelativeSource.TemplatedParent });
        shown.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 26, 0));
        shown.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        shown.SetValue(UIElement.IsHitTestVisibleProperty, false);
        shown.SetValue(TextElement.ForegroundProperty, new SolidColorBrush(Theme.InputFg));

        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        var scroll = new FrameworkElementFactory(typeof(ScrollViewer));
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.AppendChild(items);
        var drop = new FrameworkElementFactory(typeof(Border));
        drop.SetValue(Border.BackgroundProperty, new SolidColorBrush(Theme.PopupBg));
        drop.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Theme.LineStrong));
        drop.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        drop.SetValue(Border.CornerRadiusProperty, new CornerRadius(ControlRadius));
        drop.SetValue(Border.PaddingProperty, new Thickness(0, 3, 0, 3));
        drop.SetBinding(FrameworkElement.MinWidthProperty, new Binding("ActualWidth") { RelativeSource = RelativeSource.TemplatedParent });
        drop.SetBinding(FrameworkElement.MaxHeightProperty, new Binding("MaxDropDownHeight") { RelativeSource = RelativeSource.TemplatedParent });
        drop.AppendChild(scroll);
        var popup = new FrameworkElementFactory(typeof(Popup), "PART_Popup");
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetValue(Popup.PopupAnimationProperty, PopupAnimation.None);
        popup.SetValue(UIElement.FocusableProperty, false);
        popup.SetBinding(Popup.IsOpenProperty, new Binding("IsDropDownOpen") { RelativeSource = RelativeSource.TemplatedParent });
        popup.AppendChild(drop);

        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(toggle);
        root.AppendChild(shown);
        root.AppendChild(popup);
        return new ControlTemplate(typeof(ComboBox)) { VisualTree = root };
    }

    /// <summary>The padding of a dropdown's entries.</summary>
    public static Style ComboItemStyle()
    {
        var style = new Style(typeof(ComboBoxItem));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 4, 8, 4)));
        return style;
    }

    /// <summary>The picked row of a grid in the theme's accent instead of the system's white-on-blue, which the
    /// dark theme turned into white on white.</summary>
    public static void StyleSelection(DataGrid grid)
    {
        var soft = new SolidColorBrush(Theme.AccentSoft);
        grid.Resources[SystemColors.HighlightBrushKey] = soft;
        grid.Resources[SystemColors.InactiveSelectionHighlightBrushKey] = soft;
        grid.Resources[SystemColors.HighlightTextBrushKey] = Theme.LabelFg;
        grid.Resources[SystemColors.InactiveSelectionHighlightTextBrushKey] = Theme.LabelFg;
        var cell = new Style(typeof(DataGridCell));
        cell.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        cell.Setters.Add(new Setter(Control.FocusVisualStyleProperty, null));
        grid.CellStyle = cell;
    }

    /// <summary>A grid's column headers in the theme's colours: small grey text over a line. A title too long for its
    /// column ends in an ellipsis and has the whole of it in its tooltip.</summary>
    public static Style HeaderStyle()
    {
        var headerStyle = new Style(typeof(DataGridColumnHeader));
        headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Theme.ContentBg)));
        headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, Theme.SubFg));
        headerStyle.Setters.Add(new Setter(Control.FontSizeProperty, 11.0));
        headerStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(6, 5, 6, 5)));
        headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(Theme.Line)));
        headerStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)));
        headerStyle.Setters.Add(new Setter(ContentControl.ContentTemplateSelectorProperty, new HeaderTitle()));
        return headerStyle;
    }

    /// <summary>Draws a column's title that is text. A header a host made of something else stays what it is.</summary>
    private sealed class HeaderTitle : DataTemplateSelector
    {
        private readonly DataTemplate _title;

        public HeaderTitle()
        {
            var title = new FrameworkElementFactory(typeof(TextBlock));
            title.SetBinding(TextBlock.TextProperty, new Binding());
            title.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            title.AddHandler(FrameworkElement.SizeChangedEvent, new SizeChangedEventHandler(TellCut));
            _title = new DataTemplate { VisualTree = title };
        }

        public override DataTemplate SelectTemplate(object item, DependencyObject container) =>
            item is string ? _title : base.SelectTemplate(item, container);

        // Only a title that is cut gets the tooltip: over any other, the table's own help still shows.
        private static void TellCut(object sender, SizeChangedEventArgs e)
        {
            var title = (TextBlock)sender;
            var whole = new TextBlock { Text = title.Text, FontFamily = title.FontFamily, FontSize = title.FontSize, FontWeight = title.FontWeight, FontStyle = title.FontStyle, FontStretch = title.FontStretch };
            whole.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            title.ToolTip = whole.DesiredSize.Width > title.ActualWidth + 0.5 ? title.Text : null;
        }
    }
}
