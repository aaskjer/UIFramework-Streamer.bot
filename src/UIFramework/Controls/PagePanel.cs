using System;
using System.Windows;
using System.Windows.Controls;

namespace UIFramework;

/// <summary>A page's content from top to bottom. What is pinned to the bottom (<see cref="BottomFrom"/> and all after it)
/// stands at the window's lower edge while the page is shorter than the window, and at the end of the content when it is
/// longer.</summary>
internal sealed class PagePanel : StackPanel
{
    /// <summary>The index of the first child at the bottom; -1 for none.</summary>
    public int BottomFrom = -1;

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        Size size = base.ArrangeOverride(arrangeSize);
        if (BottomFrom < 0 || BottomFrom >= InternalChildren.Count)
            return size;
        double used = 0;
        foreach (UIElement child in InternalChildren)
            used += child.DesiredSize.Height;
        double spare = arrangeSize.Height - used;
        if (spare <= 0)
            return size;
        double y = 0;
        for (int i = 0; i < InternalChildren.Count; i++)
        {
            UIElement child = InternalChildren[i];
            if (i >= BottomFrom)
                child.Arrange(new Rect(0, y + spare, Math.Max(arrangeSize.Width, child.DesiredSize.Width), child.DesiredSize.Height));
            y += child.DesiredSize.Height;
        }
        return size;
    }
}
