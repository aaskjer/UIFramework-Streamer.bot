using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// What a host knows: its settings with defaults and hints. Read from the JSON the host answers
/// <c>uiframework.describe</c> with (see docs/Schema.md); never holds values.
/// </summary>
public sealed class Schema
{
    /// <summary>The project's id (<c>host</c>, "blackjack"); a window that declares no title is called after it.</summary>
    public string Host = "";
    /// <summary>The project's version (<c>version</c>); the window's, where the window names none.</summary>
    public string Version = "";
    /// <summary>The settings file (<c>settingsFile</c>), relative to the Streamer.bot folder or rooted: the settings
    /// action opens the window on it.</summary>
    public string SettingsFile = "";
    /// <summary>The window as the host declares it beside its settings (title, pages, help, about, log). Null
    /// when it declares none: the window is then named after the host, its pages the ones the settings name.</summary>
    public JObject Window;

    /// <summary>The points system the game found installed (<c>currency</c>: source, variable, name), or null:
    /// the window shows it as a pill and marks the two points settings as the fallback they are.</summary>
    public JObject Currency;
    /// <summary>The game's own translations by language code, in the shape of a conventions language file
    /// (<c>keys</c>, <c>pages</c>, <c>texts</c>), laid over the conventions' when the window is in that language.</summary>
    public JObject Lang;
    /// <summary>The settings in the order the host declares them.</summary>
    public readonly List<Setting> Settings = [];

    /// <summary>The settings a Set Argument sub-action of the project's own action sets (<c>arguments</c>: the
    /// setting's key and the argument's name, which may be an old key). Such an argument wins over the file
    /// while it is there, so the window shows the field locked and says where the value comes from.</summary>
    public readonly Dictionary<string, string> Arguments = new(StringComparer.Ordinal);
    /// <summary>The fields the project locks itself (<c>lockedFields</c>: key and why): shown, not edited.</summary>
    public readonly Dictionary<string, string> LockedFields = new(StringComparer.Ordinal);

    /// <summary>The setting of this key, or null.</summary>
    public Setting Find(string key) => Settings.FirstOrDefault(s => string.Equals(s.Key, key, StringComparison.Ordinal));

    /// <summary>Reads a schema from its JSON text, as <see cref="Parse(JObject)"/> does; an empty text throws.</summary>
    public static Schema Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("The schema is empty.");
        return Parse(JsonText.Object(json));
    }

    /// <summary>Reads a schema from its JSON. No <c>settings</c> array, a setting without a key or a key named twice
    /// throws an <see cref="ArgumentException"/>.</summary>
    public static Schema Parse(JObject root)
    {
        var schema = new Schema
        {
            Host = (string)root["host"] ?? "",
            Version = (string)root["version"] ?? "",
            SettingsFile = (string)root["settingsFile"] ?? "",
            Window = root["window"] as JObject,
            Currency = root["currency"] as JObject,
            Lang = root["lang"] as JObject
        };
        if (!(root["settings"] is JArray list))
            throw new ArgumentException("The schema has no 'settings' array.");
        int order = 0;
        foreach (JObject item in list.OfType<JObject>())
        {
            var setting = Setting.Parse(item);
            setting.Order = order++;
            if (string.IsNullOrWhiteSpace(setting.Key))
                throw new ArgumentException("A schema setting has no key.");
            if (schema.Find(setting.Key) != null)
                throw new ArgumentException($"The schema names '{setting.Key}' twice.");
            schema.Settings.Add(setting);
        }
        // "arguments": { key: argument name }, or a list of keys whose arguments carry the key's own name.
        if (root["arguments"] is JObject arguments)
            foreach (JProperty property in arguments.Properties())
                schema.Arguments[property.Name] = property.Value.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)property.Value) ? (string)property.Value : property.Name;
        else if (root["arguments"] is JArray argumentKeys)
            foreach (JToken key in argumentKeys.Where(k => k.Type == JTokenType.String))
                schema.Arguments[(string)key] = (string)key;
        if (root["lockedFields"] is JObject locked)
            foreach (JProperty property in locked.Properties())
                schema.LockedFields[property.Name] = property.Value.Type == JTokenType.String ? (string)property.Value : "";
        return schema;
    }

    /// <summary>The schema as JSON again, in the shape <see cref="Parse(JObject)"/> reads.</summary>
    public JObject ToJson()
    {
        var root = new JObject
        {
            ["host"] = Host,
            ["version"] = Version,
            ["settingsFile"] = SettingsFile,
            ["settings"] = new JArray(Settings.Select(s => s.ToJson()))
        };
        if (Window != null)
            root["window"] = Window.DeepClone();
        if (Currency != null)
            root["currency"] = Currency.DeepClone();
        if (Lang != null)
            root["lang"] = Lang.DeepClone();
        if (Arguments.Count > 0)
            root["arguments"] = JObject.FromObject(Arguments);
        if (LockedFields.Count > 0)
            root["lockedFields"] = JObject.FromObject(LockedFields);
        return root;
    }
}

