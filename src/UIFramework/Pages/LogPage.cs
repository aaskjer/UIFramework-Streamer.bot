using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace UIFramework;

/// <summary>
/// The host's log in a filterable grid: search, result, platform and day filters, a detail line for the raw
/// entry, a reload button, the folder button and the "write a log" switch. Entries come from
/// <see cref="IHostHooks.ReadLog"/>; null means the host has no log and the page is left out.
/// </summary>
public static class LogPage
{
    /// <summary>A result's colour by its words alone: WIN, JACKPOT, CORRECT, SOLVED or BLACKJACK success; LOSS, LOSE,
    /// BUST, WRONG or FAIL muted; PUSH, TIE or DRAW warning; anything else accent; none when it is empty.</summary>
    public static PillStyle DefaultStyle(string outcome)
    {
        string text = (outcome ?? "").Trim().ToUpperInvariant();
        if (text.Length == 0)
            return PillStyle.None;
        if (text.Contains("WIN") || text.Contains("JACKPOT") || text.Contains("CORRECT") || text.Contains("SOLVED") || text.Contains("BLACKJACK"))
            return PillStyle.Success;
        if (text.Contains("LOSS") || text.Contains("LOSE") || text.Contains("BUST") || text.Contains("WRONG") || text.Contains("FAIL"))
            return PillStyle.Muted;
        if (text.Contains("PUSH") || text.Contains("TIE") || text.Contains("DRAW"))
            return PillStyle.Warning;
        return PillStyle.Accent;
    }

