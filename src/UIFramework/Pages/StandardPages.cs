using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json.Linq;
using Run = System.Windows.Documents.Run;

namespace UIFramework;

/// <summary>
/// The pages every host gets for free. Each builder takes the page context and returns the page's root, or
/// null when the spec has nothing for it (no messages, no log), in which case the shell leaves the page out.
/// </summary>
public static class StandardPages
{
    /// <summary>The About page, at the foot of the rail.</summary>
    public static PageSpec About(string title = "About", string glyph = "ℹ️") => new("about", title, glyph, BuildAbout, bottom: true);
    /// <summary>The Help page, at the foot of the rail.</summary>
    public static PageSpec Help(string title = "Help", string glyph = "📖") => new("help", title, glyph, BuildHelp, bottom: true);
    /// <summary>The Log page.</summary>
    public static PageSpec Log(string title = "Log", string glyph = "📜") => new("log", title, glyph, BuildLog);
    /// <summary>The Messages page.</summary>
    public static PageSpec Messages(string title = "Messages", string glyph = "💬") => new("messages", title, glyph, BuildMessages);

    // ---- About ----------------------------------------------------------------------------------------

    /// <summary>The About page: name, versions and what the project does, the update switches, the credits, the
    /// project's wide sections, then its sections of links beside the project's links, and the framework's logo as a
    /// watermark under all of it, which nothing a project declares can take away or cover.</summary>
    public static UIElement BuildAbout(PageContext ctx) => BuildAbout(ctx, null);