/// <summary>One setting as the host declares it. Fields left null are filled from the conventions, then
/// derived from the default. See docs/Schema.md for what each means.</summary>
public sealed class Setting
{
    /// <summary>The key the value has in the settings file.</summary>
    public string Key;
    /// <summary>The value while the file holds none; without <see cref="Kind"/> it decides the kind.</summary>
    public JToken Default;
    /// <summary>One of the kinds of docs/Schema.md; left out, the conventions' for a known key, else the one the
    /// default suggests (<see cref="KindOf"/>).</summary>
    public string Kind;
    /// <summary>The id of the page the field is on; left out, the conventions', else <c>messages</c> for a template
    /// and <c>game</c> for the rest. After <see cref="Resolve"/>, the page it ends up on.</summary>
    public string Page;
    /// <summary>The heading of the field's section, in the window's language once resolved; where it changes, a
    /// new section of the page begins.</summary>
    public string Section;
    /// <summary>For a template: its group in the Messages page's picker.</summary>
    public string Group;
    /// <summary>Shown with the field; left out, the conventions' text for the key, else one made from the key.</summary>
    public string Label;
    /// <summary>One sentence about the field: its tooltip, or a line under it once the user turns that on. A note
    /// and a list show it as text.</summary>
    public string Help;
    /// <summary>The lowest and highest value of a number (one outside is saved as the nearest) or of a slider over
    /// a range, and that slider's step. Null where none is declared.</summary>
    public double? Min, Max, Step;
    /// <summary>In brackets behind a number's label (s, %, px); on a duration, min or h has it typed in minutes
    /// or hours.</summary>
    public string Unit;
    /// <summary>For an <c>emote</c> field: twitch, youtube or kick, which says where its picture comes from.</summary>
    public string Platform;
    /// <summary>For a percent: the stored value is the typed one times this (0.01 stores a fraction); null is 1.</summary>
    public double? Factor;
    /// <summary>For int, long and duration: 0 in the field means "no limit" and is stored as MaxValue.</summary>
    public bool UnlimitedAtZero;
    /// <summary>The choices of a dropdown, a slider over stops, a <c>multi</c> or a <c>country</c>; the symbols of
    /// a <c>namelist</c>, or what the names of one or of a
    /// <c>grouplist</c> belong to.</summary>
    public List<SettingOption> Options;
    /// <summary>For a message or a text field: the placeholders it offers, without braces, shown as chips.</summary>
    public List<string> Placeholders;
    /// <summary>For a message or a text field: "percent" when its text writes %name% instead of {name}; null takes the window's.</summary>
    public string PlaceholderStyle;
    /// <summary>A secret that lives in a persisted global of Streamer.bot of this name, not in the settings file:
    /// the settings action reads it for the window and writes it after a save. Never in the file, an export or the
    /// log; a reset leaves it. Needs a settings action that knows globals (stub 0.3.3).</summary>
    public string Global;
    /// <summary>The setting names a global the window neither reads nor writes: declared so that it cannot work,
    /// or the host has no globals (<see cref="IHostHooks.HasGlobals"/>). Filled in by <see cref="Resolve"/>, which
    /// locks the field; not part of a setting's own declaration.</summary>
    public bool GlobalOff;
    /// <summary>For a dropdown: its options come from the project (<see cref="IHostHooks.Options"/>), asked when the
    /// window opens and whenever the field of this key changes. "groups" offers Streamer.bot's groups; an empty
    /// text asks once.</summary>
    public string OptionsFrom;
    /// <summary>For a list the project keeps itself (<see cref="ProjectRows"/>): the key of the field its rows
    /// depend on, or "" for rows that depend on none. Null for a list the window stores.</summary>
    public string RowsFrom;
    /// <summary>For an <c>auto</c> action: asked again every so many seconds while its page shows.</summary>
    public int? Every;
    /// <summary>For an action: the window's changes are saved before the project is asked.</summary>
    public bool SaveFirst;
    /// <summary>For a list the project writes to as well: the columns that name a row ("date,name"). A save then
    /// merges with what the file holds at that moment: the project's rows stay, the user's changes win.</summary>
    public string RowKey;
    /// <summary>For a list: rows are neither added nor removed, only edited.</summary>
    public bool FixedRows;
    /// <summary>For a list shown as a table: false leaves out the first column, which counts the rows as they are
    /// shown. For rows that carry a number of their own in a column.</summary>
    public bool RowNumbers = true;
    /// <summary>For a list shown as a table and for a table: true keeps the columns within the table's width (a
    /// text too long for its column ends in an ellipsis), false lets them run past it under a horizontal
    /// scrollbar. Null: as the kind does by itself, a list within, a table past.</summary>
    public bool? FitWidth;
    /// <summary>For a list: the rows shown, "region= || Global=true || Counties~{region}": conditions joined by
    /// <c>||</c>, <c>{key}</c> a field's value in the window, <c>~</c> contains. The others stay in the file.</summary>
    public string Filter;
    /// <summary>For a list: how it is stored. <c>pairs</c> stores a list of two columns as one line of text,
    /// <c>a:b,c:d</c> (<see cref="PairList"/>); without it, as an array of rows.</summary>
    public string Format;
    /// <summary>The field is greyed out while this condition does not hold (<see cref="Requirement"/>): a switch's
    /// key, or a comparison on any field.</summary>
    public string Requires;
    /// <summary>Settings that name the same row, one after the other, share one line of the page, whatever
    /// their kind: a bet, a role and a Try button side by side.</summary>
    public string Row;
    /// <summary>For an action: the question asked before the host is called. Null asks nothing.</summary>
    public string Confirm;
    /// <summary>Shown, not edited: a status the project writes, or a field <see cref="Resolve"/> locks.</summary>
    public bool ReadOnly;
    /// <summary>The Set Argument that sets this value in the project's action (the schema's <c>arguments</c>), or
    /// null; and why the project locks the field (its <c>lockedFields</c>), or null. Filled in by
    /// <see cref="Resolve"/>, which makes either field read-only; not part of a setting's own declaration.</summary>
    public string Argument, LockReason;
    /// <summary>Locked by a Set Argument or by the project: shown with a pill and the reason, not edited.</summary>
    public bool Locked => Argument != null || LockReason != null;
    /// <summary>No field, but the value stays in the file; the user can show it in the customise mode unless the
    /// window is locked.</summary>
    public bool Hidden;
    /// <summary>For a note: it declared a label of its own, so it folds under that label (2.13.0). Filled in by
    /// <see cref="Resolve"/> from the declaration, since the conventions give every setting a label.</summary>
    [Newtonsoft.Json.JsonIgnore] public bool Folds;
    /// <summary>Shown and taken into a live snapshot, but never written to the file and never counted as a
    /// change: the inputs of a Try button.</summary>
    public bool Transient;
    /// <summary>For a bool: the switch carries a "Twitch only" pill.</summary>
    public bool TwitchOnly;
    /// <summary>For a bool: the watched action (by its name in <c>window.actions</c>) the switch follows. While
    /// that action is disabled or gone the switch shows off, cannot be changed and says why; its own value is
    /// kept and shows again once the action is back.</summary>
    public string FollowsAction;
    /// <summary>For a bool: the watched action the switch stands for. It shows whether the action is enabled and
    /// enables or disables it in Streamer.bot at once; it holds no value of its own and is never saved.</summary>
    public string SetsAction;
    /// <summary>A text field whose value is shown as dots until its eye button reveals it (a token, a secret).</summary>
    public bool Masked;
    /// <summary>Grey text inside a one-line text field while it is empty ("not set", "optional"), masked or not.</summary>
    public string Hint;
    /// <summary>The field is shown only while this condition holds (<see cref="Requirement"/>):
    /// <c>"questionSource=igdb"</c>, <c>"questionSource=opentdb|wikidata"</c>, <c>"mode!=free &amp;&amp; useBot"</c>.</summary>
    public string ShowWhen;
    /// <summary>On a dropdown: which fields each of its options shows, by option value; a field named here is
    /// shown only while one of the options naming it is picked.</summary>
    public Dictionary<string, List<string>> Shows;
    /// <summary>On a <c>multi</c> field: what each of its options means, by option value; the tooltip of its check
    /// box.</summary>
    public Dictionary<string, string> OptionHelp;
    /// <summary>The condition of the field's section (<c>.Section(name, showWhen)</c> of the window), filled in by
    /// <see cref="Resolve"/>; not part of the schema.</summary>
    public string SectionShowWhen;
    /// <summary>The condition that shows and hides the field, its own and its section's in one; null where it has neither.
    /// The Messages page offers every message, whatever its condition.</summary>
    internal string Condition => Kind == "template" && Page == "messages" ? null : SchemaPage.ShownWhile(this);
    /// <summary>On a field with a <see cref="Condition"/>: hidden (true) or shown (false) by the user, against what the
    /// condition says; null where they leave it to the condition.</summary>
    internal bool? ByHand;
    /// <summary>For an action: the host gets the values as they stand in the window, unsaved ones included. On
    /// any other field: the host is asked (<c>Test(key, live settings)</c>) whenever the field changes, and its
    /// answer's <c>set</c> fills in other fields, a preset slider.</summary>
    public bool Live;
    /// <summary>On a field that is no button: the host is asked (<c>Test(key, live settings)</c>) whenever the field
    /// changes, and its answer's <c>set</c> fills in other fields, a preset slider. What <see cref="Live"/> on such
    /// a field also means, under a name of its own.</summary>
    public bool Ask;
    /// <summary>For an action: the host's answer is shown in a panel under the button instead of the footer.</summary>
    public bool Panel;
    /// <summary>For an action: no button; the host is asked when the page is shown and after every change.</summary>
    public bool Auto;
    /// <summary>For a list or a table: its columns.</summary>
    public List<SettingColumn> Columns;
    /// <summary>A file of its own next to the settings file that holds this value (see Sidecars), and the
    /// property in it; no field: the file's root is the value.</summary>
    public string File, Field;
    /// <summary>Old keys: the store reads a value under one and writes it back under <see cref="Key"/>.</summary>
    public List<string> Aliases = [];
    /// <summary>Old key to the factor its value is multiplied with on the move (a fraction to a percent: 100).</summary>
    public Dictionary<string, double> AliasFactors = new(StringComparer.Ordinal);
    /// <summary>For a <c>path</c> that holds a file: the extensions its dialog offers first ("png,jpg"), "*" for any file.
    /// Null lets the value or the default tell a file from a folder.</summary>
    public string Files;
    /// <summary>How the field's label is written: words of <see cref="LabelStyle.Names"/> in one text ("bold underline");
    /// null or empty as usual. The user's layout has the last word once resolved.</summary>
    public string Style;
    /// <summary>How the heading of the field's section is written, by the user's layout or the window's declaration.
    /// Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    public string SectionStyle;
    /// <summary>Where the field stands among the others: the order declared, the user's layout's once resolved.</summary>
    public int Order;
    /// <summary>The section the field sits in, by the name the game declared it (or the user's layout gave it),
    /// untranslated; filled in by Resolve. <see cref="Section"/> is what the window shows.</summary>
    public string SectionId;
    /// <summary>What tells its section from others, whatever they are called: the name the extension declares it by, also
    /// where the layout file has the heading instead; the heading for one it does not declare. Filled in by
    /// <see cref="Resolve"/>.</summary>
    internal string SectionKey;
    /// <summary>The line of sections the user put this field's section on (<c>sections.&lt;page&gt;.&lt;id&gt;.row</c>
    /// in the layout file): sections naming the same row, one after the other, stand side by side. Filled in by
    /// <see cref="Resolve"/>; not part of the schema.</summary>
    public string SectionRow;
    /// <summary>On such a line: the section stands under the one before it, in that one's column
    /// (<c>sections.&lt;page&gt;.&lt;id&gt;.under</c>). Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    public bool SectionUnder;
    /// <summary>The user gave its section half the width: by itself on its line, it leaves the other half empty. Filled in
    /// by <see cref="Resolve"/>; not part of the schema.</summary>
    internal bool SectionHalf;
    /// <summary>The user's layout gives the field half the width of its line, with nothing beside it
    /// (<c>fields.&lt;key&gt;.half</c>); two such fields one after the other share a line, one the user put on a line
    /// of its own has it alone. Not for a field that shares a row with others. Filled in by <see cref="Resolve"/>;
    /// not part of the schema.</summary>
    public bool Half;
    /// <summary>The user's layout gives a number with no other number beside it the whole width of its line
    /// (<c>fields.&lt;key&gt;.half: false</c>), where it would take half of it. Filled in by <see cref="Resolve"/>; not
    /// part of the schema.</summary>
    public bool FullWidth;
    /// <summary>The place the user gave the field on its line: the cell it stands in, counted from 0, and how many cells
    /// the line has, those left empty included. <see cref="Cells"/> is null where it stands where the fields before it
    /// leave it. Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    internal int Cell;
    /// <summary>See <see cref="Cell"/>.</summary>
    internal int? Cells;
    /// <summary>The row the extension declares for the field, whatever the user's layout makes of it. Filled in by
    /// <see cref="Resolve"/>; not part of the schema.</summary>
    internal string DeclaredRow;
    /// <summary>Whether the field's section keeps its fields in the customise mode: the user's layout
    /// (<c>sections.&lt;page&gt;.&lt;id&gt;.keepFields</c>), else the window's declaration (<c>keepFields</c>). Filled in by
    /// <see cref="Resolve"/>; not part of the schema.</summary>
    public bool SectionKeepsFields;
    /// <summary>Where the field's section is pinned on its page (<see cref="PinnedSection.Places"/>), by the user's layout
    /// or the window's declaration; null where it is not. Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    public string SectionPin;
    /// <summary>For a section pinned where it is: the line of its page (of its tab) it stays on, counted from 0; null
    /// while nothing has moved there. Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    public int? SectionAt;
    /// <summary>For a pinned section: the column of its line it stands in, how many columns that line has and how many
    /// sections may stand above it in its column. The column also for one of half the width by itself. Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    internal int? SectionColumn, SectionColumns, SectionDepth;
    /// <summary>The field's section is one the user added (<c>sections.&lt;page&gt;.&lt;id&gt;.added</c>) or one the project
    /// puts others into (<see cref="SectionGiven"/>): it takes whole sections too. Filled in by <see cref="Resolve"/>; not part
    /// of the schema.</summary>
    internal bool SectionAdded;
    /// <summary>The project puts sections into the field's section (<c>inside</c>). Filled in by <see cref="Resolve"/>; not
    /// part of the schema.</summary>
    internal bool SectionGiven;
    /// <summary>That section has a frame around it in the normal window (<c>sections.&lt;page&gt;.&lt;id&gt;.frame</c>).
    /// Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    internal bool SectionFramed;
    /// <summary>The section the field's section stands in (<c>sections.&lt;page&gt;.&lt;id&gt;.in</c>, else the
    /// project's <c>inside</c>); null where it stands on the page itself. Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    internal string SectionIn;
    /// <summary>The sections around the field's section that keep what is in them in the customise mode, one to a line from
    /// the inside out; null where none does. Filled in by <see cref="Resolve"/>; not part of the schema.</summary>
    internal string SectionKeptIn;
    /// <summary>No setting, but the place of a section without fields that a pin keeps on its page, or of one the user
    /// added, whether it has fields or not. Filled in by <see cref="Resolve"/>.</summary>
    internal bool Stub;
    /// <summary>The field stands under no heading, whatever comes before it: the user's layout says so (<c>"section":
    /// ""</c>), or a pinned section stands above it. Filled in by <see cref="Resolve"/>.</summary>
    internal bool Headless;
    /// <summary>On a page with tabs: the id of the tab the field sits on, as declared (<c>tab</c>). Left out, a tab that
    /// claims the field or the page's first tab takes it.</summary>
    public string Tab;
    /// <summary>The tab the field ends up on, on a page with tabs; null on a page without. Filled in by
    /// <see cref="Resolve"/>; not part of the schema.</summary>
    public string TabId;

