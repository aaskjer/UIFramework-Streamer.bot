using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// The window: rail, header, pages, footer, saving, theme switch, reopen loop. One instance per call to
/// <see cref="Run"/>; the static gate keeps one window per settings file across hosts and instances.
/// </summary>
public sealed class Shell
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, Window> OpenWindows = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> Claimed = new(StringComparer.OrdinalIgnoreCase);

    private readonly WindowSpec _spec;
    private readonly IHostLog _log;
    private readonly IHostHooks _hooks;
    private readonly SettingsStore _store;
    private readonly string _gateKey;

    private Window _window;
    private volatile bool _shuttingDown;
    // What went wrong, for the red "i" in the header: the schema's problems and what failed while the window was open.
    private readonly ProblemList _problems;
    // Lists in files of their own that could not be read when the window opened: they show their defaults, so they
    // are never written from this window.
    private readonly HashSet<string> _unreadableLists = new(StringComparer.Ordinal);

    /// <summary>Whether the keys held make a shortcut of the window's (Ctrl+S, Ctrl+F, Ctrl+1): Ctrl without Alt.
    /// AltGr is Ctrl+Alt to Windows, and types a character: "{" on a German keyboard, "@" on a Spanish one.</summary>
    public static bool IsShortcut(ModifierKeys held) =>
        (held & ModifierKeys.Control) != 0 && (held & ModifierKeys.Alt) == 0;
    // The status line of the window that is up, for an error a handler did not catch.
    private Action<string> _onError;
    private Action _onWaiting;
    private bool _busy;

    /// <summary>While the game is asked before a save (<see cref="Patient.Wait{T}"/>) the window paints, moves and
    /// answers Windows, but takes no clicks, no keys and no close: what the answer decides must not be overtaken.</summary>
    private void Busy(bool on)
    {
        _busy = on;
        Window window = _window;
        if (window == null)
            return;
        if (window.Content is UIElement content)
            content.IsHitTestVisible = !on;
        window.Cursor = on ? Cursors.Wait : null;
        if (on)
        {
            try
            {
                _onWaiting?.Invoke();
            }
            // Runs inside the wait for the project's answer, which must not break: whatever it throws stays here.
            catch (Exception)
            {
            }
        }
    }

    /// <summary>Set by a tool (the preview's -windowshots): instead of waiting for the user, the window photographs
    /// every page whole (rail, header, footer, the page at its full height) and closes. Never set in Streamer.bot.</summary>
    public static WindowCapture Capture;

    private Shell(WindowSpec spec, IHostLog log, IHostHooks hooks)
    {
        _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        _log = log ?? new NullLog();
        // A window that keeps a setting in a global of Streamer.bot talks to its host through a guard that lets no
        // such value out; whether the host has globals at all is known before the window resolves.
        _hooks = Globals.Guard(hooks ?? new NoHooks(), spec);
        spec.HostHasGlobals = _hooks.HasGlobals;
        if (string.IsNullOrWhiteSpace(spec.SettingsPath))
            throw new ArgumentException("WindowSpec.SettingsPath is required.");
        _store = new SettingsStore(spec.SettingsPath, spec.Defaults).WithAliases(spec.Aliases, spec.AliasFactors, spec.AliasesShared);
        _gateKey = Path.GetFullPath(spec.SettingsPath);
        _problems = new ProblemList(() => _spec.Problems);
    }

    /// <summary>A failure while the window is open: into Streamer.bot's log as an error, and under the red "i".</summary>
    private void Failed(string message)
    {
        _log.Error($"{_spec.LogPrefix} {message}");
        _problems.Add(message);
    }

    /// <summary>
    /// Opens the window and blocks until it is closed for good. A second call for the same settings file
    /// while a window is up fronts that window and returns false. <paramref name="pump"/>, when given, runs
    /// on the calling thread every 100 ms while the window is open and once after it closed: the stub uses it
    /// to apply what <see cref="IHostHooks.OnSaved"/> queued, because CPH calls belong to Streamer.bot's thread.
    /// </summary>
    public static bool Run(WindowSpec spec, IHostLog log, IHostHooks hooks, Action pump = null)
    {
        var shell = new Shell(spec, log, hooks);
        if (!shell.Claim())
            return false;
        try
        {
            shell.RunLoop(pump);
        }
        finally
        {
            shell.Release();
        }
        return true;
    }

    /// <summary>Closes the window that belongs to a settings file, without the unsaved-changes question. For
    /// the stub's Dispose: Streamer.bot recompiles or shuts down, and nobody is there to answer.</summary>
    public static void Close(string settingsPath)
    {
        Window window;
        lock (Gate)
            OpenWindows.TryGetValue(Path.GetFullPath(settingsPath), out window);
        if (window == null)
            return;
        try
        {
            window.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (window.Tag is Shell shell)
                    shell._shuttingDown = true;
                try
                {
                    window.Close();
                }
                // Close runs the window's own handlers: whatever they throw stays here.
                catch (Exception)
                {
                }
            }));
        }
        // Called from the stub's Dispose on Streamer.bot's thread: nothing may escape into it.
        catch (Exception)
        {
        }
    }

    private bool Claim()
    {
        Window open;
        lock (Gate)
        {
            if (Claimed.Add(_gateKey))
                return _owns = true;
            OpenWindows.TryGetValue(_gateKey, out open);
        }
        _log.Info($"{_spec.LogPrefix} The settings window is already open - brought it to the front instead of opening another.");
        open?.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (open.WindowState == WindowState.Minimized)
                open.WindowState = WindowState.Normal;
            open.Topmost = true;
            open.Topmost = false;
            open.Activate();
        }));
        return false;
    }

    // Whether this shell still holds the claim: the window thread lets go when its window closes, and Run's own
    // release afterwards must not take the claim of a window opened again in between.
    private bool _owns;

    private void Release()
    {
        lock (Gate)
        {
            if (!_owns)
                return;
            _owns = false;
            Claimed.Remove(_gateKey);
            // A window whose build failed before it was shown never closes: it would stay among those whose
            // tooltips wrap, with all it holds, until Streamer.bot ends.
            if (OpenWindows.TryGetValue(_gateKey, out Window window))
                Ui.UnwrapToolTips(window);
            OpenWindows.Remove(_gateKey);
        }
    }

    /// <summary>A WPF window needs a thread of its own in single-threaded apartment state, which the thread
    /// pool does not hand out.</summary>
    private void RunLoop(Action pump)
    {
        Task<ReleaseTag> update = Task.Run(() =>
        {
            LoaderSettings.KeepStableOnly();
            return Web.LatestReleaseOf(_spec.GitHubRepo, _spec.Version, LoaderSettings.StableOnly, _log, _spec.LogPrefix);
        });
        var thread = new Thread(() =>
        {
            try
            {
                try
                {
                    ShowWindow(update);
                }
                finally
                {
                    // The window is gone: the next open may claim it again, even while the pump below is still
                    // stuck in a game action that never returns.
                    Release();
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
            }
            // The window thread's entry: an escape here would take Streamer.bot down.
            catch (Exception ex)
            {
                _log.Error($"{_spec.LogPrefix} GUI thread error: {ex.Message}");
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        while (thread.IsAlive)
        {
            pump?.Invoke();
            Thread.Sleep(100);
        }
        thread.Join();
        pump?.Invoke();
    }

    /// <summary>The size a window opens with: the one its layout file keeps (<see cref="LayoutFile.WindowSize"/>), else
    /// the one the project declares. A kept size is never smaller than the window's least, nor larger than
    /// <paramref name="screen"/>: a smaller screen than the one it was kept on, a hand edit. The preview's screenshots
    /// take the project's.</summary>
    public static Size OpeningSize(WindowSpec spec, LayoutFile layout, Size screen)
    {
        Size? kept = Capture == null ? layout?.WindowSize : null;
        if (kept is not Size size)
            return new Size(spec.Width, spec.Height);
        return new Size(Math.Max(spec.MinWidth, Math.Min(size.Width, Math.Min(screen.Width, spec.MaxWidth))), Math.Max(spec.MinHeight, Math.Min(size.Height, screen.Height)));
    }

    /// <summary>The room a window has: the work area where there is one screen, all screens together where there
    /// are more, since the window opens on the one with the mouse.</summary>
    public static Size ScreenRoom()
    {
        bool one = Math.Abs(SystemParameters.VirtualScreenWidth - SystemParameters.PrimaryScreenWidth) < 1
            && Math.Abs(SystemParameters.VirtualScreenHeight - SystemParameters.PrimaryScreenHeight) < 1;
        return one ? SystemParameters.WorkArea.Size : new Size(SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
    }

    /// <summary>Puts the size a window closed with into its layout, in whole pixels, to open with it next time; the
    /// project's own size is left out, so the layout keeps none. False where the layout says that already.</summary>
    public static bool Keep(WindowSpec spec, LayoutFile layout, Size closed, bool maximized)
    {
        var size = new Size(Math.Round(closed.Width), Math.Round(closed.Height));
        bool declared = size.Width == Math.Round(spec.Width) && size.Height == Math.Round(spec.Height);
        Size? wanted = declared && !maximized ? null : size;
        if (Nullable.Equals(layout.WindowSize, wanted) && layout.WindowMaximized == maximized)
            return false;
        layout.WindowSize = wanted;
        layout.WindowMaximized = maximized;
        return true;
    }

    /// <summary>Puts the place a window closed at into its layout, where it was moved or resized since it opened. One left
    /// alone keeps what the layout says: a window moved back onto a monitor, or to the middle of the screen, returns to
    /// its place once the monitor it was on is there again. False where nothing changes.</summary>
    public static bool KeepPlace(LayoutFile layout, Rect opened, Rect closed)
    {
        static bool Same(double a, double b) => Math.Abs(a - b) < 1;
        if (opened.IsEmpty || closed.IsEmpty
            || (Same(opened.X, closed.X) && Same(opened.Y, closed.Y) && Same(opened.Width, closed.Width) && Same(opened.Height, closed.Height)))
            return false;
        var place = new Point(Math.Round(closed.X), Math.Round(closed.Y));
        if (layout.WindowPlace == place)
            return false;
        layout.WindowPlace = place;
        return true;
    }

    /// <summary>The window as the project declares it, beside the layout file (<see cref="LayoutDefault"/>): written
    /// when the window opens and after a rebuild outside the customise mode, where its text changed.</summary>
    private void WriteDeclaredLayout(LayoutFile layout)
    {
        if (_spec.DeclaredLayout == null || string.IsNullOrEmpty(_spec.SettingsPath))
            return;
        string problem = LayoutDefault.Write(layout.Folder, _spec.DeclaredLayout);
        if (problem != null)
            _log.Warn($"{_spec.LogPrefix} {LayoutDefault.FileName} not written: {problem}");
    }

    /// <summary>The settings file as it is now. A damaged one that could not be kept as .broken is logged: the next
    /// save writes over the only copy.</summary>
    private SettingsLoad LoadSettings()
    {
        SettingsLoad loaded = _store.Load();
        if (loaded.NotKept != null)
            _log.Warn($"{_spec.LogPrefix} {Path.GetFileName(_spec.SettingsPath)} is damaged and could not be kept as "
                + $"{Path.GetFileName(_store.BrokenPath)} ({loaded.NotKept}); the next save writes over it.");
        return loaded;
    }

    /// <summary>What the dialog says of a settings file that could not be read.</summary>
    private static string DamagedText(SettingsLoad loaded, string fileName) =>
        Text.T("dialog.damaged.text", loaded.Damaged) +
        (loaded.FromBackup ? Text.T("dialog.damaged.backup", fileName) : Text.T("dialog.damaged.defaults")) +
        (loaded.NotKept == null ? Text.T("dialog.damaged.kept", fileName) : Text.T("dialog.damaged.notKept", fileName, loaded.NotKept));

    private void ShowWindow(Task<ReleaseTag> update)
    {
        // A mistake in one handler (a click, a timer) is logged and the window stays, with what the user typed.
        Dispatcher.CurrentDispatcher.UnhandledException += (s, e) =>
        {
            Failed($"{e.Exception.GetType().Name} in the window: {e.Exception.Message}");
            try
            {
                _onError?.Invoke(e.Exception.Message);
            }
            // Inside the dispatcher's own handler, where an escape would end the window: whatever it throws stays here.
            catch (Exception)
            {
            }
            e.Handled = true;
        };
        string fileName = Path.GetFileName(_spec.SettingsPath);
        // Nothing saved yet, neither the file nor the .bak of one: the one time the values of the version before
        // this window are looked for (further down, once the settings are resolved).
        bool neverSaved = !File.Exists(_spec.SettingsPath) && !File.Exists(_store.BackupPath);
        SettingsLoad loaded;
        try
        {
            loaded = LoadSettings();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            _log.Warn($"{_spec.LogPrefix} {fileName} could not be opened: {ex.Message}");
            MessageBox.Show(Text.T("dialog.notOpened.text", fileName, ex.Message), Text.T("dialog.notOpened.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (loaded.Damaged != null)
            MessageBox.Show(DamagedText(loaded, fileName), Text.T("dialog.damaged.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
        else if (loaded.FromBackup)
        {
            // The file is gone beside its .bak: the window shows the .bak, which the project reads as well, and says
            // so under the red "i" instead of in a dialog, as nothing is damaged. The next save writes the file.
            _log.Warn($"{_spec.LogPrefix} {fileName} is missing; the window shows {fileName}.bak, as the project reads it. The next save writes {fileName} again.");
            _problems.Add(Text.T("settings.fromBackup", fileName));
        }

        JObject settings = loaded.Settings;
        // Resolved once more, on this thread: the texts are kept per window thread (Text), so two windows in
        // different languages keep theirs. It costs a few milliseconds of the few hundred the window takes to open.
        if (_spec.Schema != null)
            Entry.Prepare(_spec, _spec.Schema);
        LayoutFile layout = _spec.Layout ?? LayoutFile.Load(_spec.SettingsPath, _spec.FilesBeside);
        _spec.Layout = layout;
        WriteDeclaredLayout(layout);
        if (layout.Problem != null)
        {
            _log.Warn($"{_spec.LogPrefix} {LayoutFile.FileName}: {layout.Problem}");
            _problems.Add($"{LayoutFile.FileName}: {layout.Problem}");
        }
        layout.ApplyTheme();
        if (_spec.Locked)
            // A locked window keeps the game's look.
            Theme.AccentOverride = null;
        // Values kept in files of their own (a word bank, a question list) come in after the settings file.
        Sidecars.Load(settings, _spec.ResolvedSettings, _spec.SettingsPath, _log, _spec.LogPrefix, _unreadableLists);
        foreach (string key in _unreadableLists)
        {
            // The list's own tooltip in the window's language, after which list and which file it is.
            Setting list = _spec.ResolvedSettings.FirstOrDefault(s => s.Key == key);
            string listFile = list != null ? $" ({System.IO.Path.GetFileName(Sidecars.PathOf(list, _spec.SettingsPath))})" : "";
            _problems.Add($"'{list?.Label ?? key}'{listFile}: {Text.T("list.unreadable")}");
        }
        // And the values kept in globals of Streamer.bot, asked of the host. What an older file holds under such a
        // key is not shown, and goes with the next save.
        Globals.Load(settings, _spec.ResolvedSettings, _hooks);
        // The actions of Streamer.bot the window watches (window.actions): asked once now, so the first build shows
        // what holds, and then about once a second until the window closes.
        var watch = new ActionWatch(_spec.Actions, _hooks);
        if (watch.Any)
            watch.Take(watch.Ask());
        var watching = new CancellationTokenSource();
        Action actionsChanged = null;
        // What the version before this window kept in its action (window.adopt), read once per open. Every build puts
        // it into the fields until a settings file is written. Read on another thread: through Streamer.bot's actions
        // and its last backups it took the window a second and more to appear. Values there in a moment are in the
        // first build, as before; later ones go into the fields when they come, but not into one the user changed.
        Adopted adopted = null;
        bool adoptedLogged = false;
        Action<Adopted> adoptedLate = null;
        if (neverSaved && _spec.Adopt.Count > 0)
        {
            // What the read needs, apart from the spec: a rebuild resolves the settings again, in place.
            var asked = new WindowSpec { LogPrefix = _spec.LogPrefix };
            asked.Adopt.AddRange(_spec.Adopt);
            asked.AdoptExcept.AddRange(_spec.AdoptExcept);
            asked.ResolvedSettings.AddRange(_spec.ResolvedSettings);
            Patient.Ask(() => Adoption.Read(asked, Adoption.Folder, _log), (read, failed) =>
            {
                if (adoptedLate != null)
                    adoptedLate(read);
                else
                    adopted = read;
            });
        }

        // The size it had when it last closed, or the one typed into the customise mode's bar; the project's where the
        // layout file keeps none.
        Size opening = OpeningSize(_spec, layout, ScreenRoom());
        var window = new Window
        {
            Title = _spec.Title + Text.T("title.settings"),
            Width = opening.Width,
            Height = opening.Height,
            MinWidth = _spec.MinWidth,
            MaxWidth = _spec.MaxWidth,
            MinHeight = _spec.MinHeight,
            FontSize = 13,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = new SolidColorBrush(Theme.ContentBg),
            Tag = this
        };
        // Where it was closed, while a monitor shows it there; else in the middle of the screen.
        if (Capture == null && WindowPlace.Opening(layout.WindowPlace, opening, WindowPlace.Monitors()) is Point place)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = place.X;
            window.Top = place.Y;
        }
        bool widthLimited = !double.IsPositiveInfinity(_spec.MaxWidth);
        if (widthLimited)
            WindowPlace.NoMaximize(window);
        else if (Capture == null && layout.WindowMaximized)
            window.WindowState = WindowState.Maximized;
        // The size to keep, read while the window still has one: its size before it was made larger or smaller,
        // where it is maximized or minimized.
        Rect openedAt = Rect.Empty, closingAt = Rect.Empty;
        window.ContentRendered += (s, e) => openedAt = window.RestoreBounds;
        bool closingMaximized = false;
        Ui.WrapToolTips(window);
        lock (Gate)
            OpenWindows[_gateKey] = window;

        var iconHolder = new Image();
        Web.LoadImageAsync(iconHolder, _spec.LogoUrl, source => window.Icon = source);

        // What the content hands up to the window: the window stays, its content is rebuilt in place after a
        // layout change in the customise mode, a theme switch or a reset, on the same page and scroll position.
        bool closeConfirmed = false;
        // While the window waits for the game's check before a save it takes no keys (see Busy). Registered once
        // and first, so it comes before the shortcuts of every rebuild.
        window.PreviewKeyDown += (s, e) => { if (_busy) e.Handled = true; };
        window.PreviewTextInput += (s, e) => { if (_busy) e.Handled = true; };
        // The tab each page had open is kept while the window is (a rebuild); a window opened anew starts on each
        // page's first tab.
        _spec.ShownTabs.Clear();
        Func<int> changes = () => 0;
        Func<(string Id, double Offset)> currentPage = () => (null, 0);
        double? keepOffset = null;
        // What a list in a file of its own showed unsaved when Reset all ran: the next build puts it back.
        JObject keepUnsaved = null;
        DispatcherTimer rainbowTimer = null;
        KeyEventHandler keyHandler = null;
        bool captureStarted = false;
        // The tour, while it is up; the shell's shortcuts wait for it. StartTour is set by every build.
        Tour tour = null;
        Action startTour = null;
        // The red "i": its panel, and the listener that shows the button when something new goes wrong.
        Action openProblems = null;
        Action problemsChanged = null;

        void Rebuild(string pageId)
        {
            (string Id, double Offset) shown = currentPage();
            if (pageId == null)
                pageId = shown.Id;
            keepOffset = pageId == shown.Id ? shown.Offset : (double?)null;
            if (_spec.Schema != null)
                Entry.Prepare(_spec, _spec.Schema);
            layout = _spec.Layout ?? LayoutFile.Load(_spec.SettingsPath, _spec.FilesBeside);
            _spec.Layout = layout;
            WriteDeclaredLayout(layout);
            layout.ApplyTheme();
            if (_spec.Locked)
                Theme.AccentOverride = null;
            _spec.ReopenPageId = pageId;
            Build();
        }

        void Build()
        {
            tour?.End();
            rainbowTimer?.Stop();
            rainbowTimer = null;
            Theme.IsRainbow = false;
            window.Title = _spec.Title + Text.T("title.settings");
            window.Background = new SolidColorBrush(Theme.ContentBg);

            var parts = new WindowParts { Actions = watch };
            JObject defaults = _spec.Defaults;
            var ctx = new PageContext
            {
                Spec = _spec,
                Settings = settings,
                Defaults = defaults,
                Parts = parts,
                Log = _log,
                Hooks = _hooks,
                Fields = new Fields(parts, settings, defaults, url => Web.OpenUrl(url, _log, _spec.LogPrefix)),
                RefreshPage = parts.Refresh,
                LiveSettings = () => settings,
                MenusOnDemand = true
            };
            var changeListeners = new List<Action>();
            ctx.OnAnyChange = changeListeners.Add;
            if (_spec.Locked)
                _spec.Customizing = false;
            bool customizing = _spec.Customizing && _spec.Schema != null;
            // The customise mode's undo lasts while the mode is on.
            if (!customizing)
                _spec.History = null;

            // ---- Pages ----
            var pages = new List<(PageSpec Spec, UIElement Page)>();
            foreach (PageSpec pageSpec in _spec.Pages)
            {
                UIElement page = null;
                try
                {
                    page = pageSpec.Build != null ? pageSpec.Build(ctx) : _hooks.BuildPage(pageSpec.Id, ctx);
                }
                // The project's code builds the page: whatever it throws, the page says why.
                catch (Exception ex)
                {
                    Failed($"Page '{pageSpec.Id}' could not be built: {ex.Message}");
                    page = Ui.Scroll(Ui.Note(Text.T("page.failed", ex.Message)));
                }
                if (page != null)
                    pages.Add((pageSpec, page));
            }
            if (pages.Count == 0)
                pages.Add((new PageSpec("empty", Text.T("page.none.title"), "⚙️", null), Ui.Scroll(Ui.Note(Text.T("page.none.text")))));
            foreach (Action wire in ctx.AfterBuild)
            {
                try
                {
                    wire();
                }
                // Wiring a page may run the project's code: whatever it throws is logged, and the window still opens.
                catch (Exception ex)
                {
                    _log.Warn($"{_spec.LogPrefix} Page wiring failed: {ex.Message}");
                    _problems.Add($"Page wiring failed: {ex.Message}");
                }
            }
            // A Hide or Show of the user's ends where the field's condition says the same with the saved values, and goes out
            // of the layout file.
            void SettleHidden()
            {
                if (!HiddenState.Settle(parts) || Capture != null)
                    return;
                try
                {
                    layout.Save();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    _log.Warn($"{_spec.LogPrefix} {LayoutFile.FileName} not written (which fields a condition shows again): {ex.Message}");
                }
            }
            SettleHidden();
            // A list whose file could not be read is not written, so it is not to be edited either: rows typed into it
            // were dropped by a save that said "Saved".
            foreach (string key in _unreadableLists)
                if (parts.Lists.TryGetValue(key, out ListEditor unread))
                {
                    unread.IsEnabled = false;
                    unread.ToolTip = Text.T("list.unreadable");
                    System.Windows.Controls.ToolTipService.SetShowOnDisabled(unread, true);
                }

            var pageHost = new Grid();
            foreach ((PageSpec Spec, UIElement Page) page in pages)
            {
                page.Page.Visibility = Visibility.Collapsed;
                pageHost.Children.Add(page.Page);
            }

            var pageTitle = new TextBlock
            {
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.LabelFg,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var rail = new Rail();
            int current = 0;
            // What the footer's button for the page does, drawn anew: set once the footer is built.
            Action drawPageButton = null;
            // ---- The groups of pages in the rail ----
            // A group's heading folds its pages away. Whether a group is folded is the user's, kept in the layout file
            // (groups.<id>.folded) whatever the window locks, like the theme. The group that holds the page shown is
            // never folded: going to a page unfolds its group, for good. The search and the tour unfold a group for
            // their time only (revealed). The customise mode shows every group, to arrange the pages in.
            var groupTitles = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (PageGroup group in _spec.RailGroups)
                groupTitles[group.Id] = group.Title;
            var headings = new Dictionary<string, Border>(StringComparer.Ordinal);
            var groupPages = new Dictionary<string, StackPanel>(StringComparer.Ordinal);
            var revealed = new HashSet<string>(StringComparer.Ordinal);
            bool touring = false;
            string GroupAt(int index) => index >= 0 && index < pages.Count && !pages[index].Spec.Bottom ? pages[index].Spec.Group : null;
            bool Folded(string group) => !customizing && layout.GroupFolded(group) && !revealed.Contains(group);
            void DrawGroups()
            {
                foreach (KeyValuePair<string, Border> heading in headings)
                {
                    bool folded = Folded(heading.Key), holdsShown = GroupAt(current) == heading.Key;
                    groupPages[heading.Key].Visibility = folded ? Visibility.Collapsed : Visibility.Visible;
                    Rail.Fold(heading.Value, folded, customizing || holdsShown);
                    if (!customizing)
                        heading.Value.ToolTip = Text.T(folded ? "rail.group.unfold" : holdsShown ? "rail.group.shown" : "rail.group.fold", groupTitles[heading.Key]);
                }
            }
            void KeepFolded(string group, bool folded)
            {
                if (layout.GroupFolded(group) == folded)
                    return;
                layout.SetGroup(group, "folded", folded ? (JToken)true : null);
                try
                {
                    layout.Save();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    _log.Warn($"{_spec.LogPrefix} {LayoutFile.FileName} not written (which groups are folded is not kept): {ex.Message}");
                }
            }
            void FoldGroup(string group, bool fold)
            {
                // The group of the page shown stays open, and so does every group while the window is customised.
                if (customizing || (fold && GroupAt(current) == group))
                    return;
                revealed.Remove(group);
                KeepFolded(group, fold);
                DrawGroups();
            }
            void ShowPage(int index)
            {
                current = index;
                string shownGroup = GroupAt(index);
                if (shownGroup != null && headings.ContainsKey(shownGroup))
                {
                    if (touring)
                        revealed.Add(shownGroup);
                    else
                        KeepFolded(shownGroup, false);
                }
                for (int i = 0; i < pages.Count; i++)
                {
                    pages[i].Page.Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
                    rail.Style(rail.Items[i], i == index);
                }
                if (headings.Count > 0)
                    DrawGroups();
                pageTitle.Text = pages[index].Spec.Title;
                drawPageButton?.Invoke();
                parts.Refresh(pages[index].Spec.Id);
            }

            var railTop = new StackPanel();
            var railBottom = new StackPanel();
            List<PageSpec> TopPages() => pages.Where(p => !p.Spec.Bottom).Select(p => p.Spec).ToList();
            // A group's heading and the panel of its pages under it, between two lines; made when its first page comes,
            // which is where the group sits in the rail.
            StackPanel GroupPanel(string id)
            {
                if (groupPages.TryGetValue(id, out StackPanel its))
                    return its;
                if (!groupTitles.ContainsKey(id))
                    groupTitles[id] = id;
                Border heading = rail.Heading(id, groupTitles[id], () => FoldGroup(id, !Folded(id)), fold => FoldGroup(id, fold));
                PageGroup declared = _spec.RailGroups.FirstOrDefault(g => g.Id == id);
                if (customizing && declared != null)
                    Customize.AttachGroup(ctx, declared, heading, TopPages);
                its = new StackPanel();
                headings[id] = heading;
                groupPages[id] = its;
                railTop.Children.Add(new Border
                {
                    BorderThickness = new Thickness(0, 1, 0, 1),
                    BorderBrush = new SolidColorBrush(Theme.Line),
                    Padding = new Thickness(0, 2, 0, 0),
                    Margin = new Thickness(0, 2, 0, 4),
                    Child = new StackPanel { Children = { heading, its } }
                });
                return its;
            }
            // In the customise mode a group left without a page keeps its heading, under the last page, to drop one on.
            bool emptyGroupsShown = !customizing;
            void EmptyGroups()
            {
                if (emptyGroupsShown)
                    return;
                emptyGroupsShown = true;
                foreach (PageGroup group in _spec.RailGroups)
                    GroupPanel(group.Id);
            }
            for (int i = 0; i < pages.Count; i++)
            {
                int index = i;
                if (pages[i].Spec.Bottom)
                    EmptyGroups();
                StackPanel into = pages[i].Spec.Bottom ? railBottom : GroupAt(i) != null ? GroupPanel(GroupAt(i)) : railTop;
                Border item = rail.Item(pages[i].Spec.Title, pages[i].Spec.Glyph ?? "•", () => ShowPage(index));
                item.ToolTip = i < 9 ? Text.T("rail.shortcut", pages[i].Spec.Title, i + 1) : i == 9 ? Text.T("rail.shortcut", pages[i].Spec.Title, 0) : pages[i].Spec.Title;
                if (customizing)
                    Customize.AttachRail(ctx, pages[i].Spec, item, TopPages);
                into.Children.Add(item);
            }
            EmptyGroups();
            var railDock = new DockPanel { Margin = new Thickness(6, 8, 6, 4) };
            DockPanel.SetDock(railBottom, Dock.Bottom);
            railDock.Children.Add(railBottom);
            railDock.Children.Add(railTop);
            var railBorder = new Border
            {
                BorderThickness = new Thickness(0, 0, 1, 0),
                BorderBrush = new SolidColorBrush(Theme.Line),
                Child = new ScrollViewer
                {
                    Content = railDock,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
                }
            };

            // ---- Header ----
            var pills = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var headerPills = new List<(HeaderPill Spec, Border Pill)>();
            foreach (HeaderPill pillSpec in _spec.HeaderPills)
            {
                Border pill = Ui.Pill("", Theme.Surface, Theme.SubColor);
                pill.ToolTip = pillSpec.Tooltip;
                Ui.SayTip(pill, pillSpec.Tooltip);
                headerPills.Add((pillSpec, pill));
                pills.Children.Add(pill);
            }
            void DrawPills()
            {
                foreach ((HeaderPill pillSpec, Border pill) in headerPills)
                {
                    (string text, PillStyle style) = pillSpec.Read(ctx);
                    pill.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible;
                    if (text == null)
                        continue;
                    if (pillSpec.ReadTooltip != null)
                    {
                        string tip = pillSpec.ReadTooltip(ctx);
                        pill.ToolTip = tip;
                        Ui.SayTip(pill, tip);
                    }
                    (Color Background, Color Foreground) colours = Ui.PillColours(style);
                    Ui.SetPill(pill, text, colours.Background, colours.Foreground);
                }
            }
            // A watched action that is enabled, disabled, deleted or back: the fields that depend on it follow, and so
            // do the pills.
            parts.OnActions(DrawPills);
            actionsChanged = parts.RaiseActions;
            // The release with its kind: "v3.7.0 (pre-release)" or "v3.7.0 (stable)".
            void ShowUpdate(ReleaseTag latest)
            {
                if (string.IsNullOrEmpty(latest?.Tag))
                    return;
                string named = Text.T(latest.Prerelease ? "update.prerelease" : "update.stable", latest.Tag);
                window.Title = _spec.Title + Text.T("title.settings") + Text.T("title.update", named);
                Border updatePill = Ui.Pill(Text.T("pill.update", named), Theme.Danger, Colors.White, () => Web.OpenUrl(_spec.ReleasesUrl, _log, _spec.LogPrefix));
                updatePill.ToolTip = Text.T("pill.update.tip");
                pills.Children.Insert(0, updatePill);
            }
            // A framework release the user answered "not now" to in the loader's dialog, or that could not be
            // downloaded: a pill until it is taken.
            {
                Version running = Web.ParseVersion(Entry.FrameworkVersion);
                Version available = Web.ParseVersion(layout.FrameworkAvailable);
                if (running != null && available != null && available > running)
                {
                    (Color Background, Color Foreground) colours = Ui.PillColours(PillStyle.Accent);
                    // With its kind where the last check of latest.json tells it.
                    bool? prerelease = UpdateNotices.FrameworkPrerelease(available);
                    string named = prerelease == null ? available.ToString() : Text.T(prerelease.Value ? "update.prerelease" : "update.stable", available);
                    Border frameworkPill = Ui.Pill(Text.T("pill.framework", named), colours.Background, colours.Foreground,
                        () => Web.OpenUrl("https://github.com/aaskjer/UIFramework-Streamer.bot/releases", _log, _spec.LogPrefix));
                    frameworkPill.ToolTip = Text.T("pill.framework.tip", running);
                    pills.Children.Add(frameworkPill);
                }
                else if (available != null)
                {
                    // That version runs by now: the settings action clears the note only when its release check runs.
                    layout.FrameworkAvailable = null;
                    try
                    {
                        layout.Save();
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                    {
                        _log.Warn($"{_spec.LogPrefix} Layout file not written: {ex.Message}");
                    }
                }
            }
            if (update.Status == TaskStatus.RanToCompletion)
                ShowUpdate(update.Result);
            else
                update.ContinueWith(done =>
                {
                    if (done.Status == TaskStatus.RanToCompletion)
                        window.Dispatcher.BeginInvoke(new Action(() => ShowUpdate(done.Result)));
                }, TaskScheduler.Default);

            var header = new DockPanel();
            // The ? at the far right shows the window's tour again, when it has one; not in the customise mode.
            Button btnTour = Ui.IconButton(Icons.Help, Icons.Font, Text.T("tip.tour"));
            btnTour.Margin = new Thickness(8, -4, -4, -4);
            btnTour.Click += (s, e) => startTour?.Invoke();
            if (_spec.Tour.Count > 0 && !customizing)
            {
                DockPanel.SetDock(btnTour, Dock.Right);
                header.Children.Add(btnTour);
            }
            // The magnifier beside it, and Ctrl+F: the search for a setting, a message or a page.
            var layers = new Grid();
            Button btnSearch = Ui.IconButton(Icons.Search, Icons.Font, Text.T("tip.search"));
            btnSearch.Name = "SearchButton";
            btnSearch.Margin = new Thickness(8, -4, 0, -4);
            SearchBar search = null;
            btnSearch.Click += (s, e) => search?.Open();
            DockPanel.SetDock(btnSearch, Dock.Right);
            header.Children.Add(btnSearch);
            // The red "i" beside it, while something went wrong: the schema's problems and the window's failures.
            Button btnProblems = ProblemsView.Button();
            btnProblems.Margin = new Thickness(8, -4, 0, -4);
            openProblems = () => ProblemsView.Open(window, layers, btnProblems, _problems);
            btnProblems.Click += (s, e) => openProblems();
            DockPanel.SetDock(btnProblems, Dock.Right);
            header.Children.Add(btnProblems);
            if (problemsChanged != null)
                _problems.Changed -= problemsChanged;
            problemsChanged = () => window.Dispatcher.BeginInvoke(new Action(() => ProblemsView.Update(btnProblems, _problems)));
            _problems.Changed += problemsChanged;
            ProblemsView.Update(btnProblems, _problems);
            DockPanel.SetDock(pills, Dock.Right);
            header.Children.Add(pills);
            header.Children.Add(pageTitle);
            var headerBorder = new Border
            {
                Padding = new Thickness(16, 9, 14, 9),
                BorderThickness = new Thickness(0, 0, 0, 1),
                BorderBrush = new SolidColorBrush(Theme.Line),
                Child = header
            };

            var body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(railBorder, 0);
            Grid.SetColumn(pageHost, 1);
            body.Children.Add(railBorder);
            body.Children.Add(pageHost);

            // ---- Footer ----
            // The status takes what the footer's buttons leave, so a long text in a narrow window is cut with an
            // ellipsis (the whole text is in its tooltip) instead of running under the buttons on the left.
            var status = new TextBlock
            {
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Right,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(10, 0, 6, 0),
                Foreground = Theme.MutedFg
            };
            // A new text is read out by a screen reader once the window is up (a saved file, a failure, a count of
            // changes); the one the window opens with is not news.
            System.Windows.Automation.AutomationProperties.SetLiveSetting(status, System.Windows.Automation.AutomationLiveSetting.Polite);
            // Until it was measured once, a TextBlock's Text does not follow its inlines: in a window that opens with unsaved
            // changes a screen reader would meet "No unsaved changes" on the link below.
            status.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            // The number of unsaved changes is a link that goes to them, one after the other.
            var unsavedText = new System.Windows.Documents.Run();
            var unsaved = new System.Windows.Documents.Hyperlink(unsavedText) { Cursor = Cursors.Hand };
            // Where its last click went: the page, the field on it, the box or name in that and its value. Forgotten once
            // nothing is unsaved.
            (int Page, int Field, int Part) pointed = (-1, 0, 0);
            string pointedValue = null;
            void SetStatus(string text, Color color, string why = null, bool link = false)
            {
                bool news = status.IsLoaded && status.Text != text;
                status.Foreground = new SolidColorBrush(color);
                if (link)
                {
                    unsavedText.Text = text;
                    unsaved.Foreground = status.Foreground;
                    // Left where it is while it shows: taken out and put in again it would lose the keyboard.
                    if (!ReferenceEquals(status.Inlines.FirstInline, unsaved))
                    {
                        status.Inlines.Clear();
                        status.Inlines.Add(unsaved);
                    }
                }
                else
                    status.Text = text;
                // With the text in front where it is a link: in a narrow window it may be cut.
                status.ToolTip = link ? $"{text}\n{Text.T("tip.unsaved")}" : why ?? text;
                if (news)
                    ScreenReader.Announce(status);
            }
            ctx.SetStatus = (text, colour, why) => SetStatus(text, colour, why);
            _onError = message => SetStatus(Text.T("status.error"), Theme.DangerText, message);
            _onWaiting = () => SetStatus(Text.T("status.waiting"), Theme.MutedColor);

            FieldBinding.VisitTree(pageHost, node =>
            {
                if (node is FrameworkElement { ToolTip: string tip } element)
                    Ui.SayTip(element, tip);
            });

            var baseline = new Dictionary<object, string>();
            FieldBinding.Snapshot(pageHost, baseline);
            // The changes since, per page and in their order: what the footer's button takes back one by one.
            var presets = new HashSet<string>(_spec.ResolvedSettings.Where(s => s.Transient && (s.Ask || s.Live) && s.Kind != "action").Select(s => s.Key), StringComparer.Ordinal);
            var history = new FieldHistory(pages.Select(p => p.Page).ToList(), baseline, presets);
            ctx.Placing = (setting, set) =>
            {
                if (setting.Kind == "action" && !setting.Auto)
                    history.Together(set);
                else
                    history.Following(setting.Auto ? null : parts.ControlOf(setting.Key), set);
            };
            ctx.PuttingBack = () => history.PuttingBack;
            ctx.HeldBack = history.HeldBack;
            // Numbers the window shows other than the file holds them (outside their limits, not a number): the next
            // save writes them too, so what the window shows is what the game reads.
            HashSet<string> repairs = FieldBinding.Repaired(settings, pageHost);
            // Of those, the ones whose box reads other than the file's value would: what the status tells the user of.
            HashSet<string> corrected = FieldBinding.Repaired(settings, pageHost, shownOtherwise: true);
            int Changes() => FieldBinding.CountChanged(pageHost, baseline);
            changes = () => { parts.CommitNames(); return Changes(); };
            parts.OnActions(() =>
            {
                if (Changes() == 0)
                    SettleHidden();
            });
            currentPage = () => (pages[current].Spec.Id, PageTabs.ScrollerOf(pages[current].Page)?.VerticalOffset ?? 0);
            // The pages with tabs: each tab that holds unsaved changes has a dot.
            var tabbed = pages.Select(p => PageTabs.Of(p.Page)).Where(t => t != null && t.Stops.Count > 0).ToList();
            // The dots, drawn against the baseline as it is now: also where the baseline moved and no field changed (a
            // save, rows a project handed over), or a tab keeps the dot of what was just saved.
            void ShowDots(int n)
            {
                history.Settle();
                if (n == 0)
                    pointed = (-1, 0, 0);
                drawPageButton?.Invoke();
                foreach (PageTabs tabs in tabbed)
                    tabs.ShowChanges(panel => n > 0 && FieldBinding.CountChanged(panel, baseline) > 0);
            }
            void ShowChanges()
            {
                int n = Changes();
                ShowDots(n);
                // What the window shows other than the file holds it (a number beyond its limits, text where a number
                // belongs) is said, not written in silence with some later save: the game still reads the file's value.
                if (n == 0 && corrected.Count > 0)
                    SetStatus(corrected.Count == 1 ? Text.T("status.repairs.one") : Text.T("status.repairs.many", corrected.Count), Theme.UnsavedText,
                        Text.T("status.repairs.why", string.Join(", ", corrected.Select(key => _spec.ResolvedSettings.FirstOrDefault(d => d.Key == key)?.Label ?? key))));
                else if (n == 0)
                    SetStatus(Text.T("status.clean"), Theme.MutedColor);
                else
                    SetStatus(n == 1 ? Text.T("status.unsaved.one") : Text.T("status.unsaved.many", n), Theme.UnsavedText, null, true);
                DrawPills();
            }
            // While rows a project hands over go into their list, the footer waits: what it says is decided once
            // they count as saved (ctx.Rebase below).
            bool handing = false;
            FieldBinding.HookChangeTracking(pageHost, field =>
            {
                history.Note(field);
                if (!handing)
                    ShowChanges();
                foreach (Action listener in changeListeners)
                    listener();
            });
            ShowChanges();
            // Over the baseline, which has the list as its file has it: it counts as unsaved, as it did before Reset all.
            if (keepUnsaved != null)
            {
                history.Together(() => FieldBinding.Apply(pageHost, keepUnsaved, true));
                keepUnsaved = null;
            }
            // What the window shows right now, read without touching it: a name half typed or a cell being edited
            // stays as it is (an action that follows the fields asks 350 ms after a change, in the middle of typing).
            ctx.LiveSettings = () =>
            {
                var live = (JObject)settings.DeepClone();
                FieldBinding.Save(live, pageHost, transientToo: true);
                return live;
            };
            // Rows the project handed over for a list it keeps are what is saved, not a change of the user's: the list
            // shows them and its baseline moves with them. Where that leaves the count of unsaved changes as it was,
            // the footer keeps what it says (the values taken over from the version before, "Saved"): the rows may
            // well arrive after that was written. It is written anew where the count moved, or where it still says
            // that the rows could not be read.
            void Rebased(int before)
            {
                if (Changes() != before)
                    ShowChanges();
                else
                {
                    ShowDots(before);
                    DrawPills();
                }
            }
            ctx.LateRows = (editor, rows) =>
            {
                int before = Changes();
                baseline[editor] = rows.ToString(Newtonsoft.Json.Formatting.None);
                history.StartFrom(editor, baseline[editor]);
                Rebased(before);
            };
            ctx.Rebase = (editor, rows, unread) =>
            {
                int before = Changes();
                handing = true;
                try
                {
                    history.Quietly(() => editor.Reload(rows));
                }
                finally
                {
                    handing = false;
                }
                baseline[editor] = editor.Serialized;
                if (unread)
                    ShowChanges();
                else
                    Rebased(before);
            };
            // The old version's values, over the baseline as well and as an answer's `set` arrives: unsaved, for the
            // user to look at and save. Not in the customise mode, whose values are frozen, and no more once a
            // settings file is there (saved, reset or imported).
            void Adopt(bool late)
            {
                if (adopted == null || customizing || File.Exists(_spec.SettingsPath))
                    return;
                // Come after the window opened: a field the user changed meanwhile keeps what they typed.
                HashSet<string> changed = late ? FieldBinding.ChangedKeys(pageHost, baseline) : [];
                List<string> taken = null;
                history.Together(() => taken = adopted.Values.Properties().Where(value => !changed.Contains(value.Name) && LiveValues.Set(parts, value.Name, value.Value)).Select(value => value.Name).ToList());
                if (taken.Count > 0)
                    SetStatus(adopted.Note(taken, out string why), Theme.UnsavedText, why);
                // The count only: a value may be a webhook or a token.
                if (!adoptedLogged)
                    _log.Info($"{_spec.LogPrefix} Old values: {taken.Count} of {adopted.Values.Count} shown in the window, unsaved until the user saves.");
                adoptedLogged = true;
            }
            Adopt(false);
            adoptedLate = read =>
            {
                adopted = read;
                Adopt(true);
            };

            Button btnTheme = layout.Rainbow
                ? Ui.IconButton("🌈", null, Text.T("tip.theme"))
                : Ui.IconButton(Theme.IsDark ? Icons.Sun : Icons.Moon, Icons.Font, Text.T("tip.theme.rainbow"));
            Button btnReset = Ui.IconButton(Icons.Reset, Icons.Font, Text.T("tip.resetAll"));
            btnReset.Margin = new Thickness(6, 0, 0, 0);
            // Not the circling arrow: that one reads the log and the tables again, and beside Reset all it looked like
            // its mirror image.
            Button btnResetPage = Ui.IconButton(Icons.Undo, Icons.Font, Text.T("tip.resetPage"));
            btnResetPage.Margin = new Thickness(6, 0, 0, 0);
            // With a change on the page in front it takes back the last one, without any it resets the page. In the
            // customise mode, whose bar has an undo of its own, it does neither.
            drawPageButton = () =>
            {
                string tip = Text.T(history.CanUndo(current) ? "tip.undoPage" : "tip.resetPage");
                btnResetPage.ToolTip = tip;
                System.Windows.Automation.AutomationProperties.SetName(btnResetPage, tip);
            };
            drawPageButton();
            Button btnCancel = Ui.TextButton(Text.T("btn.cancel"), false);
            Button btnSave = Ui.TextButton(Text.T("btn.save"), true);
            Button btnSaveExit = Ui.TextButton(Text.T("btn.saveExit"), false);

            bool SaveNow()
            {
                parts.CommitNames();
                if (!ApplyAndSave(settings, pageHost, parts, baseline, repairs))
                {
                    SetStatus(Text.T("status.notSaved"), Theme.DangerText);
                    return false;
                }
                repairs.Clear();
                corrected.Clear();
                history.Saved();
                // What reached the fields while the game checked (an answer's `set`) was not written: it is still unsaved.
                if (Changes() > 0)
                    ShowChanges();
                else
                {
                    // Nothing is unsaved: no tab keeps a dot, and the pills read the saved values.
                    ShowDots(0);
                    DrawPills();
                    SettleHidden();
                    SetStatus(Text.T("status.saved"), Theme.SuccessText);
                }
                return true;
            }
            // A button with saveFirst: what the status counts as unsaved (a change, a value shown corrected) is written
            // as Save writes it before the project is asked; with nothing of the kind it is asked at once. The
            // customise mode has nothing to save.
            ctx.SaveChanges = () =>
            {
                if (customizing)
                    return true;
                parts.CommitNames();
                return (Changes() == 0 && corrected.Count == 0) || SaveNow();
            };

            // A layout change or the mode switch: the content is rebuilt in place on the given page.
            ctx.Reopen = Rebuild;
            ctx.PageInFront = () => currentPage().Id;

            Button btnCustomize = Ui.IconButton(Icons.Edit, Icons.Font, customizing ? Text.T("tip.customise.leave") : Text.T("tip.customise"));
            btnCustomize.Margin = new Thickness(6, 0, 0, 0);
            if (customizing)
                btnCustomize.Foreground = new SolidColorBrush(Theme.AccentText);
            btnCustomize.IsEnabled = _spec.Schema != null;
            btnCustomize.Click += (s, e) =>
            {
                if (!customizing && Changes() > 0)
                {
                    MessageBoxResult answer = MessageBox.Show(Text.T("dialog.unsaved.customise"), Text.T("dialog.unsaved.title"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (answer == MessageBoxResult.Cancel)
                        return;
                    if (answer == MessageBoxResult.Yes && !SaveNow())
                        return;
                }
                _spec.Customizing = !customizing;
                Rebuild(null);
            };

            // Export and import live in the customise mode's bar. Export writes the saved settings to a file of the
            // user's choosing; import replaces the saved settings with such a file (or a settings file) at once, old
            // keys through the aliases, and rebuilds the window on them.
            string hostName = _spec.Schema?.Host ?? _spec.Title ?? "settings";
            string Folder()
            {
                try
                {
                    return Path.GetDirectoryName(_spec.SettingsPath);
                }
                catch (Exception ex) when (ex is ArgumentException || ex is PathTooLongException)
                {
                    return null;
                }
            }
            // The export behind its file dialog. A value kept in a global of Streamer.bot is not in it: DropTransient
            // leaves it out, as it does for the settings file.
            void ExportTo(string file)
            {
                // The dialog opens in the settings file's folder, so one of the window's own files is a click away.
                if (Sidecars.IsOwnFile(file, _spec.SettingsPath, _spec.ResolvedSettings, ctx.Layout?.Path))
                {
                    string own = Text.T("export.ownFile", Path.GetFileName(file));
                    SetStatus(Text.T("status.notExported"), Theme.DangerText, own);
                    MessageBox.Show(own, Text.T("export.failed.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var live = (JObject)settings.DeepClone();
                Sidecars.DropTransient(live, _spec.ResolvedSettings);
                var export = new JObject
                {
                    ["uiframework"] = "settings",
                    ["host"] = hostName,
                    ["version"] = _spec.Version ?? "",
                    ["exported"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    ["settings"] = live
                };
                try
                {
                    File.WriteAllText(file, export.ToString(Formatting.Indented));
                    SetStatus(Text.T("status.exported", Path.GetFileName(file)), Theme.SuccessText, file);
                    _log.Info($"{_spec.LogPrefix} Settings exported to {file}");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    SetStatus(Text.T("status.notExported"), Theme.DangerText, ex.Message);
                    MessageBox.Show(Text.T("export.failed.text", ex.Message), Text.T("export.failed.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            void Export()
            {
                string fileStem = Regex.Replace(hostName, @"[^\w-]+", "-").Trim('-');
                string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                var dialog = new Microsoft.Win32.SaveFileDialog
                {
                    Title = Text.T("export.title"),
                    FileName = $"{fileStem}-settings-{today}.json",
                    Filter = Text.T("export.filter"),
                    DefaultExt = ".json",
                    AddExtension = true
                };
                if (Folder() != null)
                    dialog.InitialDirectory = Folder();
                if (dialog.ShowDialog(window) == true)
                    ExportTo(dialog.FileName);
            }
            void Import()
            {
                var dialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = Text.T("import.title"),
                    Filter = Text.T("export.filter"),
                    CheckFileExists = true
                };
                if (Folder() != null)
                    dialog.InitialDirectory = Folder();
                if (dialog.ShowDialog(window) == true)
                    ImportFrom(dialog.FileName);
            }
            // The import behind its file dialog.
            void ImportFrom(string file)
            {
                JObject root;
                try
                {
                    using var reader = new Newtonsoft.Json.JsonTextReader(new StringReader(File.ReadAllText(file))) { DateParseHandling = Newtonsoft.Json.DateParseHandling.None };
                    root = JObject.Load(reader);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException || ex is JsonException)
                {
                    MessageBox.Show(Text.T("import.unreadable", ex.Message), Text.T("import.dialog.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                // An export carries the settings under "settings"; a settings file itself is the settings.
                JObject incoming = root["settings"] as JObject ?? root;
                // A host that is no text names no project: a settings file may have a setting of that name.
                string from = root["host"] is JValue { Type: JTokenType.String } named ? (string)named : null;
                if (from != null && !string.Equals(from, hostName, StringComparison.OrdinalIgnoreCase) &&
                    MessageBox.Show(Text.T("import.otherHost", from, hostName), Text.T("import.dialog.title"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    return;
                // Read as the settings file is read: old keys with their factors, dotted ones inside an object, the
                // current key winning over an old one left beside it.
                var provided = new HashSet<string>(StringComparer.Ordinal);
                JObject read = _store.Merged(incoming, provided);
                // What a save would not write is not imported either: a value the game only shows (readOnly), and one
                // its field could not hold (text for a number, an option the dropdown lacks). The rest goes through
                // its field, as a save does: a number beyond its limits is pulled into them.
                var known = new JObject();
                var refused = new List<string>();
                int unknown = 0;
                foreach (string key in provided)
                {
                    Setting declared = _spec.ResolvedSettings.FirstOrDefault(d => d.Key == key);
                    if (declared == null || declared.Transient || declared.Kind == "action" || declared.Kind == "note" || declared.Kind == "table")
                    {
                        unknown++;
                        continue;
                    }
                    string label = declared.Label ?? Conventions.Humanize(declared.Key);
                    // A value kept in a global of Streamer.bot is in no file, and is taken from none.
                    if (declared.Global != null)
                    {
                        refused.Add($"{label} ({Text.T("import.why.global")})");
                        continue;
                    }
                    if (declared.ReadOnly)
                    {
                        refused.Add($"{label} ({Text.T("import.why.readOnly")})");
                        continue;
                    }
                    string why = FieldBinding.AsSaved(pageHost, declared, read[key], out JToken value);
                    if (why != null)
                    {
                        refused.Add($"{label} ({why})");
                        continue;
                    }
                    known[key] = value?.DeepClone();
                }
                string notTaken = refused.Count == 0 ? "" : Text.T("import.refused", refused.Count, string.Join("\n  • ", refused.Take(12)) + (refused.Count > 12 ? "\n  • …" : ""));
                if (known.Count == 0)
                {
                    MessageBox.Show(Text.T("import.nothing", Path.GetFileName(file)) + notTaken, Text.T("import.dialog.title"), MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                MessageBoxResult answer = MessageBox.Show(
                    (known.Count == 1 ? Text.T("import.confirm.one", Path.GetFileName(file)) : Text.T("import.confirm.many", known.Count, Path.GetFileName(file))) +
                    (unknown == 0 ? "" : unknown == 1 ? Text.T("import.skipped.one") : Text.T("import.skipped.many", unknown)) +
                    notTaken +
                    Text.T("import.written", Path.GetFileName(_spec.SettingsPath)),
                    Text.T("import.dialog.title"), MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes)
                    return;
                // Over the file as it is now, as a save does: what the game wrote meanwhile stays, and a list file is
                // written only when the import brings its list.
                JObject merged;
                try
                {
                    SettingsLoad now = LoadSettings();
                    merged = now.Damaged == null ? now.Settings : (JObject)settings.DeepClone();
                    if (now.Damaged == null)
                        Sidecars.Load(merged, _spec.ResolvedSettings, _spec.SettingsPath, null, _spec.LogPrefix);
                    foreach (JProperty property in known.Properties())
                        merged[property.Name] = property.Value?.DeepClone();
                    // The values kept in globals stay the window's: the file has none, and the import brought none.
                    Globals.Keep(merged, settings, _spec.ResolvedSettings);
                    _spec.Clamp?.Invoke(merged);
                    // The game's own check, as before a save: it may warn, and the user may decline.
                    if (!Checked(merged))
                        return;
                    _store.Save(Sidecars.Split(merged, _spec.ResolvedSettings, _spec.SettingsPath, new HashSet<string>(known.Properties().Select(p => p.Name), StringComparer.Ordinal), _unreadableLists, null, _log, _spec.LogPrefix));
                }
                // The project's Clamp and check run here with the save: whatever fails, nothing is imported.
                catch (Exception ex)
                {
                    Box(Text.T("import.notWritten", ex.Message), Text.T("import.dialog.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                SafeHook(() => _hooks.OnSaved(merged));
                settings = merged;
                _log.Info($"{_spec.LogPrefix} Settings imported from {file} ({known.Count} taken, {unknown} skipped) and saved.");
                Rebuild(null);
            }
            ctx.ExportTo = ExportTo;
            ctx.ImportFrom = ImportFrom;

            btnSave.Click += (s, e) => SaveNow();
            // What reached the fields while the game checked is asked about, as on any close with unsaved changes.
            btnSaveExit.Click += (s, e) =>
            {
                if (SaveNow())
                {
                    closeConfirmed = Changes() == 0;
                    window.Close();
                }
            };
            btnCancel.Click += (s, e) =>
            {
                int n = Changes();
                if (n > 0)
                {
                    MessageBoxResult confirm = MessageBox.Show(
                        n == 1 ? Text.T("dialog.discard.one") : Text.T("dialog.discard.many", n),
                        Text.T("dialog.unsaved.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (confirm != MessageBoxResult.Yes)
                        return;
                }
                closeConfirmed = true;
                window.Close();
            };
            var pointer = new Pointer();
            // A field as the page shows it: with its label, and not the hidden box that holds what a multi field or a list
            // of names is saved as.
            FrameworkElement Whole(FrameworkElement field)
            {
                var tag = FieldTag.Of(field.Tag);
                if (tag != null && parts.Elements.TryGetValue(tag.Key, out FrameworkElement whole))
                    return whole;
                return tag != null && (tag.Choices != null || tag.Names) && field.Parent is FrameworkElement around ? around : field;
            }
            // Brings the first of these changed fields of the page in front into view and lets what shows each change blink:
            // of a list the row. It may be on another tab, further down, or in a message that is not the one picked.
            void PointAt(params (FrameworkElement Field, FrameworkElement Shown, string Was)[] changes)
            {
                UIElement page = pages[current].Page;
                FrameworkElement field = changes[0].Field;
                if (pages[current].Spec.Id == "messages" && Named<ComboBox>(page, "MessagePicker") is ComboBox messages
                    && messages.Items.OfType<ComboBoxItem>().FirstOrDefault(c => c.Tag as string == FieldTag.Of(field.Tag)?.Key) is ComboBoxItem message)
                    messages.SelectedItem = message;
                PageTabs.Reveal(field);
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    FrameworkElement[] shown = changes.Select(change => (change.Field is ListEditor { IsVisible: true } list ? list.ChangedRow(change.Was) : null) ?? change.Shown).ToArray();
                    // One that a condition hides right now: what it would stand in shows where.
                    while (!shown[0].IsVisible && LogicalTreeHelper.GetParent(shown[0]) is FrameworkElement around && !ReferenceEquals(around, page))
                        shown[0] = around;
                    shown[0].BringIntoView();
                    pointer.At(shown);
                }), DispatcherPriority.Loaded);
            }
            // The next unsaved change after the last one pointed at, in the order of the pages and what stands on them, and
            // after the last the first again. On another page than that, the first from there on.
            unsaved.Click += (s, e) =>
            {
                var open = pages.SelectMany((page, index) => FieldBinding.Changed(page.Page, baseline)
                    .SelectMany(change => Fields.ChangedParts(change.Field, change.Was, change.Now)
                        .Select(part => (At: (Page: index, Field: change.Place, Part: part.Place), part.Value, Change: (change.Field, part.Shown, change.Was))))).ToList();
                if (open.Count == 0)
                    return;
                // A name keeps its turn where the ones before it have moved up, and one that is gone leaves it to the next.
                int last = pointed.Page != current ? -1 : open.FindIndex(change => change.At.Page == pointed.Page && change.At.Field == pointed.Field && change.Value == pointedValue);
                (int Page, int Field, int Part) from = pointed.Page == current ? pointed : (current, 0, 0);
                int next = last >= 0 ? last + 1 : open.FindIndex(change => change.At.CompareTo(from) >= 0);
                ((int Page, int Field, int Part) at, string value, (FrameworkElement Field, FrameworkElement Shown, string Was) to) = open[next < 0 || next == open.Count ? 0 : next];
                (pointed, pointedValue) = (at, value);
                if (at.Page != current)
                    ShowPage(at.Page);
                PointAt(ReferenceEquals(to.Shown, to.Field) ? (to.Field, Whole(to.Field), to.Was) : to);
            };
            btnResetPage.Click += (s, e) =>
            {
                // A cell still being typed in is a change as well.
                changes();
                if (history.CanUndo(current))
                {
                    List<(FrameworkElement Field, string Was)> undone = history.Undo(current);
                    ShowChanges();
                    // Several at once: what the open tab has of them first, so the page stays where it is.
                    if (undone.Count > 0)
                        PointAt(undone.Select(change => (change.Field, Shown: Whole(change.Field), change.Was)).OrderBy(change => change.Shown.IsVisible ? 0 : 1).ToArray());
                    return;
                }
                MessageBoxResult confirm = MessageBox.Show(Text.T("dialog.resetPage.text", pages[current].Spec.Title), Text.T("dialog.resetPage.title"), MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes)
                    return;
                // As Reset all: a list in a file of its own (its own Restore defaults button resets it), a list with
                // fixed rows, a transient and a read-only setting, a field the user hides and a value kept in a global of
                // Streamer.bot keep what they have.
                var resettable = new JObject(defaults.Properties()
                    .Where(p => _spec.ResolvedSettings.FirstOrDefault(x => x.Key == p.Name) is var st && (st == null || (!SettingsStore.KeptByReset(st) && !st.Transient && !st.ReadOnly && st.Global == null && st.ByHand != true)))
                    .Select(p => new JProperty(p.Name, p.Value?.DeepClone())));
                history.Together(() => FieldBinding.Apply(pages[current].Page, resettable, true));
                parts.Refresh(pages[current].Spec.Id);
                ShowChanges();
            };
            btnReset.Click += (s, e) =>
            {
                MessageBoxResult confirm = MessageBox.Show(Text.T("dialog.resetAll.text"), Text.T("dialog.resetAll.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes)
                    return;

                // The file as it is now with the defaults laid over what the window shows: keys it has no field for (a
                // game's own state) and hidden settings keep their values. A damaged file starts from the window's copy.
                SettingsLoad now = null;
                try
                {
                    now = LoadSettings();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    now = null;
                }
                JObject fresh = SettingsStore.ResetShown(now != null && now.Damaged == null ? now.Settings : settings, defaults, _spec.ResolvedSettings, FieldBinding.ShownKeys(pageHost));
                // A value kept in a global of Streamer.bot is not reset: it stays as the window has it.
                Globals.Keep(fresh, settings, _spec.ResolvedSettings);
                try
                {
                    _store.Save(Sidecars.Split(fresh, _spec.ResolvedSettings, _spec.SettingsPath, new HashSet<string>(), _unreadableLists, null, _log, _spec.LogPrefix));
                }
                // Splitting the lists into their files and writing them all throws many kinds: whatever fails, nothing
                // is reset.
                catch (Exception ex)
                {
                    SetStatus(Text.T("status.notReset"), Theme.DangerText, ex.Message);
                    return;
                }
                // The lists in their own files are not reset: the game hears of them as they are in those files.
                Sidecars.Load(fresh, _spec.ResolvedSettings, _spec.SettingsPath, _log, _spec.LogPrefix);
                SafeHook(() => _hooks.OnSaved(fresh));
                // Nor are they written: rows the user changed in one and has not saved go back into its editor after the
                // rebuild, still unsaved, as Reset page leaves them. The rebuild alone dropped them without a word. The
                // same for a value kept in a global that the user changed and has not saved.
                HashSet<string> unsaved = FieldBinding.ChangedKeys(pageHost, baseline);
                var shown = new JObject();
                FieldBinding.Save(shown, pageHost);
                // So with a value kept in a global of Streamer.bot: it is the window's, in no file.
                // So with a list with fixed rows, wherever it is kept. In a list the project writes to as well (rowKey)
                // the user's changes go over the list as it is now, so a row the project added meanwhile is in it.
                keepUnsaved = new JObject(_spec.ResolvedSettings.Where(st => (SettingsStore.KeptByReset(st) || st.Global != null) && unsaved.Contains(st.Key) && shown[st.Key] != null)
                    .Select(st => new JProperty(st.Key,
                        ListMerge.Applies(st) && shown[st.Key] is JArray mine && fresh[st.Key] is JArray theirs && parts.Lists.TryGetValue(st.Key, out ListEditor list) && list.LoadedRows != null
                            ? ListMerge.Merge(list.LoadedRows, mine, theirs, st)
                            : shown[st.Key].DeepClone())));
                settings = fresh;
                Rebuild(null);
            };
            btnTheme.Click += (s, e) =>
            {
                bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                if (Changes() > 0)
                {
                    MessageBoxResult answer = MessageBox.Show(Text.T("dialog.unsaved.switch"), Text.T("dialog.unsaved.title"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                    if (answer == MessageBoxResult.Cancel)
                        return;
                    if (answer == MessageBoxResult.Yes && !SaveNow())
                        return;
                }
                try
                {
                    if (shift)
                        layout.Rainbow = !layout.Rainbow;
                    else
                        layout.Dark = !(layout.Dark ?? true);
                    layout.Save();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    SetStatus(Text.T("status.notSwitched"), Theme.DangerText, ex.Message);
                    return;
                }
                Rebuild(null);
            };

            // Ctrl+S saves, Ctrl+F searches, Ctrl+1 to Ctrl+9 jump to the first nine pages in the rail's order, Ctrl+Z
            // takes back the customise mode's last change.
            if (keyHandler != null)
                window.PreviewKeyDown -= keyHandler;
            keyHandler = (s, e) =>
            {
                // Ctrl alone: AltGr arrives as Ctrl+Alt, and AltGr+7 is the "{" of a German keyboard, not Ctrl+7.
                if (!IsShortcut(Keyboard.Modifiers) || (tour != null && tour.Open))
                    return;
                if (e.Key == Key.S)
                {
                    if (!customizing)
                        // The customise mode has no Save; its changes are written as made.
                        SaveNow();
                    e.Handled = true;
                }
                else if (e.Key == Key.F)
                {
                    search?.Open();
                    e.Handled = true;
                }
                // Not in a text box, which takes back its own typing; Ctrl+Shift+Z is no undo.
                else if (e.Key == Key.Z && customizing && (Keyboard.Modifiers & ModifierKeys.Shift) == 0
                    && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase)
                {
                    Customize.Undo(ctx);
                    e.Handled = true;
                }
                else if (e.Key >= Key.D1 && e.Key <= Key.D9 && e.Key - Key.D1 < pages.Count)
                {
                    ShowPage(e.Key - Key.D1);
                    e.Handled = true;
                }
                else if (e.Key == Key.D0 && pages.Count >= 10)
                {
                    ShowPage(9);
                    e.Handled = true;
                }
                // Ctrl+Tab and Ctrl+PageDown show the next tab of the page in front, with Shift or Ctrl+PageUp the one
                // before; the keyboard goes to the tab, whose name a screen reader says.
                else if ((e.Key == Key.Tab || e.Key == Key.PageDown || e.Key == Key.PageUp) && current < pages.Count
                    && PageTabs.Of(pages[current].Page) is PageTabs tabs && tabs.Stops.Count > 1)
                {
                    bool back = e.Key == Key.PageUp || (e.Key == Key.Tab && (Keyboard.Modifiers & ModifierKeys.Shift) != 0);
                    tabs.Step(back ? -1 : 1);
                    e.Handled = true;
                }
            };
            window.PreviewKeyDown += keyHandler;

            var leftButtons = new StackPanel { Orientation = Orientation.Horizontal };
            leftButtons.Children.Add(btnTheme);
            leftButtons.Children.Add(btnReset);
            leftButtons.Children.Add(btnResetPage);
            if (!_spec.Locked)
                leftButtons.Children.Add(btnCustomize);
            else
            {
                // Locked: no customise mode, but the language stays the user's to pick when the game offers more than
                // one, and so does where the help shows (the customise bar's switch, which a locked window lacks).
                void SavedThenRebuilt(string what)
                {
                    try
                    {
                        layout.Save();
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                    {
                        _log.Warn($"{_spec.LogPrefix} {what} not saved: {ex.Message}");
                    }
                    // A rebuild starts from what is saved: unsaved edits are offered for saving first, as the theme does.
                    // Cancel keeps the window as it is; the choice then applies the next time it opens.
                    if (Changes() > 0)
                    {
                        MessageBoxResult answer = MessageBox.Show(Text.T("dialog.unsaved.switch"), Text.T("dialog.unsaved.title"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                        if (answer == MessageBoxResult.Cancel)
                            return;
                        if (answer == MessageBoxResult.Yes && !SaveNow())
                            return;
                    }
                    Rebuild(null);
                }
                Button helpUnder = Ui.IconButton("💡", null, $"{Text.T("cust.helpLines")}\n{Text.T("cust.helpLines.tip")}");
                helpUnder.Name = "HelpLinesButton";
                helpUnder.Margin = new Thickness(6, 0, 0, 0);
                helpUnder.Opacity = layout.HelpLines ? 1.0 : 0.6;
                helpUnder.Click += (s, e) =>
                {
                    layout.HelpLines = !layout.HelpLines;
                    SavedThenRebuilt("The help's place");
                };
                leftButtons.Children.Add(helpUnder);
                ComboBox language = Customize.LanguagePicker(_spec, layout, () => SavedThenRebuilt("Language"));
                if (language != null)
                {
                    language.Margin = new Thickness(6, 0, 0, 0);
                    language.ToolTip = Text.T("cust.language");
                    leftButtons.Children.Add(language);
                }
            }
            var rightButtons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            if (customizing)
            {
                SetStatus(Text.T("status.customise"), Theme.AccentText);
                // Nothing to save in the customise mode: values are frozen, the layout file is written on every change.
                btnReset.IsEnabled = false;
                btnResetPage.IsEnabled = false;
                btnSave.Visibility = Visibility.Collapsed;
                btnSaveExit.Visibility = Visibility.Collapsed;
                btnCancel.Content = Text.T("btn.close");
            }
            rightButtons.Children.Add(btnCancel);
            rightButtons.Children.Add(btnSave);
            rightButtons.Children.Add(btnSaveExit);
            var footerDock = new DockPanel();
            DockPanel.SetDock(leftButtons, Dock.Left);
            DockPanel.SetDock(rightButtons, Dock.Right);
            footerDock.Children.Add(leftButtons);
            footerDock.Children.Add(rightButtons);
            footerDock.Children.Add(status);
            // Between the buttons the status has what they leave. In a narrow window with long button texts (German,
            // Spanish) that was room for "Ke…": it then takes a line of its own above the buttons.
            bool statusAbove = false;
            void PlaceStatus()
            {
                double room = footerDock.ActualWidth - leftButtons.ActualWidth - rightButtons.ActualWidth;
                bool above = footerDock.ActualWidth > 0 && room < 170;
                if (above == statusAbove)
                    return;
                statusAbove = above;
                footerDock.Children.Remove(status);
                if (above)
                {
                    DockPanel.SetDock(status, Dock.Top);
                    status.Margin = new Thickness(0, 0, 6, 6);
                    footerDock.Children.Insert(0, status);
                }
                else
                {
                    DockPanel.SetDock(status, Dock.Left);
                    status.Margin = new Thickness(10, 0, 6, 0);
                    footerDock.Children.Add(status);
                }
            }
            footerDock.SizeChanged += (s, e) => PlaceStatus();
            leftButtons.SizeChanged += (s, e) => PlaceStatus();
            rightButtons.SizeChanged += (s, e) => PlaceStatus();
            var footer = new Border
            {
                Padding = new Thickness(12, 9, 12, 10),
                BorderThickness = new Thickness(0, 1, 0, 0),
                BorderBrush = new SolidColorBrush(Theme.Line),
                Child = footerDock
            };

            var root = new DockPanel();
            DockPanel.SetDock(headerBorder, Dock.Top);
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(headerBorder);
            if (customizing)
            {
                FrameworkElement bar = Customize.Bar(ctx, () => { _spec.Customizing = false; Rebuild(null); }, Export, Import);
                DockPanel.SetDock(bar, Dock.Top);
                root.Children.Add(bar);
                window.Title = _spec.Title + Text.T("title.settings") + Text.T("title.customise");
            }
            // What the schema got wrong: in Streamer.bot's log, and under the red "i" in the header (no banner, no
            // list on a page: the pages stay the user's).
            foreach (string problem in _spec.Problems)
                _log.Warn($"{_spec.LogPrefix} Schema: {problem}");
            root.Children.Add(footer);
            root.Children.Add(body);
            // The window's content, and over it, while it is up, the tour or the problems panel.
            layers.Children.Add(root);
            window.Content = layers;

            // The window is never narrower than its header and footer need: the pills and buttons with some of the page
            // title beside them, the footer's buttons on one line. Pills come and go (a state, an update), so it follows.
            void KeepMinWidth()
            {
                if (!window.IsLoaded || layers.ActualWidth <= 0)
                    return;
                double frame = window.ActualWidth - layers.ActualWidth;
                double head = headerBorder.Padding.Left + headerBorder.Padding.Right + LeastTitle
                    + Natural(pills) + Natural(btnSearch) + Natural(btnProblems) + (btnTour.Parent == null ? 0 : Natural(btnTour));
                double foot = footer.Padding.Left + footer.Padding.Right + Natural(leftButtons) + Natural(rightButtons);
                double least = Math.Ceiling(Math.Max(_spec.MinWidth, Math.Max(head, foot) + frame));
                if (Math.Abs(window.MinWidth - least) > 0.5)
                    window.MinWidth = least;
                // The buttons and the pills go before the project's largest width.
                if (widthLimited && Math.Abs(window.MaxWidth - Math.Max(least, _spec.MaxWidth)) > 0.5)
                    window.MaxWidth = Math.Max(least, _spec.MaxWidth);
            }
            pills.SizeChanged += (s, e) => KeepMinWidth();
            leftButtons.SizeChanged += (s, e) => KeepMinWidth();
            rightButtons.SizeChanged += (s, e) => KeepMinWidth();
            if (window.IsLoaded)
                window.Dispatcher.BeginInvoke(new Action(KeepMinWidth), DispatcherPriority.Loaded);
            else
                window.Loaded += (s, e) => KeepMinWidth();

            // ---- The tour: each stop the spec names, resolved against this build's parts. ----
            var tourParts = new Dictionary<string, FrameworkElement>(StringComparer.Ordinal)
            {
                ["rail"] = railBorder,
                ["save"] = btnSave,
                ["saveExit"] = btnSaveExit,
                ["cancel"] = btnCancel,
                ["status"] = status,
                ["reset"] = btnReset,
                ["resetPage"] = btnResetPage,
                ["theme"] = btnTheme,
                ["tour"] = btnTour,
                ["search"] = btnSearch
            };

            // ---- The search: every page, every setting a page shows and every message, as this build has them. ----
            List<SearchEntry> SearchEntries()
            {
                var entries = new List<SearchEntry>();
                for (int i = 0; i < pages.Count; i++)
                {
                    int index = i;
                    // The keyboard goes to the page's item in the rail, as a found setting takes it to its field: a
                    // screen reader says which page is shown, and the keys go on from there as from any item of the rail.
                    entries.Add(new SearchEntry
                    {
                        Kind = SearchEntry.Page,
                        Key = pages[i].Spec.Id,
                        PageId = pages[i].Spec.Id,
                        Title = pages[i].Spec.Title,
                        Go = () =>
                    {
                        ShowPage(index);
                        Border item = rail.Items[index];
                        item.Dispatcher.BeginInvoke(new Action(() => item.Focus()), DispatcherPriority.Loaded);
                    }
                    });
                    // Each tab of a page is found by its title too; going there shows it, the keyboard on its tab.
                    if (PageTabs.Of(pages[i].Page) is PageTabs tabs && tabs.Stops.Count > 1)
                        for (int t = 0; t < tabs.Tabs.Count; t++)
                        {
                            int tab = t;
                            entries.Add(new SearchEntry
                            {
                                Kind = SearchEntry.Tab,
                                Key = $"{pages[i].Spec.Id}/{tabs.Tabs[t].Id}",
                                PageId = pages[i].Spec.Id,
                                Title = tabs.Tabs[t].Title,
                                Where = pages[i].Spec.Title,
                                Go = () =>
                                {
                                    ShowPage(index);
                                    tabs.Select(tab, false);
                                    FrameworkElement stop = tabs.Stops[tab];
                                    stop.Dispatcher.BeginInvoke(new Action(() => stop.Focus()), DispatcherPriority.Loaded);
                                }
                            });
                        }
                }
                foreach (Setting setting in _spec.ResolvedSettings)
                {
                    // A note is text to read, not something to set; a field the window does not show cannot be gone to.
                    // A folded note is a question with its answer, and is found by both.
                    if (setting.Hidden || (setting.Kind == "note" && !setting.Folds) || !parts.Elements.TryGetValue(setting.Key, out FrameworkElement field))
                        continue;
                    int index = pages.FindIndex(p => Inside(field, p.Page));
                    if (index < 0)
                        continue;
                    // Hidden itself or with a panel it sits in (the cooldown senders while a game message is picked).
                    if (!ShownOn(field, pages[index].Page))
                        continue;
                    FrameworkElement shown = field;
                    entries.Add(new SearchEntry
                    {
                        Key = setting.Key,
                        PageId = pages[index].Spec.Id,
                        Title = string.IsNullOrWhiteSpace(setting.Label) ? Conventions.Humanize(setting.Key) : setting.Label,
                        Where = string.Join(" › ", new[] { pages[index].Spec.Title, TabTitle(pages[index], setting.TabId), setting.Section }.Where(t => !string.IsNullOrWhiteSpace(t))),
                        Help = setting.Help,
                        // A multi field's choices stand on the page as its check boxes, a dropdown's in its list: found by them too.
                        Also = setting.Kind == "multi" ? string.Join(" ", Fields.MultiChoices(setting.Options).Select(o => o.Label))
                            : setting.Kind is "options" or "int" or "double" ? string.Join(" ", (setting.Options ?? []).Select(o => o.Label)) : null,
                        Go = () =>
                        {
                            ShowPage(index);
                            (shown as NoteFold)?.Open(true);
                            SearchBar.Reveal(window, layers, shown);
                        }
                    });
                }
                int messagesPage = pages.FindIndex(p => p.Spec.Id == "messages");
                ComboBox picker = messagesPage < 0 ? null : Named<ComboBox>(pages[messagesPage].Page, "MessagePicker");
                if (picker != null)
                    foreach (MessageDef message in _spec.Messages)
                    {
                        ComboBoxItem item = picker.Items.OfType<ComboBoxItem>().FirstOrDefault(c => c.Tag as string == message.Key);
                        if (item == null)
                            continue;
                        entries.Add(new SearchEntry
                        {
                            Kind = SearchEntry.Message,
                            Key = message.Key,
                            PageId = pages[messagesPage].Spec.Id,
                            Title = message.Label,
                            Where = string.IsNullOrWhiteSpace(message.Group) ? pages[messagesPage].Spec.Title : $"{pages[messagesPage].Spec.Title} › {message.Group}",
                            Help = message.Help,
                            Go = () => { ShowPage(messagesPage); picker.SelectedItem = item; SearchBar.Reveal(window, layers, picker); }
                        });
                    }
                return entries;
            }
            search = new SearchBar(window, layers, btnSearch, SearchEntries);
            _search = search;
            // While the search lists what it found, a folded group that holds one of those pages shows its pages; the
            // user's folding comes back once the box is empty or the bar closes. Going to a result unfolds its group
            // for good, as going to a page does.
            search.Listed = found =>
            {
                if (headings.Count == 0)
                    return;
                revealed.Clear();
                foreach (SearchEntry entry in found)
                {
                    string holds = GroupAt(pages.FindIndex(p => p.Spec.Id == entry.PageId));
                    if (holds != null)
                        revealed.Add(holds);
                }
                DrawGroups();
            };
            if (!_spec.Locked)
                tourParts["customise"] = btnCustomize;
            List<Tour.Stop> TourStops()
            {
                Lang lang = _spec.Conventions?.Lang;
                string Declared(string text) => text == null || lang == null ? text : lang.Text(text);
                string Own(string key)
                {
                    string text = Text.T(key);
                    return text == key ? null : text;
                }
                var stops = new List<Tour.Stop>();
                foreach (TourStop stop in _spec.Tour)
                {
                    string target = stop.Target;
                    var shown = new Tour.Stop { Title = Declared(stop.Title), Text = Declared(stop.Text), Act = stop.Act && target != null && target != "start" && target != "end" };
                    if (target == null || target == "start" || target == "end")
                    {
                        if (target != null)
                        {
                            shown.Title = shown.Title ?? Own("tour." + target + ".title");
                            shown.Text = shown.Text ?? Own("tour." + target + ".text");
                        }
                    }
                    else if (target.StartsWith("page:", StringComparison.Ordinal))
                    {
                        string id = target.Substring(5);
                        int index = pages.FindIndex(p => p.Spec.Id == id);
                        if (index < 0)
                            // Hidden by the user, or not there.
                            continue;
                        Border item = rail.Items[index];
                        shown.Target = () => item;
                        // The page itself stays bright beside its ringed rail entry.
                        shown.Area = () => pageHost;
                        shown.Show = () => ShowPage(index);
                        shown.Title = shown.Title ?? pages[index].Spec.Title;
                        shown.Text = shown.Text ?? Own("tour.page." + id + ".text") ?? Own("tour.page.text");
                    }
                    else if (tourParts.TryGetValue(target, out FrameworkElement part))
                    {
                        if (part.Visibility != Visibility.Visible || !(part.Parent is FrameworkElement))
                            continue;
                        shown.Target = () => part;
                        shown.Title = shown.Title ?? Own("tour." + target + ".title");
                        shown.Text = shown.Text ?? Own("tour." + target + ".text");
                    }
                    else if (parts.Elements.TryGetValue(target, out FrameworkElement field))
                    {
                        int index = pages.FindIndex(p => Inside(field, p.Page));
                        Setting setting = _spec.ResolvedSettings.FirstOrDefault(s => s.Key == target);
                        if (index < 0 || setting?.ByHand == true)
                            continue;
                        shown.Target = () => field;
                        shown.Show = () => { ShowPage(index); PageTabs.Reveal(field); };
                        shown.Title = shown.Title ?? setting?.Label ?? Conventions.Humanize(target);
                        shown.Text = shown.Text ?? setting?.Help;
                    }
                    else
                        continue;
                    if (string.IsNullOrEmpty(shown.Title) && string.IsNullOrEmpty(shown.Text))
                        continue;
                    stops.Add(shown);
                }
                return stops;
            }
            startTour = () =>
            {
                tour?.End();
                List<Tour.Stop> stops = TourStops();
                int back = current;
                // A stop on a page of a folded group unfolds it while the tour runs. When it ends, the page that was in
                // front comes back, and with it the user's folding.
                touring = stops.Count > 0;
                tour = Tour.Start(window, layers, stops, () =>
                {
                    tour = null;
                    touring = false;
                    revealed.Clear();
                    if (back < pages.Count)
                        ShowPage(back);
                });
            };

            int startPage = _spec.ReopenPageId == null ? -1 : pages.FindIndex(p => p.Spec.Id == _spec.ReopenPageId);
            _spec.ReopenPageId = null;
            // A window opened anew starts on the first page the rail shows, so a group the user folded stays folded;
            // with every page in a folded group it starts on the first, whose group unfolds.
            if (startPage < 0 && headings.Count > 0)
                startPage = pages.FindIndex(p => !p.Spec.Bottom && (p.Spec.Group == null || !Folded(p.Spec.Group)));
            ShowPage(startPage < 0 ? 0 : startPage);
            if (keepOffset != null && PageTabs.ScrollerOf(pages[current].Page) is ScrollViewer scroller)
            {
                double offset = keepOffset.Value;
                keepOffset = null;
                window.Dispatcher.BeginInvoke(new Action(() => scroller.ScrollToVerticalOffset(offset)), DispatcherPriority.Loaded);
            }

            if (layout.Rainbow)
                rainbowTimer = Rainbow.Start(root, headerBorder, rail.Items);

            if (Capture != null && !captureStarted)
            {
                captureStarted = true;
                WindowCapture request = Capture;
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = -20000;
                window.Top = -20000;
                window.ShowInTaskbar = false;
                window.ContentRendered += (s, e) => window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    Directory.CreateDirectory(request.Folder);
                    // Text drawn on a transparent bitmap loses its ClearType and comes out faint: the shot gets the
                    // window's background under everything.
                    if (root.Background == null)
                        root.Background = window.Background;
                    if (request.Problems)
                    {
                        // The window with the red "i" (problems-closed.png), then with its panel open (problems.png).
                        window.UpdateLayout();
                        WindowCapture.Settle(Math.Max(300, request.SettleMs / 3));
                        string closed = Path.Combine(request.Folder, "problems-closed.png");
                        WindowCapture.Save(layers, closed, layers.ActualWidth, layers.ActualHeight);
                        request.Written.Add(closed);
                        openProblems?.Invoke();
                        window.UpdateLayout();
                        WindowCapture.Settle(Math.Max(300, request.SettleMs / 3));
                        string opened = Path.Combine(request.Folder, "problems.png");
                        WindowCapture.Save(layers, opened, layers.ActualWidth, layers.ActualHeight);
                        request.Written.Add(opened);
                        closeConfirmed = true;
                        window.Close();
                        return;
                    }
                    if (request.Search != null)
                    {
                        // The search bar with what was asked for typed in (search.png), then where its first result
                        // leads, ringed (search-found.png).
                        window.UpdateLayout();
                        search.Open();
                        search.Box.Text = request.Search;
                        window.UpdateLayout();
                        WindowCapture.Settle(Math.Max(300, request.SettleMs / 3));
                        string listed = Path.Combine(request.Folder, "search.png");
                        WindowCapture.Save(layers, listed, layers.ActualWidth, layers.ActualHeight);
                        request.Written.Add(listed);
                        search.GoToSelected();
                        window.UpdateLayout();
                        WindowCapture.Settle(600);
                        string found = Path.Combine(request.Folder, "search-found.png");
                        WindowCapture.Save(layers, found, layers.ActualWidth, layers.ActualHeight);
                        request.Written.Add(found);
                        closeConfirmed = true;
                        window.Close();
                        return;
                    }
                    if (request.Tour)
                    {
                        // The tour, stop by stop, as the user sees it: tour-01.png, tour-02.png, ...
                        startTour?.Invoke();
                        for (int stop = 0; tour != null && stop < tour.Count; stop++)
                        {
                            tour.Go(stop);
                            window.UpdateLayout();
                            WindowCapture.Settle(Math.Max(300, request.SettleMs / 3));
                            string file = Path.Combine(request.Folder, $"tour-{(stop + 1).ToString("00", System.Globalization.CultureInfo.InvariantCulture)}.png");
                            WindowCapture.Save(layers, file, layers.ActualWidth, layers.ActualHeight);
                            request.Written.Add(file);
                        }
                        tour?.End();
                        closeConfirmed = true;
                        window.Close();
                        return;
                    }
                    for (int i = 0; i < pages.Count; i++)
                    {
                        string id = pages[i].Spec.Id;
                        if (request.Only != null && !request.Only.Contains(id))
                            continue;
                        ShowPage(i);
                        string named = request.Names != null && request.Names.TryGetValue(id, out string name) ? name : id;
                        // A page with tabs: each tab, the first under the page's name, the others with the tab's id
                        // behind it ("broadcaster-online"). The first is shown again after.
                        var tabs = PageTabs.Of(pages[i].Page);
                        int tabCount = tabs != null && tabs.Stops.Count > 1 ? tabs.Stops.Count : 1;
                        for (int t = 0; t < tabCount; t++)
                        {
                            if (tabs != null && tabs.Stops.Count > 1)
                                tabs.Select(t, false);
                            window.UpdateLayout();
                            WindowCapture.Settle(request.SettleMs);
                            if (request.Pick > 0)
                                foreach (DataGrid grid in WindowCapture.Descendants(window).OfType<DataGrid>())
                                    if (grid.Items.Count >= request.Pick)
                                        grid.SelectedIndex = request.Pick - 1;
                            // The page at its full height: the content is laid out taller than the window by what the page
                            // would scroll (a window cannot grow past the screen), photographed, and put back.
                            ScrollViewer scroll = PageTabs.ScrollerOf(pages[i].Page) ?? WindowCapture.Descendants(pages[i].Page).OfType<ScrollViewer>().FirstOrDefault(v => v.ScrollableHeight > 0);
                            double width = root.ActualWidth, height = root.ActualHeight;
                            if (scroll != null && scroll.ScrollableHeight > 0)
                            {
                                height = Math.Min(request.MaxHeight, height + scroll.ScrollableHeight + 2);
                                root.Measure(new Size(width, height));
                                root.Arrange(new Rect(0, 0, width, height));
                                root.UpdateLayout();
                                WindowCapture.Settle(300);
                                root.Measure(new Size(width, height));
                                root.Arrange(new Rect(0, 0, width, height));
                            }
                            string shot = t == 0 ? named : $"{named}-{tabs.Tabs[t].Id}";
                            string file = Path.Combine(request.Folder, $"{shot}.png");
                            WindowCapture.Save(root, file, width, height);
                            root.InvalidateMeasure();
                            window.UpdateLayout();
                            request.Written.Add(file);
                        }
                        if (tabCount > 1)
                            tabs.Select(0, false);
                    }
                    closeConfirmed = true;
                    window.Close();
                }), DispatcherPriority.ApplicationIdle);
            }
        }

        Build();

        // The first open of a window with a tour shows it, once: the layout file remembers that it was shown.
        bool tourOffered = false;
        window.ContentRendered += (s, e) =>
        {
            if (tourOffered || Capture != null)
                return;
            tourOffered = true;
            if (_spec.Tour.Count == 0 || _spec.Customizing || layout.TourSeen)
                return;
            layout.TourSeen = true;
            try
            {
                layout.Save();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                _log.Warn($"{_spec.LogPrefix} {LayoutFile.FileName} not written (the tour will show again): {ex.Message}");
            }
            window.Dispatcher.BeginInvoke(new Action(() => startTour?.Invoke()), DispatcherPriority.Loaded);
        };

        window.Closing += (s, e) =>
        {
            closingAt = window.RestoreBounds;
            closingMaximized = window.WindowState == WindowState.Maximized;
            if (_shuttingDown)
                return;
            // The game is being asked before a save: the answer comes within seconds, and the save it belongs to
            // is not left half done.
            if (_busy)
            {
                e.Cancel = true;
                return;
            }
            if (closeConfirmed)
                return;
            int n = changes();
            if (n == 0)
                return;
            MessageBoxResult confirm = MessageBox.Show(
                n == 1 ? Text.T("dialog.discard.one") : Text.T("dialog.discard.many", n),
                Text.T("dialog.unsaved.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
                e.Cancel = true;
        };

        if (watch.Any)
            Task.Run(async () =>
            {
                while (!watching.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(ActionWatch.Interval, watching.Token);
                    }
                    // On a task of its own, which nothing else guards: whatever ends the wait ends the watch.
                    catch (Exception)
                    {
                        break;
                    }
                    // The host answers on Streamer.bot's thread; the window takes the answer on its own.
                    Dictionary<string, KeyValuePair<string, string>> told = watch.Ask();
                    if (told == null || watching.IsCancellationRequested)
                        continue;
                    try
                    {
                        _ = window.Dispatcher.BeginInvoke(new Action(() => { if (watch.Take(told)) actionsChanged?.Invoke(); }));
                    }
                    // On a task of its own, which nothing else guards: a window that is gone ends the watch.
                    catch (Exception)
                    {
                        break;
                    }
                }
            });

        window.Closed += (s, e) =>
        {
            _window = null;
            watching.Cancel();
            rainbowTimer?.Stop();
            Theme.IsRainbow = false;

            // Rainbow is a one-off, like the games' Egg: off again once the window closes.
            bool rainbow = layout.Rainbow;
            if (rainbow)
                layout.Rainbow = false;
            // The size it closes with is the size it opens with next time. The preview's screenshots keep none.
            bool resized = Capture == null && !closingAt.IsEmpty && Keep(_spec, layout, closingAt.Size, closingMaximized);
            bool moved = Capture == null && KeepPlace(layout, openedAt, closingAt);
            if (rainbow || resized || moved)
            {
                try
                {
                    layout.Save();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    string lost = string.Join(", ", new[] { rainbow ? "rainbow mode stays on" : null, resized ? "the window's size is not kept" : null, moved ? "the window's place is not kept" : null }.Where(t => t != null));
                    _log.Warn($"{_spec.LogPrefix} {LayoutFile.FileName} not written ({lost}): {ex.Message}");
                }
            }
        };

        _window = window;
        window.ShowDialog();
    }

    private bool ApplyAndSave(JObject settings, UIElement root, WindowParts parts, Dictionary<object, string> baseline = null, ISet<string> repairs = null)
    {
        try
        {
            // A number field without a usable number, a time field without a time of day: named, nothing saved.
            string invalid = FieldBinding.WhyNotSaved(root, out string invalidTitle);
            if (invalid != null)
            {
                MessageBox.Show(invalid, invalidTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            parts.CommitNames();
            // A draft: the window's copy takes the values only once they are written, so a save that is declined (a
            // warning, a game that did not check) leaves nothing behind that a rebuild would show as saved.
            var draft = (JObject)settings.DeepClone();
            FieldBinding.Save(draft, root);
            // The fields as the draft has them become the baseline once it is written. The game's check below runs
            // the window's dispatcher, and what reaches the fields meanwhile (an answer's `set`, a timer) is not in
            // the draft: it stays unsaved instead of counting as saved.
            var drafted = new Dictionary<object, string>();
            FieldBinding.Snapshot(root, drafted);
            // After that save: a number it pulled into its min/max shows the limit now and counts as changed; so do
            // the numbers the window showed repaired since it opened, and what the window's own clamp changed.
            HashSet<string> changed = FieldBinding.ChangedKeys(root, baseline);
            if (repairs != null)
                changed.UnionWith(repairs);
            if (_spec.Clamp != null)
            {
                var unclamped = (JObject)draft.DeepClone();
                _spec.Clamp(draft);
                foreach (JProperty property in draft.Properties())
                    if (!JToken.DeepEquals(property.Value, unclamped[property.Name]))
                        changed.Add(property.Name);
            }

            if (!Checked(draft))
                return false;

            // What is written is the file as it is now with the window's changes laid over it, not the copy the window
            // read when it opened: a key the game wrote meanwhile (a viewer added from chat, a suggested question, a
            // status) survives a save that did not touch it, and a list file is written only when its list changed.
            // A file that cannot be opened stops the save (the dialog names why); a damaged one is written from the
            // window as before.
            JObject target = draft;
            ISet<string> only = null;
            // The lists the project writes to as well (rowKey) among what the user changed, each with the rows the
            // window loaded: such a list is not put over the file's but merged with it (ListMerge), so a row the
            // project added or removed meanwhile stays added or removed. One in a file of its own is merged where
            // that file is read to be written (Sidecars.Split), one in the settings file here.
            var merging = new Dictionary<string, JArray>(StringComparer.Ordinal);
            if (baseline != null)
            {
                foreach (Setting list in _spec.ResolvedSettings.Where(s => changed.Contains(s.Key) && ListMerge.Applies(s) && draft[s.Key] is JArray))
                    if ((parts.Lists.TryGetValue(list.Key, out ListEditor shown) ? shown.LoadedRows : settings[list.Key] as JArray) is JArray loaded)
                        merging[list.Key] = loaded;
                SettingsLoad now = LoadSettings();
                if (now.Damaged == null)
                {
                    target = now.Settings;
                    // A list file that cannot be read now keeps the window's copy of its lists, not the defaults.
                    var unreadable = new HashSet<string>(StringComparer.Ordinal);
                    Sidecars.Load(target, _spec.ResolvedSettings, _spec.SettingsPath, null, _spec.LogPrefix, unreadable);
                    foreach (string key in changed.Concat(unreadable))
                    {
                        if (draft[key] == null)
                            continue;
                        Setting inSettingsFile = merging.ContainsKey(key) ? _spec.ResolvedSettings.FirstOrDefault(s => s.Key == key && string.IsNullOrWhiteSpace(s.File)) : null;
                        target[key] = inSettingsFile != null && target[key] is JArray theirs
                            ? ListMerge.Merge(merging[key], (JArray)draft[key], theirs, inSettingsFile)
                            : draft[key].DeepClone();
                    }
                }
                only = changed;
            }
            // A value kept in a global of Streamer.bot is the window's, never the file's: what an older file holds
            // under its key is not laid over it, and Split leaves the key out of what is written.
            Globals.Keep(target, draft, _spec.ResolvedSettings);
            _store.Save(Sidecars.Split(target, _spec.ResolvedSettings, _spec.SettingsPath, only, _unreadableLists, merging, _log, _spec.LogPrefix));
            // The globals the user changed go to the host now, before the project hears of the save: it reads them
            // from there. One the host did not take keeps its old value here and stays an unsaved change.
            List<Setting> unwritten = Globals.Write(draft, changed, _spec.ResolvedSettings, _hooks);
            foreach (Setting setting in unwritten)
            {
                if (settings[setting.Key] != null)
                    target[setting.Key] = settings[setting.Key].DeepClone();
                else
                    target.Remove(setting.Key);
                Failed($"'{setting.Label ?? setting.Key}' could not be written to Streamer.bot's global '{setting.Global}'; it is still unsaved.");
            }
            // The lists the project keeps itself (rowsFrom) among what the user changed go to the project now, each
            // with the rows the window was handed, so the project can tell the user's changes from its own since. It
            // answers the rows as it keeps them. One it did not take stays an unsaved change.
            var keptRows = new Dictionary<string, JArray>(StringComparer.Ordinal);
            var notKept = new List<Setting>();
            if (baseline != null)
                foreach (Setting list in _spec.ResolvedSettings.Where(s => ProjectRows.Applies(s) && changed.Contains(s.Key) && draft[s.Key] is JArray))
                {
                    // With the values as they stand in the window, the ones that are never saved included: the
                    // dropdown that picks whose rows these are is such a field. The rows are the draft's.
                    var request = (JObject)draft.DeepClone();
                    FieldBinding.Save(request, root, transientToo: true);
                    request[list.Key] = draft[list.Key].DeepClone();
                    request[list.Key + ProjectRows.LoadedSuffix] = (parts.Lists.TryGetValue(list.Key, out ListEditor handed) ? handed.LoadedRows : null)?.DeepClone() ?? new JArray();
                    string answer = null, why = null;
                    try
                    {
                        answer = Patient.Wait(() => _hooks.Test(ProjectRows.SaveRequest + list.Key, request), Busy);
                    }
                    catch (OperationCanceledException)
                    {
                        // The window is gone.
                        return false;
                    }
                    // The project's code: whatever it throws is why the list is not saved.
                    catch (Exception ex)
                    {
                        why = ex.Message;
                    }
                    JArray rows = why == null ? ProjectRows.Rows(answer, out why) : null;
                    if (rows != null)
                        keptRows[list.Key] = rows;
                    else
                    {
                        notKept.Add(list);
                        Failed($"'{list.Label ?? list.Key}' could not be saved: {why} It is still unsaved.");
                    }
                }
            // The window's copy is now what was written, so the next save and a rebuild start from there.
            foreach (JProperty property in target.Properties().ToList())
                settings[property.Name] = property.Value.DeepClone();
            if (baseline != null)
            {
                var stillUnsaved = new HashSet<string>(unwritten.Select(setting => setting.Key).Concat(notKept.Select(setting => setting.Key)), StringComparer.Ordinal);
                Dictionary<object, string> before = stillUnsaved.Count == 0 ? null : new Dictionary<object, string>(baseline);
                baseline.Clear();
                foreach (KeyValuePair<object, string> field in drafted)
                    baseline[field.Key] = before != null && before.TryGetValue(field.Key, out string was) && field.Key is FrameworkElement control
                        && stillUnsaved.Contains(FieldTag.Of(control.Tag)?.Key ?? "") ? was : field.Value;
            }
            // A list the project took shows the rows it keeps (renumbered, with what its own side added), and those
            // are what the window was handed from now on. One typed in while the project worked keeps its rows.
            foreach (KeyValuePair<string, JArray> pair in keptRows)
            {
                if (!parts.Lists.TryGetValue(pair.Key, out ListEditor editor))
                    continue;
                if (!drafted.TryGetValue(editor, out string asDrafted) || editor.Serialized == asDrafted)
                {
                    editor.Reload(pair.Value);
                    if (baseline != null)
                        baseline[editor] = editor.Serialized;
                }
                else
                    editor.LoadedRows = (JArray)pair.Value.DeepClone();
            }
            // A merged list shows what was written, the project's rows among its own, and that is what the window
            // loaded from now on. One typed in while the project checked keeps its rows, still unsaved: what it held
            // when Save was pressed is what it loaded.
            foreach (string key in merging.Keys)
            {
                if (!parts.Lists.TryGetValue(key, out ListEditor editor))
                    continue;
                if (target[key] is JArray written && (!drafted.TryGetValue(editor, out string asDrafted) || editor.Serialized == asDrafted))
                {
                    editor.Reload(written);
                    if (baseline != null)
                        baseline[editor] = editor.Serialized;
                }
                else if (draft[key] is JArray held)
                    editor.LoadedRows = (JArray)held.DeepClone();
            }
            SafeHook(() => _hooks.OnSaved(settings));
            _log.Info($"{_spec.LogPrefix} Settings saved.");
            return true;
        }
        // The whole save runs the project's Clamp, check and hooks: whatever fails, the window says so and stays open.
        catch (Exception ex)
        {
            Failed($"Save error: {ex.Message}");
            Box(Text.T("dialog.saveFailed.text", ex.Message), Text.T("dialog.saveFailed.title"), MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    /// <summary>The search bar of the window as it is built now, for the tests and the screenshots.</summary>
    internal SearchBar Search => _search;
    private SearchBar _search;

    // The first element of that type and name under a page, by its logical tree (a page not yet shown has no visual one).
    private static T Named<T>(DependencyObject root, string name) where T : FrameworkElement
    {
        if (root is T match && match.Name == name)
            return match;
        foreach (DependencyObject child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            T found = Named<T>(child, name);
            if (found != null)
                return found;
        }
        return null;
    }

    /// <summary>The width the page title keeps at least beside the header's pills and buttons, as the window
    /// narrows; a longer title ends in an ellipsis.</summary>
    private const double LeastTitle = 120;

    /// <summary>How wide an element of the header or footer is when it has all the room it wants: a row of pills
    /// or buttons as the sum of its parts, which a narrow window would cut.</summary>
    private static double Natural(FrameworkElement element)
    {
        if (element == null || element.Visibility == Visibility.Collapsed)
            return 0;
        if (element is StackPanel row && row.Orientation == Orientation.Horizontal)
            return row.Margin.Left + row.Margin.Right
                + row.Children.OfType<UIElement>().Where(c => c.Visibility != Visibility.Collapsed).Sum(c => c.DesiredSize.Width);
        return element.DesiredSize.Width;
    }

    /// <summary>Whether <paramref name="element"/> sits somewhere inside <paramref name="page"/>, laid out or not.</summary>
    private static bool Inside(DependencyObject element, DependencyObject page)
    {
        for (DependencyObject node = element; node != null; node = LogicalTreeHelper.GetParent(node) ?? (node is Visual || node is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null))
            if (ReferenceEquals(node, page))
                return true;
        return false;
    }

    /// <summary>Whether an element shows once its page is in front: neither it nor anything between it and the page
    /// is hidden. The page itself is not asked: only the one in front is visible. Nor is the panel of a tab: showing
    /// the tab shows it.</summary>
    public static bool ShownOn(DependencyObject element, DependencyObject page)
    {
        for (DependencyObject node = element; node != null && !ReferenceEquals(node, page); node = LogicalTreeHelper.GetParent(node) ?? (node is Visual || node is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null))
            if (node is UIElement shown && shown.Visibility != Visibility.Visible && !(node is ScrollViewer panel && Equals(panel.Tag, PageTabs.PanelTag)))
                return false;
        return true;
    }

    /// <summary>The title of a page's tab by its id, as the strip shows it; null for a page without tabs.</summary>
    private static string TabTitle((PageSpec Spec, UIElement Page) page, string tabId)
    {
        if (tabId == null || page.Spec.Tabs.Count < 2)
            return null;
        return page.Spec.Tabs.FirstOrDefault(t => t.Id == tabId)?.Title;
    }

    /// <summary>What stands between settings and their file, for a save and an import alike: the window's own
    /// warnings and the game's check. False when the user declined to write them, or the window went meanwhile.</summary>
    private bool Checked(JObject draft)
    {
        List<string> warnings = _spec.Warnings?.Invoke(draft) ?? [];
        string fromHost = null;
        // Asked off the window's thread: a game that takes its time leaves the window alive, without input.
        try
        {
            fromHost = Patient.Wait(() => _hooks.Validate(draft), Busy);
        }
        catch (OperationCanceledException)
        {
            // The window is gone; nothing is saved behind it.
            return false;
        }
        // The project's check: whatever it throws is logged, and the window's own warnings still count.
        catch (Exception ex)
        {
            _log.Warn($"{_spec.LogPrefix} Host hook failed: {ex.Message}");
            _problems.Add($"The project's handler failed: {ex.Message}");
        }
        // The settings action tells "the game did not answer" from "no problems".
        if (Patient.IsNoAnswer(fromHost))
        {
            string why = Patient.Why(fromHost);
            MessageBoxResult unchecked_ = Box(Text.T("dialog.unchecked.text", why.Length > 0 ? why : "-"), Text.T("dialog.unchecked.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (unchecked_ != MessageBoxResult.Yes)
                return false;
            fromHost = null;
        }
        if (!string.IsNullOrWhiteSpace(fromHost))
            warnings.AddRange(fromHost.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0));
        if (warnings.Count > 0)
        {
            MessageBoxResult proceed = Box(Text.T("dialog.warnings.text", string.Join("\n  • ", warnings)), Text.T("dialog.warnings.title"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (proceed != MessageBoxResult.Yes)
                return false;
        }
        return true;
    }

    /// <summary>A message box modal to the window, for what follows the game's check. Without an owner WPF takes the
    /// active window, and the user may have gone to another one while the game took its time: the box then left the
    /// window open to clicks and to its X, with the save still waiting for the answer.</summary>
    private MessageBoxResult Box(string text, string title, MessageBoxButton buttons, MessageBoxImage image)
    {
        Window window = _window;
        return window != null ? MessageBox.Show(window, text, title, buttons, image) : MessageBox.Show(text, title, buttons, image);
    }

    private void SafeHook(Action hook)
    {
        try
        {
            hook();
        }
        // The project's hook: whatever it throws is logged and listed.
        catch (Exception ex)
        {
            _log.Warn($"{_spec.LogPrefix} Host hook failed: {ex.Message}");
            _problems.Add($"The project's handler failed: {ex.Message}");
        }
    }

    private sealed class NullLog : IHostLog
    {
        public void Info(string message)
        {
        }
        public void Warn(string message)
        {
        }
        public void Error(string message)
        {
        }
    }
}

/// <summary>What <see cref="Shell.Capture"/> asks for: the folder, which pages (null: all) and under which file
/// names, how long each page gets for pictures to arrive, which grid row to pick, the tallest a shot may be.</summary>
public sealed class WindowCapture
{
    /// <summary>Where the pictures go; created when missing.</summary>
    public string Folder;
    /// <summary>The ids of the pages to photograph; null: every page.</summary>
    public HashSet<string> Only;
    /// <summary>A page id's file name (without .png) where it is not the id itself.</summary>
    public Dictionary<string, string> Names;
    /// <summary>How long each page gets for pictures to arrive before its shot, in milliseconds.</summary>
    public int SettleMs = 1500;
    /// <summary>The row (from 1) every data grid with that many rows has selected in the shot; 0: none.</summary>
    public int Pick;
    /// <summary>The tallest a page's shot may grow to show what the page would scroll, in pixels.</summary>
    public double MaxHeight = 2400;
    /// <summary>Photograph the window's tour, one shot per stop, instead of the pages.</summary>
    public bool Tour;
    /// <summary>Photograph the window with its red "i", then with the problems panel open, instead of the pages.</summary>
    public bool Problems;
    /// <summary>Photograph the search instead of the pages: the bar with this typed into it (search.png), then the
    /// window after going to the first result (search-found.png).</summary>
    public string Search;
    /// <summary>The files written, in order; filled while the capture runs.</summary>
    public readonly List<string> Written = [];

    /// <summary>Writes the element as it is drawn now to a PNG file, at its own size.</summary>
    public static void Save(FrameworkElement element, string file) => Save(element, file, element.ActualWidth, element.ActualHeight);

    /// <summary>Writes the element to a PNG file at the given size, at the screen's DPI.</summary>
    public static void Save(FrameworkElement element, string file, double width, double height)
    {
        var source = PresentationSource.FromVisual(element);
        double dpiX = 96, dpiY = 96;
        if (source?.CompositionTarget != null)
        {
            dpiX = 96 * source.CompositionTarget.TransformToDevice.M11;
            dpiY = 96 * source.CompositionTarget.TransformToDevice.M22;
        }
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)Math.Ceiling(width * dpiX / 96), (int)Math.Ceiling(height * dpiY / 96), dpiX, dpiY, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using FileStream stream = File.Create(file);
        encoder.Save(stream);
    }

    /// <summary>Runs the dispatcher for a while, so what arrives on other threads (emote pictures) is drawn.</summary>
    public static void Settle(int ms)
    {
        if (ms <= 0)
            return;
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
        timer.Tick += (s, e) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Everything in the visual tree under <paramref name="root"/>, depth first.</summary>
    public static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (DependencyObject d in Descendants(child))
                yield return d;
        }
    }
}

/// <summary>The rainbow mode: headings, rail borders and the header line cycle through the hues.</summary>
public static class Rainbow
{
    /// <summary>Starts the cycle on the window's headings and large text under <paramref name="root"/>, the rail's
    /// items and the header's border; the caller stops the timer it returns.</summary>
    public static DispatcherTimer Start(object root, Border headerBorder, List<Border> railItems)
    {
        var textTargets = new List<TextBlock>();
        FieldBinding.VisitTree(root, obj =>
        {
            if (obj is TextBlock tb && (tb.FontWeight == FontWeights.SemiBold || tb.FontWeight == FontWeights.Bold || tb.FontSize >= 13))
                textTargets.Add(tb);
        });
        var rails = railItems.ToList();
        Theme.IsRainbow = true;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        timer.Tick += (s, e) =>
        {
            Theme.RainbowTick();
            for (int i = 0; i < textTargets.Count; i++)
                textTargets[i].Foreground = Theme.RainbowBrush(i * 18.0);
            for (int i = 0; i < rails.Count; i++)
                rails[i].BorderBrush = Theme.RainbowBrush(i * 24.0);
            headerBorder.BorderBrush = Theme.RainbowBrush(0);
        };
        timer.Start();
        return timer;
    }
}
