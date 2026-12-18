using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace UIFramework
{
    /// <summary>A note with a title of its own (a <c>note</c> with a <c>label</c>): the title as a heading with an arrow,
    /// the text under it hidden until the heading is clicked, or Enter or Space pressed on it. For an explanation that
    /// only some users need, such as how to make a webhook, which would push the fields apart if it stood open. It
    /// starts closed every time the page is built. A screen reader meets a button that expands and collapses.</summary>
    public sealed class NoteFold : StackPanel
    {
        private readonly TextBlock _arrow, _title;
        private readonly FrameworkElement _body;

        /// <summary>The heading the user clicks; the fold's name for a screen reader.</summary>
        public readonly Heading Head;

        internal NoteFold(string title, FrameworkElement body)
        {
            _body = body;
            _body.Visibility = Visibility.Collapsed;
            _body.Margin = new Thickness(18, 2, 0, 0);
            var accent = new SolidColorBrush(Theme.AccentText);
            _arrow = new TextBlock
            {
                Text = Icons.ChevronRight, FontFamily = Icons.Font, FontSize = 10, Width = 18,
                Foreground = accent, VerticalAlignment = VerticalAlignment.Center
            };
            _title = new TextBlock
            {
                Text = title, FontSize = 12, Foreground = accent, TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            var row = new DockPanel();
            DockPanel.SetDock(_arrow, Dock.Left);
            row.Children.Add(_arrow);
            row.Children.Add(_title);
            Head = new Heading(this)
            {
                Child = row,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Focusable = true,
                Padding = new Thickness(0, 2, 0, 2),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            AutomationProperties.SetName(Head, title);
            Head.MouseLeftButtonUp += (s, e) => { Toggle(); e.Handled = true; };
            Head.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Enter && e.Key != Key.Space) return;
                Toggle();
                e.Handled = true;
            };
            Head.MouseEnter += (s, e) => _title.TextDecorations = TextDecorations.Underline;
            Head.MouseLeave += (s, e) => _title.TextDecorations = null;
            Margin = new Thickness(0, 8, 0, 0);
            Children.Add(Head);
            Children.Add(_body);
        }

        /// <summary>Whether the text under the heading shows.</summary>
        public bool IsOpen => _body.Visibility == Visibility.Visible;

        /// <summary>Shows or hides the text under the heading, and tells a screen reader.</summary>
        public void Open(bool open)
        {
            if (open == IsOpen) return;
            _body.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            _arrow.Text = open ? Icons.ChevronDown : Icons.ChevronRight;
            UIElementAutomationPeer.FromElement(Head)?.RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                open ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded,
                open ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
        }

        /// <summary>Opens a closed fold, closes an open one: a click on the heading, or Enter or Space.</summary>
        public void Toggle() => Open(!IsOpen);

        /// <summary>The fold's heading: the arrow and the title, which open and close the text under them.</summary>
        public sealed class Heading : Border
        {
            private readonly NoteFold _fold;

            internal Heading(NoteFold fold) { _fold = fold; }

            /// <summary>A screen reader meets the heading as a button that expands and collapses the fold.</summary>
            protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

            private sealed class Peer : FrameworkElementAutomationPeer, IExpandCollapseProvider
            {
                public Peer(Heading owner) : base(owner) { }

                private NoteFold Fold => ((Heading)Owner)._fold;

                protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

                protected override string GetClassNameCore() => nameof(NoteFold);

                protected override bool IsKeyboardFocusableCore() => true;

                protected override List<AutomationPeer> GetChildrenCore() => null;

                public override object GetPattern(PatternInterface pattern) =>
                    pattern == PatternInterface.ExpandCollapse ? this : base.GetPattern(pattern);

                ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState =>
                    Fold.IsOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

                void IExpandCollapseProvider.Expand()
                {
                    if (!IsEnabled()) throw new ElementNotEnabledException();
                    Fold.Open(true);
                }

                void IExpandCollapseProvider.Collapse()
                {
                    if (!IsEnabled()) throw new ElementNotEnabledException();
                    Fold.Open(false);
                }
            }
        }
    }
}
