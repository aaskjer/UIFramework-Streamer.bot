using System;
using System.Linq;
using System.Reflection;
using System.Windows.Media;

namespace UIFramework;

/// <summary>
/// The palette, in one place for every host. Light and dark are the two sets the games shipped with;
/// an accent override and the rainbow mode come from the layout file. Brushes are created on each read
/// so a window built after a theme switch gets the new colours without anything being frozen.
/// </summary>
public static class Theme
{
    // Every window runs on a thread of its own, and two games' windows can be open at once: each thread keeps its
    // own palette, so one window's theme, accent or rainbow never bleeds into the other. A thread that set nothing
    // (a page built for the preview or a test on another thread) reads the last values set anywhere.
    [ThreadStatic] private static bool? _dark, _rainbow;
    [ThreadStatic] private static Color? _accent;
    [ThreadStatic] private static bool _accentSet;
    [ThreadStatic] private static double _rainbowHue;
    private static volatile bool _sharedDark, _sharedRainbow;
    private static Color? _sharedAccent;

    /// <summary>Whether this thread's window is dark; where nothing was set, the last value set anywhere.</summary>
    public static bool IsDark
    {
        get => _dark ?? _sharedDark; set
        {
            _dark = value;
            _sharedDark = value;
        }
    }
    /// <summary>Whether this thread's window runs the rainbow mode; where nothing was set, the last value set
    /// anywhere.</summary>
    public static bool IsRainbow
    {
        get => _rainbow ?? _sharedRainbow; set
        {
            _rainbow = value;
            _sharedRainbow = value;
        }
    }

    /// <summary>An accent the user picked, or null for the default blue.</summary>
    public static Color? AccentOverride
    {
        get => _accentSet ? _accent : _sharedAccent;
        set
        {
            // The accent is a solid colour: one typed with an alpha ("#80FF0000") gives its red, green and blue.
            if (value.HasValue)
                value = Color.FromRgb(value.Value.R, value.Value.G, value.Value.B);
            _accent = value;
            _accentSet = true;
            _sharedAccent = value;
        }
    }

    /// <summary>The background of the pages and their tables.</summary>
    public static Color ContentBg => IsDark ? Color.FromRgb(36, 36, 36) : Colors.White;
    /// <summary>A shade off the page's background, for frames, cards and a table's every other row.</summary>
    public static Color Surface => IsDark ? Color.FromRgb(52, 52, 52) : Color.FromRgb(243, 243, 243);
    /// <summary>The background of a button, row or rail entry under the mouse.</summary>
    public static Color Hover => IsDark ? Color.FromRgb(60, 60, 60) : Color.FromRgb(236, 236, 236);
    /// <summary>Thin borders and grid lines.</summary>
    public static Color Line => IsDark ? Color.FromRgb(60, 60, 60) : Color.FromRgb(226, 226, 226);
    /// <summary>Borders that have to stand out: popups, outlined buttons, swatches.</summary>
    public static Color LineStrong => IsDark ? Color.FromRgb(92, 92, 92) : Color.FromRgb(196, 196, 196);
    /// <summary>The colour of normal text and labels.</summary>
    public static Color TextColor => IsDark ? Color.FromRgb(235, 235, 235) : Color.FromRgb(28, 28, 28);
    /// <summary>Secondary text, a step quieter than <see cref="TextColor"/>.</summary>
    public static Color SubColor => IsDark ? Color.FromRgb(178, 178, 178) : Color.FromRgb(86, 86, 86);
    /// <summary>The quietest text: notes, counts, empty texts.</summary>
    public static Color MutedColor => IsDark ? Color.FromRgb(145, 145, 145) : Color.FromRgb(112, 112, 112);
    /// <summary><see cref="TextColor"/> as a new brush.</summary>
    public static Brush LabelFg => new SolidColorBrush(TextColor);
    /// <summary><see cref="SubColor"/> as a new brush.</summary>
    public static Brush SubFg => new SolidColorBrush(SubColor);
    /// <summary><see cref="MutedColor"/> as a new brush.</summary>
    public static Brush MutedFg => new SolidColorBrush(MutedColor);