    /// <summary>The kind a default value suggests when nothing says otherwise.</summary>
    public static string KindOf(JToken value)
    {
        if (value == null)
            return "string";
        switch (value.Type)
        {
            case JTokenType.Boolean:
                return "bool";
            case JTokenType.Integer:
                return FitsInt(value) ? "int" : "long";
            case JTokenType.Float:
                return "double";
            case JTokenType.Array:
                return "list";
            default:
                return "string";
        }
    }

    /// <summary>A whole number that an int holds; a bigger one needs a long field.</summary>
    public static bool FitsInt(JToken value)
    {
        if (value == null || value.Type != JTokenType.Integer)
            return true;
        // A number with more digits than a long is a BigInteger, which converts to nothing: it fits no int either.
        try
        {
            long l = Convert.ToInt64(((JValue)value).Value, System.Globalization.CultureInfo.InvariantCulture);
            return l >= int.MinValue && l <= int.MaxValue;
        }
        catch (Exception ex) when (ex is OverflowException || ex is InvalidCastException || ex is FormatException)
        {
            return false;
        }
    }

    /// <summary>Reads a setting from its JSON, the host block's short forms of options, columns and <c>shows</c>
    /// included.</summary>
    public static Setting Parse(JObject item)
    {
        var setting = new Setting
        {
            Key = (string)item["key"],
            Default = item["default"]?.DeepClone(),
            Kind = (string)item["kind"],
            Page = (string)item["page"],
            Tab = item["tab"]?.Type == JTokenType.String ? (string)item["tab"] : null,
            Section = (string)item["section"],
            Group = (string)item["group"],
            Label = (string)item["label"],
            Help = (string)item["help"],
            Min = (double?)item["min"],
            Max = (double?)item["max"],
            Step = (double?)item["step"],
            Unit = (string)item["unit"],
            Platform = (string)item["platform"],
            Factor = (double?)item["factor"],
            UnlimitedAtZero = item["unlimitedAtZero"]?.Type == JTokenType.Boolean && (bool)item["unlimitedAtZero"],
            Requires = (string)item["requires"],
            Row = (string)item["row"],
            Confirm = (string)item["confirm"],
            ReadOnly = (item["readOnly"] ?? item["readonly"])?.Type == JTokenType.Boolean && (bool)(item["readOnly"] ?? item["readonly"]),
            Hidden = item["hidden"]?.Type == JTokenType.Boolean && (bool)item["hidden"],
            Transient = item["transient"]?.Type == JTokenType.Boolean && (bool)item["transient"],
            TwitchOnly = item["twitchOnly"]?.Type == JTokenType.Boolean && (bool)item["twitchOnly"],
            Files = item["files"]?.Type == JTokenType.String ? (string)item["files"] : null,
            Style = item["style"]?.Type == JTokenType.String ? (string)item["style"] : null,
            FollowsAction = item["followsAction"]?.Type == JTokenType.String ? (string)item["followsAction"] : null,
            SetsAction = item["setsAction"]?.Type == JTokenType.String ? (string)item["setsAction"] : null,
            Masked = item["masked"]?.Type == JTokenType.Boolean && (bool)item["masked"],
            Hint = item["hint"]?.Type == JTokenType.String ? (string)item["hint"] : null,
            ShowWhen = (string)item["showWhen"],
            Live = item["live"]?.Type == JTokenType.Boolean && (bool)item["live"],
            Panel = item["panel"]?.Type == JTokenType.Boolean && (bool)item["panel"],
            Auto = item["auto"]?.Type == JTokenType.Boolean && (bool)item["auto"],
            File = (string)item["file"],
            Field = (string)item["field"],
            Global = (string)item["global"],
            OptionsFrom = (string)item["optionsFrom"],
            RowsFrom = item["rowsFrom"]?.Type == JTokenType.String ? (string)item["rowsFrom"] : null,
            Every = item["every"]?.Type == JTokenType.Integer ? (int?)(int)item["every"] : null,
            SaveFirst = item["saveFirst"]?.Type == JTokenType.Boolean && (bool)item["saveFirst"],
            RowKey = (string)item["rowKey"],
            FixedRows = item["fixedRows"]?.Type == JTokenType.Boolean && (bool)item["fixedRows"],
            RowNumbers = !(item["rowNumbers"]?.Type == JTokenType.Boolean && !(bool)item["rowNumbers"]),
            FitWidth = item["fitWidth"]?.Type == JTokenType.Boolean ? (bool?)(bool)item["fitWidth"] : null,
            Filter = (string)item["filter"],
            Format = item["format"]?.Type == JTokenType.String ? (string)item["format"] : null,
            // `ask` is the name for a field that asks the game whenever it changes; `live` on anything but a button
            // meant the same and is still read. `auto` (a button's answer without the button) always follows what is
            // typed and has its own box, so it brings `live` and `panel` with it.
            Ask = item["ask"]?.Type == JTokenType.Boolean && (bool)item["ask"]
        };
        if (setting.Auto)
        {
            setting.Live = true;
            setting.Panel = true;
        }
        // A schema written by hand may use the builder's short forms, which docs/Schema.md shows beside the JSON:
        // an option "value|Label", a column "key|kind|label", shows as "option: key, key", optionHelp as "option: text",
        // one aliasFactor for the first old key.
        if (item["options"] is JArray options)
            setting.Options = options.Select(SettingOption.Parse).ToList();
        if (item["shows"] is JObject shows)
            setting.Shows = shows.Properties().ToDictionary(p => p.Name, p => (p.Value as JArray ?? []).Select(k => k.ToString()).ToList(), StringComparer.Ordinal);
        else if (item["shows"] is JArray showList)
        {
            setting.Shows = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string entry in showList.Select(e => e.ToString()))
            {
                int colon = entry.IndexOf(':');
                if (colon <= 0)
                    continue;
                string option = entry.Substring(0, colon).Trim();
                if (!setting.Shows.TryGetValue(option, out List<string> keys))
                    setting.Shows[option] = keys = [];
                keys.AddRange(entry.Substring(colon + 1).Split(',').Select(k => k.Trim()).Where(k => k.Length > 0));
            }
        }
        if (item["optionHelp"] is JObject optionHelp)
            foreach (JProperty p in optionHelp.Properties())
                setting.HelpOption(p.Name, p.Value.Type == JTokenType.String ? (string)p.Value : null);
        else if (item["optionHelp"] is JArray helpList)
            foreach (string entry in helpList.Select(e => e.ToString()))
                if (entry.IndexOf(':') is int colon && colon > 0)
                    setting.HelpOption(entry.Substring(0, colon), entry.Substring(colon + 1));
        if (item["placeholders"] is JArray placeholders)
            setting.Placeholders = placeholders.Select(p => p.ToString()).ToList();
        if (item["placeholderStyle"]?.Type == JTokenType.String)
            setting.PlaceholderStyle = (string)item["placeholderStyle"];
        if (item["columns"] is JArray columns)
            setting.Columns = columns.Where(c => c is JObject || c.Type == JTokenType.String)
                .Select(c => c is JObject o ? SettingColumn.Parse(o) : SettingColumn.Parse(c.ToString())).ToList();
        if (item["aliases"] is JArray aliases)
            setting.Aliases = aliases.Select(a => a.ToString()).ToList();
        if (item["aliasFactors"] is JObject factors)
            foreach (JProperty property in factors.Properties())
                setting.AliasFactors[property.Name] = (double)property.Value;
        if (setting.Aliases.Count > 0 && (item["aliasFactor"]?.Type == JTokenType.Integer || item["aliasFactor"]?.Type == JTokenType.Float)
            && !setting.AliasFactors.ContainsKey(setting.Aliases[0]))
            setting.AliasFactors[setting.Aliases[0]] = (double)item["aliasFactor"];
        return setting;
    }

    /// <summary>The declaration as JSON, in the shape <see cref="Parse"/> reads; what is not set is left out.</summary>
    public JObject ToJson()
    {
        var item = new JObject { ["key"] = Key, ["default"] = Default?.DeepClone() ?? JValue.CreateNull() };
        if (Kind != null)
            item["kind"] = Kind;
        if (Page != null)
            item["page"] = Page;
        if (Tab != null)
            item["tab"] = Tab;
        if (Section != null)
            item["section"] = Section;
        if (Group != null)
            item["group"] = Group;
        if (Label != null)
            item["label"] = Label;
        if (Help != null)
            item["help"] = Help;
        if (Min.HasValue)
            item["min"] = Min.Value;
        if (Max.HasValue)
            item["max"] = Max.Value;
        if (Step.HasValue)
            item["step"] = Step.Value;
        if (Unit != null)
            item["unit"] = Unit;
        if (Platform != null)
            item["platform"] = Platform;
        if (Factor.HasValue)
            item["factor"] = Factor.Value;
        if (UnlimitedAtZero)
            item["unlimitedAtZero"] = true;
        if (Options != null)
            item["options"] = new JArray(Options.Select(o => o.ToJson()));
        if (Placeholders != null)
            item["placeholders"] = new JArray(Placeholders);
        if (PlaceholderStyle != null)
            item["placeholderStyle"] = PlaceholderStyle;
        if (Requires != null)
            item["requires"] = Requires;
        if (Row != null)
            item["row"] = Row;
        if (Global != null)
            item["global"] = Global;
        if (OptionsFrom != null)
            item["optionsFrom"] = OptionsFrom;
        if (RowsFrom != null)
            item["rowsFrom"] = RowsFrom;
        if (Every.HasValue)
            item["every"] = Every.Value;
        if (SaveFirst)
            item["saveFirst"] = true;
        if (RowKey != null)
            item["rowKey"] = RowKey;
        if (FixedRows)
            item["fixedRows"] = true;
        if (!RowNumbers)
            item["rowNumbers"] = false;
        if (FitWidth.HasValue)
            item["fitWidth"] = FitWidth.Value;
        if (Filter != null)
            item["filter"] = Filter;
        if (Format != null)
            item["format"] = Format;
        if (Confirm != null)
            item["confirm"] = Confirm;
        if (ReadOnly)
            item["readOnly"] = true;
        if (Hidden)
            item["hidden"] = true;
        if (Transient)
            item["transient"] = true;
        if (TwitchOnly)
            item["twitchOnly"] = true;
        if (Files != null)
            item["files"] = Files;
        if (!string.IsNullOrEmpty(Style))
            item["style"] = Style;
        if (FollowsAction != null)
            item["followsAction"] = FollowsAction;
        if (SetsAction != null)
            item["setsAction"] = SetsAction;
        if (Masked)
            item["masked"] = true;
        if (Hint != null)
            item["hint"] = Hint;
        if (ShowWhen != null)
            item["showWhen"] = ShowWhen;
        if (Shows != null)
            item["shows"] = new JObject(Shows.Select(p => new JProperty(p.Key, new JArray(p.Value))));
        if (OptionHelp != null)
            item["optionHelp"] = new JObject(OptionHelp.Select(p => new JProperty(p.Key, p.Value)));
        if (Live)
            item["live"] = true;
        if (Ask)
            item["ask"] = true;
        if (Panel)
            item["panel"] = true;
        if (Auto)
            item["auto"] = true;
        if (Columns != null)
            item["columns"] = new JArray(Columns.Select(c => c.ToJson()));
        if (File != null)
            item["file"] = File;
        if (Field != null)
            item["field"] = Field;
        if (Aliases.Count > 0)
            item["aliases"] = new JArray(Aliases);
        if (AliasFactors.Count > 0)
            item["aliasFactors"] = JObject.FromObject(AliasFactors);
        return item;
    }

    // An option's own help; one without a text is none.
    private void HelpOption(string option, string text)
    {
        if (!string.IsNullOrWhiteSpace(option) && !string.IsNullOrWhiteSpace(text))
            (OptionHelp ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase))[option.Trim()] = text.Trim();
    }

    /// <summary>A copy with its own default, options, lists and columns, which the window can change without
    /// touching the original (the conventions' settings are shared).</summary>
    public Setting Clone()
    {
        var copy = (Setting)MemberwiseClone();
        copy.Default = Default?.DeepClone();
        copy.Options = Options?.Select(o => o.Copy()).ToList();
        copy.Placeholders = Placeholders?.ToList();
        copy.Shows = Shows?.ToDictionary(p => p.Key, p => p.Value.ToList(), StringComparer.Ordinal);
        copy.OptionHelp = OptionHelp == null ? null : new Dictionary<string, string>(OptionHelp, OptionHelp.Comparer);
        copy.Columns = Columns?.Select(c => new SettingColumn { Key = c.Key, Kind = c.Kind, Label = c.Label, Platform = c.Platform, ReadOnly = c.ReadOnly }).ToList();
        copy.Aliases = Aliases.ToList();
        copy.AliasFactors = new Dictionary<string, double>(AliasFactors, StringComparer.Ordinal);
        return copy;
    }
}

