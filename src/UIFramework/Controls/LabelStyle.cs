using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace UIFramework;

/// <summary>How the label of a field, a switch or a button and the heading of a section are written: bold, italic,
/// underlined, struck through, or several of them (<c>style</c> in the schema and the layout file, the words in one text:
/// "bold underline").</summary>
public static class LabelStyle
{
    /// <summary>The words a style is made of.</summary>
    public static readonly string[] Names = ["bold", "italic", "underline", "strikethrough"];

    /// <summary>The words of a style that <see cref="Names"/> has, each once and in its order.</summary>
    public static List<string> Parse(string style)
    {
        var words = Words(style).ToList();
        return Names.Where(words.Contains).ToList();
    }

    /// <summary>The words of a style that mean nothing.</summary>
    internal static IEnumerable<string> Unknown(string style) => Words(style).Where(w => Array.IndexOf(Names, w) < 0);

    private static IEnumerable<string> Words(string style) =>
        (style ?? "").Split([' ', ',', ';', '|'], StringSplitOptions.RemoveEmptyEntries).Select(w => w.ToLowerInvariant());

    /// <summary>The style with one of its words added, or taken out where it has it; "" when none is left.</summary>
    public static string Toggled(string style, string word)
    {
        List<string> words = Parse(style);
        if (!words.Remove(word))
            words.Add(word);
        return string.Join(" ", Names.Where(words.Contains));
    }

    /// <summary>Writes a text in a style. What the style does not name stays as it is.</summary>
    public static void Apply(TextBlock text, string style)
    {
        List<string> words = Parse(style);
        if (words.Contains("bold"))
            text.FontWeight = FontWeights.Bold;
        if (words.Contains("italic"))
            text.FontStyle = FontStyles.Italic;
        if (Lines(words) is TextDecorationCollection lines)
            text.TextDecorations = lines;
    }

    /// <summary>Writes the label of a field in a style: the first text in it that begins with the label, a unit or a
    /// slider's value behind it included, or a button's caption. False where the field shows no label.</summary>
    internal static bool Apply(DependencyObject field, string label, string style)
    {
        if (string.IsNullOrWhiteSpace(label))
            return false;
        if (field is TextBlock text && text.Text.StartsWith(label, StringComparison.Ordinal))
        {
            Apply(text, style);
            return true;
        }
        if (field is Button button && button.Content is string caption && caption.StartsWith(label, StringComparison.Ordinal))
        {
            List<string> words = Parse(style);
            if (words.Contains("bold"))
                button.FontWeight = FontWeights.Bold;
            if (words.Contains("italic"))
                button.FontStyle = FontStyles.Italic;
            // The caption stays a plain text, which the button changes while it asks or waits.
            if (Lines(words) is TextDecorationCollection lines)
            {
                var written = new FrameworkElementFactory(typeof(TextBlock));
                written.SetBinding(TextBlock.TextProperty, new Binding());
                written.SetValue(TextBlock.TextDecorationsProperty, lines);
                button.ContentTemplate = new DataTemplate { VisualTree = written };
            }
            return true;
        }
        foreach (DependencyObject child in LogicalTreeHelper.GetChildren(field).OfType<DependencyObject>())
            if (Apply(child, label, style))
                return true;
        return false;
    }

    private static TextDecorationCollection Lines(List<string> words)
    {
        var lines = new TextDecorationCollection();
        if (words.Contains("underline"))
            lines.Add(TextDecorations.Underline);
        if (words.Contains("strikethrough"))
            lines.Add(TextDecorations.Strikethrough);
        if (lines.Count == 0)
            return null;
        lines.Freeze();
        return lines;
    }
}
