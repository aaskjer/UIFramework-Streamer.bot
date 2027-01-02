using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>A page as the spec names it, before the schema fills it. See docs/Schema.md, "The window".</summary>
public sealed class SpecPage
{
    /// <summary>The page's id: a standard page's (messages, log, sblog, help, about) or the project's own.</summary>
    public string Id;
    /// <summary>The title as declared; null: the conventions' title for the id, else the id made readable.</summary>
    public string Title;
    /// <summary>An emoji or a conventions icon name (gear, dice, coins …); null: the conventions' icon for the id,
    /// else a dot.</summary>
    public string Icon;
    /// <summary>Keys or wildcard patterns ("overlay*") this page claims, in order.</summary>
    public readonly List<string> Fields = [];
    /// <summary>Built by the host (IHostHooks.BuildPage), not from the schema.</summary>
    public bool Custom;
    /// <summary>At the foot of the rail, above Help, Log and About (<c>bottom</c>).</summary>
    public bool Bottom;
    /// <summary>The page's tabs as declared, in order (UiPage.Tabs); empty for a page without.</summary>
    public readonly List<SpecTab> Tabs = [];
    /// <summary>The page's own preview button (UiPage.Preview), or null.</summary>
    public SpecPreview Preview;
}

/// <summary>A tab of a page as the spec names it (UiSchema.T): its id, its title, the keys or patterns it claims and
/// its preview button.</summary>
public sealed class SpecTab
{
    /// <summary>The tab's id and its title, as declared.</summary>
    public string Id, Title;
    /// <summary>Keys or wildcard patterns this tab claims, in order.</summary>
    public readonly List<string> Fields = [];
    /// <summary>The tab's own preview button, or null.</summary>
    public SpecPreview Preview;
}

/// <summary>A preview button (UiPage.Preview, UiTab.Preview): the name the project is asked with, the button's text
/// and its tooltip.</summary>
public sealed class SpecPreview
{
    /// <summary>The name the project is asked with, the button's text and its tooltip.</summary>
    public string Name, Title, Help;

    /// <summary>A preview as the schema writes it, <c>{ "name", "title", "help" }</c>; null for anything that is none.
    /// One without a name or a title is named among <paramref name="problems"/> and left out.</summary>
    public static SpecPreview Parse(JToken token, string where, List<string> problems)
    {
        if (!(token is JObject o))
            return null;
        string name = o["name"]?.Type == JTokenType.String ? ((string)o["name"]).Trim() : null;
        string title = o["title"]?.Type == JTokenType.String ? ((string)o["title"]).Trim() : null;
        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(title))
        {
            problems?.Add($"The preview of {where} has no {(string.IsNullOrEmpty(name) ? "name" : "title")}; it is left out. Write Preview(\"name\", \"Title\").");
            return null;
        }
        return new SpecPreview { Name = name, Title = title, Help = o["help"]?.Type == JTokenType.String ? (string)o["help"] : null };
    }
}

/// <summary>A group of pages in the rail, under a heading the user can fold (UiWindow.Group): its id, its title
/// and the ids of its pages in the order the rail shows them.</summary>
public sealed class PageGroup
{
    /// <summary>The group's id and its heading.</summary>
    public string Id, Title;
    /// <summary>The ids of its pages, in order.</summary>
    public readonly List<string> Pages = [];
}

/// <summary>
/// Reads the window a schema declares into a <see cref="WindowSpec"/>. The pages it names are kept as <see cref="WindowSpec.SpecPages"/> for
/// <see cref="Resolve"/> to fill from the schema.
/// </summary>
public static class SpecJson
{
    /// <summary>Reads a window declaration from its JSON text; empty text gives a window of defaults.</summary>
    public static WindowSpec Parse(string json, string settingsPath = null) => Parse(Root(json), settingsPath);

    /// <summary>The spec JSON as an object; empty text is an empty object.</summary>
    public static JObject Root(string json)
    {
        return string.IsNullOrWhiteSpace(json) ? [] : JsonText.Object(json);
    }

