using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UIFramework;

/// <summary>The symbols a name list's options name: an option of one character with a label (<c>",|Comma"</c>). A
/// symbol typed on its own goes into the list as its name, in the window's language; several characters may share
/// a name (<c>'</c> and <c>’</c> both Apostrophe).</summary>
public sealed class SymbolNames
{
    private readonly List<(string Symbol, string Name, string Declared)> _symbols;

    private SymbolNames(List<(string Symbol, string Name, string Declared)> symbols) => _symbols = symbols;

    /// <summary>The symbols among <paramref name="options"/>, or null where none names one: an option whose value is
    /// one character that is no space and whose label is a name of its own without a comma, which would split it
    /// in the stored list. The first option of a character counts.</summary>
    public static SymbolNames From(IEnumerable<SettingOption> options)
    {
        var symbols = new List<(string Symbol, string Name, string Declared)>();
        foreach (SettingOption option in options ?? [])
        {
            string value = option?.Value ?? "", name = (option?.Label ?? "").Trim();
            if (string.IsNullOrWhiteSpace(value) || new StringInfo(value).LengthInTextElements != 1)
                continue;
            if (name.Length == 0 || name == value || name.Contains(",") || symbols.Any(s => s.Symbol == value))
                continue;
            symbols.Add((value, name, (option.Declared ?? name).Trim()));
        }
        return symbols.Count == 0 ? null : new SymbolNames(symbols);
    }

    /// <summary>True when <paramref name="text"/> is one of the symbols, exactly.</summary>
    public bool Has(string text) => _symbols.Any(s => s.Symbol == text);

    /// <summary>The name of the symbol <paramref name="typed"/> is, spaces around it aside; null for anything else.</summary>
    public string Named(string typed)
    {
        string text = (typed ?? "").Trim();
        foreach ((string Symbol, string Name, string Declared) s in _symbols)
            if (s.Symbol == text)
                return s.Name;
        return null;
    }

    /// <summary>True when two entries of the list mean the same: the same name, case ignored, or a symbol, its name
    /// and the name the project declared for it, of any character that shares the name.</summary>
    public bool Same(string a, string b)
    {
        if (string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
            return true;
        HashSet<string> meant = Meant(a);
        return meant.Count > 0 && Meant(b).Overlaps(meant);
    }

    private HashSet<string> Meant(string entry)
    {
        string text = (entry ?? "").Trim();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { text };
        foreach ((string Symbol, string Name, string Declared) s in _symbols)
            if (s.Symbol == text)
            {
                names.Add(s.Name);
                names.Add(s.Declared);
            }
        var meant = new HashSet<string>(StringComparer.Ordinal);
        foreach ((string Symbol, string Name, string Declared) s in _symbols)
            if (s.Symbol == text || names.Contains(s.Name) || names.Contains(s.Declared))
                meant.Add(s.Symbol);
        return meant;
    }
}
