using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>Where a field is drawn in its section (<see cref="SchemaPage.Spots"/>).</summary>
internal sealed class FieldSpot
{
    /// <summary>The kind of its line, as <see cref="SchemaPage.LineOf"/> has it.</summary>
    public string Kind;
    /// <summary>The line of the section and the cell there, both counted from 0, and how many cells the line has.</summary>
    public int Line, Cell, Cells;
}

/// <summary>A section of a page as it is drawn: its heading and the fields under it.</summary>
public sealed class SectionRun
{
    /// <summary>The name the extension declared, which the layout file knows the section by; null for the fields
    /// before the first heading.</summary>
    public string Id;
    /// <summary>The heading as the window shows it, or null.</summary>
    public string Title;
    /// <summary>The line of sections the layout names for it, or null.</summary>
    public string Row;
    /// <summary>On a line of sections side by side: it stands under the section before it, in that one's column.
    /// Never for the first section of a line, nor on a line of one column.</summary>
    public bool Under;
    /// <summary>It keeps half the width with nothing beside it.</summary>
    public bool Half;
    /// <summary>On a page with tabs: the tab its fields are on; null on a page without.</summary>
    public string Tab;
    /// <summary>Whether its fields stay in it in the customise mode (<see cref="Setting.SectionKeepsFields"/>).</summary>
    public bool KeepsFields;
    /// <summary>Where the section is pinned (<see cref="PinnedSection.Places"/>); null where it is not.</summary>
    public string Pin;
    /// <summary>The line of its page a section pinned where it is stays on, counted from 0; null while nothing moved.</summary>
    public int? At;
    /// <summary>How its heading is written (<see cref="LabelStyle"/>).</summary>
    public string Style;
    /// <summary>Whether it takes whole sections (<see cref="In"/>) besides fields and needs none: one the user added in the
    /// customise mode, or one the project puts others into.</summary>
    public bool Added;
    /// <summary>Whether the project puts others into it (<c>inside</c>): it can be reset, not deleted.</summary>
    public bool Given;
    /// <summary>Whether one the user added has a frame around it in the normal window.</summary>
    public bool Framed;
    /// <summary>The section it stands in, by that one's <see cref="Id"/>; null for one on the page itself. The sections
    /// in another one have lines of their own there, as those of a tab have.</summary>
    public string In;
    /// <summary>How many of its width fit across the page: its line's columns, times those of the sections it stands
    /// in.</summary>
    public int Parts = 1;
    /// <summary>Whether it is pinned and stays where it is. The sections beside it are free to go.</summary>
    public bool Held => Pin != null;
    /// <summary>Whether two sections stand on lines of the same kind: on one tab, and in the same section or in none.</summary>
    internal bool SharesSpace(SectionRun other) => Tab == other.Tab && In == other.In;
    /// <summary>Which line of sections it is on, counted from 0, and how many columns that line has: one for each
    /// section there, but those under another; as many as it had when a section on it was pinned, empty ones
    /// included, and two where one of half the width stands by itself.</summary>
    public int Line, Columns = 1;
    /// <summary>The column it stands in, counted from 0, and for a pinned section how many sections may stand above it
    /// there.</summary>
    public int Column, Depth;
    /// <summary>The sections of its line, itself included.</summary>
    public List<SectionRun> Shared;
    /// <summary>The fields under the heading, in the page's order.</summary>
    public readonly List<Setting> Fields = [];
}

/// <summary>
/// Renders a page from its settings: section headings where the section changes, numbers three to a row,
/// switches two to a row, settings naming the same <c>row</c> side by side, everything else on its own line.
/// Sections the user's layout puts on one line stand side by side, each in a column of its own.
/// Each kind maps to one of the <see cref="Fields"/>.
/// </summary>
public static class SchemaPage
{
    // A time of day is as short as a number and lines up with them.
    private static readonly HashSet<string> NumberKinds = ["int", "long", "double", "percent", "duration", "time"];

    /// <summary>A page without tabs: its settings in a scroll viewer, in the customise mode each in a draggable
    /// frame. A field dropped on it moves to <paramref name="pageId"/>, or to the first setting's page.</summary>
    public static UIElement Build(PageContext ctx, List<Setting> settings, string pageId = null)
    {
        StackPanel page = Ui.PageStack();
        ScrollViewer scroll = Ui.Scroll(page);
        if (ctx.Customizing)
        {
            FillCustomizing(ctx, page, settings);
            Customize.AcceptDrops(ctx, scroll, page, pageId ?? (settings.Count > 0 ? settings[0].Page : null));
        }
        else
            Fill(ctx, page, settings);
        return scroll;
    }

    /// <summary>A page with tabs, or with a preview button and no tabs: a panel for each tab, built as a page
    /// without tabs is, under a strip with the tabs and the button (<see cref="PageTabs"/>). Each field is on the
    /// tab <see cref="Setting.TabId"/> names; one naming none the page shows is on its first.</summary>
    public static UIElement Build(PageContext ctx, List<Setting> settings, string pageId, List<PageTab> tabs, SpecPreview preview)
    {
        tabs = tabs ?? [];
        if (tabs.Count == 0 && preview == null)
            return Build(ctx, settings, pageId);
        var groups = new List<List<Setting>>();
        if (tabs.Count == 0)
            groups.Add(settings);
        else
        {
            var ids = new HashSet<string>(tabs.Select(t => t.Id), StringComparer.Ordinal);
            for (int i = 0; i < tabs.Count; i++)
            {
                string id = tabs[i].Id;
                bool first = i == 0;
                groups.Add(settings.Where(s => s.TabId == id || (first && (s.TabId == null || !ids.Contains(s.TabId)))).ToList());
            }
        }
        var panels = new List<ScrollViewer>();
        foreach (List<Setting> group in groups)
        {
            string tab = tabs.Count == 0 ? null : tabs[panels.Count].Id;
            StackPanel page = Ui.PageStack();
            ScrollViewer scroll = Ui.Scroll(page);
            if (ctx.Customizing)
            {
                FillCustomizing(ctx, page, group, pageId);
                Customize.AcceptDrops(ctx, scroll, page, pageId, null, tab);
            }
            else
                Fill(ctx, page, group);
            panels.Add(scroll);
        }
        return new PageTabs(ctx, pageId, tabs, preview, panels);
    }

    /// <summary>The customise mode: every field in a draggable frame with its menu; those the normal window does not
    /// show, hidden by the user, the extension or a condition, dimmed.</summary>
    private static void FillCustomizing(PageContext ctx, StackPanel page, List<Setting> settings, string ofPage = null)
    {
        // The page as the window shows it, rows and all, every field in a draggable frame; hidden ones dimmed.
        string pageId = settings.Count > 0 ? settings[0].Page : ofPage ?? "";
        Fill(ctx, page, settings, (s, element) => Customize.Wrap(ctx, s, element, pageId), pageId);
        if (settings.Count == 0)
            page.Children.Add(Ui.Note(Text.T("cust.emptyPage")));
    }

    /// <summary>Draws fields into a panel of a standard page, in the customise mode each in its frame. Those of the About
    /// page stay as they are: no frame, no handle, no menu.</summary>
    internal static void FillInto(PageContext ctx, StackPanel into, List<Setting> settings)
    {
        bool stays = settings.Count > 0 && settings[0].Page == Resolve.AboutId;
        // Values are not edited in the mode.
        into.IsEnabled = !(ctx.Customizing && stays);
        if (ctx.Customizing && !stays)
            FillCustomizing(ctx, into, settings);
        else
            Fill(ctx, into, settings);
    }

    /// <summary>Fields the spec put on a standard page, above that page's own content. A page with nothing of its
    /// own (no messages, no help) shows the fields alone instead of going with them.</summary>
    public static UIElement Prepend(PageContext ctx, List<Setting> settings, UIElement inner)
    {
        if (settings.Count == 0)
            return inner;
        if (inner == null)
            return Build(ctx, settings);
        string pageId = settings[0].Page;
        // Help and About scroll as a whole, the fields with them.
        if ((pageId == "help" || pageId == "about") && inner is ScrollViewer all && StackOf(all) is StackPanel page)
        {
            var part = new FieldStack();
            FillInto(ctx, part, settings);
            page.Children.Insert(0, part);
            if (ctx.Customizing && pageId != Resolve.AboutId)
                Customize.AcceptDrops(ctx, all, part, pageId, part);
            return inner;
        }
        StackPanel top = Ui.PageStack();
        top.Margin = new Thickness(16, 2, 16, 0);
        FillInto(ctx, top, settings);
        ScrollViewer above = Ui.Scroll(top);
        if (ctx.Customizing)
            Customize.AcceptDrops(ctx, above, top, pageId);
        var dock = new DockPanel();
        // The log or the messages keep half of the page, however many fields are above them.
        dock.SizeChanged += (s, e) => above.MaxHeight = Math.Max(120, e.NewSize.Height / 2);
        DockPanel.SetDock(above, Dock.Top);
        dock.Children.Add(above);
        dock.Children.Add(inner);
        return dock;
    }

    // The stack a page's content is in: About has it in a grid with the watermark.
    private static StackPanel StackOf(ScrollViewer scroll) =>
        scroll.Content as StackPanel ?? (scroll.Content as Grid)?.Children.OfType<StackPanel>().FirstOrDefault();

