using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace UIFramework;

/// <summary>Points at what the window went to, an unsaved change or a field whose change was taken back: a ring in the
/// accent colour that blinks and goes. It looks like the one around what the search found, but lies on the page itself:
/// it scrolls with what it is around and is gone with its tab. One window has one; pointing anew takes back the rings of
/// the time before, so a quick second click leaves no doubt where it went.</summary>
internal sealed class Pointer
{
    private readonly List<(AdornerLayer Layer, Ring Ring)> _rings = [];

    /// <summary>Lets the elements blink. What does not show is passed over.</summary>
    internal void At(IEnumerable<FrameworkElement> elements)
    {
        foreach ((AdornerLayer layer, Ring ring) in _rings)
            layer.Remove(ring);
        _rings.Clear();
        foreach (FrameworkElement element in elements.Distinct())
        {
            if (!element.IsVisible || AdornerLayer.GetAdornerLayer(element) is not AdornerLayer layer)
                continue;
            var ring = new Ring(element);
            layer.Add(ring);
            _rings.Add((layer, ring));
            var blink = new DoubleAnimationUsingKeyFrames();
            foreach ((double opacity, int at) in new[] { (1.0, 0), (1.0, 250), (0.1, 400), (1.0, 550), (1.0, 1300), (0.0, 2000) })
                blink.KeyFrames.Add(new LinearDoubleKeyFrame(opacity, TimeSpan.FromMilliseconds(at)));
            blink.Completed += (sender, e) =>
            {
                layer.Remove(ring);
                _rings.Remove((layer, ring));
            };
            ring.BeginAnimation(UIElement.OpacityProperty, blink);
        }
    }

    /// <summary>The ring around one element, a little wider than it; within a table's row, which has no room around it. The
    /// mouse goes through it.</summary>
    internal sealed class Ring : Adorner
    {
        internal Ring(UIElement element) : base(element)
        {
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            var around = new Rect(AdornedElement.RenderSize);
            // Hidden while it blinks.
            if (around.Width == 0 || around.Height == 0)
                return;
            if (AdornedElement is DataGridRow)
                around.Inflate(-2, -2);
            else
                around.Inflate(5, 4);
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(28, Theme.Accent.R, Theme.Accent.G, Theme.Accent.B)),
                new Pen(new SolidColorBrush(Theme.Accent), 2), around, 7, 7);
        }
    }
}