/// <summary>One choice of a setting: the value stored and the label shown.</summary>
public sealed class SettingOption
{
    /// <summary>The value stored and the label shown; the label is the value where none is declared.</summary>
    public string Value, Label;
    /// <summary>The label as the project declared it, where the window's language translated <see cref="Label"/>;
    /// null where it did not.</summary>
    public string Declared;

    /// <summary>Reads an option: an object with value and label, a plain value, or the host block's short form
    /// "value|Label".</summary>
    public static SettingOption Parse(JToken token)
    {
        if (token is JObject o)
            return new SettingOption { Value = (string)o["value"] ?? "", Label = (string)o["label"] ?? (string)o["value"] ?? "" };
        // A number option is read without the system's decimal mark: 0.5 stays "0.5" on a German Windows.
        string text = FieldBinding.Invariant(token);
        // The builder's short form, "value|Label", in a schema written by hand.
        int bar = token.Type == JTokenType.String ? text.IndexOf('|') : -1;
        if (bar >= 0)
            return new SettingOption { Value = text.Substring(0, bar), Label = text.Substring(bar + 1) };
        return new SettingOption { Value = text, Label = text };
    }

    /// <summary>The option as JSON: the plain value where the label is the same, else an object with both.</summary>
    public JToken ToJson() => Value == Label ? (JToken)Value : new JObject { ["value"] = Value, ["label"] = Label };