    /// <summary>The About page with switches of the project's own under the framework's (updates, stable releases
    /// only), in their look.</summary>
    internal static UIElement BuildAbout(PageContext ctx, List<Setting> switches)
    {
        WindowSpec spec = ctx.Spec;
        StackPanel page = Ui.PageStack();
        // The game's credits and its own links are declared texts like the sections': translated where the
        // conventions or the game's Tx know them.
        string T(string declared) => ctx.Worded(declared);

        // No logo declared: no empty square beside the name.
        var logo = new Decoration { Width = 72, Height = 72, Margin = new Thickness(0, 0, 14, 0) };
        if (string.IsNullOrWhiteSpace(spec.LogoUrl))
            logo.Visibility = Visibility.Collapsed;
        else
            Web.LoadImageAsync(logo, spec.LogoUrl);
        var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(new TextBlock { Text = spec.Title, FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Theme.LabelFg });
        names.Children.Add(new TextBlock
        {
            Text = Text.T("about.version", spec.Version ?? "?", Entry.FrameworkVersion),
            FontSize = 12,
            Foreground = Theme.SubFg,
            Margin = new Thickness(0, 2, 0, 0)
        });
        // What the project does, in a line of its own under the version.
        if (!string.IsNullOrWhiteSpace(spec.About.Description))
        {
            TextBlock description = Ui.TextWithLinks(T(spec.About.Description), ctx.OpenUrl);
            description.FontSize = 12.5;
            description.Foreground = Theme.LabelFg;
            description.Margin = new Thickness(0, 6, 0, 0);
            names.Children.Add(description);
        }
        // Whether this game takes part in the one update notice in chat per Streamer.bot start.
        if (ctx.Layout != null)
        {
            var notices = new CheckBox
            {
                Content = Text.T("about.updateNotices"),
                IsChecked = ctx.Layout.UpdateNotices,
                ToolTip = Text.T("about.updateNotices.tip"),
                Template = Ui.SwitchTemplate(),
                Foreground = Theme.SubFg,
                FontSize = 12,
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 6, 0, 0)
            };
            AutomationProperties.SetName(notices, Text.T("about.updateNotices"));
            notices.Click += (s, e) =>
            {
                ctx.Layout.UpdateNotices = notices.IsChecked == true;
                try
                {
                    ctx.Layout.Save();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    ctx.Log?.Warn($"{spec.LogPrefix} {LayoutFile.FileName}: {ex.Message}");
                }
            };
            names.Children.Add(notices);
            // Stable releases only, for every extension in this Streamer.bot: kept beside the shared DLL (loader.json).
            var stable = new CheckBox
            {
                Content = Text.T("about.stableOnly"),
                IsChecked = LoaderSettings.StableOnly,
                ToolTip = Text.T("about.stableOnly.tip"),
                Template = Ui.SwitchTemplate(),
                Foreground = Theme.SubFg,
                FontSize = 12,
                Cursor = Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 4, 0, 0)
            };
            AutomationProperties.SetName(stable, Text.T("about.stableOnly"));
            stable.Click += (s, e) =>
            {
                if (LoaderSettings.SetStableOnly(stable.IsChecked == true))
                    return;
                ctx.Log?.Warn($"{spec.LogPrefix} {LoaderSettings.FilePath} could not be read or written; stable releases only stays {(LoaderSettings.StableOnly ? "on" : "off")}.");
                stable.IsChecked = LoaderSettings.StableOnly;
            };
            names.Children.Add(stable);
        }
        if (switches != null && switches.Count > 0)
        {
            var mine = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            SchemaPage.FillInto(ctx, mine, switches);
            if (ctx.Customizing)
                Customize.AcceptDrops(ctx, null, mine, "about", mine);
            foreach (Setting s in switches)
                if (ctx.Parts.Switches.TryGetValue(s.Key, out CheckBox toggle))
                {
                    toggle.Foreground = Theme.SubFg;
                    toggle.FontSize = 12;
                }
            names.Children.Add(mine);
        }
        if (!string.IsNullOrWhiteSpace(spec.About.Credits))
            names.Children.Add(new TextBlock
            {
                Text = T(spec.About.Credits),
                FontSize = 12,
                Foreground = Theme.SubFg,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            });
        var head = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
        DockPanel.SetDock(logo, Dock.Left);
        head.Children.Add(logo);
        head.Children.Add(names);
        page.Children.Add(head);

        // The credits as a table in a box, like an action's answer: the labels grey in a column of their own.
        if (spec.About.CreditRows.Count > 0)
        {
            page.Children.Add(Ui.Section(Text.T("about.credits")));
            var rows = new StackPanel();
            Grid.SetIsSharedSizeScope(rows, true);
            foreach (Credit credit in spec.About.CreditRows)
                rows.Children.Add(CreditRow(string.IsNullOrWhiteSpace(credit.Label) ? "" : T(credit.Label), T(credit.Text), ctx));
            page.Children.Add(new Border
            {
                Background = new SolidColorBrush(Theme.Surface),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12, 8, 12, 8),
                Child = rows
            });
        }

        // The project's sections with more than links (what it needs, how to support it) over the full width, in the
        // order it declares them. Then two columns: its sections of links on the left, its links and the framework's
        // on the right. A window too narrow for both has them under each other; a project with only one of them has
        // it over the full width.
        static bool Wide(HelpSection section) => section.Wide ?? section.Lines.Any(line => line.LinkText == null);
        foreach (HelpSection section in spec.About.Sections.Where(Wide))
            AddSection(page, section, ctx, false);
        var own = new StackPanel();
        foreach (HelpSection section in spec.About.Sections.Where(section => !Wide(section)))
            AddSection(own, section, ctx, false);
        var project = new StackPanel();
        // Every address once: a project that lists its repository or releases among its own links (as the
        // framework already does from `releases`) does not get them twice.
        var shown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Line(params (string Text, string Url, string Name)[] links)
        {
            var fresh = links.Where(link => !string.IsNullOrWhiteSpace(link.Url) && shown.Add(link.Url.Trim().TrimEnd('/'))).ToList();
            if (fresh.Count > 0)
                project.Children.Add(Ui.LinksLine(fresh, ctx.OpenUrl));
        }
        if (spec.RepoUrl != null)
            Line(("GitHub", spec.RepoUrl, Text.T("about.onGitHub", spec.Title)), (Text.T("about.releases"), spec.ReleasesUrl, null));
        foreach (Link link in spec.About.Links)
            Line((T(link.Text), link.Url, null));
        // Then the links every window ends with, line by line as conventions/keys.json lists them (where to report a
        // problem, the framework's page beside Streamer.bot's): a text is a window text's key or the text itself.
        if (spec.About.ShowDefaultLinks)
        {
            Conventions conventions = spec.Conventions ?? Conventions.Default;
            foreach (List<Link> line in conventions.AboutLinkLines)
                Line(line
                    .Where(link => spec.About.ShowStreamerBotLink || link.Url.IndexOf("streamer.bot", StringComparison.OrdinalIgnoreCase) < 0)
                    .Select(link => (Text.T(link.Text), link.Url.Trim() == "{issues}" ? (spec.RepoUrl != null ? $"{spec.RepoUrl}/issues" : conventions.FrameworkIssues) : link.Url, (string)null))
                    .ToArray());
        }
        if (project.Children.Count > 0)
            project.Children.Insert(0, Ui.Section(Text.T("about.project")));
        FrameworkElement[] columns = new[] { own, project }.Where(column => column.Children.Count > 0).ToArray<FrameworkElement>();
        if (columns.Length > 1)
            page.Children.Add(Ui.Columns(columns, least: 240, gap: 24));
        else if (columns.Length == 1)
            page.Children.Add(columns[0]);

        // The framework's logo, faint like a watermark, in the bottom right corner: this window is the original
        // UIFramework. Under the content, never over it: the page is at least as tall as the view, the logo in
        // its last row, so a short page has it in the corner and a long one at its end.
        FrameworkElement mark = Watermark(ctx);
        if (mark == null)
            return Ui.Scroll(page);
        var body = new Grid();
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.Children.Add(page);
        Grid.SetRow(mark, 1);
        body.Children.Add(mark);
        ScrollViewer scroll = Ui.Scroll(body);
        body.SetBinding(FrameworkElement.MinHeightProperty, new Binding("ViewportHeight") { Source = scroll });
        return scroll;
    }

    /// <summary>A line of the credits: the label in the box's grey column, what it credits beside it with its links;
    /// without a label the text takes the whole line.</summary>
    private static FrameworkElement CreditRow(string label, string text, PageContext ctx)
    {
        TextBlock value = Ui.TextWithLinks(text, ctx.OpenUrl);
        value.FontSize = 12.5;
        value.Foreground = Theme.LabelFg;
        value.VerticalAlignment = VerticalAlignment.Center;
        var row = new Grid { Margin = new Thickness(0, 2, 0, 2), MinHeight = 22 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, SharedSizeGroup = "CreditLabel" });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (label.Length > 0)
        {
            // A long label (another language's) wraps rather than pushing the text out of the box.
            row.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                Foreground = Theme.SubFg,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 180,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 24, 0)
            });
            Grid.SetColumn(value, 1);
            // Read out as its words: "Built for: Streamer.bot by nate1280", not the addresses behind them.
            AutomationProperties.SetName(value, $"{label}: {System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\[\]\r\n]+)\]\(https?://[^\s)]+\)", "$1")}");
        }
        else
            Grid.SetColumnSpan(value, 2);
        row.Children.Add(value);
        return row;
    }

    /// <summary>The name of the watermark on the About page, for tests and screen readers.</summary>
    public const string WatermarkName = "UIFramework watermark";

    private static readonly object LogoLock = new();
    private static ImageSource _logoDark, _logoLight;

    /// <summary>The framework's logo (mark and wordmark) for a dark or a light ground, from the DLL; null when it is
    /// missing. Frozen, so any window's thread can show it.</summary>
    public static ImageSource FrameworkLogo(bool dark)
    {
        lock (LogoLock)
        {
            ImageSource cached = dark ? _logoDark : _logoLight;
            if (cached != null)
                return cached;
            try
            {
                using Stream stream = typeof(StandardPages).Assembly.GetManifestResourceStream($"UIFramework.assets.uiframework-logo-{(dark ? "dark" : "light")}.png");
                if (stream == null)
                    return null;
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                if (dark)
                    _logoDark = image;
                else
                    _logoLight = image;
                return image;
            }
            // WPF's picture decoder throws many kinds: whatever fails, the window has no logo.
            catch (Exception)
            {
                return null;
            }
        }
    }

    private static FrameworkElement Watermark(PageContext ctx)
    {
        ImageSource source = FrameworkLogo(Theme.IsDark);
        if (source == null)
            return null;
        Conventions conventions = ctx.Spec?.Conventions ?? Conventions.Default;
        string url = conventions.AboutLinks.FirstOrDefault(l => l.Text == "about.framework")?.Url ?? "https://github.com/aaskjer/UIFramework-Streamer.bot";
        const double faint = 0.35;
        var logo = new Image
        {
            Source = source,
            Width = 150,
            Stretch = Stretch.Uniform,
            Opacity = faint,
            Cursor = Cursors.Hand,
            ToolTip = Text.T("about.watermark", Entry.FrameworkVersion),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 8, 16, 12)
        };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        AutomationProperties.SetName(logo, WatermarkName);
        AutomationProperties.SetHelpText(logo, Text.T("about.watermark", Entry.FrameworkVersion));
        logo.MouseEnter += (s, e) => logo.Opacity = 0.9;
        logo.MouseLeave += (s, e) => logo.Opacity = faint;
        logo.MouseLeftButtonUp += (s, e) => ctx.OpenUrl(url);
        return logo;
    }

    // ---- Help -----------------------------------------------------------------------------------------

    /// <summary>The Help page: the declared help sections, then the custom triggers and the methods; null when
    /// there is none of them.</summary>
    public static UIElement BuildHelp(PageContext ctx)
    {
        if (ctx.Spec.Help.Count == 0 && ctx.Spec.Triggers.Count == 0 && ctx.Spec.Methods.Count == 0)
            return null;
        StackPanel page = Ui.PageStack();
        bool first = true;
        foreach (HelpSection section in ctx.Spec.Help)
        {
            AddSection(page, section, ctx, first);
            first = false;
        }
        AddDeclared(page, ctx, first);
        return Ui.Scroll(page);
    }

    /// <summary>The name a trigger's Fire button asks the game under, followed by the trigger's code (the host
    /// block's UiTriggers.FireRequest).</summary>
    public const string FireRequest = "uiframework.trigger:";
    /// <summary>The Tag of every trigger's Fire button, for the tests to find them by.</summary>
    public const string FireButtonTag = "uiframework.fire";

    /// <summary>What the game declared for the streamer's own actions, after its own help: the custom triggers
    /// with their arguments and a button that fires each with its sample values, then the methods for an Execute
    /// C# Method sub-action.</summary>
    private static void AddDeclared(StackPanel page, PageContext ctx, bool first)
    {
        string T(string declared) => ctx.Worded(declared);
        if (ctx.Spec.Triggers.Count > 0)
        {
            page.Children.Add(Ui.Section(Text.T("help.triggers"), first));
            page.Children.Add(Ui.Note(Text.T("help.triggers.note")));
            first = false;
            foreach (Declared trigger in ctx.Spec.Triggers)
            {
                TextBlock row = Ui.CommandRow(trigger.Name, T(trigger.What ?? ""));
                row.Margin = new Thickness(0, 10, 0, 0);
                page.Children.Add(row);
                if (trigger.Args.Count > 0)
                    page.Children.Add(Ui.Note(Text.T("help.args", string.Join(", ", trigger.Args.Select(a => string.IsNullOrEmpty(a.Text) ? a.Name : $"{a.Name} ({a.Text})")))));
                Button fire = Ui.TextButton(Text.T("help.trigger.fire"), false);
                fire.Tag = FireButtonTag;
                fire.Margin = new Thickness(0, 6, 0, 0);
                fire.HorizontalAlignment = HorizontalAlignment.Left;
                fire.ToolTip = Text.T("help.trigger.fire.tip");
                AutomationProperties.SetName(fire, $"{Text.T("help.trigger.fire")}: {trigger.Name}");
                Declared declared = trigger;
                // Asked off the window's thread like every other request (Patient): with the game busy on another
                // request the window stood still for five seconds. The button is greyed until the answer is there,
                // and no answer says why (the settings action's reason) instead of guessing at an older game.
                fire.Click += (s, e) =>
                {
                    var settings = (JObject)ctx.Settings?.DeepClone();
                    fire.IsEnabled = false;
                    Patient.Ask(() => ctx.Hooks?.Test(FireRequest + declared.Code, settings), (answer, error) =>
                    {
                        fire.IsEnabled = true;
                        string why = error != null ? error.Message : Patient.Why(answer);
                        if (answer == "fired")
                            ctx.SetStatus?.Invoke(Text.T("help.trigger.fired", declared.Name), Theme.SuccessText, null);
                        else
                            ctx.SetStatus?.Invoke(Text.T("help.trigger.notFired", declared.Name), Theme.DangerText, why.Length > 0 ? why : Text.T("help.trigger.notFired.why"));
                    },
                    waiting: () => ctx.SetStatus?.Invoke(Text.T("action.waiting", declared.Name), Theme.MutedColor, null));
                };
                page.Children.Add(fire);
            }
        }
        if (ctx.Spec.Methods.Count > 0)
        {
            page.Children.Add(Ui.Section(Text.T("help.methods"), first));
            page.Children.Add(Ui.Note(Text.T("help.methods.note", ctx.Spec.Title)));
            foreach (Declared method in ctx.Spec.Methods)
            {
                TextBlock row = Ui.CommandRow(method.Name, T(method.What ?? ""));
                row.Margin = new Thickness(0, 10, 0, 0);
                page.Children.Add(row);
                foreach ((string Name, string Text) arg in method.Args)
                    page.Children.Add(Ui.CommandRow($"  {arg.Name}", T(arg.Text ?? "")));
            }
        }
    }

    private static void AddSection(StackPanel page, HelpSection section, PageContext ctx, bool first)
    {
        // In another language the conventions and the game's own translations (Tx) translate what they know,
        // heading by heading and line by line; what nothing knows stays as declared.
        string T(string declared) => ctx.Worded(declared);
        if (!string.IsNullOrEmpty(section.Heading))
            page.Children.Add(Ui.Section(T(section.Heading), first));
        foreach (HelpLine line in section.Lines)
        {
            if (line.Note != null)
                page.Children.Add(Ui.Note(T(line.Note)));
            else if (line.Command != null)
                page.Children.Add(Ui.CommandRow(line.Command, T(line.What ?? "")));
            else if (line.LinkText != null)
                page.Children.Add(ctx.Fields.LinkLine(T(line.LinkText), line.Url));
            else if (line.Live != null)
            {
                var live = new StackPanel();
                page.Children.Add(live);
                Func<PageContext, IEnumerable<string>> read = line.Live;
                void Redraw()
                {
                    live.Children.Clear();
                    IEnumerable<string> notes;
                    try
                    {
                        notes = read(ctx) ?? [];
                    }
                    // A live help line is the project's code: whatever it throws shows in its place.
                    catch (Exception ex)
                    {
                        notes = [$"({ex.Message})"];
                    }
                    foreach (string note in notes)
                        live.Children.Add(Ui.Note(note));
                }
                ctx.Parts.OnShow("help", Redraw);
                Redraw();
            }
        }
    }

    // ---- Messages -------------------------------------------------------------------------------------

    /// <summary>The Messages page: a picker for the declared messages, the picked one's text with its placeholders,
    /// and a chat preview with the sender switches; null when there are no messages. In the customise mode, the
    /// page that edits the messages' layout instead.</summary>
    public static UIElement BuildMessages(PageContext ctx)
    {
        if (ctx.Customizing)
            return Customize.MessagesPage(ctx);
        WindowSpec spec = ctx.Spec;
        List<MessageDef> defs = spec.Messages;
        if (defs.Count == 0)
            return null;
        Fields f = ctx.Fields;
        WindowParts parts = ctx.Parts;
        SenderKeys keys = spec.Senders;
        StackPanel page = Ui.PageStack();

        var picker = new ComboBox
        {
            Name = "MessagePicker",
            Height = 28,
            MaxDropDownHeight = 440,
            VerticalContentAlignment = VerticalAlignment.Center,
            Template = Ui.ComboTemplate(),
            ItemContainerStyle = Ui.ComboItemStyle(),
            Foreground = new SolidColorBrush(Theme.InputFg)
        };
        Ui.WheelToPage(picker);
        string group = null;
        foreach (MessageDef def in defs)
        {
            if (def.Group != group)
            {
                group = def.Group;
                picker.Items.Add(new ComboBoxItem { Content = group, IsEnabled = false, FontSize = 11, FontWeight = FontWeights.SemiBold });
            }
            picker.Items.Add(new ComboBoxItem { Content = def.Label, Tag = def.Key, Padding = new Thickness(16, 3, 6, 3) });
        }

        // The help of this page's own fields follows the user's choice like a declared field's: a tooltip, or a
        // line under the field (the customise bar's switch).
        bool helpLines = SchemaPage.HelpLines(ctx);
        string Tip(string key) => helpLines ? null : Text.T(key);

        Grid top;
        ComboBox separator = null;
        if (!string.IsNullOrEmpty(keys.NumberSeparator))
        {
            separator = f.StringCombo(Text.T("messages.numbers"), keys.NumberSeparator,
                [(".", "12.345"), (",", "12,345"), (" ", "12 345"), ("", "12345")],
                Tip("messages.numbers.tip"));
            // What this page draws itself is named like a schema page's fields, so the search and the tour find it.
            FrameworkElement numbers = Ui.Labeled(Text.T("messages.numbers"), separator);
            if (helpLines)
                numbers = SchemaPage.HelpUnder(ctx, numbers, Text.T("messages.numbers.tip"));
            parts.Elements[keys.NumberSeparator] = numbers;
            top = Ui.Row([2.4, 1.0], Ui.Labeled(Text.T("messages.message"), picker), numbers);
        }
        else
            top = Ui.Row(Ui.Labeled(Text.T("messages.message"), picker));
        top.Margin = new Thickness(0, 12, 0, 0);

        var help = new TextBlock { FontSize = 12, Foreground = Theme.MutedFg, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };

        var editors = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        var touched = new HashSet<TextBox>();
        foreach (MessageDef def in defs)
        {
            TextBox box = f.TemplateBox($"{def.Group}: {def.Label}", def.Key);
            box.Visibility = Visibility.Collapsed;
            // A message a Set Argument sets, or one the project locks: read, not typed into.
            if (def.LockNote != null)
                box.IsReadOnly = true;
            box.GotKeyboardFocus += (sender, e) => touched.Add(box);
            editors.Children.Add(box);
        }

        var tokens = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
        var previewBox = new Border
        {
            Background = new SolidColorBrush(Theme.Surface),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(12, 9, 12, 9),
            Child = preview
        };

        CheckBox useBot = null, sendAction = null, useBotCd = null, sendActionCd = null;
        var gameSender = new StackPanel { Orientation = Orientation.Horizontal };
        if (keys.UseBot != null)
        {
            useBot = f.Toggle(Text.T("messages.botAccount"), keys.UseBot, Tip("messages.botAccount.tip"));
            parts.Elements[keys.UseBot] = useBot;
            gameSender.Children.Add(useBot);
        }
        if (keys.SendAction != null)
        {
            sendAction = f.Toggle(Text.T("messages.sendMe"), keys.SendAction, Tip("messages.sendMe.tip"));
            parts.Elements[keys.SendAction] = sendAction;
            Fields.TwitchOnly(sendAction);
            sendAction.Margin = new Thickness(18, 0, 0, 0);
            gameSender.Children.Add(sendAction);
        }
        bool hasCooldownSenders = keys.CooldownUseBot != null && defs.Any(d => keys.IsCooldownGroup(d.Group));
        var cooldownSender = new StackPanel { Orientation = Orientation.Horizontal };
        if (hasCooldownSenders)
        {
            useBotCd = f.Toggle(Text.T("messages.botAccount"), keys.CooldownUseBot, Tip("messages.cooldownBot.tip"));
            parts.Elements[keys.CooldownUseBot] = useBotCd;
            cooldownSender.Children.Add(useBotCd);
            if (keys.CooldownSendAction != null)
            {
                sendActionCd = f.Toggle(Text.T("messages.sendMe"), keys.CooldownSendAction, Tip("messages.cooldownMe.tip"));
                parts.Elements[keys.CooldownSendAction] = sendActionCd;
                Fields.TwitchOnly(sendActionCd);
                sendActionCd.Margin = new Thickness(18, 0, 0, 0);
                cooldownSender.Children.Add(sendActionCd);
            }
        }
        var scope = new TextBlock { FontSize = 12, Foreground = Theme.MutedFg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        var senders = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        senders.Children.Add(gameSender);
        senders.Children.Add(cooldownSender);
        if (hasCooldownSenders)
            senders.Children.Add(scope);

        // With the help under the fields: one line per sender switch that shows, under their row.
        var senderHelp = new StackPanel();
        void DrawSenderHelp(bool cooldown)
        {
            senderHelp.Children.Clear();
            if (!helpLines)
                return;
            void Line(CheckBox toggle, string label, string tip)
            {
                if (toggle != null)
                    senderHelp.Children.Add(SchemaPage.HelpLine(ctx, $"{Text.T(label)}: {Text.T(tip)}"));
            }
            if (cooldown)
            {
                Line(useBotCd, "messages.botAccount", "messages.cooldownBot.tip");
                Line(sendActionCd, "messages.sendMe", "messages.cooldownMe.tip");
            }
            else
            {
                Line(useBot, "messages.botAccount", "messages.botAccount.tip");
                Line(sendAction, "messages.sendMe", "messages.sendMe.tip");
            }
        }

        MessageDef current = null;

        void Render()
        {
            if (current == null)
                return;
            bool cooldown = hasCooldownSenders && keys.IsCooldownGroup(current.Group);
            string text = parts.Boxes[current.Key].Text;
            Dictionary<string, string> samples = spec.SampleValues?.Invoke(ctx) ?? [];
            var picked = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string token in current.Tokens)
                picked[token] = samples.TryGetValue(token, out string value) ? value : "";
            string botKey = cooldown ? keys.CooldownUseBot : keys.UseBot;
            string actionKey = cooldown ? keys.CooldownSendAction : keys.SendAction;
            bool bot = botKey == null || f.LiveSwitch(botKey);
            bool action = actionKey != null && f.LiveSwitch(actionKey);
            RenderChat(preview, FillTemplate(text, picked, current.Percent), bot, action);
        }

        void Pick(string key)
        {
            current = defs.First(d => d.Key == key);
            foreach (MessageDef def in defs)
                parts.Boxes[def.Key].Visibility = def.Key == key ? Visibility.Visible : Visibility.Collapsed;

            help.Inlines.Clear();
            help.Inlines.Add(new Run(current.Group) { FontWeight = FontWeights.SemiBold });
            help.Inlines.Add(new Run("  ·  "));
            Ui.AddHelpText(help.Inlines, current.Help);

            tokens.Children.Clear();
            // A locked message says why where its chips would be: a chip would write into a text nobody may edit.
            if (current.LockNote != null)
                tokens.Children.Add(new TextBlock { Text = current.LockNote, FontSize = 12, Foreground = Theme.MutedFg, TextWrapping = TextWrapping.Wrap });
            else if (current.Tokens.Length == 0)
                tokens.Children.Add(new TextBlock { Text = Text.T("messages.noPlaceholders"), FontSize = 12, Foreground = Theme.MutedFg });
            string target = current.Key;
            foreach (string token in current.LockNote != null ? [] : current.Tokens)
            {
                string placeholder = current.Placeholder(token);
                Button chip = Ui.ChipButton(placeholder, spec.TokenHelp?.Invoke(target, token));
                chip.Click += (sender, e) =>
                {
                    TextBox box = parts.Boxes[target];
                    Ui.InsertAtCaret(box, placeholder, !touched.Contains(box));
                };
                tokens.Children.Add(chip);
            }

            bool cooldown = hasCooldownSenders && keys.IsCooldownGroup(current.Group);
            gameSender.Visibility = cooldown ? Visibility.Collapsed : Visibility.Visible;
            cooldownSender.Visibility = cooldown ? Visibility.Visible : Visibility.Collapsed;
            DrawSenderHelp(cooldown);
            scope.Text = cooldown ? Text.T("messages.scope.cooldown") : Text.T("messages.scope.game");
            Render();
        }

        foreach (MessageDef def in defs)
            parts.Boxes[def.Key].TextChanged += (sender, e) => Render();
        foreach (CheckBox toggle in new[] { useBot, sendAction, useBotCd, sendActionCd }.Where(t => t != null))
        {
            toggle.Checked += (sender, e) => Render();
            toggle.Unchecked += (sender, e) => Render();
        }
        if (separator != null)
            separator.SelectionChanged += (sender, e) => parts.Refresh("messages");
        picker.SelectionChanged += (sender, e) =>
        {
            if (picker.SelectedItem is ComboBoxItem item && item.Tag is string key)
                Pick(key);
        };
        parts.OnShow("messages", Render);

        page.Children.Add(top);
        page.Children.Add(help);
        page.Children.Add(editors);
        page.Children.Add(tokens);
        page.Children.Add(Ui.Section(Text.T("messages.preview")));
        page.Children.Add(previewBox);
        page.Children.Add(senders);
        page.Children.Add(senderHelp);
        page.Children.Add(Ui.Note(Text.T("messages.preview.note")));

        picker.SelectedItem = picker.Items.OfType<ComboBoxItem>().First(i => defs[0].Key.Equals(i.Tag));
        return Ui.Scroll(page);
    }

    /// <summary>A message with its placeholders filled: {name}, or %name% for a message in the percent style.</summary>
    public static string FillTemplate(string template, Dictionary<string, string> values, bool percent = false)
    {
        string text = template ?? "";
        foreach (KeyValuePair<string, string> pair in values)
            text = text.Replace(TokenStyle.Write(pair.Key, percent), pair.Value ?? "");
        return text;
    }

    /// <summary>Draws a message as chat shows it: the sender (the bot or your channel), then the text, coloured and in
    /// italics as a /me (<paramref name="action"/>); a note in its place when the message is empty.</summary>
    public static void RenderChat(TextBlock target, string message, bool bot, bool action)
    {
        target.Inlines.Clear();
        if (string.IsNullOrWhiteSpace(message))
        {
            target.Inlines.Add(new Run(Text.T("messages.empty")) { Foreground = Theme.MutedFg, FontStyle = FontStyles.Italic });
            return;
        }
        target.Inlines.Add(new Run(bot ? Text.T("messages.yourBot") : Text.T("messages.yourChannel")) { FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Theme.AccentText) });
        target.Inlines.Add(new Run(action ? " " : ": ") { Foreground = Theme.LabelFg });
        var body = new Run(message) { Foreground = action ? new SolidColorBrush(Theme.AccentText) : Theme.LabelFg };
        if (action)
            body.FontStyle = FontStyles.Italic;
        target.Inlines.Add(body);
    }

    // ---- Log ------------------------------------------------------------------------------------------

    /// <summary>The Log page, as <see cref="LogPage.Build"/> makes it.</summary>
    public static UIElement BuildLog(PageContext ctx) => LogPage.Build(ctx);

    /// <summary>Streamer.bot's own log as a page, as <see cref="StreamerBotLogPage.Build"/> makes it.</summary>
    public static UIElement BuildStreamerBotLog(PageContext ctx) => StreamerBotLogPage.Build(ctx);
}
