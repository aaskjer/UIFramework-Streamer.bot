using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// Moves values between the controls and the settings object. A control takes part when its Tag is a
/// <see cref="FieldTag"/>; the tag says which key and how the text is read. The same walk serves saving,
/// resetting to defaults, counting unsaved changes and validating the numbers.
/// </summary>
public static class FieldBinding
{
    /// <summary>Calls <paramref name="visitor"/> with the node and everything inside it, depth first: a decorator's
    /// child, a panel's children, a content control's content (not a dropdown's items).</summary>
    public static void VisitTree(object node, Action<object> visitor)
    {
        if (node == null)
            return;
        visitor(node);

        if (node is Decorator d)
            VisitTree(d.Child, visitor);
        else if (node is Panel p)
        {
            foreach (object child in p.Children)
                VisitTree(child, visitor);
        }
        else if (node is ContentControl cc && !(node is ComboBoxItem))
            VisitTree(cc.Content, visitor);
    }

    /// <summary>Writes every tagged control's value into the settings object. Transient fields are left out
    /// unless asked for: a save never carries them, a live snapshot for the host does.</summary>
    public static void Save(JObject settings, object root, bool transientToo = false)
    {
        VisitTree(root, node =>
        {
            if (node is CheckBox chk && FieldTag.Of(chk.Tag) is FieldTag ct && (transientToo || !ct.Transient))
                settings[ct.Key] = chk.IsChecked ?? false;
            else if (node is TextBox txt && FieldTag.Of(txt.Tag) is FieldTag tt && (transientToo || !tt.Transient))
            {
                // No number in a number box, no time of day in a time box: only one hidden by a condition gets this far
                // (the check before saving names a shown one). It keeps what is stored instead of saving 0.
                if (!transientToo && ((IsNumberKind(tt) && !IsValidNumber(tt, txt.Text)) || (tt.Kind == FieldKind.Time && !IsValidTime(tt, txt.Text))))
                    return;
                settings[tt.Key] = ValueOf(tt, txt.Text, out bool clamped);
                // A number pulled into its min/max shows what was saved, so the box and the file never differ; so
                // does a time typed "9:5" and saved "09:05".
                if (clamped && !transientToo)
                    txt.Text = Display(tt, settings[tt.Key]);
            }
            else if (node is ComboBox cmb && FieldTag.Of(cmb.Tag) is FieldTag mt && (transientToo || !mt.Transient) && cmb.SelectedItem is ComboBoxItem selected)
                settings[mt.Key] = ComboValue(mt, selected.Tag);
            else if (node is ListEditor list && FieldTag.Of(list.Tag) is FieldTag lt && (transientToo || !lt.Transient))
                // A live snapshot leaves a cell being edited alone.
                settings[lt.Key] = transientToo ? list.Peek : list.Value;
            else if (node is OptionSlider slider && FieldTag.Of(slider.Tag) is FieldTag st && (transientToo || !st.Transient))
                settings[st.Key] = slider.Stored;
        });
    }

    /// <summary>Marks every tagged control under the element as transient.</summary>
    public static void MarkTransient(object root)
    {
        VisitTree(root, node =>
        {
            FieldTag tag = node is CheckBox chk ? FieldTag.Of(chk.Tag)
                    : node is TextBox txt ? FieldTag.Of(txt.Tag)
                    : node is ComboBox cmb ? FieldTag.Of(cmb.Tag)
                    : node is OptionSlider slider ? FieldTag.Of(slider.Tag)
                    : node is ListEditor list ? FieldTag.Of(list.Tag) : null;
            if (tag != null)
                tag.Transient = true;
        });
    }

    private static JToken ValueOf(FieldTag tag, string text) => ValueOf(tag, text, out _);

    /// <summary>A box's text as the value it would be stored as, in invariant text: what a condition on the field
    /// compares, the same whether the field is shown or read from the file.</summary>
    public static string StoredText(FieldTag tag, string text) =>
        tag.Kind == FieldKind.Template || tag.Kind == FieldKind.String ? text ?? "" : Invariant(ValueOf(tag, text));