    private static void ShowAnswerBox(StackPanel panel)
    {
        if (panel.Parent is Border box && Equals(box.Tag, AnswerBox))
            box.Visibility = panel.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Marks the box an action's answer goes into, so a row can put it under itself.</summary>
    private const string AnswerBox = "action-answer";

    /// <summary>The sections of a page as it draws them, from its fields in their order: a new one wherever a field
    /// names another section than the one in hand, the fields before the first heading as one without a title.
    /// Sections whose rows (<see cref="Setting.SectionRow"/>) are the same, one after the other, share a line. On a
    /// page with tabs each tab's fields make sections of their own, tab after tab, as each tab draws them. The sections
    /// that stand in another one come after those of the page; <see cref="Reading"/> has them in the order they are
    /// read in.</summary>
    public static List<SectionRun> Runs(IEnumerable<Setting> ordered)
    {
        var runs = new List<SectionRun>();
        foreach (IGrouping<string, Setting> space in ordered.GroupBy(s => s.TabId).SelectMany(tab => tab.GroupBy(s => s.SectionIn).OrderBy(g => g.Key == null ? 0 : 1)))
        {
            string section = null, known = null;
            SectionRun run = null;
            foreach (Setting setting in space)
            {
                // Two may show the same heading, the user's own beside another or two the user gave one name, and are two
                // sections all the same.
                if (run == null || (setting.Section != null && (setting.Section != section || setting.SectionKey != known || ((setting.SectionAdded || run.Added) && setting.SectionId != run.Id)))
                    || (setting.Headless && run.Id != null))
                {
                    bool headed = setting.Section != null;
                    (section, known) = headed || setting.Headless ? (setting.Section, setting.SectionKey) : (section, known);
                    run = new SectionRun
                    {
                        Id = headed ? setting.SectionId ?? setting.Section : null,
                        Title = setting.Section,
                        Row = headed ? setting.SectionRow : null,
                        Under = headed && setting.SectionUnder,
                        Tab = setting.TabId,
                        Added = headed && setting.SectionAdded,
                        Given = headed && setting.SectionGiven,
                        Framed = headed && setting.SectionFramed,
                        In = setting.SectionIn,
                        KeepsFields = headed && setting.SectionKeepsFields,
                        Pin = headed ? setting.SectionPin : null,
                        At = headed ? setting.SectionAt : null,
                        Columns = headed && setting.SectionPin != null ? setting.SectionColumns ?? 1 : 1,
                        Half = headed && setting.SectionHalf,
                        Column = headed && (setting.SectionPin != null || setting.SectionHalf) ? setting.SectionColumn ?? 0 : 0,
                        Depth = headed && setting.SectionPin != null ? setting.SectionDepth ?? 0 : 0,
                        Style = headed ? setting.SectionStyle : null
                    };
                    runs.Add(run);
                }
                run.Fields.Add(setting);
            }
        }
        // A section under another one is on that one's line; the first of a line is under none.
        var lines = new List<List<SectionRun>>();
        for (int i = 0; i < runs.Count; i++)
        {
            if (i == 0 || string.IsNullOrEmpty(runs[i].Row) || runs[i].Row != runs[i - 1].Row || !runs[i].SharesSpace(runs[i - 1]))
            {
                runs[i].Under = false;
                lines.Add([]);
            }
            lines[lines.Count - 1].Add(runs[i]);
        }
        // A line of one column is sections one under the other: each is a line of its own.
        int line = -1;
        foreach (List<SectionRun> shared in lines)
        {
            if (shared.Count(r => !r.Under) < 2 && !shared.Any(r => r.Half || (r.Held && r.Columns > 1)))
            {
                foreach (SectionRun run in shared)
                {
                    run.Under = false;
                    run.Line = ++line;
                    run.Shared = [run];
                }
                continue;
            }
            line++;
            // A pinned section keeps its column, with an empty one beside it where another section has left.
            // One of half the width has its side by itself only.
            List<List<SectionRun>> stacks = ColumnsOf(shared);
            int next = stacks.Count == 1 && !shared.Any(r => r.Held) && shared.First(r => r.Half).Column > 0 ? 1 : 0;
            foreach (List<SectionRun> column in stacks)
            {
                int at = Math.Max(next, column.Where(r => r.Held).Select(r => r.Column).DefaultIfEmpty(0).Max());
                for (int i = 0; i < column.Count; i++)
                {
                    column[i].Column = at;
                    column[i].Depth = Math.Max(column[i].Depth, i);
                }
                next = at + 1;
            }
            int columns = Math.Max(next, shared.Where(r => r.Held).Select(r => r.Columns).DefaultIfEmpty(1).Max());
            if (columns < 2)
                columns = 2;
            foreach (SectionRun run in shared)
            {
                run.Line = line;
                run.Columns = columns;
                run.Shared = shared;
            }
        }
        foreach (SectionRun run in runs)
        {
            run.Parts = run.Columns;
            for (SectionRun holder = HolderOf(runs, run); holder != null; holder = HolderOf(runs, holder))
                run.Parts *= holder.Columns;
        }
        return runs;
    }

    /// <summary>The section another one stands in, or null for one on the page itself.</summary>
    internal static SectionRun HolderOf(IEnumerable<SectionRun> runs, SectionRun run) =>
        run.In == null ? null : runs.FirstOrDefault(r => r.Added && r.Id == run.In && r.Tab == run.Tab);

    /// <summary>A section with all that stand in it, in the order they are read in.</summary>
    internal static IEnumerable<SectionRun> Whole(List<SectionRun> runs, SectionRun run) =>
        new[] { run }.Concat(!run.Added ? [] : runs.Where(r => r.In == run.Id && r.Tab == run.Tab).SelectMany(r => Whole(runs, r)));

    /// <summary>The sections in the order they are read in: each with those that stand in it right behind it.</summary>
    internal static IEnumerable<SectionRun> Reading(List<SectionRun> runs) => runs.Where(r => r.In == null).SelectMany(r => Whole(runs, r));

    /// <summary>The columns of a line of sections, those one under the other together.</summary>
    private static List<List<SectionRun>> ColumnsOf(List<SectionRun> line)
    {
        var columns = new List<List<SectionRun>>();
        foreach (SectionRun run in line)
        {
            if (columns.Count == 0 || !run.Under)
                columns.Add([]);
            columns[columns.Count - 1].Add(run);
        }
        return columns;
    }

    /// <summary>Whether the pinned sections of a line, as it would be after a move, keep their column, their width and
    /// their place in the column.</summary>
    internal static bool Holds(List<SectionRun> line)
    {
        if (!line.Any(r => r.Held))
            return true;
        int next = 0;
        foreach (List<SectionRun> column in ColumnsOf(line))
        {
            foreach (SectionRun run in column.Where(r => r.Held))
            {
                if (next > run.Column || column.IndexOf(run) > run.Depth)
                    return false;
                next = run.Column;
            }
            next++;
        }
        return next <= line.Where(r => r.Held).Max(r => r.Columns);
    }

    /// <summary>Where a line of sections is pinned: at an end of the page before the line one of them is on.</summary>
    internal static string PinOf(List<SectionRun> line) => PinnedSection.Places.FirstOrDefault(pin => line.Any(r => r.Pin == pin));

    /// <summary>The lines of one tab's sections with the pinned ones in their places: those pinned to the top first,
    /// those pinned to the bottom last, each in the order they came in, and one pinned where it is on the line it was
    /// pinned on, with the others around it.</summary>
    internal static List<List<SectionRun>> Arrange(List<List<SectionRun>> lines)
    {
        if (lines.All(l => PinOf(l) == null))
            return lines;
        var tops = lines.Where(l => PinOf(l) == PinnedSection.Top).ToList();
        var bottoms = lines.Where(l => PinOf(l) == PinnedSection.Bottom).ToList();
        var middle = lines.Where(l => PinOf(l) != PinnedSection.Top && PinOf(l) != PinnedSection.Bottom).ToList();
        var here = middle.Where(l => PinOf(l) != null)
            .Select(l => (Line: l, At: l.First(r => r.Pin != null).At ?? tops.Count + middle.IndexOf(l))).OrderBy(l => l.At).ToList();
        var arranged = tops.Concat(middle.Where(l => PinOf(l) == null)).ToList();
        foreach ((List<SectionRun> line, int at) in here)
            arranged.Insert(Math.Max(tops.Count, Math.Min(at, arranged.Count)), line);
        arranged.AddRange(bottoms);
        return arranged;
    }

    /// <summary>How many numbers share a line: three, two in a section that stands beside another, one beside two.</summary>
    public static int NumbersPerLine(int columns) => columns <= 1 ? 3 : columns == 2 ? 2 : 1;

    /// <summary>How many switches share a line: two, one in a section that stands beside another.</summary>
    public static int SwitchesPerLine(int columns) => columns <= 1 ? 2 : 1;

    /// <summary>Whether a row is one fields share: named by the extension or the user, not the "~key" a field on a
    /// line of its own carries (the layout's <c>""</c>).</summary>
    public static bool SharesRow(string row) => !string.IsNullOrEmpty(row) && !row.StartsWith("~", StringComparison.Ordinal);

    /// <summary>The kind of line a field sits on and how many fields of that kind one line takes, in a section on a
    /// line of <paramref name="columns"/> columns: half the width (<see cref="Setting.Half"/>), two to a line, or
    /// alone on a line of its own (<c>""</c> in the layout's row); a row, all that name it, one after the other,
    /// whatever their kind; numbers three, switches two, fewer beside other sections; anything else alone. One the user
    /// gave a place on its line shares it only with those of its row that have as many places. The field
    /// by itself: <see cref="LinesOf"/> also gives a number with no other number beside it half the width.</summary>
    public static (string Kind, int Most) LineOf(Setting setting, int columns)
    {
        if (setting.Cells is int cells)
            return ($"{CellsKind}{cells} {(SharesRow(setting.Row) ? setting.Row : $"~{setting.Key}")}", cells);
        if (SharesRow(setting.Row))
            return ($"row {setting.Row}", int.MaxValue);
        if (setting.Half)
            return (HalfKind(setting), 2);
        if (!string.IsNullOrEmpty(setting.Row))
            return ($"row {setting.Row}", int.MaxValue);
        string kind = IsNumber(setting) ? "number" : setting.Kind == "bool" ? "bool" : "single";
        return (kind, kind == "number" ? NumbersPerLine(columns) : kind == "bool" ? SwitchesPerLine(columns) : 1);
    }

    /// <summary>The line of each field of one section, in the order given, as <see cref="LineOf"/> has it; and a
    /// number with no other number before or after it, which would sit in a line of empty cells, is a field of half
    /// the width, unless the user gave it the whole line (<see cref="Setting.FullWidth"/>). Not where a number has a
    /// line of its own anyway (a section beside two others).</summary>
    public static List<(string Kind, int Most)> LinesOf(IList<Setting> fields, int columns)
    {
        var lines = fields.Select(f => LineOf(f, columns)).ToList();
        var result = new List<(string Kind, int Most)>(lines);
        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i].Half || fields[i].Cells != null || !StandsAlone(fields, lines, i, columns))
                continue;
            if (!fields[i].FullWidth)
                result[i] = (HalfKind(fields[i]), 2);
            else if (lines[i].Kind == "number")
                result[i] = ("single", 1);
        }
        return result;
    }

    /// <summary>Whether a field of one section is a number that no other number stands beside, where numbers share a
    /// line: of half the width by itself.</summary>
    internal static bool StandsAlone(IList<Setting> fields, int index, int columns) =>
        StandsAlone(fields, fields.Select(f => LineOf(f, columns)).ToList(), index, columns);

    private static bool StandsAlone(IList<Setting> fields, List<(string Kind, int Most)> lines, int index, int columns)
    {
        Setting field = fields[index];
        if (!IsNumber(field) || SharesRow(field.Row) || NumbersPerLine(columns) <= 1)
            return false;
        // On a line of its own ("" in the layout) nothing stands beside it, whatever comes before or after it.
        return !string.IsNullOrEmpty(field.Row)
            || ((index == 0 || lines[index - 1].Kind != "number") && (index == fields.Count - 1 || lines[index + 1].Kind != "number"));
    }

    private static bool IsNumber(Setting setting) => NumberKinds.Contains(setting.Kind ?? "");

    // Two of half the width one after the other share a line; one on a line of its own ("~key") has it alone.
    private static string HalfKind(Setting setting) => string.IsNullOrEmpty(setting.Row) ? "half" : $"half {setting.Row}";

    /// <summary>Whether a kind of <see cref="LineOf"/> is half the width.</summary>
    public static bool IsHalf(string kind) => kind == "half" || (kind?.StartsWith("half ", StringComparison.Ordinal) ?? false);

    /// <summary>The most places a line has.</summary>
    internal const int MostCells = 12;

    private const string CellsKind = "cells ";

    /// <summary>Whether a kind of <see cref="LineOf"/> is a line whose fields have the places the user gave them.</summary>
    internal static bool HasCells(string kind) => kind?.StartsWith(CellsKind, StringComparison.Ordinal) ?? false;

    /// <summary>Whether the user gave a field its line: a row of their own, half the width or a place on it.</summary>
    private static bool IsPlaced(Setting field) => field.Cells != null || field.Half || field.Row != field.DeclaredRow;

    /// <summary>Where the fields of one section are drawn, in the order given: the line, counted from 0, the cell there and
    /// how many cells the line has, empty ones included.</summary>
    internal static List<FieldSpot> Spots(IList<Setting> fields, int columns)
    {
        List<(string Kind, int Most)> kinds = LinesOf(fields, columns);
        var spots = new List<FieldSpot>();
        for (int from = 0, line = 0, end; from < fields.Count; from = end, line++)
        {
            (string kind, int most) = kinds[from];
            end = from + 1;
            while (kind != "single" && end < fields.Count && kinds[end].Kind == kind && end - from < most)
                end++;
            bool placed = HasCells(kind);
            int cells = placed || kind == "number" || IsHalf(kind) ? most : end - from;
            // Two in one cell, as written by hand: the later one goes to the first that is free.
            var taken = new HashSet<int>();
            for (int i = from; i < end; i++)
            {
                int cell = placed ? fields[i].Cell : i - from;
                if (!taken.Add(cell))
                    taken.Add(cell = Enumerable.Range(0, cells).First(c => !taken.Contains(c)));
                spots.Add(new FieldSpot { Kind = kind, Line = line, Cell = cell, Cells = cells });
            }
        }
        return spots;
    }

    /// <summary>Draws the sections of a page with their fields; <paramref name="holder"/>: those that stand in that one,
    /// into its own panel. Returns what it drew for the fields.</summary>
    private static List<FrameworkElement> Fill(PageContext ctx, StackPanel page, List<Setting> settings,
        Func<Setting, FrameworkElement, FrameworkElement> wrap = null, string pageId = null, SectionRun holder = null)
    {
        var all = new List<FrameworkElement>();
        // Where the fields of the section in hand go: the page, or the section's own panel when it stands beside
        // others, and in the customise mode, where that panel is what a dragged section is dropped on.
        Panel into = page;
        FrameworkElement heading = null;
        var sectionFields = new List<FrameworkElement>();

        void Add(FrameworkElement line)
        {
            FieldStack.MarkField(line);
            into.Children.Add(line);
        }
        // What goes with the row above it.
        void AddUnder(FrameworkElement line)
        {
            FieldStack.MarkUnder(line);
            into.Children.Add(line);
        }

        // Draws one line of fields, each in its cell.
        void DrawLine(List<(Setting Field, FrameworkElement Element, FieldSpot Spot)> fields)
        {
            string kind = fields[0].Spot.Kind;
            int count = fields[0].Spot.Cells;
            bool named = kind.StartsWith("row ", StringComparison.Ordinal);
            if (named || (HasCells(kind) && fields.Count > 1))
                fields.ForEach(f => InRow(f.Element));
            // The last number of a longer run keeps its share of the width, as the numbers above it have, and a
            // field of half the width its half.
            if (count == 1 && kind != "bool" && kind != "number")
                Add(fields[0].Element);
            else
            {
                var cells = new FrameworkElement[count];
                foreach ((Setting _, FrameworkElement element, FieldSpot spot) in fields)
                    cells[spot.Cell] = element;
                for (int i = 0; i < count; i++)
                {
                    if (cells[i] != null)
                        continue;
                    cells[i] = wrap != null ? Customize.EmptyCell(ctx, pageId, fields[0].Field.Key, i) : new TextBlock();
                    // A line with all its fields hidden takes no room.
                    if (wrap == null)
                        VisibilityWatch.ShowWhileAnyVisible(cells[i], fields.Select(f => f.Element));
                }
                // In a named row a button takes the room it needs, and an answer box goes under the whole row, as it does
                // where the fields have the places the user gave them.
                var answers = new List<FrameworkElement>();
                var lines = new List<FrameworkElement>();
                double[] weights = cells.Select(c => 1.0).ToArray();
                if (named || (HasCells(kind) && fields.Count > 1))
                    for (int i = 0; i < count; i++)
                    {
                        // A field with its help line under it is looked at through that wrapper.
                        FrameworkElement cell = Core(cells[i]);
                        if (AnsweringButton(cell) != null)
                        {
                            var stack = (StackPanel)cell;
                            UIElement box = stack.Children[1];
                            stack.Children.Remove(box);
                            // Under the row, the answer still follows its action: hidden while the action is. The
                            // action's conditions hide the cell, its help-line wrapper when it has one.
                            var holder = new Border { Child = box };
                            holder.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding("Visibility") { Source = cells[i] });
                            answers.Add(holder);
                        }
                        if (!named)
                            continue;
                        if (cell is Button || (cell is StackPanel only && only.Children.Count == 1 && only.Children[0] is Button))
                        {
                            weights[i] = 0;
                            // A button's column is only as wide as the button, so its help line goes under the row,
                            // where it can wrap; it hides with the button.
                            if (!ReferenceEquals(cell, cells[i]) && cells[i] is StackPanel wrapper && wrapper.Children.Count == 2 && wrapper.Children[1] is FrameworkElement line)
                            {
                                wrapper.Children.Remove(line);
                                var under = new Border { Child = line };
                                under.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding("Visibility") { Source = wrapper });
                                lines.Add(under);
                            }
                        }
                    }
                if (wrap != null || !(named || HasCells(kind)))
                    LevelSwitches(fields.Select(f => (f.Field, Core(ctx.Parts.Elements[f.Field.Key]))).ToList());
                // Fields the user put beside each other stay so for as long as they fit at all.
                Add(Ui.Row(weights, cells, c => Ui.ControlOf(Core(c)), fields.Any(f => IsPlaced(f.Field))));
                foreach (FrameworkElement line in lines)
                    AddUnder(line);
                foreach (FrameworkElement box in answers)
                    AddUnder(box);
            }
        }

        // A heading whose every field is hidden (showWhen) hides with them.
        void WatchSection()
        {
            if (heading == null || sectionFields.Count == 0)
                return;
            VisibilityWatch.ShowWhileAnyVisible(heading, sectionFields.ToList());
        }

        // The sections of the line in hand, when they stand side by side (a column holding those under one another),
        // and whether that line is the page's first.
        var beside = new List<FrameworkElement>();
        int sectionLine = -1;
        bool top = false;
        List<SectionRun> inLine = null;
        // The empty columns beside a section that keeps its width, up to a column.
        void Gaps(int until)
        {
            while (beside.Count < until)
                beside.Add(wrap != null ? Customize.EmptyColumn(ctx, inLine, beside.Count, pageId) : new Border());
        }
        void EndLine()
        {
            if (beside.Count == 0)
                return;
            Gaps(inLine[0].Columns);
            // An empty column starts where the sections beside it do.
            double from = beside.SelectMany(b => b is DockPanel column ? column.Children.OfType<FrameworkElement>().Take(1) : [b]).Max(b => b.Margin.Top);
            foreach (FrameworkElement empty in beside.Where(b => b is Border { Tag: null }))
                empty.Margin = new Thickness(0, from, 0, 0);
            page.Children.Add(Ui.Columns(beside.ToArray()));
            beside.Clear();
        }

        List<SectionRun> everywhere = Runs(settings.Where(s => wrap != null || !s.Hidden).OrderBy(s => s.Order));
        var runs = everywhere.Where(r => r.In == holder?.Id && (holder == null || r.Tab == holder.Tab)).ToList();
        var bottomLines = new HashSet<int>(runs.Where(r => PinOf(r.Shared) == PinnedSection.Bottom).Select(r => r.Line));
        foreach (SectionRun run in runs)
        {
            if (run.Line != sectionLine)
            {
                EndLine();
                sectionLine = run.Line;
                // In another section, the first below that one's heading.
                top = page.Children.Count == (holder == null ? 0 : 1);
                if (bottomLines.Contains(run.Line) && page is PagePanel stack && stack.BottomFrom < 0)
                    stack.BottomFrom = page.Children.Count;
            }
            bool framed = wrap != null && run.Title != null;
            bool holds = run.Added && everywhere.Any(r => r.In == run.Id && r.Tab == run.Tab);
            // A frame of its own in the normal window; in the customise mode every section has one.
            bool boxed = run.Framed && wrap == null;
            bool own = run.Columns > 1 || framed || holds || boxed;
            into = own ? new FieldStack() : (Panel)page;
            heading = null;
            sectionFields.Clear();
            if (run.Title != null)
            {
                Setting first = run.Fields[0];
                TextBlock title = Ui.Section(run.Title, top && !run.Under);
                LabelStyle.Apply(title, run.Style);
                heading = framed ? Customize.WrapHeading(ctx, run, title, pageId) : title;
                into.Children.Add(heading);
                // A heading that reads otherwise while a condition holds (.Section(name, title:, titleWhen:)).
                SectionTitle other = ctx.Spec?.SectionTitles.FirstOrDefault(t => t.Name == first.SectionId && (t.Page == null || t.Page == first.Page));
                if (other != null && wrap == null)
                {
                    string plain = run.Title, worded = ctx.Spec.Conventions?.Lang?.Text(other.Title) ?? other.Title;
                    ctx.AfterBuild.Add(() => Requirement.Wire(ctx.Fields, ctx.Parts, other.When, on => title.Text = on ? worded : plain));
                }
            }

            var drawn = new List<Setting>();
            foreach (Setting setting in run.Fields)
            {
                // The place of a section the user added shows only while nothing is in it.
                if (setting.Stub && run.Added && (holds || run.Fields.Count > 1))
                    continue;
                FrameworkElement element = Render(ctx, setting);
                if (element == null)
                    continue;
                ctx.Parts.Elements[setting.Key] = element;
                if (wrap != null)
                    element = setting.Stub ? Customize.EmptySection(ctx, setting) : wrap(setting, element);
                sectionFields.Add(element);
                drawn.Add(setting);
            }
            // Which fields share a line hangs on the fields around them, so it is read once all are drawn.
            List<FieldSpot> spots = Spots(drawn, run.Parts);
            foreach (IGrouping<int, int> line in Enumerable.Range(0, drawn.Count).GroupBy(i => spots[i].Line))
                DrawLine(line.Select(i => (drawn[i], sectionFields[i], spots[i])).ToList());
            if (holds)
                sectionFields.AddRange(Fill(ctx, (StackPanel)into, settings, wrap, pageId, run));
            all.AddRange(sectionFields);
            WatchSection();
            if (!own)
                continue;
            FrameworkElement cell = framed ? Customize.WrapSection(ctx, run, into) : into;
            if (boxed)
            {
                cell = Box((StackPanel)into);
                VisibilityWatch.ShowWhileAnyVisible(cell, sectionFields.ToList());
            }
            if (run.Columns > 1 && run.Under && beside.Count > 0)
                InColumn(beside, cell);
            else if (run.Columns > 1)
            {
                inLine = run.Shared;
                Gaps(run.Column);
                beside.Add(cell);
            }
            else
                page.Children.Add(cell);
        }
        EndLine();
        return all;
    }

    /// <summary>The frame around a section the user gave one, which shows what stands in it.</summary>
    private static Border Box(StackPanel content)
    {
        var box = new Border
        {
            Tag = BoxTag,
            Child = content,
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Theme.Line),
            Padding = new Thickness(12, 9, 12, 12)
        };
        // The room above the heading goes outside the frame.
        if (content.Children.Count > 0 && content.Children[0] is FrameworkElement heading)
        {
            box.Margin = new Thickness(0, heading.Margin.Top, 0, 0);
            heading.Margin = new Thickness(heading.Margin.Left, 0, heading.Margin.Right, heading.Margin.Bottom);
        }
        return box;
    }

    /// <summary>What the frame around a section in the normal window is marked with.</summary>
    public const string BoxTag = "uiframework.sectionBox";

    /// <summary>What a column of sections one under the other is marked with, for the customise mode to find them.</summary>
    public const string ColumnTag = "uiframework.column";

    /// <summary>Puts a section under the last column of a line: the column becomes a panel of sections one under the
    /// other, the last of them as tall as the rest of the line, so a drop below it lands on it.</summary>
    private static void InColumn(List<FrameworkElement> beside, FrameworkElement cell)
    {
        FrameworkElement last = beside[beside.Count - 1];
        if (last is not DockPanel column || !Equals(column.Tag, ColumnTag))
        {
            column = new DockPanel { Tag = ColumnTag, LastChildFill = true };
            beside[beside.Count - 1] = column;
            DockPanel.SetDock(last, Dock.Top);
            column.Children.Add(last);
        }
        DockPanel.SetDock(cell, Dock.Top);
        column.Children.Add(cell);
    }

    /// <summary>A button or a switch beside labelled fields sits on their baseline. With a help line under it, the
    /// line hangs below the field, so the field is lined up from the top like a switch.</summary>
    private static void InRow(FrameworkElement element)
    {
        FrameworkElement core = Core(element);
        if (core is Button button)
        {
            if (ReferenceEquals(core, element))
                button.VerticalAlignment = VerticalAlignment.Bottom;
            else
                Ui.Held(button);
        }
        else if (AnsweringButton(core) is Button asks)
        {
            // Its answer goes under the whole line (DrawLine).
            if (ReferenceEquals(core, element))
                core.VerticalAlignment = VerticalAlignment.Bottom;
            else
                Ui.Held(asks);
        }
        else
            SwitchesOf(core).ForEach(toggle => Ui.Held(toggle));
    }

    /// <summary>The button of an action whose answer goes into a box under it, null for any other field.</summary>
    private static Button AnsweringButton(FrameworkElement core) =>
        core is StackPanel stack && stack.Children.Count == 2 && stack.Children[1] is Border { Tag: AnswerBox } ? stack.Children[0] as Button : null;

    /// <summary>A switch, also the one bound to an action with its stand-in; nothing for any other field.</summary>
    private static List<CheckBox> SwitchesOf(FrameworkElement core) =>
        core is CheckBox toggle ? [toggle] : core is StackPanel { Tag: ActionSwitchTag } bound ? bound.Children.OfType<CheckBox>().ToList() : [];

    private const string ActionSwitchTag = "uiframework.actionSwitch";

    /// <summary>Has the switches of a line stand on one height, however many lines their labels take: beside labelled
    /// fields where <see cref="InRow"/> has them, else at the top of the line.</summary>
    private static void LevelSwitches(List<(Setting Field, FrameworkElement Core)> line)
    {
        bool labelled = line.Any(f => SwitchesOf(f.Core).Count == 0 && f.Field.Kind is not ("action" or "note"));
        foreach (CheckBox toggle in line.SelectMany(f => SwitchesOf(f.Core)))
            if (labelled)
                Ui.Held(toggle);
            else
                toggle.VerticalAlignment = VerticalAlignment.Top;
    }

    /// <summary>The field inside a help-line wrapper, or the element itself.</summary>
    private static FrameworkElement Core(FrameworkElement element) =>
        element is StackPanel wrapper && Equals(wrapper.Tag, HelpWrapTag) && wrapper.Children.Count == 2 && wrapper.Children[0] is FrameworkElement field
            ? field : element;

    private const string HelpWrapTag = "uiframework.helpWrap";

    /// <summary>A number's label with its unit behind it, "Every (min)". Whole numbers showed none, though the
    /// timer's intervals rely on it; a label that names the unit already (a game's own "Every (min)") stays.</summary>
    public static string WithUnit(string label, string unit)
    {
        if (string.IsNullOrWhiteSpace(unit))
            return label;
        string tail = $"({unit.Trim()})";
        return (label ?? "").TrimEnd().EndsWith(tail, StringComparison.OrdinalIgnoreCase) ? label : $"{label} {tail}";
    }

    /// <summary>Whether a field shows its <c>placeholders</c> as chips under it: a text the user types, on one line or
    /// several. On the Messages page a message's chips are the page's own.</summary>
    internal static bool TakesChips(Setting s) =>
        s.Placeholders != null && s.Placeholders.Count > 0 && !s.Masked && !s.ReadOnly && (s.Options == null || s.Options.Count == 0)
        && s.Kind is null or "" or "string" or "text" or "template";

    /// <summary>The chips under a text: a click writes the placeholder at the caret, or at the end of a text the user
    /// has not been in yet.</summary>
    private static WrapPanel PlaceholderChips(PageContext ctx, Setting s, TextBox box)
    {
        bool percent = TokenStyle.IsPercent(s.PlaceholderStyle ?? ctx.Spec?.PlaceholderStyle), touched = false;
        box.GotKeyboardFocus += (sender, e) => touched = true;
        var chips = new WrapPanel { Margin = new Thickness(0, 6, 0, 2) };
        foreach (string token in s.Placeholders)
        {
            string placeholder = TokenStyle.Write(token, percent);
            Button chip = Ui.ChipButton(placeholder, ctx.Spec?.TokenHelp?.Invoke(s.Key, token));
            chip.Click += (sender, e) => Ui.InsertAtCaret(box, placeholder, !touched);
            chips.Children.Add(chip);
        }
        return chips;
    }

    /// <summary>Whether a field shows a label a style can go on: a list and a note without a label of its own show none, and
    /// a message's is the picker's.</summary>
    internal static bool TakesStyle(Setting s) =>
        s.Kind != "list" && (s.Kind != "note" || s.Folds) && !(s.Kind == "template" && s.Page == "messages");

    /// <summary>The control for one setting, by its kind (text only when it is read-only), with its tooltip or help
    /// line; once the page is built, <c>requires</c> greys it out and <c>showWhen</c> hides it.</summary>
    public static FrameworkElement Render(PageContext ctx, Setting s)
    {
        Fields f = ctx.Fields;
        string label = s.Label ?? Conventions.Humanize(s.Key);
        // A switch carries "Twitch only" as a pill; any other field says it in its label (a reward's id, a button).
        // It was read for switches alone and did nothing elsewhere, without a word.
        if (s.TwitchOnly && s.Kind != "bool" && s.Kind != "note")
            label += $" ({Text.T("field.twitchOnly")})";
        string help = s.Help ?? "";
        // The user may have the help as a line under each field instead of in its tooltip (the customise bar). A
        // note and a list show their help as text anyway.
        bool helpLine = ctx.Layout?.HelpLines == true && !string.IsNullOrWhiteSpace(help) && s.Kind != "note" && s.Kind != "list";
        // A field without help has no tooltip: an empty one opened as an empty box.
        string tip = helpLine || string.IsNullOrWhiteSpace(help) ? null : help;
        FrameworkElement element;
        if (s.ReadOnly)
        {
            // Shown, not edited; its help, its conditions and its section's go with it like any field's. Several
            // choices show by their labels, a time as it is written ("09:05"), or as it is stored when it is none.
            string shown = s.Kind == "multi" ? Fields.MultiLabels(s.Options, f.Token(s.Key))
                : s.Kind == "time" && FieldBinding.TryTime(f.String(s.Key), out string time) ? time
                : s.Kind == "country" ? CountryShown(ctx, s, f.String(s.Key)) : f.String(s.Key);
            var value = new TextBlock { Text = shown, FontSize = 13, Foreground = Theme.LabelFg, Margin = new Thickness(0, 4, 0, 4), TextWrapping = s.Kind == "multi" ? TextWrapping.Wrap : TextWrapping.NoWrap };
            element = s.Locked ? LockedField(ctx, s, label, value) : Ui.Labeled(label, value);
            if (!string.IsNullOrEmpty(tip))
                element.ToolTip = tip;
        }
        else
            switch (s.Kind)
            {
                case "bool":
                    {
                        CheckBox toggle = f.Toggle(label, s.Key, tip);
                        if (s.TwitchOnly)
                            Fields.TwitchOnly(toggle);
                        string bound = !string.IsNullOrWhiteSpace(s.SetsAction) ? s.SetsAction : s.FollowsAction;
                        bool watched = !string.IsNullOrWhiteSpace(bound) && (ctx.Spec?.Actions?.Any(a => a.Name == bound.Trim()) ?? false);
                        element = watched && !InFrame(ctx, s) ? ActionSwitch(ctx, s, toggle, label, bound.Trim()) : toggle;
                        // What shows while it is on shows as such in the customise mode, too.
                        if (watched && InFrame(ctx, s) && !string.IsNullOrWhiteSpace(s.SetsAction))
                            ShowState(ctx, toggle, bound.Trim());
                        break;
                    }
                case "int":
                    element = s.Options != null && s.Options.Count > 0
                        ? f.IntCombo(label, s.Key, s.Options.Select(o => (int.TryParse(o.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0, o.Label)).ToArray(), tip)
                        : f.IntField(WithUnit(label, s.Unit), s.Key, tip, s.UnlimitedAtZero);
                    SetRange(ctx, s);
                    break;
                case "long":
                    element = f.LongField(WithUnit(label, s.Unit), s.Key, tip, s.UnlimitedAtZero);
                    SetRange(ctx, s);
                    break;
                case "duration":
                    element = f.DurationField(label, s.Key, tip, s.Unit, s.UnlimitedAtZero);
                    SetRange(ctx, s);
                    break;
                case "double":
                    if (s.Options != null && s.Options.Count > 0)
                        element = f.DoubleCombo(label, s.Key, s.Options.Select(o => (double.TryParse(o.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0.0, o.Label)).ToArray(), tip);
                    else
                    {
                        element = f.DoubleField(WithUnit(label, s.Unit), s.Key, tip);
                        SetRange(ctx, s);
                    }
                    break;
                case "percent":
                    element = f.PercentField(label, s.Key, s.Factor ?? 1.0, tip, s.Min ?? 0, s.Max ?? 100);
                    break;
                case "options":
                    if (s.OptionsFrom != null)
                    {
                        element = OptionsFromField(ctx, s, label, tip);
                        break;
                    }
                    (string Value, string Label)[] options = (s.Options ?? []).Select(o => (o.Value, o.Label)).ToArray();
                    element = options.Length == 0 ? (s.Masked ? f.MaskedField(label, s.Key, tip, s.Hint) : f.TextField(label, s.Key, tip, s.Hint)) : f.StringComboField(label, s.Key, options, tip);
                    break;
                case "country":
                    element = f.StringComboField(label, s.Key, CountryOptions(ctx, s, f.String(s.Key)), tip);
                    break;
                case "namelist":
                    element = Stack(Ui.SmallLabel(label, 6), f.NameList(label, s.Key, Text.T("field.namelist.hint"), tip, symbols: SymbolNames.From(s.Options), prefixes: NamePrefixes.From(s.Options)));
                    break;
                case "grouplist":
                    element = Stack(Ui.SmallLabel(label, 6), f.NameList(label, s.Key, Text.T("field.grouplist.hint"), tip, names => StreamerBotGroups(ctx, names), prefixes: NamePrefixes.From(s.Options)));
                    break;
                case "multi":
                    // Nothing to tick without options: a text field, as an options field without options is one. A field
                    // named like the heading it stands under shows no caption of its own: the heading says it already.
                    if (Fields.MultiChoices(s.Options).Count == 0)
                        element = f.TextField(label, s.Key, tip);
                    else if (string.Equals((label ?? "").Trim(), (s.Section ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                        // Without a caption the field's help has no place but the boxes: it follows what each one means.
                        element = f.MultiField(label, s.Key, s.Options, tip, tip == null ? s.OptionHelp : s.OptionHelp?.ToDictionary(o => o.Key, o => $"{o.Value}\n\n{tip}", s.OptionHelp.Comparer));
                    else
                    {
                        TextBlock caption = Ui.SmallLabel(label, 6);
                        if (s.OptionHelp != null)
                        {
                            // The boxes say what they mean: what the field is for stands on its caption.
                            caption.HorizontalAlignment = HorizontalAlignment.Left;
                            caption.ToolTip = tip;
                        }
                        element = Stack(caption, f.MultiField(label, s.Key, s.Options, tip, s.OptionHelp));
                    }
                    break;
                case "time":
                    // A unit is said behind the label, as a number's: "Announce at (UTC)".
                    element = f.TimeField(WithUnit(label, s.Unit), s.Key, tip);
                    break;
                case "colour":
                case "color":
                    element = f.ColourField(label, s.Key, tip);
                    break;
                case "path":
                    element = PathField(ctx, s, label, tip);
                    break;
                case "emote":
                    element = EmoteField(ctx, s, label, tip);
                    break;
                case "slider":
                    {
                        bool stops = s.Options != null && s.Options.Count > 0;
                        bool whole = s.Default == null || s.Default.Type != JTokenType.Float;
                        element = f.SliderField(label, s.Key, tip, s.Options, s.Min ?? 0, s.Max ?? (stops ? s.Options.Count - 1 : 100), s.Step ?? (whole ? 1 : 0.1), whole, s.Unit);
                        break;
                    }
                case "note":
                    {
                        // The place of a section without fields: the heading alone.
                        if (s.Stub)
                        {
                            element = new Border();
                            break;
                        }
                        string says = string.IsNullOrEmpty(help) ? (s.Default?.Type == JTokenType.String ? (string)s.Default : "") : help;
                        FrameworkElement note = s.Folds ? Ui.NoteWithLinks(says, ctx.OpenUrl) : Ui.PageNote(says, ctx.OpenUrl);
                        note.Margin = new Thickness(0, 8, 0, 0);
                        // A label of its own makes the note a fold: the label as a heading, the text hidden until it is
                        // clicked. Without one the note stands open, as before 2.13.0.
                        element = s.Folds ? new NoteFold(label, (TextBlock)note) : note;
                        break;
                    }
                case "text":
                case "template":
                    TextBox box = f.TemplateBox(label, s.Key);
                    box.ToolTip = tip;
                    element = Ui.Labeled(label, box);
                    break;
                case "action":
                    element = ActionButton(ctx, s, label, tip);
                    break;
                case "table":
                    element = Table(ctx, s, label, tip);
                    break;
                case "list":
                    {
                        // A list the project fills as well (rowKey, fixedRows, filter) writes back what the user did not
                        // change as it was loaded. Its filter reads the fields once they are all built.
                        List<SettingColumn> columns = Translated(ctx, s.Columns);
                        var filter = ListFilter.Parse(s.Filter);
                        // A list stored as pairs of text: its cells do not take what parts the pairs in that text.
                        bool pairs = PairList.Applies(s);
                        // A list the project keeps: empty until the project hands over its rows, with no defaults to restore.
                        bool kept = ProjectRows.Applies(s);
                        var editor = new ListEditor(s.Key, label, columns, kept ? [] : f.Token(s.Key) as JArray, kept ? null : ctx.Defaults?[s.Key] as JArray, help, ctx.Hooks,
                            s.FixedRows, ListMerge.Applies(s) || filter != null || kept,
                            pairs ? new Dictionary<string, string> { [s.Columns[0].Key] = PairList.KeyForbidden, [s.Columns[1].Key] = PairList.ValueForbidden } : null,
                            s.RowNumbers, s.FitWidth != false);
                        if (pairs)
                            editor.PairColumns = s.Columns;
                        if (kept)
                            AskForRows(ctx, s, label, editor);
                        ctx.Parts.Lists[s.Key] = editor;
                        if (filter != null)
                            ctx.AfterBuild.Add(() => filter.Wire(ctx.Fields, ctx.Parts, columns, editor));
                        editor.Margin = new Thickness(0, 8, 0, 0);
                        element = string.IsNullOrEmpty(help) ? (FrameworkElement)editor : Stack(Ui.HelpNote(help), editor);
                        break;
                    }
                default:
                    element = s.Masked ? f.MaskedField(label, s.Key, tip, s.Hint) : f.TextField(label, s.Key, tip, s.Hint);
                    break;
            }
        if (!string.IsNullOrEmpty(s.Style) && TakesStyle(s))
            LabelStyle.Apply(element, label, s.Style);
        if (TakesChips(s) && !s.Locked && ctx.Parts.Boxes.TryGetValue(s.Key, out TextBox written))
            element = Stack(element, PlaceholderChips(ctx, s, written));
        if (s.Transient)
            FieldBinding.MarkTransient(element);
        if ((s.Ask || s.Live) && s.Kind != "action" && !s.ReadOnly)
        {
            // A field that asks the host whenever it changes; `set` in the answer fills in other fields (a preset slider).
            // Each question has a number, as a button's: an answer that comes after a later question was asked
            // (it waited behind another request) does not put its values over the later one's.
            FrameworkElement source = element;
            int asked = 0;
            ctx.AfterBuild.Add(() => FieldBinding.HookChangeTracking(source, () =>
            {
                int mine = ++asked;
                // What the undo puts back is complete as it is: an answer would set the other fields anew.
                if (!ctx.PuttingBack())
                    Ask(ctx, s, label, null, () => mine == asked);
            }));
        }

        // The help line goes with the field: greyed and hidden with it.
        if (helpLine)
            element = HelpUnder(ctx, element, help);

        // Greyed out while `requires` does not hold; hidden while `showWhen` or the section's condition does not.
        // All of the hiding conditions must hold to show the field. A `requires` with "hide:" in front is no
        // longer read (the red i says so): such a field shows, and is not greyed by a key that is none.
        FrameworkElement target = element;
        string grey = null, show = ShownWhile(s);
        if (!string.IsNullOrWhiteSpace(s.Requires) && !s.Requires.Trim().StartsWith("hide:", StringComparison.OrdinalIgnoreCase))
            grey = s.Requires.Trim();
        // In the customise mode every field stays in view, and its frame says what a condition hides (Customize.Wrap).
        if (InFrame(ctx, s))
            return element;
        if (grey != null)
        {
            KnowChoices(ctx);
            ctx.AfterBuild.Add(() => Requirement.Wire(ctx.Fields, ctx.Parts, grey, on => Grey(target, !on)));
        }
        if (show != null)
            HiddenState.Follow(ctx, s, show, (hidden, _) => target.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible);
        return element;
    }

    /// <summary>Whether a field stands in a frame of the customise mode. Those of the About page have none there: they
    /// show as in the normal window.</summary>
    private static bool InFrame(PageContext ctx, Setting s) => ctx.Customizing && s.Page != Resolve.AboutId;

    /// <summary>The condition a field shows under, its own and its section's in one; null where it has neither.</summary>
    internal static string ShownWhile(Setting s)
    {
        string all = string.Join(" && ", new[] { s.ShowWhen, s.SectionShowWhen }.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()));
        return all.Length == 0 ? null : all;
    }

    /// <summary>Tells the conditions the choices of every <c>multi</c> setting, shown or not: a condition on one asks
    /// whether a value is ticked, also while that field is hidden and its saved text is read.</summary>
    internal static void KnowChoices(PageContext ctx)
    {
        foreach (Setting multi in ctx.Spec?.ResolvedSettings?.Where(x => x.Kind == "multi") ?? [])
            if (!ctx.Parts.Choices.ContainsKey(multi.Key) && Fields.MultiChoices(multi.Options) is var choices && choices.Count > 0)
                ctx.Parts.Choices[multi.Key] = choices.Select(o => o.Value).ToArray();
    }

    /// <summary>What a country field offers, by the names of the window's language: every country, or the ones its
    /// <c>options</c> name. An entry for "no country" comes first where the default is none, where an option with
    /// an empty value names it, or where the file holds none (so opening the window picks no country by itself).
    /// An option's own label stands in place of the country's name.</summary>
    public static (string Value, string Label)[] CountryOptions(PageContext ctx, Setting s, string stored)
    {
        string language = ctx?.Spec?.Conventions?.Lang?.Code;
        var declared = (s.Options ?? []).Where(o => o != null).ToList();
        SettingOption none = declared.FirstOrDefault(o => string.IsNullOrWhiteSpace(o.Value));
        var named = declared.Where(o => !string.IsNullOrWhiteSpace(o.Value)).ToList();
        var entries = new List<(string Value, string Label)>();
        bool noDefault = s.Default == null || s.Default.Type == JTokenType.Null || FieldBinding.Invariant(s.Default).Trim().Length == 0;
        if (none != null || noDefault || string.IsNullOrWhiteSpace(stored))
            entries.Add(("", none != null && !string.IsNullOrWhiteSpace(none.Label) ? none.Label : Text.T("field.country.none")));
        foreach ((string Code, string Label) country in Countries.Listed(language, named.Count > 0 ? named.Select(o => o.Value).Distinct(StringComparer.OrdinalIgnoreCase) : null))
        {
            SettingOption own = named.FirstOrDefault(o => string.Equals(o.Value.Trim(), country.Code, StringComparison.OrdinalIgnoreCase));
            bool relabelled = own != null && !string.IsNullOrWhiteSpace(own.Label) && !string.Equals(own.Label.Trim(), own.Value.Trim(), StringComparison.OrdinalIgnoreCase);
            entries.Add((country.Code, relabelled ? own.Label : country.Label));
        }
        return entries.ToArray();
    }

    /// <summary>A country as a field that is only shown says it: the name with the code, or what is stored.</summary>
    private static string CountryShown(PageContext ctx, Setting s, string stored)
    {
        (string Value, string Label) entry = CountryOptions(ctx, s, stored).FirstOrDefault(o => string.Equals(o.Value, (stored ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
        return entry.Label ?? stored ?? "";
    }

    /// <summary>Whether the user has the help as lines under the fields (the customise bar's switch) instead of in
    /// the tooltips. The pages the framework draws itself ask this for their own fields.</summary>
    public static bool HelpLines(PageContext ctx) => ctx.Layout?.HelpLines == true;

    /// <summary>A field that is locked: its label with a pill, and under it why. One a Set Argument of the
    /// project's action sets shows no value: what the file holds is not what counts while the argument is there.
    /// One the project locks itself shows its value, a secret as dots. One kept in a global the window does not
    /// read (<see cref="Setting.GlobalOff"/>) shows none either: the window does not know it.</summary>
    private static FrameworkElement LockedField(PageContext ctx, Setting s, string label, TextBlock value)
    {
        bool argument = s.Argument != null;
        var head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        head.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Theme.SubFg, VerticalAlignment = VerticalAlignment.Center });
        head.Children.Add(Ui.Pill(Text.T(argument ? "field.setArgument" : "field.locked"), Theme.AccentSoft, Theme.AccentText));
        var panel = new StackPanel();
        panel.Children.Add(head);
        if (!argument && !s.GlobalOff)
        {
            if (s.Masked && value.Text.Length > 0)
                value.Text = new string('•', 8);
            panel.Children.Add(value);
        }
        string why = argument ? Text.T("field.setArgument.why", s.Argument) : s.LockReason;
        if (!string.IsNullOrWhiteSpace(why))
        {
            // Its own line, not the field's help line: it shows whether the help sits under the fields or in tooltips.
            TextBlock line = Ui.NoteWithLinks(why, ctx.OpenUrl);
            line.FontSize = 11;
            line.Margin = new Thickness(0, 3, 0, 6);
            panel.Children.Add(line);
        }
        System.Windows.Automation.AutomationProperties.SetName(panel, $"{label} ({Text.T(argument ? "field.setArgument" : "field.locked")})");
        return panel;
    }

    /// <summary>A help text as the small line that goes under a field.</summary>
    public static TextBlock HelpLine(PageContext ctx, string help)
    {
        TextBlock line = Ui.NoteWithLinks(help, ctx.OpenUrl);
        line.FontSize = 11;
        // Apart from the next field's label.
        line.Margin = new Thickness(0, 3, 0, 6);
        line.Tag = HelpLineTag;
        return line;
    }

    /// <summary>A field with its help as a line underneath.</summary>
    public static FrameworkElement HelpUnder(PageContext ctx, FrameworkElement field, string help)
    {
        TextBlock line = HelpLine(ctx, help);
        var wrapper = new StackPanel { Tag = HelpWrapTag };
        wrapper.Children.Add(field);
        wrapper.Children.Add(line);
        return wrapper;
    }

    /// <summary>The Tag of the line under a switch bound to an action that says why it cannot be used, for tests.</summary>
    public const string ActionLineTag = "uiframework.actionLine";

    /// <summary>A switch bound to an action of Streamer.bot the window watches, which it follows live.
    /// <c>followsAction</c>: while the action is disabled or gone, the switch shows off and cannot be changed, and a
    /// line under it says why. A stand-in is shown for that time: the switch itself keeps its value, which is what
    /// is saved, and shows again once the action is back. <c>setsAction</c>: the switch shows whether the action is
    /// enabled, and a click enables or disables it in Streamer.bot at once; it is never saved and no change.</summary>
    private static FrameworkElement ActionSwitch(PageContext ctx, Setting s, CheckBox toggle, string label, string action)
    {
        bool sets = !string.IsNullOrWhiteSpace(s.SetsAction);
        TextBlock why = Ui.Note("");
        why.Tag = ActionLineTag;
        why.Visibility = Visibility.Collapsed;
        var stack = new StackPanel { Tag = ActionSwitchTag };
        stack.Children.Add(toggle);
        CheckBox standIn = null;
        if (sets)
            FieldBinding.MarkTransient(toggle);
        else
        {
            standIn = new CheckBox
            {
                Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
                IsChecked = false,
                ToolTip = toggle.ToolTip,
                Margin = toggle.Margin,
                Template = Ui.SwitchTemplate(),
                Foreground = Theme.LabelFg,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            System.Windows.Automation.AutomationProperties.SetName(standIn, label);
            Grey(standIn, true);
            stack.Children.Add(standIn);
        }
        stack.Children.Add(why);

        bool telling = false;
        void Apply()
        {
            ActionWatch watch = ctx.Parts.Actions;
            string state = watch?.State(action) ?? ActionWatch.On;
            string title = watch?.Title(action) ?? action;
            why.Text = state == ActionWatch.Off ? Text.T("action.off", title) : state == ActionWatch.Missing ? Text.T("action.missing", title) : "";
            if (sets)
            {
                telling = true;
                toggle.IsChecked = state == ActionWatch.On;
                telling = false;
                // Without a host that can tell (and set) there is nothing to switch.
                Grey(toggle, state == ActionWatch.Missing || watch == null || !watch.Known);
                why.Visibility = state == ActionWatch.Missing ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                bool usable = state == ActionWatch.On;
                toggle.Visibility = usable ? Visibility.Visible : Visibility.Collapsed;
                standIn.Visibility = usable ? Visibility.Collapsed : Visibility.Visible;
                why.Visibility = usable ? Visibility.Collapsed : Visibility.Visible;
            }
        }
        if (sets)
        {
            RoutedEventHandler flipped = (sender, e) =>
            {
                if (telling)
                    return;
                if (ctx.Parts.Actions != null && ctx.Parts.Actions.Set(action, toggle.IsChecked == true))
                    ctx.Parts.RaiseActions();
                else
                    Apply();
            };
            toggle.Checked += flipped;
            toggle.Unchecked += flipped;
        }
        ctx.AfterBuild.Add(() =>
        {
            Apply();
            ctx.Parts.OnActions(Apply);
        });
        return stack;
    }

    /// <summary>Has a switch that sets an action of Streamer.bot show whether that action is on, and no more: it is not
    /// worked in the customise mode.</summary>
    private static void ShowState(PageContext ctx, CheckBox toggle, string action)
    {
        FieldBinding.MarkTransient(toggle);
        void Apply() => toggle.IsChecked = (ctx.Parts.Actions?.State(action) ?? ActionWatch.On) == ActionWatch.On;
        ctx.AfterBuild.Add(() =>
        {
            Apply();
            ctx.Parts.OnActions(Apply);
        });
    }

    /// <summary>The Tag of a help line under a field, for tests and the tour.</summary>
    public const string HelpLineTag = "uiframework.helpLine";

    /// <summary>Greys a field out, or back in. Disabled alone looks the same as enabled on some kinds (a list, a
    /// slider, a label above a box), so the whole field is also dimmed.</summary>
    public static void Grey(UIElement field, bool grey)
    {
        field.IsEnabled = !grey;
        field.SetValue(Ui.FadedProperty, grey);
        field.Opacity = grey ? Ui.DisabledOpacity : 1.0;
    }

    /// <summary>The columns with their labels in the window's language: a declared label the conventions or the
    /// game's own translations know is replaced, the rest stays as declared.</summary>
    private static List<SettingColumn> Translated(PageContext ctx, List<SettingColumn> columns)
    {
        Lang lang = ctx.Spec.Conventions?.Lang;
        if (columns == null || lang == null || !lang.Translates)
            return columns;
        return columns.Select(c => new SettingColumn { Key = c.Key, Kind = c.Kind, Label = lang.Text(c.Label), Platform = c.Platform, ReadOnly = c.ReadOnly }).ToList();
    }

    private static void SetRange(PageContext ctx, Setting s)
    {
        if (!s.Min.HasValue && !s.Max.HasValue)
            return;
        if (ctx.Parts.Boxes.TryGetValue(s.Key, out TextBox box) && box.Tag is FieldTag tag)
        {
            if (s.Min.HasValue)
                tag.Min = s.Min.Value;
            if (s.Max.HasValue)
                tag.Max = s.Max.Value;
        }
    }

    private static StackPanel Stack(params UIElement[] children)
    {
        var panel = new StackPanel();
        foreach (UIElement child in children)
            panel.Children.Add(child);
        return panel;
    }

    /// <summary>A text box for one emote with its picture beside it (see <see cref="EmotePictures"/>).</summary>
    private static FrameworkElement EmoteField(PageContext ctx, Setting s, string label, string help)
    {
        TextBox box = ctx.Fields.SettingBox(label, s.Key, help);
        // YouTube's own emojis (":name:") have their pictures in the table inside the DLL, as in a list's column.
        string platform = (s.Platform ?? "twitch").ToLowerInvariant();
        Image image = EmotePictures.Picture(platform, box.Text, ctx.Hooks);
        image.Margin = new Thickness(0, 2, 6, 0);
        box.LostFocus += (sender, e) => EmotePictures.Show(image, platform, box.Text, ctx.Hooks);
        var dock = new DockPanel();
        DockPanel.SetDock(image, Dock.Left);
        dock.Children.Add(image);
        dock.Children.Add(box);
        return Ui.Labeled(label, dock);
    }

    // Streamer.bot's groups, asked of the settings action once per window (one hooks object each, as the emote
    // sources are), when a grouplist field first gets the cursor; every grouplist field of the window shares the
    // answer, also after the window rebuilt its pages. The question goes off the window's thread (Patient): a
    // Streamer.bot that takes its time leaves the box to type in meanwhile.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IHostHooks, GroupsAnswer> GroupsAsked =
        new();

    private sealed class GroupsAnswer
    {
        public List<string> Names;
        public readonly List<Action<List<string>>> Waiting = [];
    }

    private static void StreamerBotGroups(PageContext ctx, Action<List<string>> then)
    {
        IHostHooks hooks = ctx.Hooks;
        GroupsAnswer answer = GroupsAsked.GetValue(hooks, h => new GroupsAnswer());
        if (answer.Names != null)
        {
            then(answer.Names);
            return;
        }
        answer.Waiting.Add(then);
        if (answer.Waiting.Count > 1)
            // Asked already: the answer goes to every field waiting for it.
            return;
        Patient.Ask(hooks.Groups, (json, error) =>
        {
            answer.Names = GroupNames(error == null ? json : null);
            var waiting = answer.Waiting.ToList();
            answer.Waiting.Clear();
            foreach (Action<List<string>> field in waiting)
                field(answer.Names);
        });
    }

    /// <summary>The names in the settings action's answer to Groups, a JSON array of strings: sorted, without empty
    /// and repeated ones. None for no answer (a settings action before stub 0.3.2, a preview) or one that is no
    /// such array.</summary>
    public static List<string> GroupNames(string json)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(json) && JsonText.Parse(json) is JArray array)
                return array.Where(t => t.Type == JTokenType.String).Select(t => ((string)t).Trim()).Where(n => n.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        // No JSON: nothing to suggest.
        catch (Newtonsoft.Json.JsonException)
        {
        }
        return [];
    }

    /// <summary>How long after the last change of the field a dropdown's <c>optionsFrom</c> names the project is asked
    /// for the options again, in milliseconds. The tests shorten it.</summary>
    public static int OptionsFromDelayMs = 350;

    /// <summary>A dropdown whose options come from the project (<c>optionsFrom</c>). "groups": Streamer.bot's groups,
    /// from the settings action. Otherwise the project is asked (<see cref="IHostHooks.Options"/>) with the values
    /// as they stand in the window, once every page is built, and again a moment after the last change of the
    /// field the text names; an empty text, the dropdown's own key or one no field shows asks that once only.</summary>
    /// <remarks>Asked off the window's thread (<see cref="Patient"/>). Each question has a number: an answer that
    /// comes after a later question was asked is dropped. A change that leaves the window as it was when the last
    /// question was asked (there and back within the moment) asks nothing. No options in the answer, no answer and
    /// one that cannot be read leave the declared options; the latter two leave a line in the log.</remarks>
    private static FrameworkElement OptionsFromField(PageContext ctx, Setting s, string label, string help)
    {
        var declared = (s.Options ?? []).Select(o => (o.Value, o.Label)).ToList();
        FrameworkElement element = ctx.Fields.OfferedComboField(label, s.Key, declared, help, out Action<IList<(string Value, string Label)>> offer);
        string from = s.OptionsFrom.Trim();
        if (from == "groups")
        {
            ctx.AfterBuild.Add(() => StreamerBotGroups(ctx, names => offer(names.Select(n => (n, n)).ToList())));
            return element;
        }

        int asked = 0;
        string askedWith = null;
        void Unread(string why) => ctx.Log?.Warn($"{ctx.Spec?.LogPrefix} The options of '{s.Key}' could not be read: {why}");
        void Ask()
        {
            JObject values;
            string state;
            try
            {
                // A copy: the question is put together on another thread while the window goes on changing its own.
                values = (JObject)(ctx.LiveSettings != null ? ctx.LiveSettings() : ctx.Settings).DeepClone();
                state = values.ToString(Newtonsoft.Json.Formatting.None);
            }
            // Reading the window goes through every field on every page: whatever fails is told, and nothing is asked.
            catch (Exception ex)
            {
                Unread(ex.Message);
                return;
            }
            if (state == askedWith)
                return;
            askedWith = state;
            int mine = ++asked;
            // Waited for as the pages are built; after a change the options there are stay until the new ones come.
            bool first = mine == 1;
            Patient.Ask(() => ctx.Hooks.Options(s.Key, values), (json, error) =>
            {
                if (mine != asked)
                    return;
                List<SettingOption> options = null;
                string failed = error != null ? error.Message : Patient.IsNoAnswer(json) ? Patient.Why(json) : null;
                if (failed == null && (options = OfferedOptions(json)) == null)
                    failed = json.Length > 200 ? $"{json.Substring(0, 200)}…" : json;
                if (failed != null)
                {
                    Unread(failed.Length > 0 ? failed : "no answer");
                    // The same values may be asked with again.
                    askedWith = null;
                }
                offer(options?.Select(o => (o.Value, o.Label)).ToList());
            }, waiting: null, hold: first);
        }

        ctx.AfterBuild.Add(() =>
        {
            if (from.Length > 0 && from != s.Key)
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(1, OptionsFromDelayMs)) };
                timer.Tick += (sender, e) => { timer.Stop(); Ask(); };
                Requirement.Listen(ctx.Parts, from, () => { timer.Stop(); timer.Start(); });
            }
            Ask();
        });
        return element;
    }

    /// <summary>A list the project keeps (<see cref="ProjectRows"/>): the project is asked for its rows once the
    /// pages are built, and again shortly after the field named in <c>rowsFrom</c> changes. Rows that arrive are no
    /// change of the user's. While the list holds unsaved changes that field does not move on: the rows belong
    /// to what it named when they were handed over, so it goes back and the footer says to save or undo first.</summary>
    private static void AskForRows(PageContext ctx, Setting s, string label, ListEditor editor)
    {
        string from = s.RowsFrom.Trim();
        int asked = 0;
        JToken askedFor = null;
        bool reverting = false;
        // The footer says so until rows arrive.
        bool unread = false;
        void Unread(string why)
        {
            unread = true;
            ctx.Log?.Warn($"{ctx.Spec?.LogPrefix} The rows of '{s.Key}' could not be read: {why}");
            ctx.SetStatus?.Invoke(Text.T("list.rows.unread", label), Theme.DangerText, why);
        }
        void Ask()
        {
            if (ctx.Hooks == null)
                return;
            JObject values;
            try
            {
                values = (JObject)(ctx.LiveSettings != null ? ctx.LiveSettings() : ctx.Settings).DeepClone();
            }
            // Reading the window goes through every field on every page: whatever fails is told, and nothing is asked.
            catch (Exception ex)
            {
                Unread(ex.Message);
                return;
            }
            askedFor = from.Length > 0 ? Requirement.Live(ctx.Fields, ctx.Parts, from)?.DeepClone() : null;
            string before = editor.Serialized;
            int mine = ++asked;
            Patient.Ask(() => ctx.Hooks.Test(ProjectRows.RowsRequest + s.Key, values), (answer, error) =>
            {
                if (mine != asked)
                    return;
                string why = error?.Message;
                JArray rows = why == null ? ProjectRows.Rows(answer, out why) : null;
                if (rows == null)
                {
                    Unread(why);
                    return;
                }
                // Rows changed meanwhile (a rebuild put the unsaved ones back) stay as they are, unsaved: only what
                // they are compared with on Save is new.
                if (editor.Serialized != before)
                {
                    editor.LoadedRows = rows;
                    ctx.LateRows(editor, rows);
                    return;
                }
                bool said = unread;
                unread = false;
                if (ctx.Rebase != null)
                    ctx.Rebase(editor, rows, said);
                else
                    editor.Reload(rows);
            });
        }
        bool Unsaved() => !JToken.DeepEquals(editor.LoadedRows ?? [], editor.Value);

        ctx.AfterBuild.Add(() =>
        {
            if (from.Length > 0 && from != s.Key)
            {
                var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(1, OptionsFromDelayMs)) };
                timer.Tick += (sender, e) => { timer.Stop(); Ask(); };
                Requirement.Listen(ctx.Parts, from, () =>
                {
                    if (reverting)
                        return;
                    JToken now = Requirement.Live(ctx.Fields, ctx.Parts, from);
                    if (askedFor != null && !JToken.DeepEquals(now, askedFor) && Unsaved())
                    {
                        reverting = true;
                        ctx.HeldBack();
                        try
                        {
                            LiveValues.Set(ctx.Parts, from, askedFor);
                        }
                        finally
                        {
                            reverting = false;
                        }
                        // After the count of unsaved changes, which every change of a field writes into the footer.
                        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
                            new Action(() => ctx.SetStatus?.Invoke(Text.T("list.rows.saveFirst", label), Theme.UnsavedText, null)),
                            System.Windows.Threading.DispatcherPriority.Background);
                        return;
                    }
                    timer.Stop();
                    timer.Start();
                });
            }
            Ask();
        });
    }

    /// <summary>The options in the project's answer for a dropdown with <c>optionsFrom</c>: a JSON array of
    /// "value", "value|Label" or <c>{ "value": ..., "label": ... }</c>; a number is its own value, anything else
    /// in the array is left out. None for an empty answer; null for one that is no such array.</summary>
    public static List<SettingOption> OfferedOptions(string json)
    {
        var options = new List<SettingOption>();
        if (string.IsNullOrWhiteSpace(json))
            return options;
        JToken answer;
        try
        {
            answer = JsonText.Parse(json);
        }
        catch (Newtonsoft.Json.JsonException)
        {
            return null;
        }
        if (answer.Type == JTokenType.Null)
            return options;
        if (!(answer is JArray array))
            return null;
        foreach (JToken entry in array)
        {
            if (entry is JObject o)
            {
                if (!(o["value"] is JValue value) || value.Type == JTokenType.Null)
                    continue;
                string text = FieldBinding.Invariant(value);
                options.Add(new SettingOption { Value = text, Label = o["label"] is JValue shown && shown.Type != JTokenType.Null ? FieldBinding.Invariant(shown) : text });
            }
            else if (entry.Type == JTokenType.String || entry.Type == JTokenType.Integer || entry.Type == JTokenType.Float)
                options.Add(SettingOption.Parse(entry));
        }
        return options;
    }

    private static FrameworkElement PathField(PageContext ctx, Setting s, string label, string help)
    {
        TextBox box = ctx.Fields.SettingBox(label, s.Key, (string.IsNullOrEmpty(help) ? "" : $"{help}\n") + Text.T("field.path.tip"));
        // Windows' own dialog: for a file when the value or the default names one, else for a folder. What is chosen
        // under the Streamer.bot folder is written relative to it.
        Button browse = Ui.IconButton(PathPicker.BrowseGlyph, Icons.Font, Text.T("field.path.browse"));
        browse.Margin = new Thickness(6, 0, 0, 0);
        browse.Click += (sender, e) =>
        {
            string baseFolder = AppDomain.CurrentDomain.BaseDirectory;
            string declared = s.Default?.Type == JTokenType.String ? (string)s.Default : null;
            PathPicker.Plan plan = s.Files == null ? PathPicker.For(box.Text, declared, baseFolder) : PathPicker.ForFile(box.Text, declared, baseFolder, s.Files);
            string chosen;
            try
            {
                chosen = PathPicker.Choose(plan, Window.GetWindow(box), Text.T(plan.File ? "field.path.pickFile" : "field.path.pickFolder", label), Text.T("field.path.allFiles"));
            }
            // Windows' own dialogs, the folder one through COM: whatever they throw is logged, and the field stays.
            catch (Exception ex)
            {
                ctx.Log?.Warn($"{ctx.Spec.LogPrefix} The dialog for '{s.Key}' could not open: {ex.Message}");
                return;
            }
            if (chosen != null)
                box.Text = PathPicker.Stored(chosen);
        };
        var dock = new DockPanel();
        // A field declared for a file (files) has the dialog only.
        if (s.Files == null)
        {
            Button open = Ui.IconButton(Icons.Folder, Icons.Font, Text.T("field.path.open"));
            open.Margin = new Thickness(6, 0, 0, 0);
            open.Click += (sender, e) =>
            {
                // A value that names a file opens the folder the file is in: the button made a folder of the file's
                // name ("overlay\state.json"), or failed on a file that was there.
                string folder = PathPicker.FolderToOpen(box.Text, AppDomain.CurrentDomain.BaseDirectory);
                if (folder != null)
                    Web.OpenFolder(folder, ctx.Log, ctx.Spec.LogPrefix);
            };
            DockPanel.SetDock(open, Dock.Right);
            dock.Children.Add(open);
        }
        DockPanel.SetDock(browse, Dock.Right);
        dock.Children.Add(browse);
        dock.Children.Add(box);
        return Ui.Labeled(label, dock);
    }

    /// <summary>The shortest <c>every</c> of an auto action, in seconds. Each question runs the project's action in
    /// Streamer.bot, one after the other with everything else the window asks; a shorter one is taken as this.</summary>
    public const int ShortestEvery = 5;

    /// <summary>How long a second of <c>every</c> lasts, in milliseconds. The tests shorten it.</summary>
    public static int EverySecondMs = 1000;

    /// <summary>The time between two questions of an auto action with <c>every</c>: not below
    /// <see cref="ShortestEvery"/>, and no longer than a timer runs (some 24 days).</summary>
    public static TimeSpan EveryInterval(int seconds) =>
        TimeSpan.FromMilliseconds(Math.Min((long)Math.Max(seconds, ShortestEvery) * Math.Max(1, EverySecondMs), int.MaxValue));

    /// <summary>An action: a button that asks the host. With <c>live</c> the host gets the values as they stand
    /// in the window; with <c>panel</c> its answer goes into a panel under the button; with <c>auto</c> there is
    /// no button, the host is asked when the page is shown and after every change, a moment after the last, and
    /// with <c>every</c> again every so many seconds while the panel shows. With <c>saveFirst</c> the button
    /// saves the window's changes before it asks.</summary>
    private static FrameworkElement ActionButton(PageContext ctx, Setting s, string label, string help)
    {
        StackPanel panel = null;
        if (s.Panel || s.Auto)
            panel = new StackPanel();

        // Each question has a number: an answer that comes after a later question was asked is not shown over it.
        // How many are still out, and whether the window changed since the last one was asked, is what keeps the
        // interval and a return to the page from asking the same thing twice.
        int asked = 0, underWay = 0;
        bool changed = false;
        Button button = null;
        void Run(bool hold)
        {
            int mine = ++asked;
            changed = false;
            underWay++;
            // A panel is asked again shortly after a change, so an answer that comes after one is dropped: it is for the
            // values before, and its `set` would go over what was typed meanwhile.
            Ask(ctx, s, label, panel, () => mine == asked && !(s.Auto && changed), button, () => underWay--, hold);
        }

        if (s.Auto)
        {
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            timer.Tick += (sender, e) => { timer.Stop(); Run(hold: false); };
            ctx.OnAnyChange(() => { changed = true; timer.Stop(); timer.Start(); });
            var box = new Border
            {
                Background = new SolidColorBrush(Theme.Surface),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 8, 0, 0),
                ToolTip = string.IsNullOrEmpty(help) ? null : help,
                Child = panel
            };
            // With `every` it is asked again every so many seconds, while the panel shows: its page is the one in
            // front and the window is open. WPF says when that ends (another page, a rebuild, the window closed)
            // and when it holds again; a hidden panel has no timer running. A question still out is not asked a
            // second time, and one a change is about to ask is left to that. Not in the customise mode, where
            // nothing is to be followed.
            System.Windows.Threading.DispatcherTimer again = null;
            if (s.Every.HasValue && !ctx.Customizing)
            {
                again = new System.Windows.Threading.DispatcherTimer { Interval = EveryInterval(s.Every.Value) };
                again.Tick += (sender, e) => { if (underWay == 0 && !changed) Run(hold: false); };
                box.IsVisibleChanged += (sender, e) => { again.Stop(); if (box.IsVisible) again.Start(); };
            }
            ctx.Parts.OnShow(s.Page ?? "", () =>
            {
                // A question still out that asked with what the window shows now is the one to wait for.
                if (underWay == 0 || changed)
                {
                    timer.Stop();
                    // Waited for the first time, so the page comes with its box filled; later the last answer stands in it.
                    Run(hold: asked == 0);
                }
                // The interval counts from here.
                if (again != null)
                {
                    again.Stop();
                    if (box.IsVisible)
                        again.Start();
                }
            });
            return Stack(Ui.SmallLabel(label, 0), box);
        }

        button = Ui.TextButton(label, false);
        button.Margin = new Thickness(0, 8, 0, 0);
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.ToolTip = help;
        button.Click += (sender, e) =>
        {
            if (s.Confirm != null &&
                MessageBox.Show(s.Confirm, label, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            // saveFirst: the window's changes are saved as its Save button saves them, the check and its question
            // included. Without that save the project is not asked: it would answer for what the file still holds.
            if (s.SaveFirst && !ctx.SaveChanges())
                return;
            Run(hold: true);
        };
        if (panel == null)
            return button;
        // The answer box shows once there is an answer in it, not as an empty bar before the first click.
        var result = new Border
        {
            Tag = AnswerBox,
            Visibility = Visibility.Collapsed,
            Background = new SolidColorBrush(Theme.Surface),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 8, 0, 0),
            Child = panel
        };
        return Stack(button, result);
    }

    /// <summary>Asks the host about a setting and places the answer: "set" (values for other fields of the window,
    /// applied as if typed, nothing saved) and "status" (a line for the footer) are taken out of a JSON answer; the
    /// rest goes to the panel when there is one, to the footer otherwise.</summary>
    /// <remarks>The game is asked off the window's thread (<see cref="Patient"/>): an answer that takes its time
    /// leaves the window usable, with the button greyed until it is there. No answer at all (the settings action's
    /// marker) is shown as a failure, not as "done".</remarks>
    /// <param name="ctx">The page's context: the host, the values, the footer.</param>
    /// <param name="s">The setting asked about; its key goes to the host.</param>
    /// <param name="label">The setting's label, for the lines that name it.</param>
    /// <param name="panel">The box the answer goes into; null puts it in the footer.</param>
    /// <param name="current">Whether this is still the latest question; false drops its answer.</param>
    /// <param name="button">Greyed while the question is out, or null.</param>
    /// <param name="done">Called once the question is no longer out: answered, failed, or never asked.</param>
    /// <param name="hold">Whether the window's thread waits a moment for a quick answer, so that what the answer sets is
    /// in the fields before the user types on.</param>
    private static void Ask(PageContext ctx, Setting s, string label, StackPanel panel, Func<bool> current = null, Button button = null, Action done = null, bool hold = true)
    {
        void Failed(string why)
        {
            if (panel != null)
            {
                ResultPanel.Render(panel, Text.T("action.failedWhy", label, why), failed: true);
                ShowAnswerBox(panel);
            }
            else
                ctx.SetStatus(Text.T("action.failed", label), Theme.DangerText, why);
        }
        JObject settings;
        try
        {
            // A field with `ask` asks with what the window shows, as `live` on it did before `ask` had a name; a
            // button does so with `live`. A copy: the question is put together on another thread while the window
            // goes on changing its own.
            bool live = s.Live || (s.Ask && s.Kind != "action");
            settings = live && ctx.LiveSettings != null ? ctx.LiveSettings() : (JObject)ctx.Settings.DeepClone();
        }
        // Reading the window goes through every field on every page: whatever fails is told, and nothing is asked.
        catch (Exception ex)
        {
            done?.Invoke();
            Failed(ex.Message);
            return;
        }
        if (button != null)
            button.IsEnabled = false;
        Patient.Ask(() => ctx.Hooks.Test(s.Key, settings), (result, error) =>
        {
            done?.Invoke();
            if (button != null)
                button.IsEnabled = true;
            if (current != null && !current())
                return;
            if (error != null)
            {
                Failed(error.Message);
                return;
            }
            if (Patient.IsNoAnswer(result))
            {
                string why = Patient.Why(result);
                if (panel != null)
                {
                    ResultPanel.Render(panel, Text.T("action.noAnswerWhy", label, why.Length > 0 ? why : "-"), failed: true);
                    ShowAnswerBox(panel);
                }
                else
                    ctx.SetStatus(Text.T("action.noAnswer", label), Theme.DangerText, why);
                return;
            }
            try
            {
                Place(ctx, s, label, panel, result);
            }
            // The project's answer in whatever shape it came, drawn with the host's hooks: whatever fails is told.
            catch (Exception ex)
            {
                Failed(ex.Message);
            }
        },
        waiting: () => { if (panel == null && s.Kind == "action") ctx.SetStatus(Text.T("action.waiting", label), Theme.MutedColor, null); },
        hold);
    }

    private static void Place(PageContext ctx, Setting s, string label, StackPanel panel, string result)
    {
        {
            JObject structured = ResultPanel.TryParse(result);
            ctx.Placing(s, () =>
            {
                if (structured?["set"] is JObject values)
                    LiveValues.Apply(ctx.Parts, values);
                // "copy": { "to": "from" } puts one field's value into another inside the window, as if typed. The
                // project names the fields and never sees the value: the way to copy a secret, which it is handed
                // only as "" or "*".
                if (structured?["copy"] is JObject copies)
                    LiveValues.Copy(ctx.Fields, ctx.Parts, copies);
            });
            string status = (string)structured?["status"];
            // "layout": a layout file's JSON (a backup's) in place of the window's. Written at once, and by the window
            // itself, which would write its own over a file changed behind its back; shown from the next opening on.
            if (structured?["layout"] is JObject layout && ctx.Layout != null && ctx.Spec?.Locked != true)
                try
                {
                    ctx.Layout.Restore(layout.ToString());
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    status = Text.T("cust.layoutFailed.text", ex.Message);
                    ctx.Log?.Warn($"{ctx.Spec?.LogPrefix} {LayoutFile.FileName}: {ex.Message}");
                }
            string clipboard = (string)structured?["clipboard"];
            // "open": a web address, a file or a folder for the window to open (a page the project wrote). What it
            // will not open, or cannot, is said in the footer instead of the answer's own line.
            string open = (string)structured?["open"];
            string notOpened = string.IsNullOrWhiteSpace(open) ? null : Opener.Open(open, ctx.Log, ctx.Spec?.LogPrefix);
            if (clipboard != null)
            {
                // The window's thread is an STA one, which the clipboard wants; the game's is not.
                try
                {
                    Clipboard.SetText(clipboard);
                }
                catch (System.Runtime.InteropServices.ExternalException ex)
                {
                    status = (status ?? "") + Text.T("action.clipboardBusy", ex.Message);
                }
            }
            if (panel != null)
            {
                ResultPanel.Render(panel, result ?? "", ctx.Hooks);
                ShowAnswerBox(panel);
                // `status` is the footer's line beside a panel too: one answer may carry lines, a bar and a status.
                if (status != null)
                    ctx.SetStatus(status, Theme.SuccessText, null);
            }
            else if (structured != null)
            {
                if (status != null || s.Kind == "action")
                    ctx.SetStatus(status ?? Text.T("action.done", label), Theme.SuccessText, null);
            }
            else if (result != null || s.Kind == "action")
                ctx.SetStatus(result ?? Text.T("action.done", label), Theme.SuccessText, null);
            if (notOpened != null)
                ctx.SetStatus(Text.T("open.failed", label), Theme.DangerText, notOpened);
        }
    }

    private static FrameworkElement Table(PageContext ctx, Setting s, string label, string help)
    {
        List<SettingColumn> columns = Translated(ctx, s.Columns) ?? [];
        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            RowHeaderWidth = 0,
            MaxHeight = 320,
            FontSize = 12,
            Background = new SolidColorBrush(Theme.ContentBg),
            RowBackground = new SolidColorBrush(Theme.ContentBg),
            Foreground = Theme.LabelFg,
            BorderThickness = new Thickness(0),
            HorizontalGridLinesBrush = new SolidColorBrush(Theme.Line),
            ColumnHeaderStyle = Ui.HeaderStyle(),
            ToolTip = help
        };
        var cellText = new Style(typeof(TextBlock));
        cellText.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 4, 6, 4)));
        // fitWidth: the columns stay within the table, the last one taking what the others leave; without it
        // they are as wide as their contents, under a horizontal scrollbar.
        bool fit = s.FitWidth == true;
        if (fit)
            TableWidth.Trim(cellText);
        foreach (SettingColumn column in columns)
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = column.Label ?? column.Key,
                Binding = new Binding($"[{column.Key}]"),
                Width = DataGridLength.Auto,
                MinWidth = 50,
                ElementStyle = cellText
            });
        if (fit && grid.Columns.Count > 0)
        {
            grid.Columns[grid.Columns.Count - 1].Width = new DataGridLength(1, DataGridLengthUnitType.Star);
            TableWidth.KeepWithin(grid);
        }

        // A click on a header sorts by what the cells are worth, not by their text (TableSort). The grid's own sort
        // would put 10 before 2. The order stays when the rows are read again.
        List<Dictionary<string, string>> sent = [];
        int sortedBy = -1;
        ListSortDirection direction = ListSortDirection.Ascending;
        void Show()
        {
            grid.ItemsSource = sortedBy < 0 ? sent
                : TableSort.Sorted(sent, columns[sortedBy].Key, direction, decimals: columns[sortedBy].Kind == "double");
            // New rows clear the column's direction.
            if (sortedBy >= 0)
                grid.Columns[sortedBy].SortDirection = direction;
        }
        grid.Sorting += (sender, e) =>
        {
            e.Handled = true;
            int clicked = grid.Columns.IndexOf(e.Column);
            direction = clicked == sortedBy && direction == ListSortDirection.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            sortedBy = clicked;
            Show();
        };

        // What a table without rows says ("Nothing here yet", "Loading") stands under the column headers, inside the
        // table's frame. Laid over the grid it covered them: a grid without rows is no taller than its headers.
        TextBlock empty = Ui.Note(Text.T("table.empty"));
        empty.HorizontalAlignment = HorizontalAlignment.Center;
        empty.Margin = new Thickness(8, 8, 8, 10);
        var gridAndNote = new StackPanel();
        gridAndNote.Children.Add(grid);
        gridAndNote.Children.Add(empty);
        var host = new Border
        {
            BorderBrush = new SolidColorBrush(Theme.Line),
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(Theme.ContentBg),
            Child = gridAndNote
        };

        // The rows come from the game, asked off the window's thread (Patient): a game that takes its time leaves
        // "Loading" in the table instead of holding the window, and one that does not answer is said to have not.
        int asked = 0;
        void Load()
        {
            int mine = ++asked;
            Patient.Ask(() => ctx.Hooks.ReadTable(s.Key), (json, error) =>
            {
                if (mine != asked)
                    return;
                var rows = new List<Dictionary<string, string>>();
                string failed = null;
                try
                {
                    if (error != null)
                        throw error;
                    if (Patient.IsNoAnswer(json))
                        failed = Patient.Why(json);
                    else if (!string.IsNullOrWhiteSpace(json) && JsonText.Parse(json) is JArray array)
                        foreach (JObject item in array.OfType<JObject>())
                            rows.Add(item.Properties().ToDictionary(p => p.Name, p => FieldBinding.Invariant(p.Value)));
                }
                // The project's error is thrown again here, of whatever type its code threw: all of it is told.
                catch (Exception ex)
                {
                    failed = ex.Message;
                }
                if (failed != null)
                    ctx.Log?.Warn($"{ctx.Spec.LogPrefix} Table '{s.Key}' could not be read: {failed}");
                sent = rows;
                Show();
                empty.Text = failed != null ? Text.T("table.noAnswer") : Text.T("table.empty");
                empty.Foreground = failed != null ? new SolidColorBrush(Theme.DangerText) : Theme.MutedFg;
                empty.ToolTip = string.IsNullOrEmpty(failed) ? null : failed;
                empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            },
            waiting: () =>
            {
                if (grid.Items.Count > 0)
                    // The rows it has stay until the new ones are there.
                    return;
                empty.Text = Text.T("table.loading");
                empty.Foreground = Theme.MutedFg;
                empty.Visibility = Visibility.Visible;
            });
        }

        Button reload = Ui.IconButton(Icons.Refresh, Icons.Font, Text.T("table.reload"));
        reload.Click += (sender, e) => Load();
        var head = new DockPanel { Margin = new Thickness(0, 6, 0, 4) };
        DockPanel.SetDock(reload, Dock.Right);
        head.Children.Add(reload);
        head.Children.Add(Ui.SmallLabel(label, 0));
        // Asked when its page is shown, as a field with auto is: not for a page nobody looks at.
        ctx.Parts.OnShow(s.Page ?? "", Load);
        return Stack(head, host);
    }
}
