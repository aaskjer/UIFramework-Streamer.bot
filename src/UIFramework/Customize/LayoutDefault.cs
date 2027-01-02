using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// uiframework.layout.default.json beside the layout file: the window as the project declares it, in the layout
/// file's shape, for whoever writes the layout file by hand. It is written anew when the window opens and never
/// read. Every entry carries a <c>name</c>, what the window calls the thing; the layout file does not read it,
/// so an entry copied over as it is changes nothing and pins no name.
/// </summary>
public static class LayoutDefault
{
    /// <summary>The file's name, beside the layout file.</summary>
    public const string FileName = "uiframework.layout.default.json";

    /// <summary>The window as the spec has it after a resolve without the user's layout. <paramref name="language"/>:
    /// the language a window without a layout file is in, null where the project names its own.</summary>
    public static JObject Of(WindowSpec spec, string language)
    {
        string title = string.IsNullOrWhiteSpace(spec.Title) ? "the project" : spec.Title.Trim();
        var root = new JObject
        {
            ["$comment"] = $"How {title} lays out its window, in the shape of {LayoutFile.FileName}. Written anew whenever the window opens and never read: copy what you want to change into "
                + $"{LayoutFile.FileName}. A \"name\" only says what the window calls a page, a group, a field or a section."
                + (spec.Locked ? " This window's layout is locked: it reads the theme, the language, helpLines, updateNotices the window's size and its place, and nothing else." : "")
        };
        var theme = new JObject { ["dark"] = true };
        if (!spec.Locked)
            theme["accent"] = "";
        root["theme"] = theme;
        if (language != null)
            root["language"] = language;
        root["helpLines"] = false;
        root["updateNotices"] = true;
        // The size the window opens with until it is closed at another one, which it keeps.
        root["window"] = new JObject { ["width"] = (int)Math.Round(spec.Width), ["height"] = (int)Math.Round(spec.Height) };
        if (spec.Locked)
            return root;

        var pages = new JObject();
        var fields = new JObject();
        var sections = new JObject();
        bool grouped = spec.RailGroups.Count > 0;
        int top = 0;
        // About stays as declared, whatever the layout file says.
        foreach (PageSpec page in spec.Pages.Where(p => p.Id != Resolve.AboutId))
        {
            var entry = new JObject { ["name"] = page.Title, ["icon"] = page.Glyph };
            // The pages at the foot of the rail keep their place: only the top group is sorted.
            if (!page.Bottom)
            {
                entry["order"] = top++ * 10;
                if (grouped)
                    entry["group"] = page.Group ?? "";
            }
            entry["hidden"] = false;
            pages[page.Id] = entry;

            List<Setting> onPage = Customize.OnPage(spec, page.Id);
            for (int i = 0; i < onPage.Count; i++)
            {
                Setting setting = onPage[i];
                // The place of a pinned section without fields is no field.
                if (setting.Stub)
                    continue;
                var field = new JObject { ["name"] = setting.Label, ["page"] = page.Id };
                if (setting.TabId != null)
                    field["tab"] = setting.TabId;
                if (setting.SectionId != null)
                    field["section"] = setting.SectionId;
                field["order"] = i * 10;
                if (!string.IsNullOrEmpty(setting.Row))
                    field["row"] = setting.Row;
                field["hidden"] = setting.Hidden;
                if (!string.IsNullOrEmpty(setting.Style))
                    field["style"] = setting.Style;
                fields[setting.Key] = field;
            }
            // A page with tabs has the sections of each tab under "<page>/<tab>".
            foreach (SectionRun run in SchemaPage.Runs(onPage).Where(run => run.Id != null))
            {
                string key = LayoutFile.SectionsOf(page.Id, run.Tab);
                var here = sections[key] as JObject;
                if (here == null)
                    sections[key] = here = [];
                var section = new JObject { ["name"] = run.Title, ["row"] = run.Row ?? "" };
                if (run.Under)
                    section["under"] = true;
                if (run.In != null)
                    section["in"] = run.In;
                section["keepFields"] = run.KeepsFields;
                if (run.Pin != null)
                    section["pin"] = run.Pin;
                if (!string.IsNullOrEmpty(run.Style))
                    section["style"] = run.Style;
                here[run.Id] = section;
            }
        }
        root["pages"] = pages;
        if (grouped)
        {
            var groups = new JObject();
            foreach (PageGroup group in spec.RailGroups)
                groups[group.Id] = new JObject { ["name"] = group.Title, ["folded"] = false };
            root["groups"] = groups;
        }
        root["fields"] = fields;
        root["sections"] = sections;
        return root;
    }

    /// <summary>Writes the file into <paramref name="folder"/> where its text changed. Returns why it could not be
    /// written, or null.</summary>
    public static string Write(string folder, JObject root)
    {
        try
        {
            string path = Path.Combine(folder, FileName), text = Text(root);
            if (File.Exists(path) && File.ReadAllText(path) == text)
                return null;
            Directory.CreateDirectory(folder);
            SettingsStore.WriteAllTextAtomic(path, text);
            return null;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
        {
            return ex.Message;
        }
    }

    /// <summary>The file's text: an entry (a page, a field, a section) on a line of its own, the entries of a
    /// list under each other with their braces in one column.</summary>
    public static string Text(JObject root)
    {
        var text = new StringBuilder();
        Write(text, root, 0);
        return text.Append(Environment.NewLine).ToString();
    }

    private static bool Flat(JToken token) => !(token is JObject o) || o.Properties().All(p => !(p.Value is JContainer));

    private static void Write(StringBuilder text, JToken token, int depth)
    {
        var entries = token as JObject;
        if (entries == null)
        {
            text.Append(token.ToString(Formatting.None));
            return;
        }
        if (Flat(entries))
        {
            text.Append(entries.Count == 0 ? "{}" : "{ " + string.Join(", ", entries.Properties().Select(p => $"{JsonConvert.ToString(p.Name)}: {p.Value.ToString(Formatting.None)}")) + " }");
            return;
        }
        // A list of entries: their braces line up, unless one name is far longer than the rest.
        bool list = entries.Properties().All(p => p.Value is JObject && Flat(p.Value));
        int width = list ? Math.Min(40, entries.Properties().Max(p => JsonConvert.ToString(p.Name).Length)) : 0;
        text.Append('{');
        bool first = true;
        foreach (JProperty property in entries.Properties())
        {
            string name = JsonConvert.ToString(property.Name);
            text.Append(first ? "" : ",").Append(Environment.NewLine).Append(' ', (depth + 1) * 2).Append(name).Append(": ");
            if (name.Length < width)
                text.Append(' ', width - name.Length);
            Write(text, property.Value, depth + 1);
            first = false;
        }
        text.Append(Environment.NewLine).Append(' ', depth * 2).Append('}');
    }
}