    /// <summary>Whether a result is the one a declaration names: "GAME-OVER", or with * for any run of
    /// characters ("WIN-*", "*LTTR"), whatever the case.</summary>
    public static bool Matches(string pattern, string result)
    {
        pattern = (pattern ?? "").Trim();
        if (pattern.Length == 0)
            return false;
        string regex = $"^{System.Text.RegularExpressions.Regex.Escape(pattern).Replace(@"\*", ".*")}$";
        return System.Text.RegularExpressions.Regex.IsMatch((result ?? "").Trim(), regex,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }

    /// <summary>The styles a declaration (log.styles) may name.</summary>
    public static readonly string[] StyleNames = ["success", "warning", "error", "muted", "accent", "none"];

    /// <summary>The style a declaration names: one of <see cref="StyleNames"/>.</summary>
    public static bool TryStyle(string name, out PillStyle style)
    {
        switch ((name ?? "").Trim().ToLowerInvariant())
        {
            case "success":
                style = PillStyle.Success;
                return true;
            case "warning":
                style = PillStyle.Warning;
                return true;
            case "error":
                style = PillStyle.Danger;
                return true;
            case "muted":
                style = PillStyle.Muted;
                return true;
            case "accent":
                style = PillStyle.Accent;
                return true;
            case "none":
                style = PillStyle.None;
                return true;
            default:
                style = PillStyle.None;
                return false;
        }
    }

    /// <summary>The value a result is filtered by: what the game declared for it (log.outcome, "DUEL WIN" to
    /// "WIN"), else the result itself, in capitals.</summary>
    public static string OutcomeOf(LogSpec spec, string raw)
    {
        if (spec.Outcome != null)
            return spec.Outcome(raw);
        foreach (KeyValuePair<string, string> declared in spec.Outcomes)
            if (Matches(declared.Key, raw))
                return (declared.Value ?? "").Trim().ToUpperInvariant();
        return (raw ?? "").Trim().ToUpperInvariant();
    }

    /// <summary>The colour of a result: the first declared style (log.styles) that names the result as the log
    /// has it or as it is filtered, else by the words in it (<see cref="DefaultStyle"/>).</summary>
    public static PillStyle StyleOf(LogSpec spec, string raw)
    {
        string outcome = OutcomeOf(spec, raw);
        if (spec.ResultStyle != null)
            return spec.ResultStyle(outcome);
        foreach (KeyValuePair<string, string> declared in spec.Styles)
            if ((Matches(declared.Key, raw) || Matches(declared.Key, outcome)) && TryStyle(declared.Value, out PillStyle style))
                return style;
        return DefaultStyle(outcome);
    }

    /// <summary>The log page; null when the host has no log.</summary>
    public static UIElement Build(PageContext ctx)
    {
        LogSpec spec = ctx.Spec.Log;
        // The log is read on another thread: a project's whole log folder took the window's thread with it at every
        // open and after every round. A log that is there in a moment is shown at once, as before, and a host
        // without a log (null) leaves the page out; a slower one comes in when it is read.
        List<LogEntry> first = null;
        bool firstIn = false, noLog = false;
        Action<List<LogEntry>> fill = null;
        Read(ctx, read =>
        {
            if (read == null)
                noLog = true;
            if (fill != null)
                fill(read ?? []);
            else
            {
                first = read;
                firstIn = true;
            }
        });
        if (noLog && fill == null)
            return null;

        string AllDates = Text.T("log.allDays");
        string AllResults = Text.T("log.allResults");
        string AllPlatforms = Text.T("log.allPlatforms");
        Func<string, string> outcome = r => OutcomeOf(spec, r);

        var root = new DockPanel { Margin = new Thickness(16, 12, 16, 12) };
        var entries = new ReplaceableRows<LogEntry>(first ?? []);
        ICollectionView view = CollectionViewSource.GetDefaultView(entries);
        // Until the first read is in, the table says so instead of "nothing yet".
        bool reading = !firstIn;
        // While the dropdowns are filled again; the list is filtered once, afterwards.
        bool filling = false;

        var search = new TextBox { ToolTip = Text.T("log.search.tip") };
        Ui.StyleInput(search);
        AutomationProperties.SetName(search, Text.T("log.search"));
        Grid searchHost = Ui.WithHint(search, Text.T("log.search"));

        ComboBox results = Ui.PlainCombo(Text.T("log.result"), AllResults);
        ComboBox platforms = Ui.PlainCombo(Text.T("log.platform"), new[] { AllPlatforms }.Concat(spec.Platforms).ToArray());
        ComboBox dates = Ui.PlainCombo(Text.T("log.day"), AllDates);

        Button reload = Ui.IconButton(Icons.Refresh, Icons.Font, Text.T("log.reload"));
        reload.Margin = new Thickness(8, 0, 0, 0);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        buttons.Children.Add(reload);
        if (!string.IsNullOrEmpty(spec.Folder))
        {
            // The folder, as on a path field.
            Button openFolder = Ui.IconButton(Icons.Folder, Icons.Font, Text.T("log.openFolder"));
            openFolder.Margin = new Thickness(6, 0, 0, 0);
            // Beside Streamer.bot, where the watcher and the settings action look: the declared "Chat Games/Logs" as
            // it is was taken from the process's current directory, which a file dialog moves (Export, Import).
            openFolder.Click += (sender, e) => Web.OpenFolder(spec.FullFolder ?? spec.Folder, ctx.Log, ctx.Spec.LogPrefix);
            buttons.Children.Add(openFolder);
        }
        var searchRow = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Right);
        searchRow.Children.Add(buttons);
        searchRow.Children.Add(searchHost);

        Grid filters = Ui.Row(results, platforms, dates);
        filters.Margin = new Thickness(0, 8, 0, 0);
        var toolbar = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        toolbar.Children.Add(searchRow);
        toolbar.Children.Add(filters);

        var grid = new DataGrid
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            CanUserAddRows = false,
            CanUserDeleteRows = false,
            SelectionMode = DataGridSelectionMode.Single,
            SelectionUnit = DataGridSelectionUnit.FullRow,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            RowHeaderWidth = 0,
            ItemsSource = view,
            FontSize = 12,
            Background = new SolidColorBrush(Theme.ContentBg),
            RowBackground = new SolidColorBrush(Theme.ContentBg),
            Foreground = Theme.LabelFg,
            BorderBrush = new SolidColorBrush(Theme.Line),
            BorderThickness = new Thickness(1),
            HorizontalGridLinesBrush = new SolidColorBrush(Theme.Line),
            ColumnHeaderStyle = Ui.HeaderStyle()
        };

