using System;

namespace UIFramework;

/// <summary>A page's content from top to bottom. What is pinned to the bottom (<see cref="BottomFrom"/> and all after it)
/// stands at the window's lower edge while the page is shorter than the window, and at the end of the content when it is
/// longer.</summary>
internal sealed class PagePanel : FieldStack
{
    /// <summary>The index of the first child at the bottom; -1 for none.</summary>
    public int BottomFrom = -1;

    /// <summary>A page that starts with a field has the room over it that one with a heading has (<see cref="Ui.Section"/>).</summary>
    protected override double Above => 12;

    protected override double Down(int index, double spare) => BottomFrom >= 0 && index >= BottomFrom ? Math.Max(0, spare) : 0;
}