    /// <summary>The blue a window has while the user picked no accent.</summary>
    public static Color DefaultAccent => IsDark ? Color.FromRgb(96, 165, 250) : Color.FromRgb(37, 99, 235);
    /// <summary>The accent in use: the user's, or the default blue.</summary>
    public static Color Accent => AccentOverride ?? DefaultAccent;
    /// <summary>Text and links in the accent's colour, lighter in the dark theme and darker in the light one,
    /// so they read.</summary>
    public static Color AccentText => AccentOverride.HasValue
        ? (IsDark ? Colours.Lighten(AccentOverride.Value, 0.35) : Colours.Darken(AccentOverride.Value, 0.15))
        : (IsDark ? Color.FromRgb(147, 197, 253) : Color.FromRgb(29, 78, 216));
    /// <summary>A pale accent for backgrounds: accent pills, the customise bar.</summary>
    public static Color AccentSoft => AccentOverride.HasValue
        ? Colours.Mix(AccentOverride.Value, ContentBg, IsDark ? 0.72 : 0.82)
        : (IsDark ? Color.FromRgb(30, 58, 95) : Color.FromRgb(219, 234, 254));
    /// <summary>The fill of a primary button: the user's accent, or the same blue in both themes.</summary>
    public static Color Primary => AccentOverride ?? Color.FromRgb(37, 99, 235);
    /// <summary><see cref="Primary"/> under the mouse, a little darker; a little lighter where black text on it would
    /// get hard to read.</summary>
    public static Color PrimaryHover
    {
        get
        {
            if (!AccentOverride.HasValue)
                return Color.FromRgb(29, 78, 216);
            Color darker = Colours.Darken(AccentOverride.Value, 0.12);
            return Colours.TextOn(darker) == OnPrimary ? darker : Colours.Lighten(AccentOverride.Value, 0.12);
        }
    }
    /// <summary>Text on <see cref="Primary"/>: white, or black on a light accent.</summary>
    public static Color OnPrimary => Colours.TextOn(Primary);
    /// <summary>A symbol on <see cref="Accent"/> (the tick of a check box): white, or black on a light accent.</summary>
    public static Color OnAccent => Colours.TextOn(Accent);
    /// <summary>The track of a switch that is off.</summary>
    public static Color ToggleOff => IsDark ? Color.FromRgb(98, 98, 98) : Color.FromRgb(189, 189, 189);
    /// <summary>The pale green behind a success pill.</summary>
    public static Color SuccessSoft => IsDark ? Color.FromRgb(20, 83, 45) : Color.FromRgb(220, 252, 231);
    /// <summary>The green of text that reports success, on its own or on <see cref="SuccessSoft"/>.</summary>
    public static Color SuccessText => IsDark ? Color.FromRgb(134, 239, 172) : Color.FromRgb(21, 128, 61);
    /// <summary>The pale amber behind a warning pill.</summary>
    public static Color WarningSoft => IsDark ? Color.FromRgb(113, 63, 18) : Color.FromRgb(254, 243, 199);
    /// <summary>The amber of text that warns, on its own or on <see cref="WarningSoft"/>.</summary>
    public static Color WarningText => IsDark ? Color.FromRgb(253, 230, 138) : Color.FromRgb(146, 64, 14);
    /// <summary>Orange for what is not saved yet: the status line's count of changes, a page tab's dot.</summary>
    public static Color UnsavedText => IsDark ? Color.FromRgb(251, 146, 60) : Color.FromRgb(194, 65, 12);
    /// <summary>The pale red behind a danger pill.</summary>
    public static Color DangerSoft => IsDark ? Color.FromRgb(105, 26, 26) : Color.FromRgb(254, 226, 226);
    /// <summary>The red of text that reports a failure, on its own or on <see cref="DangerSoft"/>.</summary>
    public static Color DangerText => IsDark ? Color.FromRgb(252, 165, 165) : Color.FromRgb(185, 28, 28);
    /// <summary>A strong red, the same in both themes, for fills: the problems badge, the update pill.</summary>
    public static Color Danger => Color.FromRgb(220, 38, 38);

