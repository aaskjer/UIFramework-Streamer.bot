using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace UIFramework;

/// <summary>What a screen reader hears without the keyboard going there: a polite live region.</summary>
internal static class ScreenReader
{
    /// <summary>Has a screen reader say the element's name once it has finished what it is saying. An element not
    /// on screen yet (a row just listed) is said once it is; one that never gets there says nothing. Nothing
    /// happens while no screen reader listens.</summary>
    internal static void Announce(FrameworkElement element)
    {
        if (element == null)
            return;
        if (AutomationProperties.GetLiveSetting(element) == AutomationLiveSetting.Off)
            AutomationProperties.SetLiveSetting(element, AutomationLiveSetting.Polite);
        if (!AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
            return;
        if (element.IsLoaded)
            Raise(element);
        else
            element.Dispatcher.BeginInvoke(new Action(() => { if (element.IsLoaded) Raise(element); }), DispatcherPriority.Background);
    }

    private static void Raise(UIElement element) =>
        (UIElementAutomationPeer.FromElement(element) ?? UIElementAutomationPeer.CreatePeerForElement(element))
            ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
}

/// <summary>A border that works as a button: a click, Enter or Space runs <see cref="Pressed"/>, Tab reaches it,
/// and a screen reader meets a button named by the border's name or else by the text it holds. For a pill that
/// opens something, a colour to pick. A plain Border with a click has no place in UI Automation and no key. It
/// answers the mouse as a button does: shaded under it, a little faded while pressed.</summary>
internal sealed class Pressable : Border
{
    internal Action Pressed;

    // The mouse went down on it and has not left since. A release alone is no click: the press that closes an open
    // picker goes to the picker, its release to the swatch underneath, which opened the picker again.
    private bool _down;

    public Pressable()
    {
        Focusable = true;
        Cursor = Cursors.Hand;
    }

    /// <summary>What lies over a background under the mouse: a tenth of black, or of white where the background is too
    /// dark for that to show. The text on it stays readable either way.</summary>
    internal static Color Shade(Color background)
    {
        Color over = Colours.Luminance(background) < 0.1 ? Colors.White : Colors.Black;
        return Color.FromArgb(26, over.R, over.G, over.B);
    }

    // Drawn over the background, not set as one: a pill's colours change while the mouse is on it.
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (IsMouseOver && Background is SolidColorBrush { Color: Color background })
            dc.DrawRoundedRectangle(new SolidColorBrush(Shade(background)), null, new Rect(RenderSize), CornerRadius.TopLeft, CornerRadius.TopLeft);
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _down = false;
        Opacity = 1.0;
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _down = true;
        Opacity = 0.8;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        Opacity = 1.0;
        if (!_down)
            return;
        _down = false;
        Pressed?.Invoke();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || (e.Key != Key.Enter && e.Key != Key.Space))
            return;
        e.Handled = true;
        Pressed?.Invoke();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer : FrameworkElementAutomationPeer, IInvokeProvider
    {
        public Peer(Pressable owner) : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override string GetClassNameCore() => nameof(Pressable);
        // The text inside is the name; read again on its own it would be said twice.
        protected override List<AutomationPeer> GetChildrenCore() => null;

        protected override string GetNameCore()
        {
            string name = base.GetNameCore();
            return string.IsNullOrEmpty(name) && Owner is Border { Child: TextBlock text } ? text.Text ?? "" : name;
        }

        public override object GetPattern(PatternInterface pattern) =>
            pattern == PatternInterface.Invoke ? this : base.GetPattern(pattern);

        void IInvokeProvider.Invoke()
        {
            if (!IsEnabled())
                throw new ElementNotEnabledException();
            ((Pressable)Owner).Pressed?.Invoke();
        }
    }
}

/// <summary>A frame the keyboard reaches in the customise mode, a field's or a section heading's: a screen reader
/// meets a group named by the frame's name (the field's label, the heading). A plain Border has no place in UI
/// Automation, and the keyboard on it read as nothing.</summary>
internal sealed class NamedFrame : Border
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer : FrameworkElementAutomationPeer
    {
        public Peer(NamedFrame owner) : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetClassNameCore() => nameof(NamedFrame);
    }
}

/// <summary>A picture that only decorates: what it shows is said in text beside it (the project's name beside its
/// logo, an emote's code beside its picture), so a screen reader passes it over instead of saying "image".</summary>
internal sealed class Decoration : Image
{
    protected override AutomationPeer OnCreateAutomationPeer() => null;
}

/// <summary>A button that shows a glyph and is named by its tooltip. The glyph, a private character of the icon
/// font or an emoji, is not read as a text of its own.</summary>
internal sealed class GlyphButton : Button
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed class Peer : ButtonAutomationPeer
    {
        public Peer(Button owner) : base(owner)
        {
        }
        protected override List<AutomationPeer> GetChildrenCore() => null;
    }
}