    /// <summary>The stored value of a box's text; <paramref name="clamped"/> says the number was pulled into the
    /// setting's min/max, so the box can show what was really saved.</summary>
    private static JToken ValueOf(FieldTag tag, string text, out bool clamped)
    {
        clamped = false;
        string trimmed = (text ?? "").Trim();
        switch (tag.Kind)
        {
            case FieldKind.Int when tag.Factor != 1.0 && tag.Factor > 0:
                {
                    // A duration typed in minutes or hours: stored as whole seconds, the limits in seconds too.
                    double typed = TryParseTyped(trimmed, out double t) ? t : 0.0;
                    if (tag.UnlimitedAtZero && typed == 0)
                        return int.MaxValue;
                    double seconds = Math.Round(typed * tag.Factor, MidpointRounding.AwayFromZero);
                    long whole = seconds >= int.MaxValue ? int.MaxValue : seconds <= int.MinValue ? int.MinValue : (long)seconds;
                    long kept = ClampWhole(tag, whole, int.MinValue, int.MaxValue);
                    clamped = kept != whole;
                    return (int)kept;
                }
            case FieldKind.Int:
                {
                    if (!long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole))
                        // More digits than an int holds.
                        whole = IsDigits(trimmed) ? int.MaxValue : 0;
                    if (tag.UnlimitedAtZero && whole == 0)
                        return int.MaxValue;
                    long kept = ClampWhole(tag, whole, int.MinValue, int.MaxValue);
                    clamped = kept != whole;
                    return (int)kept;
                }
            case FieldKind.Long:
                {
                    if (!long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long whole))
                        whole = IsDigits(trimmed) ? long.MaxValue : 0L;
                    if (tag.UnlimitedAtZero && whole == 0)
                        return long.MaxValue;
                    long kept = ClampWhole(tag, whole, long.MinValue, long.MaxValue);
                    clamped = kept != whole;
                    return kept;
                }
            case FieldKind.Double:
                {
                    double parsed = TryParseTyped(text, out double d) ? d : 0.0;
                    double kept = Math.Max(tag.Min, Math.Min(tag.Max, parsed));
                    clamped = kept != parsed;
                    // A percent typed as 35 is 35 * 0.01, which is 0.35000000000000003: ten decimals, as the box
                    // shows, save 0.35. A number without a factor is saved as typed.
                    return tag.Factor == 1.0 ? kept : Math.Round(kept * tag.Factor, 10);
                }
            case FieldKind.Bool:
                return string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase);
            case FieldKind.Template:
                return text ?? "";
            case FieldKind.Time:
                {
                    // Stored as "HH:mm" however it was typed. Text that is no time of day stays what it is: the check
                    // before saving names it, and a live snapshot hands the project what the box shows.
                    if (!TryTime(trimmed, out string time))
                        return trimmed;
                    clamped = time != (text ?? "");
                    return time;
                }
            default:
                if (tag.Choices != null)
                    return MultiText(tag.Choices, text ?? "");
                return tag.KeepSpaces ? text ?? "" : trimmed;
        }
    }

    /// <summary>The values a <c>multi</c> field's text names: its choices first, in their own order and spelling
    /// (blanks around a value and its case do not matter), then the values none of the choices has, as they are
    /// stored. Each once. A value that is no choice is kept this way until the user takes it out.</summary>
    public static List<string> MultiValues(string[] choices, string text)
    {
        var named = new List<string>();
        foreach (string part in (text ?? "").Split(','))
        {
            string value = part.Trim();
            if (value.Length > 0 && !named.Contains(value, StringComparer.OrdinalIgnoreCase))
                named.Add(value);
        }
        var ticked = (choices ?? []).Where(choice => named.Contains(choice, StringComparer.OrdinalIgnoreCase)).ToList();
        var others = named.Where(value => !ticked.Contains(value, StringComparer.OrdinalIgnoreCase)).ToList();
        return ticked.Concat(others).ToList();
    }

    /// <summary>A stored value as a <c>multi</c> field holds and writes it: its values (<see cref="MultiValues"/>)
    /// separated by commas, "" for none. An array of values (a file written by hand) is read as those values.</summary>
    public static string MultiText(string[] choices, JToken value)
    {
        string text = value is JArray list ? string.Join(",", list.Where(item => !(item is JContainer)).Select(Invariant))
            : value is JContainer ? "" : Invariant(value);
        return string.Join(",", MultiValues(choices, text));
    }

    /// <summary>A time of day as it may be typed, written as "HH:mm" on the 24-hour clock: hours alone ("9",
    /// "17"), hours and minutes with a colon, a point or an h between them ("9:5", "09:05", "9.05", "9h05", "9h"),
    /// or three or four digits ("905", "0905"). False for anything else, 24:00 and 9:60 included.</summary>
    public static bool TryTime(string text, out string time)
    {
        time = null;
        string t = (text ?? "").Trim();
        string hours = t, minutes = "";
        int mark = t.IndexOfAny([':', '.', 'h', 'H']);
        if (mark >= 0)
        {
            hours = t.Substring(0, mark);
            minutes = t.Substring(mark + 1);
            if (minutes.Length > 2)
                return false;
        }
        else if (t.Length == 3 || t.Length == 4)
        {
            hours = t.Substring(0, t.Length - 2);
            minutes = t.Substring(t.Length - 2);
        }
        if (hours.Length < 1 || hours.Length > 2 || !IsDigits(hours) || (minutes.Length > 0 && !IsDigits(minutes)))
            return false;
        int hour = int.Parse(hours, CultureInfo.InvariantCulture);
        int minute = minutes.Length == 0 ? 0 : int.Parse(minutes, CultureInfo.InvariantCulture);
        if (hour > 23 || minute > 59)
            return false;
        time = $"{hour.ToString("00", CultureInfo.InvariantCulture)}:{minute.ToString("00", CultureInfo.InvariantCulture)}";
        return true;
    }

    /// <summary>Whether a time box's text can be saved: a time of day, or nothing where the field may be empty.</summary>
    public static bool IsValidTime(FieldTag tag, string text) =>
        string.IsNullOrWhiteSpace(text) ? tag != null && tag.AllowEmpty : TryTime(text, out _);

    private static long ClampWhole(FieldTag tag, long value, long typeMin, long typeMax)
    {
        double min = Math.Max(tag.Min, typeMin), max = Math.Min(tag.Max, typeMax);
        if (value < min)
            return min <= typeMin ? typeMin : (long)Math.Ceiling(min);
        if (value > max)
            return max >= typeMax ? typeMax : (long)Math.Floor(max);
        return value;
    }

    private static JToken ComboValue(FieldTag tag, object itemTag)
    {
        switch (tag.Kind)
        {
            case FieldKind.Int:
                return itemTag is int ii ? ii : 0;
            case FieldKind.Long:
                return itemTag is long ll ? ll : itemTag is int il ? il : 0L;
            case FieldKind.Double:
                return itemTag is double dd ? dd : 0.0;
            case FieldKind.Bool:
                return itemTag is bool bb && bb;
            default:
                return itemTag is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : itemTag?.ToString() ?? "";
        }
    }

    /// <summary>A value as text the same on every Windows: numbers with a point, never "0,5" on a German system.</summary>
    public static string Invariant(JToken value)
    {
        if (value == null || value.Type == JTokenType.Null)
            return "";
        if (value.Type == JTokenType.String)
            return (string)value;
        if (value is JValue v && v.Value is IFormattable f)
            return v.Type == JTokenType.Float ? Convert.ToDouble(v.Value, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture) : f.ToString(null, CultureInfo.InvariantCulture);
        if (value is JValue b && b.Type == JTokenType.Boolean)
            return (bool)b ? "true" : "false";
        return value.ToString(Newtonsoft.Json.Formatting.None);
    }

    /// <summary>A stored value as a number whatever form it came in: a number, a string "0.5" or "0,5" (one from a
    /// German system), false for anything else ("", "abc", an array), so a page never breaks on a bad value.</summary>
    public static bool TryNumber(JToken value, out double number)
    {
        number = 0;
        if (value == null || value.Type == JTokenType.Null)
            return false;
        if (value.Type == JTokenType.Integer || value.Type == JTokenType.Float)
        {
            if (!ToDouble(((JValue)value).Value, out number))
                return false;
            return !double.IsNaN(number) && !double.IsInfinity(number);
        }
        return value.Type == JTokenType.String && TryParseFinite((string)value, out number);
    }

    /// <summary>A stored number as a double; a whole number with more digits than a long (Newtonsoft reads it as a
    /// BigInteger, which converts to nothing) through its text, so a page never breaks on it.</summary>
    public static bool ToDouble(object value, out double number)
    {
        number = 0;
        if (value is IConvertible)
        {
            try
            {
                number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception ex) when (ex is InvalidCastException || ex is FormatException || ex is OverflowException)
            {
            }
        }
        string text = value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value?.ToString();
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>A stored whole number exactly (a number token or digits as text); false for a fraction, anything
    /// else or a number beyond a long.</summary>
    public static bool TryLong(JToken value, out long number)
    {
        number = 0;
        if (value == null)
            return false;
        if (value.Type == JTokenType.Integer)
        {
            try
            {
                number = (long)value;
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }
        return value.Type == JTokenType.String && long.TryParse(((string)value).Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>The text a control shows for a stored value.</summary>
    public static string Display(FieldTag tag, JToken value)
    {
        switch (tag.Kind)
        {
            case FieldKind.Double:
                {
                    // A value that is no number ("", "abc", an array) shows empty instead of breaking the page; the
                    // check before saving then names the field.
                    if (!TryNumber(value, out double d))
                        return value == null || value.Type == JTokenType.Null ? "0" : "";
                    double factor = tag.Factor != 0 ? tag.Factor : 1.0;
                    // Up to ten decimals: a stored 0.005 shows (and saves back) as 0.005, not 0.01; float noise like
                    // 10.000000000000002 still reads 10.
                    return (d / factor).ToString("0.##########", CultureInfo.InvariantCulture);
                }
            case FieldKind.Long:
            case FieldKind.Int:
                {
                    // A whole number as it is: through a double, one past 2^53 (an id) would lose its last digits.
                    if (tag.Factor == 1.0 && TryLong(value, out long exact))
                    {
                        long top = tag.Kind == FieldKind.Int ? int.MaxValue : long.MaxValue;
                        return tag.UnlimitedAtZero && exact >= top ? "0" : exact.ToString(CultureInfo.InvariantCulture);
                    }
                    if (!TryNumber(value, out double d))
                        return value == null || value.Type == JTokenType.Null ? "0" : "";
                    double ceiling = tag.Kind == FieldKind.Int ? int.MaxValue : long.MaxValue;
                    if (tag.UnlimitedAtZero && d >= ceiling)
                        return "0";
                    // A duration in minutes or hours: the seconds shown in its unit, to the second (90 s reads 1.5).
                    if (tag.Factor != 1.0 && tag.Factor > 0)
                        return (d / tag.Factor).ToString("0.####", CultureInfo.InvariantCulture);
                    // A fraction in a whole-number field is shown as it is, not cut: the check before saving names it.
                    if (d != Math.Floor(d))
                        return d.ToString("0.##########", CultureInfo.InvariantCulture);
                    if (d >= long.MaxValue)
                        return long.MaxValue.ToString(CultureInfo.InvariantCulture);
                    if (d <= long.MinValue)
                        return long.MinValue.ToString(CultureInfo.InvariantCulture);
                    return ((long)d).ToString(CultureInfo.InvariantCulture);
                }
            case FieldKind.Time:
                // As it is stored, "09:05" also for a "9:5" from a file written by hand. What is no time of day
                // shows empty, as a number box does for what is no number: the check before saving then names the
                // field, unless it may be empty.
                return value is JContainer || !TryTime(Invariant(value), out string time) ? "" : time;
            default:
                return tag.Choices != null ? MultiText(tag.Choices, value) : Invariant(value);
        }
    }

    /// <summary>Puts the values into the controls as if typed: every control takes its key's value, or, with
    /// <paramref name="onlyPresent"/>, only the controls whose key the object names (an import). Returns the keys
    /// a control took.</summary>
    public static HashSet<string> Apply(UIElement page, JObject values, bool onlyPresent)
    {
        var placed = new HashSet<string>(StringComparer.Ordinal);
        VisitTree(page, node =>
        {
            FieldTag tag = node is CheckBox c ? FieldTag.Of(c.Tag)
                    : node is TextBox t ? FieldTag.Of(t.Tag)
                    : node is ComboBox m ? FieldTag.Of(m.Tag)
                    : node is OptionSlider s ? FieldTag.Of(s.Tag)
                    : node is ListEditor l ? FieldTag.Of(l.Tag) : null;
            if (tag == null || (onlyPresent && (values[tag.Key] == null || tag.Transient)))
                return;
            placed.Add(tag.Key);

            if (node is CheckBox chk && FieldTag.Of(chk.Tag) is FieldTag ct)
            {
                JToken want = values[ct.Key];
                chk.IsChecked = want != null && (want.Type == JTokenType.Boolean ? (bool)want : string.Equals(want.ToString(), "true", StringComparison.OrdinalIgnoreCase));
                return;
            }

            if (node is ListEditor list && FieldTag.Of(list.Tag) is FieldTag lt)
            {
                list.Set(values[lt.Key] as JArray);
                return;
            }

            if (node is OptionSlider slider && FieldTag.Of(slider.Tag) is FieldTag st)
            {
                slider.Put(values[st.Key]);
                return;
            }

            if (node is TextBox txt && FieldTag.Of(txt.Tag) is FieldTag tt)
            {
                txt.Text = Display(tt, values[tt.Key]);
                return;
            }

            if (node is ComboBox cmb && FieldTag.Of(cmb.Tag) is FieldTag mt)
            {
                JToken want = values[mt.Key];
                foreach (object raw in cmb.Items)
                {
                    if (!(raw is ComboBoxItem item) || item.Tag == null)
                        continue;
                    bool hit;
                    // A value that is no number matches no entry instead of breaking the reset.
                    if (mt.Kind == FieldKind.Double)
                        hit = item.Tag is double dd && TryNumber(want, out double wd) && Math.Abs(dd - wd) < 0.001;
                    else if (mt.Kind == FieldKind.Int || mt.Kind == FieldKind.Long)
                        hit = TryNumber(want, out double wl) && Convert.ToDouble(item.Tag, CultureInfo.InvariantCulture) == wl;
                    else
                        hit = string.Equals(item.Tag is IFormattable tf ? tf.ToString(null, CultureInfo.InvariantCulture) : item.Tag.ToString(), Invariant(want), StringComparison.OrdinalIgnoreCase);
                    if (hit)
                    {
                        cmb.SelectedItem = item;
                        break;
                    }
                }
            }
        });
        return placed;
    }

    /// <summary>What a control holds, as text, for the change count; null for furniture and transient fields.</summary>
    public static string ControlValue(object node) => ControlValue(node, false);

    /// <summary>The same, of a transient field as well where asked for.</summary>
    internal static string ControlValue(object node, bool transientToo)
    {
        if (node is not FrameworkElement { Tag: FieldTag tag } || (tag.Transient && !transientToo))
            return null;
        if (node is CheckBox chk)
            return (chk.IsChecked ?? false).ToString();
        if (node is TextBox txt)
            return txt.Text ?? "";
        if (node is ComboBox cmb)
            return cmb.SelectedItem is ComboBoxItem item && item.Tag != null ? ComboText(item) : "";
        if (node is ListEditor list)
            return list.Serialized;
        return node is OptionSlider slider ? slider.StoredText : null;
    }

    /// <summary>Gives a control back what <see cref="ControlValue(object)"/> said it held. One that cannot take it (an option the
    /// dropdown no longer has) keeps what it shows.</summary>
    internal static void Put(FrameworkElement control, string value)
    {
        if (control is CheckBox chk)
            chk.IsChecked = value == bool.TrueString;
        else if (control is TextBox txt)
            txt.Text = value;
        else if (control is ComboBox cmb)
        {
            // The project may have named its options anew meanwhile, in another case.
            var options = cmb.Items.OfType<ComboBoxItem>().Where(item => item.Tag != null).ToList();
            if ((options.FirstOrDefault(item => ComboText(item) == value)
                ?? options.FirstOrDefault(item => string.Equals(ComboText(item), value, StringComparison.OrdinalIgnoreCase))) is ComboBoxItem had)
                cmb.SelectedItem = had;
            // Nothing was picked.
            else if (value.Length == 0)
                cmb.SelectedItem = null;
        }
        else if (control is ListEditor list)
            list.PutBack((JArray)JsonText.Parse(value));
        else if (control is OptionSlider slider)
            slider.PutBack(value);
    }

    private static string ComboText(ComboBoxItem item) =>
        item.Tag is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : item.Tag.ToString();

    /// <summary>The keys of the tagged controls whose value differs from the baseline, or that the baseline does
    /// not know (a field built after it): what the user changed since the window opened or last saved.</summary>
    public static HashSet<string> ChangedKeys(object root, Dictionary<object, string> baseline)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        VisitTree(root, obj =>
        {
            string v = ControlValue(obj);
            if (v == null)
                return;
            FieldTag tag = obj is FrameworkElement fe ? FieldTag.Of(fe.Tag) : null;
            if (tag == null)
                return;
            if (baseline == null || !baseline.TryGetValue(obj, out string was) || !string.Equals(was, v, StringComparison.Ordinal))
                keys.Add(tag.Key);
        });
        return keys;
    }

    /// <summary>The keys of the number boxes whose value, as the window would save it, is not the one the settings
    /// hold: a value outside the field's limits or not a number, which the box shows as its limit or its default.
    /// The window writes these with the next save, so the box and the file agree. A key the settings do not have
    /// is left to the game's own default. The same goes for a time (text that is none, or one written another
    /// way than "HH:mm") and for the ticked values of a multi field in another spelling than the options'.</summary>
    public static HashSet<string> Repaired(JObject settings, object root) => Repaired(settings, root, false);

    /// <summary>The same; with <paramref name="shownOtherwise"/> only the keys whose box reads other than the file's
    /// value would: a number pulled into its limits, text where a number belongs. A value that is merely stored
    /// in another form (a ceiling's 0 for "no limit", written as the type's largest number) is nothing to tell the
    /// user about.</summary>
    public static HashSet<string> Repaired(JObject settings, object root, bool shownOtherwise)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        VisitTree(root, node =>
        {
            if (!(node is FrameworkElement fe) || !(FieldTag.Of(fe.Tag) is FieldTag tag) || tag.Transient)
                return;
            JToken have = settings?[tag.Key];
            if (have == null || have.Type == JTokenType.Null)
                return;
            JToken would;
            if (node is TextBox txt)
            {
                // Number boxes, a time and the ticked values of a multi field, which are written in one spelling
                // ("09:05", the options' own): any other text is shown as it is stored.
                if (!IsNumberKind(tag) && tag.Kind != FieldKind.Time && tag.Choices == null)
                    return;
                would = ValueOf(tag, txt.Text);
                // Text that is no time of day shows as nothing, and so does the empty box of a time that may be
                // empty: the two read alike, yet the file's text goes with the next save, which is told.
                bool noTime = tag.Kind == FieldKind.Time && (have is JContainer || !IsValidTime(tag, Invariant(have)));
                if (shownOtherwise && !noTime && Display(tag, have) == Display(tag, would))
                    return;
            }
            else if (node is CheckBox chk)
                // "yes" shown as off.
                would = chk.IsChecked ?? false;
            else if (node is ComboBox cmb && cmb.SelectedItem is ComboBoxItem selected)
                would = ComboValue(tag, selected.Tag);
            else if (node is OptionSlider slider)
                // A scale pulls into its range.
                would = slider.Stored;
            else
                return;
            if (!SameValue(have, would))
                keys.Add(tag.Key);
        });
        return keys;
    }

    /// <summary>Two stored values the same: numbers by value (in any form, float noise aside), switches by
    /// value, anything else by its invariant text.</summary>
    private static bool SameValue(JToken a, JToken b)
    {
        if (TryLong(a, out long la) && TryLong(b, out long lb))
            return la == lb;
        if (TryNumber(a, out double x) && TryNumber(b, out double y))
            return Math.Abs(x - y) <= 1e-9 * Math.Max(1, Math.Max(Math.Abs(x), Math.Abs(y)));
        if (a.Type == JTokenType.Boolean || b.Type == JTokenType.Boolean)
            return a.Type == b.Type && (bool)a == (bool)b;
        return string.Equals(Invariant(a), Invariant(b), StringComparison.Ordinal);
    }

    /// <summary>The keys the window has a field for that holds a value (not transient, not read-only): what it shows.</summary>
    public static HashSet<string> ShownKeys(object root)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        VisitTree(root, node =>
        {
            if (ControlValue(node) != null && node is FrameworkElement fe && FieldTag.Of(fe.Tag) is FieldTag tag && !tag.Transient)
                keys.Add(tag.Key);
        });
        return keys;
    }

    /// <summary>Notes what each tagged control under the root holds (<see cref="ControlValue(object)"/>): the baseline
    /// <see cref="CountChanged"/> counts against.</summary>
    public static void Snapshot(UIElement root, Dictionary<object, string> into)
    {
        VisitTree(root, obj =>
        {
            string v = ControlValue(obj);
            if (v != null)
                into[obj] = v;
        });
    }

    /// <summary>How many changes the tagged controls under the root hold against the baseline: one for each control
    /// with another value, and one for each box ticked or cleared of a <c>multi</c> field and each name added to or
    /// taken out of a list of names. A control the baseline does not know does not count.</summary>
    public static int CountChanged(UIElement root, Dictionary<object, string> baseline) =>
        Changed(root, baseline).Sum(change => Changes(FieldTag.Of(change.Field.Tag), change.Was, change.Now));

    /// <summary>The controls <see cref="CountChanged"/> counts, in the order they stand under the root: each with its
    /// place among all that hold a value, what the baseline has for it and what it holds now.</summary>
    internal static List<(int Place, FrameworkElement Field, string Was, string Now)> Changed(UIElement root, Dictionary<object, string> baseline)
    {
        var changed = new List<(int Place, FrameworkElement Field, string Was, string Now)>();
        int place = 0;
        VisitTree(root, obj =>
        {
            if (obj is not FrameworkElement field || ControlValue(field) is not string now)
                return;
            place++;
            if (baseline.TryGetValue(field, out string was) && !string.Equals(was, now, StringComparison.Ordinal))
                changed.Add((place, field, was, now));
        });
        return changed;
    }

    // How many changes lead from one value of a field to another. Several values between commas count one by one; the
    // same ones in another order or spelling are one change, as the text that is saved is another.
    private static int Changes(FieldTag tag, string was, string now)
    {
        if (tag == null || (tag.Choices == null && !tag.Names))
            return 1;
        List<string> before = MultiValues(tag.Choices, was), after = MultiValues(tag.Choices, now);
        return Math.Max(1, before.Except(after, StringComparer.OrdinalIgnoreCase).Count() + after.Except(before, StringComparer.OrdinalIgnoreCase).Count());
    }

    /// <summary>Calls <paramref name="onChanged"/> whenever a tagged control under the root changes: a switch
    /// flipped, a text typed, an option picked, a list edited, a slider moved.</summary>
    public static void HookChangeTracking(UIElement root, Action onChanged) => HookChangeTracking(root, _ => onChanged());

    /// <summary>The same, told which control changed.</summary>
    internal static void HookChangeTracking(UIElement root, Action<FrameworkElement> onChanged)
    {
        VisitTree(root, obj =>
        {
            if (obj is CheckBox chk && chk.Tag is FieldTag)
            {
                chk.Checked += (s, e) => onChanged(chk);
                chk.Unchecked += (s, e) => onChanged(chk);
            }
            else if (obj is TextBox txt && txt.Tag is FieldTag)
                txt.TextChanged += (s, e) => onChanged(txt);
            else if (obj is ComboBox cmb && cmb.Tag is FieldTag)
                cmb.SelectionChanged += (s, e) => onChanged(cmb);
            else if (obj is ListEditor list && list.Tag is FieldTag)
                list.Changed += () => onChanged(list);
            else if (obj is OptionSlider slider && slider.Tag is FieldTag)
                slider.ValueChanged += (s, e) => onChanged(slider);
        });
    }

    /// <summary>A value from outside (an import) as the window would save it: through the field that shows its key,
    /// so a number is pulled into the field's limits, a switch is a switch and a dropdown one of its options.
    /// Returns why the value cannot be taken (in the window's language), or null with what to store in
    /// <paramref name="saved"/>. A key no field shows is taken as it is.</summary>
    public static string AsSaved(object root, string key, JToken value, out JToken saved) =>
        AsSaved(root, key, value, out saved, out _);

    /// <summary>The same for a declared setting: one no field shows (hidden, or on a page that is) is checked against
    /// its declaration instead: its kind, limits, options and columns.</summary>
    public static string AsSaved(object root, Setting declared, JToken value, out JToken saved)
    {
        // A settings file holds a list of pairs as text; the check and the window want its rows.
        if (PairList.Applies(declared) && value?.Type == JTokenType.String)
            value = PairList.Rows(value, declared.Columns);
        string why = AsSaved(root, declared.Key, value, out saved, out bool shown);
        return shown ? why : AsDeclared(declared, value, out saved);
    }

    private static string AsSaved(object root, string key, JToken value, out JToken saved, out bool shown)
    {
        JToken result = value;
        string problem = null;
        bool found = false;
        VisitTree(root, node =>
        {
            if (found || !(node is FrameworkElement fe) || !(FieldTag.Of(fe.Tag) is FieldTag tag) || tag.Transient || tag.Key != key)
                return;
            found = true;
            if (node is CheckBox)
            {
                if (TrySwitch(value, out bool on))
                    result = on;
                else
                    problem = Text.T("import.why.switch");
            }
            else if (node is TextBox && IsNumberKind(tag))
            {
                string text = Display(tag, value);
                if (value is JContainer || !IsValidNumber(tag, text))
                    problem = Text.T("import.why.number");
                else
                    result = ValueOf(tag, text);
            }
            else if (node is TextBox && tag.Kind == FieldKind.Time)
            {
                // As typed into the field: "9:5" is taken as "09:05", nothing only where the field may be empty.
                if (value is JContainer || !IsValidTime(tag, Invariant(value)))
                    problem = Text.T("import.why.time");
                else
                    result = ValueOf(tag, Invariant(value));
            }
            else if (node is TextBox && tag.Choices != null)
            {
                // As the file's value is read: in the options' spelling and order, a value none of them has kept
                // (the field shows it, to be taken out there).
                if (value is JObject || (value is JArray items && items.Any(item => item is JContainer)))
                    problem = Text.T("import.why.text");
                else
                    result = MultiText(tag.Choices, value);
            }
            else if (node is TextBox)
            {
                // As a save takes the box's text: a name, path, colour or token without spaces at either end.
                if (value is JContainer)
                    problem = Text.T("import.why.text");
                else
                    result = ValueOf(tag, Invariant(value));
            }
            else if (node is ComboBox cmb)
            {
                string wanted = Invariant(value);
                ComboBoxItem item = cmb.Items.OfType<ComboBoxItem>().FirstOrDefault(i => string.Equals(Invariant(ComboValue(tag, i.Tag)), wanted, StringComparison.OrdinalIgnoreCase));
                if (item != null)
                    result = ComboValue(tag, item.Tag);
                // A dropdown the project names the options of holds what the file holds, offered right now or not.
                else if (tag.OptionsAsked && !(value is JContainer))
                    result = wanted;
                else
                    problem = Text.T("import.why.option");
            }
            else if (node is OptionSlider slider)
            {
                // A twin of the slider takes the value: a number is pulled into its range, a stop must be one of its
                // stops. The value the slider keeps from the file (no stop has it) is taken back as it is.
                var twin = new OptionSlider { Options = slider.Options, Whole = slider.Whole, Minimum = slider.Minimum, Maximum = slider.Maximum };
                if (slider.IsKept && string.Equals(slider.StoredText, Invariant(value), StringComparison.OrdinalIgnoreCase))
                    result = slider.Stored;
                else if (twin.Put(value))
                    result = twin.Stored;
                else
                    problem = Text.T(slider.Options != null ? "import.why.option" : "import.why.number");
            }
            else if (node is ListEditor list)
                problem = RowsAsSaved(value, list.Columns, out result);
        });
        saved = result;
        shown = found;
        return problem;
    }

    private static bool TrySwitch(JToken value, out bool on)
    {
        string text = Invariant(value).Trim();
        on = string.Equals(text, "true", StringComparison.OrdinalIgnoreCase);
        return on || string.Equals(text, "false", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A value from outside for a setting no field shows, held to what the setting declares: its kind, its
    /// limits, its options, its columns. The project may keep a state of its own in such a setting, so what is not
    /// declared is no reason to refuse: a minus without a <c>min</c>, any value where there is no default to go by.</summary>
    private static string AsDeclared(Setting setting, JToken value, out JToken saved)
    {
        saved = value;
        if (value == null || value.Type == JTokenType.Null)
            return null;
        bool hasOptions = setting.Options != null && setting.Options.Count > 0 && setting.OptionsFrom == null;
        switch (setting.Kind)
        {
            case "bool":
                if (!TrySwitch(value, out bool on))
                    return Text.T("import.why.switch");
                saved = on;
                return null;
            case "list":
                return RowsAsSaved(value, setting.Columns, out saved);
            case "time":
                var time = new FieldTag(setting.Key, FieldKind.Time) { AllowEmpty = Invariant(setting.Default).Trim().Length == 0 };
                if (value is JContainer || !IsValidTime(time, Invariant(value)))
                    return Text.T("import.why.time");
                saved = ValueOf(time, Invariant(value));
                return null;
            case "int" or "long" or "duration" or "double" or "percent" or "slider" or "options" when hasOptions:
                SettingOption option = value is JContainer ? null
                    : setting.Options.FirstOrDefault(o => string.Equals(o.Value, Invariant(value), StringComparison.OrdinalIgnoreCase));
                if (option == null)
                    return Text.T("import.why.option");
                if (setting.Kind is not ("slider" or "options"))
                    return NumberAsDeclared(setting, value, out saved);
                if (value.Type == JTokenType.String)
                    saved = option.Value;
                return null;
            case "int" or "long" or "duration" or "double" or "percent" or "slider":
                return NumberAsDeclared(setting, value, out saved);
            case "multi" or "namelist" or "grouplist":
                // An array of values is read as those values, as a field of the kind reads it.
                return value is JObject || (value is JArray items && items.Any(item => item is JContainer)) ? Text.T("import.why.text") : null;
            default:
                bool anything = setting.Default == null || setting.Default.Type == JTokenType.Null || setting.Default is JContainer;
                return value is JContainer && !anything ? Text.T("import.why.text") : null;
        }
    }

    private static string NumberAsDeclared(Setting setting, JToken value, out JToken saved)
    {
        saved = value;
        if (!TryNumber(value, out double number))
            return Text.T("import.why.number");
        // The limits of a percent are in the unit that is typed, the value in the one that is stored.
        double factor = setting.Kind == "percent" ? setting.Factor ?? 1.0 : 1.0;
        double min = setting.Min * factor ?? double.MinValue, max = setting.Max * factor ?? double.MaxValue;
        bool slider = setting.Kind == "slider";
        if (setting.Kind is "double" or "percent" || (slider && setting.Default?.Type != JTokenType.Integer))
        {
            double kept = Math.Max(min, Math.Min(max, number));
            if (kept != number || value.Type == JTokenType.String)
                saved = Math.Round(kept, 10);
            return null;
        }
        if (slider)
            number = Math.Round(number, MidpointRounding.AwayFromZero);
        if (number != Math.Floor(number))
            return Text.T("import.why.number");
        long top = setting.Kind == "long" ? long.MaxValue : int.MaxValue, bottom = setting.Kind == "long" ? long.MinValue : int.MinValue;
        // Through the double only where the token is no exact whole number: one past 2^53 would lose its last digits.
        if (!TryLong(value, out long whole))
            whole = number >= long.MaxValue ? long.MaxValue : number <= long.MinValue ? long.MinValue : (long)number;
        saved = setting.UnlimitedAtZero && (whole == 0 || whole >= top)
            ? top
            : ClampWhole(new FieldTag(setting.Key, FieldKind.Long) { Min = min, Max = max }, whole, bottom, top);
        return null;
    }

    /// <summary>A list from outside as its editor would save it, or why it is not taken. Every row is an object, and
    /// a cell holds what its column does: a number written as text becomes one, an empty cell is 0 or off. A column
    /// the user only reads and a property no column shows are the project's, and stay as they come.</summary>
    private static string RowsAsSaved(JToken value, IList<SettingColumn> columns, out JToken saved)
    {
        saved = value;
        if (!(value is JArray))
            return Text.T("import.why.list");
        if (columns == null || columns.Count == 0)
            return null;
        var rows = (JArray)value.DeepClone();
        for (int i = 0; i < rows.Count; i++)
        {
            if (!(rows[i] is JObject row))
                return Text.T("import.why.rowShape", i + 1);
            foreach (SettingColumn column in columns.Where(c => !c.ReadOnly && row[c.Key] != null))
            {
                string why = CellAsSaved(column.Kind, row[column.Key], out JToken cell);
                if (why != null)
                    return Text.T("import.why.row", i + 1, column.Label ?? column.Key, why);
                if (!ReferenceEquals(cell, row[column.Key]))
                    row[column.Key] = cell;
            }
        }
        saved = rows;
        return null;
    }

    private static string CellAsSaved(string kind, JToken value, out JToken saved)
    {
        saved = value;
        string text = Invariant(value).Trim();
        switch (kind)
        {
            case "bool":
                bool on = false;
                if (text.Length > 0 && !TrySwitch(value, out on))
                    return Text.T("import.why.switch");
                if (value.Type != JTokenType.Boolean)
                    saved = on;
                return null;
            case "int" or "long":
                long whole = 0;
                if (text.Length > 0 && !long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out whole))
                    return Text.T("import.why.number");
                if (value.Type != JTokenType.Integer)
                    saved = whole;
                return null;
            case "double":
                double number = 0;
                if (text.Length > 0 && !TryParseTyped(text, out number))
                    return Text.T("import.why.number");
                if (value.Type != JTokenType.Integer && value.Type != JTokenType.Float)
                    saved = number;
                return null;
            default:
                return value is JContainer ? Text.T("import.why.text") : null;
        }
    }

    /// <summary>Number fields whose text is not a usable number, as "Label: 'text'" lines.</summary>
    public static List<string> InvalidNumberFields(object root) => InvalidFields(root, IsNumberKind, IsValidNumber);

    /// <summary>Time fields whose text is no time of day (or empty where the field may not be), named as
    /// <see cref="InvalidNumberFields"/> names a number field.</summary>
    public static List<string> InvalidTimeFields(object root) => InvalidFields(root, tag => tag.Kind == FieldKind.Time, IsValidTime);

    private static List<string> InvalidFields(object root, Func<FieldTag, bool> ofKind, Func<FieldTag, string, bool> valid)
    {
        var invalid = new List<string>();
        VisitTree(root, o =>
        {
            if (!(o is TextBox box) || !(FieldTag.Of(box.Tag) is FieldTag tag) || !ofKind(tag))
                return;
            // Never saved, or hidden by a showWhen or a section's condition: nothing to stop a save for.
            if (tag.Transient || HiddenOnPage(box, root))
                return;
            string text = box.Text.Trim();
            if (!valid(tag, text))
                invalid.Add(FieldLabel(box) + (text.Length == 0 ? $": {Text.T("field.empty")}" : $": '{text}'"));
        });
        return invalid;
    }

    /// <summary>What stops a save, as the text of its dialog: the number fields without a usable number and the
    /// time fields without a time of day, each under its own sentence. Null when nothing stops it.</summary>
    public static string WhyNotSaved(object root, out string title)
    {
        List<string> numbers = InvalidNumberFields(root);
        List<string> times = InvalidTimeFields(root);
        title = numbers.Count > 0 ? Text.T("dialog.invalidNumbers.title") : times.Count > 0 ? Text.T("dialog.invalidTimes.title") : null;
        var said = new List<string>();
        if (numbers.Count > 0)
            said.Add(Text.T("dialog.invalidNumbers.text", string.Join("\n", numbers)));
        if (times.Count > 0)
            said.Add(Text.T("dialog.invalidTimes.text", string.Join("\n", times)));
        return said.Count == 0 ? null : string.Join("\n\n", said);
    }

    private static bool IsNumberKind(FieldTag tag) => tag.Kind == FieldKind.Int || tag.Kind == FieldKind.Long || tag.Kind == FieldKind.Double;

    /// <summary>Whether a number box's text is a number its field takes: a decimal, a whole number (with a minus
    /// where allowed), a duration in its unit.</summary>
    private static bool IsValidNumber(FieldTag tag, string text)
    {
        text = (text ?? "").Trim();
        return tag.Kind == FieldKind.Double ? TryParseTyped(text, out _)
            : tag.Factor != 1.0 ? TryParseTyped(text, out double typed) && (typed >= 0 || AllowsNegative(tag))
            : IsWhole(text, AllowsNegative(tag));
    }

    /// <summary>Whether something between the element and its page is collapsed (a showWhen, a section's condition).
    /// The page itself being collapsed (another page is showing) does not count: its fields are still checked.</summary>
    private static bool HiddenOnPage(FrameworkElement element, object root)
    {
        for (DependencyObject node = element; node != null && !ReferenceEquals(node, root);)
        {
            DependencyObject parent = (node as FrameworkElement)?.Parent ?? (node is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(node) : null);
            if (node is ScrollViewer || ReferenceEquals(parent, root))
                return false;
            if (node is UIElement ui && ui.Visibility != Visibility.Visible)
                return true;
            node = parent;
        }
        return false;
    }

    /// <summary>A box's name in a message: its automation name (the field's label), else its tag's key.</summary>
    public static string FieldLabel(TextBox box)
    {
        string name = AutomationProperties.GetName(box);
        return string.IsNullOrWhiteSpace(name) ? box.Tag?.ToString() ?? "" : name;
    }

    /// <summary>Whether the text is one or more of the digits 0 to 9 and nothing else.</summary>
    public static bool IsDigits(string text) => !string.IsNullOrEmpty(text) && text.All(c => c >= '0' && c <= '9');

    /// <summary>A whole-number field takes a minus only when its setting declares a min below 0.</summary>
    public static bool AllowsNegative(FieldTag tag) => tag != null && tag.Min < 0 && tag.Min > double.MinValue;

    /// <summary>Digits, with a leading minus where the setting allows negatives.</summary>
    public static bool IsWhole(string text, bool negative) =>
        IsDigits(text) || (negative && text != null && text.Length > 1 && text[0] == '-' && IsDigits(text.Substring(1)));

    /// <summary>A number as the user typed it: a point or a comma as the decimal mark, but "1,000" (a comma before
    /// exactly three digits) or a text with both marks is ambiguous and not taken for 1.</summary>
    public static bool TryParseTyped(string text, out double value)
    {
        value = 0;
        string t = (text ?? "").Trim().TrimEnd('%').Trim();
        if (t.Contains(",") && t.Contains("."))
            return false;
        int comma = t.LastIndexOf(',');
        if (comma > 0 && t.Length - comma - 1 == 3 && t.Substring(comma + 1).All(char.IsDigit))
        {
            string before = t.Substring(0, comma).TrimStart('-');
            if (before.Length > 0 && before.All(char.IsDigit) && before.TrimStart('0').Length > 0)
                return false;
        }
        return TryParseFinite(t, out value);
    }

    /// <summary>A number with a point or a comma as the decimal mark, whatever the system's language; a trailing %
    /// is ignored. Unlike <see cref="TryParseTyped"/>, "1,000" is 1.</summary>
    public static bool TryParseInvariantDouble(string text, out double value)
    {
        string normalized = (text ?? "").Trim().TrimEnd('%').Trim().Replace(",", ".");
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>As <see cref="TryParseInvariantDouble"/>, but NaN and infinity are no number.</summary>
    public static bool TryParseFinite(string text, out double value) =>
        TryParseInvariantDouble(text, out value) && !double.IsNaN(value) && !double.IsInfinity(value);
}