    /// <summary>The background of text boxes and dropdowns.</summary>
    public static Color InputBg => IsDark ? Color.FromRgb(48, 48, 48) : Colors.White;
    /// <summary>The text and caret of text boxes and dropdowns.</summary>
    public static Color InputFg => IsDark ? Colors.White : Colors.Black;
    /// <summary>The background of popups and dropdown lists.</summary>
    public static Color PopupBg => IsDark ? Color.FromRgb(44, 44, 44) : Colors.White;
    /// <summary>The border of text boxes and dropdowns.</summary>
    public static Color InputBorder => IsDark ? Color.FromRgb(86, 86, 86) : Color.FromRgb(190, 190, 190);

    /// <summary>Turns this thread's rainbow hue on by two degrees, once per tick of the rainbow mode.</summary>
    public static void RainbowTick()
    {
        _rainbowHue += 2.0;
        if (_rainbowHue >= 360.0)
            _rainbowHue -= 360.0;
    }

    /// <summary>A brush in this thread's rainbow hue, turned on by <paramref name="offset"/> degrees
    /// so neighbours differ.</summary>
    public static SolidColorBrush RainbowBrush(double offset)
    {
        double hue = (_rainbowHue + offset) % 360.0;
        return new SolidColorBrush(Colours.HsvToRgb(hue, 0.85, 1.0));
    }
}

/// <summary>Colour arithmetic shared by the theme, the colour picker and the colour fields.</summary>
public static class Colours
{
    /// <summary>An opaque colour from a hue in degrees (wrapped round), a saturation and a value (0 to 1).</summary>
    public static Color HsvToRgb(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = v - c;
        double r1, g1, b1;
        if (h < 60)
        {
            r1 = c;
            g1 = x;
            b1 = 0;
        }
        else if (h < 120)
        {
            r1 = x;
            g1 = c;
            b1 = 0;
        }
        else if (h < 180)
        {
            r1 = 0;
            g1 = c;
            b1 = x;
        }
        else if (h < 240)
        {
            r1 = 0;
            g1 = x;
            b1 = c;
        }
        else if (h < 300)
        {
            r1 = x;
            g1 = 0;
            b1 = c;
        }
        else
        {
            r1 = c;
            g1 = 0;
            b1 = x;
        }
        return Color.FromRgb((byte)Math.Round((r1 + m) * 255), (byte)Math.Round((g1 + m) * 255), (byte)Math.Round((b1 + m) * 255));
    }