    /// <summary>Reads a window declaration (docs/Schema.md, "The window"); <paramref name="settingsPath"/>, where
    /// given, wins over its <c>settingsFile</c>. What cannot be read is named in
    /// <see cref="WindowSpec.ReadProblems"/>.</summary>
    public static WindowSpec Parse(JObject root, string settingsPath = null)
    {
        var spec = new WindowSpec
        {
            Title = (string)root["title"] ?? "Settings",
            Version = (string)root["version"],
            GitHubRepo = (string)root["releases"] ?? (string)root["gitHubRepo"],
            LogoUrl = (string)root["logo"],
            SettingsPath = settingsPath ?? (string)root["settingsFile"],
            LogPrefix = (string)root["logPrefix"] ?? $"[{(string)root["title"] ?? "UIFramework"}/Settings]"
        };
        if (root["width"] != null)
            spec.Width = (double)root["width"];
        if (root["height"] != null)
            spec.Height = (double)root["height"];
        ReadWidths(spec, root);
        if (root["language"] != null)
            spec.Language = (string)root["language"];
        spec.Locked = root["locked"]?.Type == JTokenType.Boolean && (bool)root["locked"];
        if (root["placeholderStyle"]?.Type == JTokenType.String)
            spec.PlaceholderStyle = (string)root["placeholderStyle"];
        if (root["requires"]?.Type == JTokenType.String)
            spec.Requires = (string)root["requires"];
        else if (root["requires"] != null && root["requires"].Type != JTokenType.Null)
            spec.ReadProblems.Add($"The window's requires is {root["requires"].ToString(Formatting.None)}, which is no version in quotes like \"2.1.0\"; it is not checked.");
        if (root["groups"] is JArray groups)
            foreach (JObject item in groups.OfType<JObject>())
            {
                var group = new PageGroup { Id = (string)item["id"], Title = (string)item["title"] };
                if (item["pages"] is JArray groupPages)
                    group.Pages.AddRange(groupPages.Where(p => p.Type == JTokenType.String).Select(p => (string)p));
                // One without an id is kept too: Resolve names it among the problems and leaves it out.
                spec.Groups.Add(group);
            }

        if (root["pages"] is JArray pages)
        {
            foreach (JToken item in pages)
            {
                var page = new SpecPage();
                if (item.Type == JTokenType.String)
                    page.Id = item.ToString();
                else if (item is JObject o)
                {
                    page.Id = (string)o["id"];
                    page.Title = (string)o["title"];
                    page.Icon = (string)o["icon"];
                    page.Custom = o["custom"]?.Type == JTokenType.Boolean && (bool)o["custom"] || o["custom"]?.Type == JTokenType.String;
                    page.Bottom = o["bottom"]?.Type == JTokenType.Boolean && (bool)o["bottom"];
                    if (o["fields"] is JArray fields)
                        page.Fields.AddRange(fields.Select(f => f.ToString()));
                    // Tabs: what Resolve does with them (and what it names when one is wrong) is its business.
                    if (o["tabs"] is JArray tabs)
                        foreach (JObject t in tabs.OfType<JObject>())
                        {
                            var tab = new SpecTab
                            {
                                Id = t["id"]?.Type == JTokenType.String ? ((string)t["id"]).Trim() : null,
                                Title = t["title"]?.Type == JTokenType.String ? (string)t["title"] : null
                            };
                            if (t["fields"] is JArray tabFields)
                                tab.Fields.AddRange(tabFields.Where(f => f.Type == JTokenType.String).Select(f => (string)f));
                            tab.Preview = SpecPreview.Parse(t["preview"], $"the tab '{tab.Id}' of the page '{page.Id}'", spec.ReadProblems);
                            page.Tabs.Add(tab);
                        }
                    page.Preview = SpecPreview.Parse(o["preview"], $"the page '{page.Id}'", spec.ReadProblems);
                }
                if (!string.IsNullOrWhiteSpace(page.Id))
                    spec.SpecPages.Add(page);
            }
        }

        // UiWindow.Override of an older host block: what it said about a setting belongs in the table.
        if (root["overrides"] is JObject overrides && overrides.Count > 0)
        {
            string changed = string.Join(", ", overrides.Properties().Select(p => $"'{p.Name}'"));
            spec.ReadProblems.Add($"The window changes {changed} (UiWindow.Override, or \"overrides\" in the schema). That is no longer read: "
                + "say page, label, help, section and hidden where the setting is declared, S(…).");
        }

        if (root["samples"] is JObject samples)
            foreach (JProperty property in samples.Properties())
                spec.Samples[property.Name] = property.Value.ToString();

        // What an action would answer, for the preview and the screenshots: text, or a JSON object as the host would send it.
        if (root["answers"] is JObject answers)
            foreach (JProperty property in answers.Properties())
                spec.Answers[property.Name] = property.Value.Type == JTokenType.String ? (string)property.Value : property.Value.ToString(Newtonsoft.Json.Formatting.None);

        if (root["senders"] is JObject senders)
        {
            // A key that is there with null hides that switch (docs/Schema.md); a key left out keeps the default.
            string Sender(string name, string fallback) =>
                senders[name] == null ? fallback : senders[name].Type == JTokenType.Null ? null : (string)senders[name];
            spec.Senders.UseBot = Sender("useBot", spec.Senders.UseBot);
            spec.Senders.SendAction = Sender("sendAction", spec.Senders.SendAction);
            spec.Senders.CooldownUseBot = Sender("cooldownUseBot", spec.Senders.CooldownUseBot);
            spec.Senders.CooldownSendAction = Sender("cooldownSendAction", spec.Senders.CooldownSendAction);
            spec.Senders.CooldownGroup = Sender("cooldownGroup", spec.Senders.CooldownGroup);
            if (senders["numberSeparator"] != null)
                spec.Senders.NumberSeparator = senders["numberSeparator"].Type == JTokenType.Null ? null : (string)senders["numberSeparator"];
        }

        if (root["help"] is JArray help)
            foreach (JObject section in help.OfType<JObject>())
                spec.Help.Add(ParseSection(section, spec, "help"));

        ParseDeclared(root["triggers"] as JArray, spec.Triggers, needsCode: true);
        ParseDeclared(root["methods"] as JArray, spec.Methods, needsCode: false);

        if (root["about"] is JObject about)
        {
            if (about["description"]?.Type == JTokenType.String)
                spec.About.Description = (string)about["description"];
            if (about["credits"] is JValue credits)
                spec.About.Credits = (string)credits;
            foreach (JToken row in about["creditRows"] as JArray ?? [])
            {
                if (row is JObject credit && credit["text"]?.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)credit["text"]))
                    spec.About.CreditRows.Add(new Credit(credit["label"]?.Type == JTokenType.String ? (string)credit["label"] : "", (string)credit["text"]));
                else
                    spec.ReadProblems.Add("A credit of the About page has no text (a Link or a Note where a Credit belongs?); it is left out.");
            }
            if (about["sections"] is JArray sections)
                foreach (JObject section in sections.OfType<JObject>())
                    spec.About.Sections.Add(ParseSection(section, spec, "About"));
            if (about["links"] is JArray links)
                foreach (JObject link in links.OfType<JObject>())
                {
                    // The builder hands every line as one type, so a Cmd, a Note or a Tip compiles here too.
                    if (string.IsNullOrWhiteSpace((string)link["text"]) || string.IsNullOrWhiteSpace((string)link["url"]))
                        spec.ReadProblems.Add("A link of the About page has no text or no url (a Cmd, a Note or a Tip where a Link belongs?); it is left out.");
                    else
                        spec.About.Links.Add(new Link((string)link["text"], (string)link["url"]));
                }
            if (about["streamerBotLink"]?.Type == JTokenType.Boolean)
                spec.About.ShowStreamerBotLink = (bool)about["streamerBotLink"];
            if (about["defaultLinks"]?.Type == JTokenType.Boolean)
                spec.About.ShowDefaultLinks = (bool)about["defaultLinks"];
        }

        // Streamer.bot's log as a page: { "match": [ "[My Project" ] }, the texts alone as a list, or true for every line.
        JToken sbLog = root["streamerBotLog"];
        if (sbLog != null && sbLog.Type != JTokenType.Null && !(sbLog.Type == JTokenType.Boolean && !(bool)sbLog))
        {
            spec.SbLog.Declared = true;
            JToken match = sbLog is JObject declaredLog ? declaredLog["match"] : sbLog;
            if (match is JArray texts)
                spec.SbLog.Match.AddRange(texts.Where(t => t.Type == JTokenType.String).Select(t => (string)t).Where(t => !string.IsNullOrEmpty(t)));
            else if (match != null && match.Type == JTokenType.String && ((string)match).Length > 0)
                spec.SbLog.Match.Add((string)match);
            if (sbLog is JObject withWidth && withWidth["fitWidth"]?.Type == JTokenType.Boolean)
                spec.SbLog.FitWidth = (bool)withWidth["fitWidth"];
        }

        if (root["log"] is JObject log)
        {
            spec.Log.Folder = (string)log["folder"];
            spec.Log.Files = (string)log["files"];
            spec.Log.WriteLogKey = (string)log["writeLogKey"];
            if (log["writeLogLabel"] != null)
                spec.Log.WriteLogLabel = (string)log["writeLogLabel"];
            spec.Log.WriteLogHelp = (string)log["writeLogHelp"];
            if (log["emptyText"] != null)
                spec.Log.EmptyText = (string)log["emptyText"];
            if (log["fitWidth"]?.Type == JTokenType.Boolean)
                spec.Log.FitWidth = (bool)log["fitWidth"];
            if (log["columns"] is JArray columns)
                foreach (JToken column in columns)
                {
                    if (column is JObject c)
                        spec.Log.Columns.Add(new LogColumn((string)c["header"] ?? (string)c["field"], (string)c["field"]));
                    else
                        spec.Log.Columns.Add(new LogColumn(column.ToString(), column.ToString()));
                }
            if (log["results"] is JArray results)
                spec.Log.Results.AddRange(results.Select(r => r.ToString()));
            Pairs(log["styles"], spec.Log.Styles);
            Pairs(log["outcome"], spec.Log.Outcomes);
            if (log["platforms"] is JArray platforms)
            {
                spec.Log.Platforms.Clear();
                spec.Log.Platforms.AddRange(platforms.Select(p => p.ToString()));
            }
        }

        if (root["sections"] is JArray sectionList)
            foreach (JObject section in sectionList.OfType<JObject>())
            {
                string name = Str(section["name"]), page = Str(section["page"]), tab = Str(section["tab"]);
                if (string.IsNullOrWhiteSpace(name))
                    continue;
                page = string.IsNullOrWhiteSpace(page) ? null : page.Trim();
                tab = string.IsNullOrWhiteSpace(tab) ? null : tab.Trim();
                if (!string.IsNullOrWhiteSpace(Str(section["showWhen"])))
                    spec.SectionConditions[name] = Str(section["showWhen"]);
                // Another heading while a condition holds; on one page where the declaration names it.
                if (!string.IsNullOrWhiteSpace(Str(section["title"])) && !string.IsNullOrWhiteSpace(Str(section["titleWhen"])))
                    spec.SectionTitles.Add(new SectionTitle
                    {
                        Name = name,
                        Page = page,
                        Title = Str(section["title"]),
                        When = Str(section["titleWhen"]).Trim()
                    });
                // Its fields stay in it in the customise mode; on one page, and one tab of it, where the declaration
                // names them.
                if (section["keepFields"]?.Type == JTokenType.Boolean && (bool)section["keepFields"])
                    spec.KeptSections.Add(new KeptSection { Name = name, Page = page, Tab = tab });
                // Side by side with the sections that name the same row, one after the other.
                if (!string.IsNullOrWhiteSpace(Str(section["row"])))
                    spec.SectionRows.Add(new DeclaredRow { Name = name, Page = page, Tab = tab, Row = Str(section["row"]).Trim(), Under = section["under"]?.Type == JTokenType.Boolean && (bool)section["under"] });
                // Below the heading of another one, which needs no field of its own.
                if (!string.IsNullOrWhiteSpace(Str(section["inside"])))
                    spec.NestedSections.Add(new NestedSection { Name = name, Page = page, Tab = tab, Inside = Str(section["inside"]).Trim() });
                // Its heading in bold, italic, underlined or struck through.
                if (!string.IsNullOrWhiteSpace(Str(section["style"])))
                    spec.StyledSections.Add(new StyledSection { Name = name, Page = page, Tab = tab, Style = Str(section["style"]).Trim() });
                // Pinned to the top or the bottom of its page, or to the line it is on.
                if (!string.IsNullOrWhiteSpace(Str(section["pin"])))
                    spec.PinnedSections.Add(new PinnedSection { Name = name, Page = page, Tab = tab, Pin = Str(section["pin"]).Trim().ToLowerInvariant() });
            }

        // The old actions whose values the window takes over: an object with the action's id and its mappings, or
        // the id alone. What does not fit is told by the resolve, which knows the settings.
        if (root["adopt"] is JArray adopt)
            foreach (JToken item in adopt)
            {
                var source = new AdoptSource();
                if (item is JObject old)
                {
                    source.ActionId = (old["action"] as JValue)?.Value?.ToString();
                    if (old["map"] is JArray map)
                        source.Map.AddRange(map.OfType<JValue>().Where(m => m.Type != JTokenType.Null).Select(m => m.ToString()));
                }
                else if (item is JValue id)
                    source.ActionId = id.Value?.ToString();
                else
                    continue;
                spec.Adopt.Add(source);
            }
        // The actions of Streamer.bot the window watches: a name to call each by, its id, and a title for the texts.
        if (root["actions"] is JArray actions)
            foreach (JObject item in actions.OfType<JObject>())
                spec.Actions.Add(new WatchedAction { Name = (Str(item["name"]) ?? "").Trim(), Id = (Str(item["id"]) ?? "").Trim(), Title = (Str(item["title"]) ?? "").Trim() });
        // What the old version shipped in place of a value: a list of texts, or one.
        if (root["adoptExcept"] is JArray excepts)
            spec.AdoptExcept.AddRange(excepts.OfType<JValue>().Where(e => e.Type != JTokenType.Null).Select(e => e.ToString()));
        else if (root["adoptExcept"] is JValue except && except.Type != JTokenType.Null)
            spec.AdoptExcept.Add(except.ToString());

        if (root["tour"] is JArray tour)
            foreach (JToken stop in tour)
            {
                // A stop is an object, or just the name of its target ("save"): the framework's own text then.
                if (stop.Type == JTokenType.String)
                    spec.Tour.Add(new TourStop(stop.ToString()));
                else if (stop is JObject t)
                {
                    string target = (string)t["target"], title = (string)t["title"], text = (string)t["text"];
                    if (string.IsNullOrWhiteSpace(target) && string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(text))
                    {
                        // The builder hands every line as one type, so a Cmd, a Link or a Note compiles in a tour.
                        if (t.Count > 0)
                            spec.ReadProblems.Add("A stop of the tour has neither a target nor a title nor a text (a Cmd, a Link or a Note where a Tip belongs?); it is left out.");
                        continue;
                    }
                    spec.Tour.Add(new TourStop(string.IsNullOrWhiteSpace(target) ? null : target.Trim(), title, text)
                    { Act = t["act"]?.Type == JTokenType.Boolean && (bool)t["act"] });
                }
            }

        if (root["headerPills"] is JArray pillList)
            foreach (JObject pill in pillList.OfType<JObject>())
            {
                if (pill["states"] is JArray stateList)
                {
                    // A pill that says one of several things: the first state whose condition holds, none where
                    // none does. A field a Set Argument sets counts as filled in: the action has a value for it,
                    // whatever the window holds.
                    var states = new List<PillState>();
                    foreach (JObject declared in stateList.OfType<JObject>())
                    {
                        string text = Str(declared["text"]);
                        if (string.IsNullOrWhiteSpace(text))
                            continue;
                        var state = new PillState { When = Str(declared["when"]), Text = text, Tone = Str(declared["tone"]), Tooltip = Str(declared["tooltip"]) };
                        state.Parts = Requirement.Parse(state.When);
                        states.Add(state);
                    }
                    if (states.Count == 0)
                        continue;
                    bool Holds(PageContext ctx, Requirement.Part part)
                    {
                        if (part.Op == null && ctx.Spec?.ResolvedSettings?.FirstOrDefault(s => s.Key == part.Key)?.Argument != null)
                            return !part.Not;
                        return ctx.Parts != null && ctx.Fields != null && Requirement.Holds(ctx.Fields, ctx.Parts, part);
                    }
                    PillState Current(PageContext ctx) => states.FirstOrDefault(state => state.Parts.All(part => Holds(ctx, part)));
                    string Worded(PageContext ctx, string text) => text == null ? null : ctx.Spec?.Conventions?.Lang?.Text(text) ?? text;
                    spec.HeaderPills.Add(new HeaderPill(null, ctx => Current(ctx) is PillState now ? (Worded(ctx, now.Text), now.Style) : ((string)null, PillStyle.None))
                    {
                        States = states,
                        ReadTooltip = ctx => Worded(ctx, Current(ctx)?.Tooltip)
                    });
                    continue;
                }
                string key = (string)pill["key"];
                string on = (string)pill["on"], off = (string)pill["off"], tooltip = (string)pill["tooltip"];
                if (string.IsNullOrEmpty(key))
                    continue;
                spec.HeaderPillKeys.Add(key);
                // A switch the window does not show (its page or field hidden in the customise mode) is read from
                // the saved value: the pill said "off" for whatever was not on the window.
                bool On(PageContext ctx) => ctx.Parts != null && ctx.Parts.Switches.ContainsKey(key)
                    ? ctx.Fields.LiveSwitch(key)
                    : ctx.Fields.Token(key) is JToken saved && saved.Type == JTokenType.Boolean && (bool)saved;
                spec.HeaderPills.Add(new HeaderPill(tooltip, ctx => On(ctx)
                    ? (ctx.Spec.Conventions.Lang.Text(on), PillStyle.Success)
                    : (ctx.Spec.Conventions.Lang.Text(off), off == null ? PillStyle.None : PillStyle.Muted)));
            }

        return spec;
    }

    // A text of the declaration; null for anything else (a number, a list, nothing).
    private static string Str(JToken token) => token != null && token.Type == JTokenType.String ? (string)token : null;

    // Pairs in order: an object ({ "WIN-*": "success" }), or a list of "WIN-*|success" as the builder takes them.
    private static void Pairs(JToken declared, List<KeyValuePair<string, string>> into)
    {
        if (declared is JObject map)
            foreach (JProperty property in map.Properties())
                into.Add(new KeyValuePair<string, string>(property.Name, property.Value?.ToString()));
        else if (declared is JArray list)
            foreach (JToken item in list)
            {
                string text = item.ToString();
                int bar = text.LastIndexOf('|');
                if (bar > 0)
                    into.Add(new KeyValuePair<string, string>(text.Substring(0, bar).Trim(), text.Substring(bar + 1).Trim()));
            }
    }

    // A trigger without a code cannot be fired and one without a name cannot be shown: both are left out.
    private static void ParseDeclared(JArray list, List<Declared> into, bool needsCode)
    {
        if (list == null)
            return;
        foreach (JObject o in list.OfType<JObject>())
        {
            string name = (string)o["name"], code = (string)o["code"];
            if (string.IsNullOrWhiteSpace(name) || (needsCode && string.IsNullOrWhiteSpace(code)))
                continue;
            var declared = new Declared { Name = name.Trim(), Code = code?.Trim(), What = (string)o["what"] };
            if (o["args"] is JArray args)
                foreach (JToken arg in args)
                {
                    string argName = arg is JObject a ? (string)a["name"] : arg.ToString();
                    if (!string.IsNullOrWhiteSpace(argName))
                        declared.Args.Add((argName.Trim(), arg is JObject t ? (string)t["text"] : null));
                }
            into.Add(declared);
        }
    }

    private static HelpSection ParseSection(JObject o, WindowSpec spec = null, string where = null)
    {
        var section = new HelpSection((string)o["heading"]);
        if (o["wide"]?.Type == JTokenType.Boolean)
            section.Wide = (bool)o["wide"];
        if (o["lines"] is JArray lines)
            foreach (JToken line in lines)
            {
                if (line.Type == JTokenType.String)
                {
                    section.Note(line.ToString());
                    continue;
                }
                if (!(line is JObject l))
                    continue;
                if (l["note"] != null)
                    section.Note((string)l["note"]);
                else if (l["command"] != null)
                    section.Command((string)l["command"], (string)l["what"] ?? "");
                else if (l["link"] != null)
                    section.Link((string)l["link"], (string)l["url"]);
                // The builder hands every line as one type, so a Tip compiles in a help section.
                else
                    spec?.ReadProblems.Add($"A line of the {where} section '{(string)o["heading"]}' is neither a note, a command nor a link (a Tip?); it is left out.");
            }
        return section;
    }

    /// <summary>The window's least, largest and fixed width (<c>minWidth</c>, <c>maxWidth</c>, <c>fixedWidth</c>), and
    /// the width it opens with brought within them. What makes no sense is named among the problems.</summary>
    private static void ReadWidths(WindowSpec spec, JObject root)
    {
        double? Read(string name)
        {
            JToken value = root[name];
            if (value == null || value.Type == JTokenType.Null)
                return null;
            if (value.Type is JTokenType.Integer or JTokenType.Float && (double)value > 0 && !double.IsInfinity((double)value))
                return (double)value;
            spec.ReadProblems.Add($"The window's {name} is {value.ToString(Formatting.None)}, which is no width in pixels; it is not read.");
            return null;
        }
        double? least = Read("minWidth"), most = Read("maxWidth"), one = Read("fixedWidth");
        if (one != null)
        {
            if (least != null || most != null)
                spec.ReadProblems.Add("The window has a fixedWidth and a minWidth or maxWidth; only the fixedWidth is read.");
            least = most = one;
        }
        else if (most < least)
        {
            spec.ReadProblems.Add($"The window's maxWidth ({most}) is less than its minWidth ({least}); the maxWidth is not read.");
            most = null;
        }
        if (most != null)
            spec.MaxWidth = most.Value;
        spec.MinWidth = least ?? Math.Min(spec.MinWidth, spec.MaxWidth);
        spec.Width = Math.Max(spec.MinWidth, Math.Min(spec.Width, spec.MaxWidth));
    }
}
