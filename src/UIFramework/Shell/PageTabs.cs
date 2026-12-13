using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>A page with tabs (<c>.Tabs(T(...))</c> in the host block), or with a preview button alone: a strip under
    /// the page's title with a stop for each tab and the preview button on its right, and under it the panel of the
    /// tab that is shown. The first tab is shown until the user picks another, which the window keeps while it is open.</summary>
    /// <remarks>Every tab's fields are built with the page: conditions, the count of unsaved changes and the values
    /// the window asks the project with reach across the tabs as they do across a page. The panels of the other tabs
    /// are collapsed, not left out. Left and Right (Home, End) move along the strip, Ctrl+Tab and Ctrl+PageDown (with
    /// Shift, Ctrl+PageUp) from anywhere on the page. A screen reader meets a tab list with its tabs, each selected or
    /// not and saying whether it holds unsaved changes.</remarks>
    public sealed class PageTabs : DockPanel
    {
        /// <summary>The Tag of a tab's panel. A panel collapsed because its tab is not shown does not count as hiding
        /// what is on it where the window asks whether a field shows (search, the tour): showing its tab shows it.</summary>
        public const string PanelTag = "uiframework.tabPanel";

        /// <summary>The page these tabs are on.</summary>
        public string PageId { get; }

        /// <summary>The tabs as the strip shows them; none for a page with a preview button and no tabs.</summary>
        public IReadOnlyList<PageTab> Tabs => _tabs;

        /// <summary>The panels, one per tab (one for a page without tabs), each a scroller with the tab's fields.</summary>
        public IReadOnlyList<ScrollViewer> Panels => _panels;

        /// <summary>The tab shown, counted from 0.</summary>
        public int Selected { get; private set; }

        /// <summary>The panel of the tab shown.</summary>
        public ScrollViewer Shown => _panels[Selected];

        /// <summary>The preview button of the tab shown, or null when it has none.</summary>
        public Button ShownPreview => Selected < _previews.Count ? _previews[Selected] : null;

        /// <summary>Raised after <see cref="Select"/> showed another tab, with its index.</summary>
        public event Action<int> SelectionChanged;

        private readonly List<PageTab> _tabs;
        private readonly List<ScrollViewer> _panels;
        private readonly List<TabStop> _stops = new List<TabStop>();

        /// <summary>The stops in the strip, one per tab, in order: what Tab reaches (the one shown) and the arrow keys
        /// move along.</summary>
        public IReadOnlyList<FrameworkElement> Stops => _stops;
        private readonly List<Button> _previews = new List<Button>();
        private readonly PageContext _ctx;

        internal PageTabs(PageContext ctx, string pageId, List<PageTab> tabs, SpecPreview pagePreview, List<ScrollViewer> panels)
        {
            _ctx = ctx;
            PageId = pageId;
            _tabs = tabs ?? new List<PageTab>();
            _panels = panels;
            LastChildFill = true;

            string pageTitle = ctx?.Spec?.Pages.FirstOrDefault(p => p.Id == pageId)?.Title ?? pageId;
            var strip = new TabStrip(this) { MinHeight = 42 };
            AutomationProperties.SetName(strip, Text.T("tabs.name", pageTitle));
            // The line under the strip, across its whole width; the open tab's underline lies over it.
            var line = new Border { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, Background = new SolidColorBrush(Theme.Line), IsHitTestVisible = false };
            var row = new DockPanel { LastChildFill = true, Margin = new Thickness(14, 0, 12, 0) };

            // One button per tab, the one of the tab shown visible: each tab may open its own preview.
            var buttons = new Grid { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            int count = Math.Max(1, _tabs.Count);
            var made = new Dictionary<string, Button>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++)
            {
                var preview = _tabs.Count > 0 ? _tabs[i].Preview : pagePreview;
                Button button = null;
                if (preview != null)
                {
                    // Tabs that open the same preview share one button: it stays where it is when the tab changes.
                    string key = preview.Name + "\n" + preview.Title + "\n" + preview.Help;
                    if (!made.TryGetValue(key, out button))
                    {
                        button = PreviewButton(ctx, preview);
                        button.Visibility = Visibility.Collapsed;
                        buttons.Children.Add(button);
                        made[key] = button;
                    }
                }
                _previews.Add(button);
            }
            DockPanel.SetDock(buttons, Dock.Right);
            row.Children.Add(buttons);

            var stops = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < _tabs.Count; i++)
            {
                int index = i;
                var stop = new TabStop(this, _tabs[i].Title) { Invoked = () => Select(index, true) };
                _stops.Add(stop);
                stops.Children.Add(stop);
            }
            // Wider than the page, the strip scrolls with the keyboard's focus; no bar takes its room.
            var along = new ScrollViewer
            {
                Content = stops,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false
            };
            row.Children.Add(along);
            strip.Child = new Grid { Children = { line, row } };
            DockPanel.SetDock(strip, Dock.Top);
            Children.Add(strip);

            var body = new Grid();
            for (int i = 0; i < _panels.Count; i++)
            {
                var panel = _panels[i];
                panel.Tag = PanelTag;
                if (i < _tabs.Count) AutomationProperties.SetName(panel, _tabs[i].Title);
                body.Children.Add(panel);
            }
            Children.Add(body);

            // The tab the user had open stays open when the window rebuilds its pages (the customise mode, a theme).
            int start = 0;
            if (ctx?.Spec != null && ctx.Spec.ShownTabs.TryGetValue(pageId ?? "", out var shown))
                start = Math.Max(0, _tabs.FindIndex(t => t.Id == shown));
            Show(start);
        }

        /// <summary>The tabs of a page as the window built it (a page with tabs is its tabs); null for a page without.</summary>
        public static PageTabs Of(DependencyObject page) => page as PageTabs;

        /// <summary>The scroller of a page as it is shown: the panel of its tab shown, else the page itself when it is
        /// one; null when the page has neither.</summary>
        public static ScrollViewer ScrollerOf(DependencyObject page) => Of(page)?.Shown ?? page as ScrollViewer;

        /// <summary>Shows the tab an element is on, so that a search hit or a tour stop is in front. True when it is
        /// on a tab (shown now); false for an element on no tab.</summary>
        public static bool Reveal(DependencyObject element)
        {
            for (DependencyObject at = element, below = null; at != null; below = at, at = Up(at))
                if (at is PageTabs tabs && below is Grid body)
                {
                    // `below` is the grid of panels; the panel is the child of it that holds the element.
                    for (DependencyObject inner = element; inner != null; inner = Up(inner))
                        if (inner is ScrollViewer panel && ReferenceEquals(Up(panel), body))
                        {
                            int index = tabs._panels.IndexOf(panel);
                            if (index < 0) return false;
                            tabs.Select(index, false);
                            return true;
                        }
                    return false;
                }
            return false;
        }

        /// <summary>The tab of the given id on this page, counted from 0, or -1.</summary>
        public int IndexOf(string tabId) => _tabs.FindIndex(t => t.Id == tabId);

        /// <summary>Shows a tab. With <paramref name="focus"/> the keyboard goes to its stop in the strip.</summary>
        public void Select(int index, bool focus)
        {
            if (index < 0 || index >= _panels.Count) return;
            bool other = index != Selected;
            Show(index);
            if (focus && index < Stops.Count)
                Stops[index].Focus();
            if (index < Stops.Count) Stops[index].BringIntoView();
            if (other)
                SelectionChanged?.Invoke(index);
        }

        /// <summary>Shows the next tab (<paramref name="by"/> 1) or the one before (-1), round the end; the keyboard
        /// goes to its stop. False for a page with one tab or none.</summary>
        public bool Step(int by, bool focus = true)
        {
            if (Stops.Count < 2) return false;
            Select(((Selected + by) % Stops.Count + Stops.Count) % Stops.Count, focus);
            return true;
        }

        private void Show(int index)
        {
            Selected = index;
            for (int i = 0; i < _panels.Count; i++)
                _panels[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < Stops.Count; i++)
                _stops[i].ShowSelected(i == index);
            var shown = ShownPreview;
            foreach (var button in _previews.Where(b => b != null).Distinct())
                button.Visibility = ReferenceEquals(button, shown) ? Visibility.Visible : Visibility.Collapsed;
            if (_ctx?.Spec != null && PageId != null && index < _tabs.Count)
                _ctx.Spec.ShownTabs[PageId] = _tabs[index].Id;
        }

        /// <summary>Puts a dot on the tabs that hold unsaved changes, as <paramref name="changed"/> says of a panel.</summary>
        public void ShowChanges(Func<UIElement, bool> changed)
        {
            for (int i = 0; i < Stops.Count && i < _panels.Count; i++)
                _stops[i].ShowUnsaved(changed(_panels[i]));
        }

        /// <summary>Whether the tab holds unsaved changes, as the dot on its stop says.</summary>
        public bool ShowsUnsaved(int index) => index >= 0 && index < _stops.Count && _stops[index].Unsaved;

        private static DependencyObject Up(DependencyObject element) =>
            LogicalTreeHelper.GetParent(element) ?? (element is Visual || element is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(element) : null);

        // ---- The preview button ------------------------------------------------------------------------------

        /// <summary>The name a preview request carries in front of the preview's name.</summary>
        public const string PreviewRequest = "uiframework.preview:";

        /// <summary>The button on the right of the strip: an eye, the title, the sign for "opens outside". A click asks
        /// the project for the preview with the values as they stand in the window, saved or not, and opens what it
        /// answers.</summary>
        private static Button PreviewButton(PageContext ctx, SpecPreview preview)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(new TextBlock { Text = Icons.Eye, FontFamily = Icons.Font, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 6, 0) });
            content.Children.Add(new TextBlock { Text = preview.Title, VerticalAlignment = VerticalAlignment.Center });
            content.Children.Add(new TextBlock { Text = Icons.Open, FontFamily = Icons.Font, FontSize = 10, Foreground = Theme.SubFg, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, 1, 0, 0) });
            var button = new Button
            {
                Content = content,
                Height = 28,
                FontSize = 12,
                Cursor = Cursors.Hand,
                Foreground = Theme.LabelFg,
                VerticalAlignment = VerticalAlignment.Center,
                Template = Ui.ButtonTemplate(Colors.Transparent, Theme.Hover, Theme.LineStrong, 6, new Thickness(10, 0, 10, 0)),
                ToolTip = string.IsNullOrWhiteSpace(preview.Help) ? Text.T("preview.tip") : preview.Help
            };
            AutomationProperties.SetName(button, preview.Title);
            AutomationProperties.SetHelpText(button, Text.T("preview.tip"));
            button.Click += (sender, e) => AskForPreview(ctx, preview, button);
            return button;
        }

        /// <summary>Asks the project for a preview and opens what it answers: <c>{"open": "…"}</c>, a web address or a
        /// file, or the address or path alone as text. <c>status</c> in the answer is the footer's line.</summary>
        internal static void AskForPreview(PageContext ctx, SpecPreview preview, Button button)
        {
            string title = preview.Title;
            if (ctx?.Hooks == null) return;
            JObject values;
            try { values = ctx.LiveSettings != null ? (JObject)ctx.LiveSettings().DeepClone() : (JObject)ctx.Settings.DeepClone(); }
            catch (Exception ex) { ctx.SetStatus(Text.T("preview.failed", title), Theme.DangerText, ex.Message); return; }
            if (button != null) button.IsEnabled = false;
            Patient.Ask(() => ctx.Hooks.Test(PreviewRequest + preview.Name, values), (answer, error) =>
            {
                if (button != null) button.IsEnabled = true;
                if (error != null) { ctx.SetStatus(Text.T("preview.failed", title), Theme.DangerText, error.Message); return; }
                if (Patient.IsNoAnswer(answer))
                {
                    string why = Patient.Why(answer);
                    ctx.SetStatus(Text.T("action.noAnswer", title), Theme.DangerText, why.Length > 0 ? why : null);
                    return;
                }
                var structured = ResultPanel.TryParse(answer);
                string target = structured != null ? (string)structured["open"] : Opener.LooksOpenable(answer) ? answer.Trim() : null;
                string status = structured != null ? (string)structured["status"] : null;
                if (structured == null && target == null && !string.IsNullOrWhiteSpace(answer))
                {
                    // Words from the project, not something to open: why it made no preview.
                    ctx.SetStatus(Text.T("preview.failed", title), Theme.DangerText, answer.Trim());
                    return;
                }
                if (string.IsNullOrWhiteSpace(target))
                {
                    ctx.SetStatus(status ?? Text.T("preview.nothing", title), status != null ? Theme.SuccessText : Theme.MutedColor, null);
                    return;
                }
                string refused = Opener.Open(target, ctx.Log, ctx.Spec?.LogPrefix);
                if (refused != null)
                    ctx.SetStatus(Text.T("preview.refused", title), Theme.DangerText, refused);
                else
                    ctx.SetStatus(status ?? Text.T("preview.opened", title), Theme.SuccessText, target.Trim());
            },
            waiting: () => ctx.SetStatus(Text.T("action.waiting", title), Theme.MutedColor, null));
        }

        // ---- The strip and its stops in UI Automation ---------------------------------------------------------

        /// <summary>The strip: a tab list to a screen reader, its stops the tabs, one of them selected.</summary>
        private sealed class TabStrip : Border
        {
            private readonly PageTabs _tabs;
            public TabStrip(PageTabs tabs) { _tabs = tabs; }

            protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

            private sealed class Peer : FrameworkElementAutomationPeer, ISelectionProvider
            {
                public Peer(TabStrip owner) : base(owner) { }
                private PageTabs Tabs => ((TabStrip)Owner)._tabs;

                protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;
                protected override string GetClassNameCore() => "PageTabStrip";

                // The tabs, then the preview button: straight under the list, not under the scroller they sit in.
                protected override List<AutomationPeer> GetChildrenCore()
                {
                    var children = new List<AutomationPeer>();
                    foreach (var stop in Tabs.Stops)
                        if (UIElementAutomationPeer.CreatePeerForElement(stop) is AutomationPeer peer) children.Add(peer);
                    if (Tabs.ShownPreview != null && UIElementAutomationPeer.CreatePeerForElement(Tabs.ShownPreview) is AutomationPeer button)
                        children.Add(button);
                    return children;
                }

                public override object GetPattern(PatternInterface pattern) =>
                    pattern == PatternInterface.Selection && Tabs.Stops.Count > 0 ? this : base.GetPattern(pattern);

                IRawElementProviderSimple[] ISelectionProvider.GetSelection()
                {
                    if (Tabs.Selected >= Tabs.Stops.Count) return new IRawElementProviderSimple[0];
                    var peer = UIElementAutomationPeer.CreatePeerForElement(Tabs.Stops[Tabs.Selected]);
                    return new[] { ProviderFromPeer(peer) };
                }
                bool ISelectionProvider.CanSelectMultiple => false;
                bool ISelectionProvider.IsSelectionRequired => true;
            }
        }

        /// <summary>A tab in the strip: its title, underlined while it is shown, a dot while it holds unsaved changes.
        /// A click, Enter or Space shows it; Left and Right, Home and End move along the strip and show the tab they
        /// land on. Only the stop of the tab shown is reached with Tab.</summary>
        internal sealed class TabStop : Border
        {
            internal Action Invoked;
            private readonly PageTabs _tabs;
            private readonly TextBlock _label;
            private readonly Ellipse _dot;
            private bool _selected;
            internal bool Unsaved { get; private set; }
            internal bool IsSelected => _selected;
            internal string Title => _label.Text;

            public TabStop(PageTabs tabs, string title)
            {
                _tabs = tabs;
                _label = new TextBlock { Text = title, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Foreground = Theme.SubFg };
                _dot = new Ellipse
                {
                    Width = 6,
                    Height = 6,
                    Fill = new SolidColorBrush(Theme.UnsavedText),
                    Margin = new Thickness(6, 1, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Visibility = Visibility.Collapsed
                };
                var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                content.Children.Add(_label);
                content.Children.Add(_dot);
                Child = content;
                Name = "Tab" + new string(title.Where(char.IsLetterOrDigit).ToArray());
                Padding = new Thickness(12, 0, 12, 0);
                Margin = new Thickness(0, 0, 2, 0);
                BorderThickness = new Thickness(0, 0, 0, 2);
                BorderBrush = Brushes.Transparent;
                Background = Brushes.Transparent;
                Cursor = Cursors.Hand;
                Focusable = true;
                KeyboardNavigation.SetIsTabStop(this, false);
                AutomationProperties.SetName(this, title);
                MouseEnter += (s, e) => { if (!_selected) _label.Foreground = Theme.LabelFg; };
                MouseLeave += (s, e) => { if (!_selected) _label.Foreground = Theme.SubFg; };
            }

            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
            {
                base.OnMouseLeftButtonUp(e);
                Invoked?.Invoke();
                e.Handled = true;
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                if (e.Handled) return;
                int at = _tabs._stops.IndexOf(this), last = _tabs._stops.Count - 1;
                switch (e.Key)
                {
                    case Key.Enter:
                    case Key.Space: Invoked?.Invoke(); break;
                    case Key.Right: _tabs.Select(at >= last ? 0 : at + 1, true); break;
                    case Key.Left: _tabs.Select(at <= 0 ? last : at - 1, true); break;
                    case Key.Home: _tabs.Select(0, true); break;
                    case Key.End: _tabs.Select(last, true); break;
                    default: return;
                }
                e.Handled = true;
            }

            internal void ShowSelected(bool selected)
            {
                _label.Foreground = selected || IsMouseOver ? Theme.LabelFg : Theme.SubFg;
                _label.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
                BorderBrush = selected ? new SolidColorBrush(Theme.Accent) : Brushes.Transparent;
                KeyboardNavigation.SetIsTabStop(this, selected);
                if (_selected == selected) return;
                _selected = selected;
                var peer = UIElementAutomationPeer.FromElement(this);
                if (peer == null) return;
                peer.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !selected, selected);
                if (selected && AutomationPeer.ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected))
                    peer.RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
            }

            internal void ShowUnsaved(bool unsaved)
            {
                if (Unsaved == unsaved) return;
                Unsaved = unsaved;
                _dot.Visibility = unsaved ? Visibility.Visible : Visibility.Collapsed;
                string said = unsaved ? Text.T("tab.unsaved") : "";
                ToolTip = unsaved ? said : null;
                AutomationProperties.SetItemStatus(this, said);
            }

            protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

            private sealed class Peer : FrameworkElementAutomationPeer, ISelectionItemProvider
            {
                public Peer(TabStop owner) : base(owner) { }
                private TabStop Stop => (TabStop)Owner;

                protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;
                protected override string GetClassNameCore() => "PageTab";
                protected override List<AutomationPeer> GetChildrenCore() => null;
                protected override bool IsKeyboardFocusableCore() => true;

                public override object GetPattern(PatternInterface pattern) =>
                    pattern == PatternInterface.SelectionItem ? this : base.GetPattern(pattern);

                bool ISelectionItemProvider.IsSelected => Stop._selected;
                IRawElementProviderSimple ISelectionItemProvider.SelectionContainer
                {
                    get
                    {
                        var strip = Stop._tabs.Children.OfType<TabStrip>().FirstOrDefault();
                        var peer = strip == null ? null : UIElementAutomationPeer.CreatePeerForElement(strip);
                        return peer == null ? null : ProviderFromPeer(peer);
                    }
                }
                void ISelectionItemProvider.Select()
                {
                    if (!IsEnabled()) throw new ElementNotEnabledException();
                    Stop.Invoked?.Invoke();
                }
                // One tab is always shown: another tab can only take its place.
                void ISelectionItemProvider.AddToSelection() { if (!Stop._selected) throw new InvalidOperationException(); }
                void ISelectionItemProvider.RemoveFromSelection() { if (Stop._selected) throw new InvalidOperationException(); }
            }
        }
    }
}
