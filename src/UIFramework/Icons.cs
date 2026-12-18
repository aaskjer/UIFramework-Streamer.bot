using System.Windows.Media;

namespace UIFramework;

/// <summary>Glyphs from Segoe Fluent Icons (Segoe MDL2 Assets on older Windows), used for the buttons the
/// window itself owns. Page icons in the rail are emoji, chosen by the spec.</summary>
public static class Icons
{
    /// <summary>The icon font: Segoe Fluent Icons, Segoe MDL2 Assets where that is missing.</summary>
    public static readonly FontFamily Font = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    /// <summary>The magnifier of the search button.</summary>
    public const string Search = "";

    /// <summary>The question mark of the tour button.</summary>
    public const string Help = "";

    /// <summary>The sun and moon of the theme button, the arrow of reset-all and of the customise bar's reset of the
    /// layout, the circling arrows of a reload button.</summary>
    public const string Sun = "", Moon = "", Reset = "", Refresh = "";
    /// <summary>The cross of a remove or close button, the arrow of a link that opens outside the window, and the
    /// chevrons of an open and a folded section.</summary>
    public const string Remove = "", Open = "", ChevronDown = "", ChevronRight = "";
    /// <summary>The pencil of the customise button, a pin, the folder of an open-folder button, and the tick a
    /// copy button shows once it copied.</summary>
    public const string Edit = "", Pin = "", Folder = "", Check = "";
    /// <summary>The two sheets of a copy button (an answer's value with <c>copy</c>).</summary>
    public const string Copy = "";
    /// <summary>The arrow of the reset-page button and of the customise bar's undo.</summary>
    public const string Undo = "";
    /// <summary>The eye that shows a masked field's value, and the one on a page's preview button.</summary>
    public const string Eye = "";
    /// <summary>The export and import buttons of the customise bar.</summary>
    public const string Export = "", Import = "";
    /// <summary>The lock behind the heading of a section that keeps its fields, in the customise mode.</summary>
    public const string Lock = "";
}
