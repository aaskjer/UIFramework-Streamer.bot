using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UIFramework;

/// <summary>
/// The order a click on a column header of a read-only table gives its rows. The cells are text, and a column of
/// numbers is sorted by their value, however the project writes them ("9" before "10", "52.468" before
/// "45.494.356"). Rows that are equal in the column keep the order the project sent them in, and cells without a
/// value come last in both directions.
/// </summary>
public static class TableSort
{
    private static readonly Regex s_grouped = new(@"^-?[1-9]\d{0,2}([.,])\d{3}(\1\d{3})*$", RegexOptions.CultureInvariant);

    /// <summary>The rows in the order of one column.</summary>
    /// <param name="rows">The rows in the order the project sent them.</param>
    /// <param name="key">The column's key.</param>
    /// <param name="direction">Which way.</param>
    /// <param name="decimals">The column is declared as <c>double</c>: a lone point is a decimal point.</param>
    public static List<Dictionary<string, string>> Sorted(IReadOnlyCollection<Dictionary<string, string>> rows, string key,
        ListSortDirection direction, bool decimals = false)
    {
        string Cell(Dictionary<string, string> row) => row.TryGetValue(key, out string text) ? (text ?? "").Trim() : "";
        bool down = direction == ListSortDirection.Descending;
        // OrderBy keeps equal rows as they were, in both directions.
        IOrderedEnumerable<Dictionary<string, string>> filled = rows.OrderBy(r => IsEmpty(Cell(r)));
        Dictionary<string, decimal> numbers = Numbers(rows.Select(Cell), decimals);
        if (numbers != null)
        {
            decimal Value(Dictionary<string, string> row) => numbers.TryGetValue(Cell(row), out decimal value) ? value : 0;
            return (down ? filled.ThenByDescending(Value) : filled.ThenBy(Value)).ToList();
        }
        StringComparer byText = StringComparer.CurrentCultureIgnoreCase;
        return (down ? filled.ThenByDescending(Cell, byText) : filled.ThenBy(Cell, byText)).ToList();
    }

    // What each cell is worth, or null when one of them is no number: the column is text then.
    private static Dictionary<string, decimal> Numbers(IEnumerable<string> cells, bool decimals)
    {
        var texts = cells.Where(c => !IsEmpty(c)).Distinct().ToList();
        // "1.500" alone is ambiguous. It is grouped when every number of the column with a separator can be.
        bool grouped = !decimals && texts.Select(Plain).Where(t => t.IndexOfAny(['.', ',']) >= 0).All(s_grouped.IsMatch);
        var numbers = new Dictionary<string, decimal>();
        foreach (string text in texts)
        {
            string plain = Plain(text);
            int point = plain.LastIndexOf('.'), comma = plain.LastIndexOf(',');
            if (grouped)
                plain = plain.Replace(".", "").Replace(",", "");
            else if (point >= 0 && comma >= 0)
                // Both: the last one is the decimal point, the other one groups.
                plain = point > comma ? plain.Replace(",", "") : plain.Replace(".", "").Replace(',', '.');
            else if (s_grouped.IsMatch(plain) && plain.Count(c => c is '.' or ',') > 1)
                plain = plain.Replace(".", "").Replace(",", "");
            else
                plain = plain.Replace(',', '.');
            if (!decimal.TryParse(plain, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                    CultureInfo.InvariantCulture, out decimal value))
                return null;
            numbers[text] = value;
        }
        return numbers.Count == 0 ? null : numbers;
    }

    private static bool IsEmpty(string cell) => cell is "" or "-" or "–" or "—";

    // Without the spaces and apostrophes that group digits ("1 234", "1'234"); between anything else they stay.
    private static string Plain(string text)
    {
        var plain = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            bool groups = (char.IsWhiteSpace(text[i]) || text[i] is '\'' or '’') && i > 0 && char.IsDigit(text[i - 1])
                && i + 3 < text.Length && char.IsDigit(text[i + 1]) && char.IsDigit(text[i + 2]) && char.IsDigit(text[i + 3]);
            if (!groups)
                plain.Append(text[i]);
        }
        return plain.ToString();
    }
}