        Ui.StyleSelection(grid);
        var cellText = new Style(typeof(TextBlock));
        cellText.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(6, 4, 6, 4)));
        cellText.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        // fitWidth: the columns stay within the table, the last one taking what the others leave (the box under
        // the list shows the whole line); without it they are as wide as their contents, under a scrollbar.
        bool fit = spec.FitWidth == true;
        if (fit)
            TableWidth.Trim(cellText);
        grid.Columns.Add(TextColumn(Text.T("log.time"), new Binding("Timestamp") { Converter = new TimeText() }, cellText));
        grid.Columns.Add(ResultColumn(r => StyleOf(spec, r)));
        List<LogColumn> columns = spec.Columns.Count > 0 ? spec.Columns : [new(Text.T("log.user"), "User"), new(Text.T("log.platform"), "Platform")];
        foreach (LogColumn column in columns)
            grid.Columns.Add(TextColumn(ctx.Worded(column.Header), new Binding { Converter = new FieldReader(column.Field) }, cellText));
        if (fit)
        {
            grid.Columns[grid.Columns.Count - 1].Width = new DataGridLength(1, DataGridLengthUnitType.Star);
            TableWidth.KeepWithin(grid);
        }

        var empty = new TextBlock
        {
            FontSize = 12,
            Foreground = Theme.MutedFg,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(24),
            IsHitTestVisible = false
        };
        var gridHost = new Grid();
        gridHost.Children.Add(grid);
        gridHost.Children.Add(empty);

        var details = new TextBox
        {
            Height = 44,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 8, 0, 0),
            FontSize = 12,
            ToolTip = Text.T("log.line.tip")
        };
        Ui.StyleColors(details);
        AutomationProperties.SetName(details, Text.T("log.line"));

        DockPanel.SetDock(toolbar, Dock.Top);
        root.Children.Add(toolbar);
        if (!string.IsNullOrEmpty(spec.WriteLogKey))
        {
            string T(string declared) => ctx.Worded(declared);
            // Its help follows the user's choice like a declared field's: a tooltip, or a line under the switch.
            string writeHelp = T(spec.WriteLogHelp);
            bool helpLine = SchemaPage.HelpLines(ctx) && !string.IsNullOrWhiteSpace(writeHelp);
            CheckBox writeLog = ctx.Fields.Toggle(T(spec.WriteLogLabel), spec.WriteLogKey, helpLine ? null : writeHelp);
            writeLog.Margin = new Thickness(0, 10, 0, 0);
            // The customise mode has no Save: a switch flipped there would be dropped with the next rebuild.
            if (ctx.Customizing)
                writeLog.IsEnabled = false;
            FrameworkElement writeRow = helpLine ? SchemaPage.HelpUnder(ctx, writeLog, writeHelp) : writeLog;
            // Named like a schema page's fields, so the search and the tour find the switch.
            ctx.Parts.Elements[spec.WriteLogKey] = writeRow;
            DockPanel.SetDock(writeRow, Dock.Bottom);
            root.Children.Add(writeRow);
        }
        DockPanel.SetDock(details, Dock.Bottom);
        root.Children.Add(details);
        root.Children.Add(gridHost);

        void ApplyFilter()
        {
            string query = search.Text.Trim().ToLowerInvariant();
            string result = results.SelectedItem as string ?? AllResults;
            string where = platforms.SelectedItem as string ?? AllPlatforms;
            string day = dates.SelectedItem as string ?? AllDates;

            // Set anew, it filters the list anew.
            view.Filter = o =>
            {
                if (!(o is LogEntry x))
                    return false;
                if (result != AllResults && !string.Equals(outcome(x.Result), result.ToUpperInvariant(), StringComparison.OrdinalIgnoreCase))
                    return false;
                if (where != AllPlatforms && !string.Equals(x.Platform, where, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (day != AllDates && x.Timestamp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) != day)
                    return false;
                if (query.Length > 0 && !x.SearchBlob.Contains(query))
                    return false;
                return true;
            };
            empty.Text = reading ? Text.T("log.reading")
                : entries.Count == 0 ? (spec.EmptyText != null ? ctx.Worded(spec.EmptyText) : Text.T("log.nothingYet")) : Text.T("log.noMatch");
            empty.Visibility = view.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        }

        void FillDates(string keep)
        {
            dates.Items.Clear();
            dates.Items.Add(AllDates);
            foreach (DateTime day in entries.Where(x => x.Timestamp != DateTime.MinValue).Select(x => x.Timestamp.Date).Distinct().OrderByDescending(d => d))
                dates.Items.Add(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            dates.SelectedItem = keep != null && dates.Items.Contains(keep) ? keep : AllDates;
        }

        // A game that declares no results offers the ones its log holds, so they are filled again with every
        // reload: a log that was empty when the window opened gets its results with the first round.
        void FillResults(string keep)
        {
            results.Items.Clear();
            results.Items.Add(AllResults);
            foreach (string option in spec.Results.Count > 0
                ? spec.Results
                : entries.Select(e => outcome(e.Result)).Where(r => r.Length > 0).Distinct().OrderBy(r => r).Select(Title))
                results.Items.Add(option);
            results.SelectedItem = keep != null && results.Items.Contains(keep) ? keep : AllResults;
        }

        grid.SelectionChanged += (sender, e) => details.Text = grid.SelectedItem is LogEntry picked ? picked.Raw ?? "" : "";
        search.TextChanged += (sender, e) => ApplyFilter();
        results.SelectionChanged += (sender, e) => { if (!filling) ApplyFilter(); };
        platforms.SelectionChanged += (sender, e) => ApplyFilter();
        dates.SelectionChanged += (sender, e) => { if (!filling) ApplyFilter(); };
        // The newest read wins: one that comes in after a later one was asked for is dropped.
        int asked = 0;
        // The log was written to while another page was in front: it is read when this one is shown.
        bool outdated = false;
        void Reload()
        {
            outdated = false;
            int mine = ++asked;
            Read(ctx, reloaded => { if (mine == asked) Show(reloaded ?? []); }, hold: false);
        }
        void Show(List<LogEntry> reloaded)
        {
            reading = false;
            string keepDay = dates.SelectedItem as string;
            string keepResult = results.SelectedItem as string;
            // The log is read again by itself while a round runs in chat: the picked entry, found again by its
            // raw line, and its detail line stay. So does the place being read: the grid keeps its offset, which counts
            // rows, and the newest line is the first row, so every line a round adds pushed the rows down by one.
            // The entry at the top of the grid is found again and put back there. At the very top nothing is held:
            // new lines show as they come.
            string keepRaw = (grid.SelectedItem as LogEntry)?.Raw;
            var viewer = grid.Template?.FindName("DG_ScrollViewer", grid) as ScrollViewer;
            int top = viewer != null && viewer.CanContentScroll ? (int)viewer.VerticalOffset : 0;
            string topRaw = top > 0 && top < grid.Items.Count ? (grid.Items[top] as LogEntry)?.Raw : null;
            filling = true;
            try
            {
                entries.ReplaceAll(reloaded);
                FillDates(keepDay);
                FillResults(keepResult);
            }
            finally
            {
                filling = false;
            }
            ApplyFilter();
            LogEntry again = string.IsNullOrEmpty(keepRaw) ? null : view.OfType<LogEntry>().FirstOrDefault(x => x.Raw == keepRaw);
            grid.SelectedItem = again;
            if (again == null)
                details.Text = "";
            int now = RowOf(grid.Items, topRaw, top);
            if (now >= 0)
                viewer.ScrollToVerticalOffset(now);
        }
        reload.Click += (sender, e) => Reload();
        Follow(root, spec, ctx, () =>
        {
            if (root.IsVisible)
                Reload();
            else
                outdated = true;
        });
        root.IsVisibleChanged += (sender, e) => { if (outdated && root.IsVisible) Reload(); };

        FillDates(null);
        FillResults(null);
        ApplyFilter();
        // The first read, when it is still on its way.
        fill = read => { if (asked == 0) Show(read); };
        return root;
    }

    /// <summary>Reads the log on another thread and hands <paramref name="then"/> the entries, newest first, on the
    /// window's thread: at once when the read is quick, else when it is done. Null: the host has no log. A read
    /// that fails is logged and handed over as no entries. Without <paramref name="hold"/> the window's thread does not
    /// wait for a quick one either.</summary>
    private static void Read(PageContext ctx, Action<List<LogEntry>> then, bool hold = true) =>
        Patient.Ask(() => { IEnumerable<LogEntry> read = ctx.Hooks.ReadLog(); return read == null ? null : NewestFirst(read).ToList(); }, (read, failed) =>
        {
            if (failed != null)
            {
                ctx.Log.Warn($"{ctx.Spec.LogPrefix} Log could not be read: {failed.Message}");
                read = [];
            }
            then(read);
        }, waiting: null, hold);

    /// <summary>Calls <paramref name="reload"/> whenever a file in the log's folder changes, so a round played in chat
    /// shows up without the reload button.</summary>
    private static void Follow(FrameworkElement page, LogSpec spec, PageContext ctx, Action reload)
    {
        if (spec.FullFolder != null)
            FollowFolder(page, spec.FullFolder, string.IsNullOrWhiteSpace(spec.Files) ? "*" : spec.Files, 600, true, ctx, "The log", reload);
    }

    /// <summary>Calls <paramref name="changed"/> shortly after a file of the folder was written, created or renamed.
    /// Writes come in bursts, so a short timer gathers them: it counts from the last write
    /// (<paramref name="fromLastWrite"/>) or from the first. A folder that is not there yet (no log written so
    /// far) is looked for every few seconds. Everything stops with the page or the window.</summary>
    internal static void FollowFolder(FrameworkElement page, string folder, string files, int settleMs, bool fromLastWrite, PageContext ctx, string what, Action changed)
    {
        System.IO.FileSystemWatcher watcher = null;
        var settle = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(settleMs) };
        settle.Tick += (sender, e) =>
        {
            settle.Stop();
            try
            {
                changed();
            }
            // A timer's tick, and the reload it runs asks the project: whatever it throws is logged.
            catch (Exception ex)
            {
                ctx.Log?.Warn($"{ctx.Spec.LogPrefix} {what} could not be read again: {ex.Message}");
            }
        };
        Dispatcher dispatcher = page.Dispatcher;
        // The watcher calls this on a thread of its own, where nothing catches what escapes: that would take
        // Streamer.bot down with it. All it does is hand the change to the window's thread.
        void Changed(object sender, System.IO.FileSystemEventArgs e)
        {
            try
            {
                dispatcher.BeginInvoke(new Action(() =>
                {
                    if (fromLastWrite)
                        settle.Stop();
                    if (!settle.IsEnabled)
                        settle.Start();
                }));
            }
            // The watcher's own thread, which nothing else guards: an escape would take Streamer.bot down.
            catch (Exception)
            {
            }
        }
        bool Start()
        {
            if (!System.IO.Directory.Exists(folder))
                return false;
            try
            {
                watcher = new System.IO.FileSystemWatcher(folder, files)
                {
                    NotifyFilter = System.IO.NotifyFilters.LastWrite | System.IO.NotifyFilters.FileName | System.IO.NotifyFilters.Size
                };
                watcher.Changed += Changed;
                watcher.Created += Changed;
                watcher.Renamed += Changed;
                watcher.EnableRaisingEvents = true;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is System.IO.IOException || ex is NotSupportedException
                || ex is System.Security.SecurityException)
            {
                ctx.Log?.Warn($"{ctx.Spec.LogPrefix} {what} folder is not followed: {ex.Message}");
                watcher = null;
            }
            return true;
        }
        var look = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        look.Tick += (sender, e) =>
        {
            if (Start())
            {
                look.Stop();
                settle.Start();
            }
        };
        // The page going (a rebuild) and the window closing both end it. Unloaded alone missed the close: WPF queues
        // it, and the window's thread shuts its dispatcher down before the queue is run, so every window closed left
        // its watcher on the folder, holding the whole window.
        EventHandler closing = null;
        bool stopped = true;
        void Begin()
        {
            stopped = false;
            if (!Start())
                look.Start();
            dispatcher.ShutdownStarted += closing;
        }
        void Stop()
        {
            stopped = true;
            look.Stop();
            settle.Stop();
            if (watcher != null)
            {
                watcher.EnableRaisingEvents = false;
                watcher.Dispose();
                watcher = null;
            }
            dispatcher.ShutdownStarted -= closing;
        }
        closing = (sender, e) => Stop();
        Begin();
        page.Unloaded += (sender, e) => Stop();
        // Windows unloads a window's elements and loads them again when its theme changes: the page is still
        // there, so it is followed again, and read once for what was written meanwhile.
        page.Loaded += (sender, e) =>
        {
            if (stopped)
            {
                Begin();
                settle.Start();
            }
        };
    }

    /// <summary>The entries with the newest first. The host hands them over in the order they were written (the
    /// settings action: file by file, line by line) and a time has whole seconds, so a round's end writes several
    /// lines of one second. The sort keeps the order it is given for equal times: given the other way round, the
    /// last of them is the first row, as in every other second.</summary>
    private static IEnumerable<LogEntry> NewestFirst(IEnumerable<LogEntry> read) => read.Reverse().OrderByDescending(x => x.Timestamp);

    /// <summary>The row that holds the entry with this raw line, or -1. Two entries can read the same (a line
    /// without a time): the one nearest to where it was is meant.</summary>
    public static int RowOf(System.Collections.IList rows, string raw, int was)
    {
        if (string.IsNullOrEmpty(raw))
            return -1;
        int found = -1;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i] is LogEntry entry && entry.Raw == raw && (found < 0 || Math.Abs(i - was) < Math.Abs(found - was)))
                found = i;
        return found;
    }

    // "WIN" reads "Win"; every part of "GAME-OVER" or "CP_START" gets its capital: "Game-Over", "Cp_Start".
    private static string Title(string upper)
    {
        char[] chars = upper.ToLowerInvariant().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (i == 0 || chars[i - 1] == '-' || chars[i - 1] == '_' || chars[i - 1] == ' ')
                chars[i] = char.ToUpperInvariant(chars[i]);
        return new string(chars);
    }

    private static DataGridTextColumn TextColumn(string header, Binding binding, Style element)
    {
        return new DataGridTextColumn
        {
            Header = header,
            Binding = binding,
            Width = DataGridLength.Auto,
            MinWidth = 50,
            ElementStyle = element
        };
    }

    private static DataGridTemplateColumn ResultColumn(Func<string, PillStyle> style)
    {
        var converter = new ResultPill(style);
        var pill = new FrameworkElementFactory(typeof(Border));
        pill.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        pill.SetValue(Border.PaddingProperty, new Thickness(7, 1, 7, 2));
        pill.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 3, 6, 3));
        pill.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        pill.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        pill.SetBinding(Border.BackgroundProperty, new Binding("Result") { Converter = converter, ConverterParameter = "background" });
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetValue(TextBlock.FontSizeProperty, 11.0);
        text.SetBinding(TextBlock.TextProperty, new Binding("Result") { Converter = converter, ConverterParameter = "text" });
        text.SetBinding(TextBlock.ForegroundProperty, new Binding("Result") { Converter = converter, ConverterParameter = "foreground" });
        pill.AppendChild(text);
        return new DataGridTemplateColumn
        {
            Header = Text.T("log.result"),
            CellTemplate = new DataTemplate { VisualTree = pill },
            Width = DataGridLength.Auto,
            MinWidth = 90,
            SortMemberPath = "Result"
        };
    }

    // A line without a time that can be read (LogEntry.Parse leaves DateTime.MinValue) has an empty Time cell, not
    // 0001-01-01 00:00:00; the column still sorts by the time itself.
    private sealed class TimeText : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is DateTime time && time != DateTime.MinValue ? time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : "";
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    private sealed class FieldReader : IValueConverter
    {
        private readonly string _field;
        public FieldReader(string field)
        {
            _field = field;
        }
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => (value as LogEntry)?.Field(_field) ?? "";
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    private sealed class ResultPill : IValueConverter
    {
        // By the result as the log has it.
        private readonly Func<string, PillStyle> _style;

        public ResultPill(Func<string, PillStyle> style)
        {
            _style = style;
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string raw = (value as string ?? "").Trim();
            string part = parameter as string;
            if (part == "text")
            {
                if (raw.Length == 0)
                    return "";
                string shown = raw.ToUpperInvariant() == raw ? Title(raw) : raw;
                return shown;
            }
            (Color Background, Color Foreground) colours = Ui.PillColours(_style(raw));
            return new SolidColorBrush(part == "background" ? colours.Background : colours.Foreground);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