    /// <summary>A colour's hue in degrees (0 to 360), saturation and value (0 to 1); alpha is ignored.</summary>
    public static void RgbToHsv(Color c, out double h, out double s, out double v)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;
        v = max;
        s = max == 0 ? 0 : delta / max;
        if (delta == 0)
            h = 0;
        else if (max == r)
            h = 60 * (((g - b) / delta) % 6);
        else if (max == g)
            h = 60 * (((b - r) / delta) + 2);
        else
            h = 60 * (((r - g) / delta) + 4);
        if (h < 0)
            h += 360;
    }

    /// <summary>#RRGGBB, or #AARRGGBB for a colour that is not opaque, so its alpha is not lost.</summary>
    public static string ToHex(Color c) => c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>#RGB, #RRGGBB or #AARRGGBB, with or without the #.</summary>
    public static bool TryParseHex(string text, out Color colour)
    {
        colour = Colors.Transparent;
        string hex = (text ?? "").Trim().TrimStart('#');
        if ((hex.Length != 3 && hex.Length != 6 && hex.Length != 8) || !hex.All(Uri.IsHexDigit))
            return false;
        // "#abc" is short for "#aabbcc", as WPF and the web read it; without an alpha the colour is opaque.
        if (hex.Length == 3)
            hex = new string([hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]]);
        if (hex.Length == 6)
            hex = $"FF{hex}";
        colour = Color.FromArgb(Convert.ToByte(hex.Substring(0, 2), 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16), Convert.ToByte(hex.Substring(6, 2), 16));
        return true;
    }

    /// <summary>A colour by its name, in any case: "red", "Blue", "yellow", "DarkOrange" (the names of
    /// <see cref="Colors"/>, "grey" spelt either way). Letters only, so no hex code is taken for one.</summary>
    public static bool TryParseName(string text, out Color colour)
    {
        colour = Colors.Transparent;
        string name = (text ?? "").Trim();
        if (name.Length == 0 || !name.All(char.IsLetter))
            return false;
        const System.Reflection.BindingFlags named = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.IgnoreCase;
        PropertyInfo known = typeof(Colors).GetProperty(name, named)
            ?? typeof(Colors).GetProperty(System.Text.RegularExpressions.Regex.Replace(name, "grey", "gray", System.Text.RegularExpressions.RegexOptions.IgnoreCase), named);
        if (known == null || known.PropertyType != typeof(Color))
            return false;
        colour = (Color)known.GetValue(null, null);
        return true;
    }

    /// <summary>A hex code or a colour's name: what a colour box holds that the picker can start from.</summary>
    public static bool TryParse(string text, out Color colour) => TryParseHex(text, out colour) || TryParseName(text, out colour);

    /// <summary>A solid colour, which is what the accent takes: #RGB, #RRGGBB (with or without the #) or a name
    /// like "red". A code with an alpha ("#80FF0000") and "transparent" are none.</summary>
    public static bool TryParseSolid(string text, out Color colour) => TryParse(text, out colour) && colour.A == 255;

    /// <summary>The brush of a colour field's swatch: the colour as <see cref="TryParseHex"/> reads it, so the
    /// swatch shows what the picker opens on ("F1C40F" without its # too). What that does not read (a name like
    /// "red") is shown as WPF reads it; anything else is black. The accent's swatch is Customize.AccentSwatch.</summary>
    public static SolidColorBrush ParseHexBrush(string hex)
    {
        if (TryParseHex(hex, out Color colour))
            return new SolidColorBrush(colour);
        try
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(string.IsNullOrWhiteSpace(hex) ? "#000000" : hex));
        }
        // WPF reads any text here, a ContextColor with its profile file too: whatever it throws, the swatch is black.
        catch
        {
            return new SolidColorBrush(Colors.Black);
        }
    }

    /// <summary>The red (0), green (1) or blue (2) part of a colour.</summary>
    public static int ChannelOf(Color colour, int channel) => channel == 0 ? colour.R : channel == 1 ? colour.G : colour.B;

    /// <summary>The colour, opaque, with its red (0), green (1) or blue (2) part set to <paramref name="value"/>,
    /// held to 0 to 255.</summary>
    public static Color WithChannel(Color colour, int channel, int value)
    {
        byte b = (byte)Math.Max(0, Math.Min(255, value));
        return Color.FromRgb(channel == 0 ? b : colour.R, channel == 1 ? b : colour.G, channel == 2 ? b : colour.B);
    }

    /// <summary>An opaque colour between two: <paramref name="towardsB"/> 0 is <paramref name="a"/>, 1 is
    /// <paramref name="b"/>, held to that range.</summary>
    public static Color Mix(Color a, Color b, double towardsB)
    {
        towardsB = Math.Max(0, Math.Min(1, towardsB));
        return Color.FromRgb(
            (byte)Math.Round(a.R + (b.R - a.R) * towardsB),
            (byte)Math.Round(a.G + (b.G - a.G) * towardsB),
            (byte)Math.Round(a.B + (b.B - a.B) * towardsB));
    }

    /// <summary>How bright a colour looks, from 0 (black) to 1 (white): the relative luminance WCAG measures contrast
    /// with. Alpha is ignored.</summary>
    public static double Luminance(Color c)
    {
        static double Linear(byte channel)
        {
            double v = channel / 255.0;
            return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
    }

    /// <summary>Black or white, whichever reads better on <paramref name="background"/>. The contrast is at least 4.5
    /// to 1 on any colour.</summary>
    public static Color TextOn(Color background)
    {
        double bright = Luminance(background);
        return 1.05 / (bright + 0.05) >= (bright + 0.05) / 0.05 ? Colors.White : Colors.Black;
    }

    /// <summary>The colour mixed towards white by <paramref name="amount"/>, from 0 to 1.</summary>
    public static Color Lighten(Color c, double amount) => Mix(c, Colors.White, amount);
    /// <summary>The colour mixed towards black by <paramref name="amount"/>, from 0 to 1.</summary>
    public static Color Darken(Color c, double amount) => Mix(c, Colors.Black, amount);
}
