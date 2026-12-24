using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace UIFramework;

/// <summary>What the names of a name list or a group list belong to, from its options (<c>"twitch|Twitch"</c>, <c>"kick|Kick"</c>): a
/// dropdown before the box picks one, and a name goes into the list as <c>value:name</c> (<c>kick:alice</c>).</summary>
public sealed class NamePrefixes
{
    private readonly List<(string Value, string Label)> _prefixes;

    private NamePrefixes(List<(string Value, string Label)> prefixes) => _prefixes = prefixes;

    /// <summary>The prefixes <paramref name="options"/> name, or null for a list without them: every option has a
    /// value of more than one character (one of a single character names a symbol, see <see cref="SymbolNames"/>)
    /// that holds no colon, comma or semicolon, which part a prefix from its name and one name from the next.</summary>
    public static NamePrefixes From(IEnumerable<SettingOption> options)
    {
        var prefixes = new List<(string Value, string Label)>();
        foreach (SettingOption option in options ?? [])
        {
            string value = (option?.Value ?? "").Trim(), label = (option?.Label ?? "").Trim();
            if (new StringInfo(value).LengthInTextElements < 2 || value.IndexOfAny([':', ',', ';']) >= 0)
                return null;
            if (!prefixes.Any(p => Same(p.Value, value)))
                prefixes.Add((value, label.Length == 0 ? value : label));
        }
        return prefixes.Count == 0 ? null : new NamePrefixes(prefixes);
    }

    /// <summary>The labels in the order declared, for the dropdown.</summary>
    public string[] Labels => _prefixes.Select(p => p.Label).ToArray();

    /// <summary>A typed name as the list stores it, with the prefix picked in the dropdown (its place among
    /// <see cref="Labels"/>). A name typed with one of the prefixes keeps that one. Null when no name is left.</summary>
    public string Stored(string typed, int picked)
    {
        (string Value, string Label)? own = Split(typed, out string name);
        name = name.TrimStart('@').Trim();
        return name.Length == 0 ? null : (own ?? _prefixes[Math.Max(0, Math.Min(picked, _prefixes.Count - 1))]).Value + ":" + name;
    }

    /// <summary>The names <paramref name="stored"/> has under the picked prefix, comma-separated without it: a group
    /// taken for one platform is still offered for the others.</summary>
    public string Chosen(string stored, int picked)
    {
        string value = _prefixes[Math.Max(0, Math.Min(picked, _prefixes.Count - 1))].Value;
        var names = new List<string>();
        foreach (string entry in Fields.SplitNames(stored))
            if (Split(entry, out string name) is { } own && own.Value == value)
                names.Add(name);
        return string.Join(",", names);
    }

    /// <summary>A stored entry as its chip shows it: "Kick: alice". One without a prefix, or with one the options do
    /// not have, reads as it is stored.</summary>
    public string Shown(string entry) => Split(entry, out string name) is { } own ? own.Label + ": " + name : entry;

    private (string Value, string Label)? Split(string entry, out string name)
    {
        name = (entry ?? "").Trim();
        int colon = name.IndexOf(':');
        if (colon < 0)
            return null;
        string before = name.Substring(0, colon).Trim();
        foreach ((string Value, string Label) p in _prefixes)
            if (Same(p.Value, before))
            {
                name = name.Substring(colon + 1).Trim();
                return p;
            }
        return null;
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