    internal SettingOption Copy() => new() { Value = Value, Label = Label, Declared = Declared };
}

/// <summary>A column of a list or a table.</summary>
public sealed class SettingColumn
{
    /// <summary>The property that holds the cell in a row, the column's kind (string, text, int, long, double, bool
    /// or emote; string by default) and its header.</summary>
    public string Key, Kind = "string", Label;
    /// <summary>For an <c>emote</c> column: twitch, youtube or kick, which says where its picture comes from.</summary>
    public string Platform;
    /// <summary>A column the game fills and the user only reads (who suggested a question, when it arrived).</summary>
    public bool ReadOnly;

    /// <summary>Reads a column from its JSON object; without a kind it is string, without a label the key.</summary>
    public static SettingColumn Parse(JObject o) => new()
    {
        Key = (string)o["key"],
        Kind = (string)o["kind"] ?? "string",
        Label = (string)o["label"] ?? (string)o["key"],
        Platform = (string)o["platform"],
        ReadOnly = (o["readOnly"] ?? o["readonly"])?.Type == JTokenType.Boolean && (bool)(o["readOnly"] ?? o["readonly"])
    };

    /// <summary>The builder's short form, "key|kind|label", with "readonly" and an emote column's platform as flags
    /// at the end; the label may itself contain a | and is the key when left out.</summary>
    public static SettingColumn Parse(string text)
    {
        List<string> parts = (text ?? "").Split('|').ToList();
        var column = new SettingColumn { Key = parts[0].Trim(), Kind = parts.Count > 1 && parts[1].Trim().Length > 0 ? parts[1].Trim() : "string" };
        bool Flag(string part) => part == "readonly" || part == "twitch" || part == "youtube" || part == "kick";
        while (parts.Count > 3 || (parts.Count == 3 && Flag(parts[2])))
        {
            string last = parts[parts.Count - 1];
            if (last == "readonly")
                column.ReadOnly = true;
            else if (Flag(last))
                column.Platform = last;
            else
                break;
            parts.RemoveAt(parts.Count - 1);
        }
        column.Label = parts.Count > 2 ? string.Join("|", parts.Skip(2)) : column.Key;
        return column;
    }

    /// <summary>The column as a JSON object, in the shape <see cref="Parse(JObject)"/> reads.</summary>
    public JObject ToJson()
    {
        var o = new JObject { ["key"] = Key, ["kind"] = Kind, ["label"] = Label };
        if (Platform != null)
            o["platform"] = Platform;
        if (ReadOnly)
            o["readOnly"] = true;
        return o;
    }
}
