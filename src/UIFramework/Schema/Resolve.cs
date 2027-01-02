using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// Turns the four layers into the pages the shell shows: the conventions complete each setting, the schema
/// says what exists, the spec says where it goes and what the window is called, the layout (phase 4) is the
/// user's last word. The result lands in <see cref="WindowSpec.Pages"/>, <see cref="WindowSpec.Defaults"/>,
/// <see cref="WindowSpec.Messages"/> and the alias maps.
/// </summary>
public static class Resolve
{
    /// <summary>The About page. It is as the project declares it: nothing the user's layout says about it counts.</summary>
    internal const string AboutId = "about";

    // The group at the foot of the rail, in this order whatever order the game declares them in: how to play, what
    // happened, who made it.
    private static readonly string[] TrailingPages = ["help", "log", "sblog", "about"];

    /// <summary>Fills <paramref name="spec"/> from the schema: each setting completed by the conventions (null:
    /// <see cref="Conventions.Default"/>) and placed by the user's layout (null: none), then the defaults, the alias
    /// maps, the Messages page's entries, the pages and the problems found on the way.</summary>
    public static void Apply(WindowSpec spec, Schema schema, Conventions conventions, LayoutFile layout = null)
    {
        conventions = conventions ?? Conventions.Default;
        Lang lang = conventions.Lang;
        bool customizing = spec.Customizing;

        spec.Problems.Clear();
        spec.Problems.AddRange(spec.ReadProblems);
        CheckRequires(spec);

        // 1. Complete every setting.
        var settings = new List<Setting>();
        var declaredSections = new HashSet<string>(StringComparer.Ordinal);
        // Where the game put each field, before the user's layout moves it: what the check of split sections reads.
        var asDeclared = new List<(string Key, string Page, int Order, string Section, bool Hidden)>();
        // What the game hides (`hidden`), before the user's layout: the same with every resolve.
        var hiddenByGame = new HashSet<string>(StringComparer.Ordinal);
        // Each field's order as the project declares it, and the fields the user's layout gives an order of its own:
        // what places a field the user never placed on a page the user sorted.
        var declaredOrder = new Dictionary<string, int>(StringComparer.Ordinal);
        var placedByUser = new HashSet<string>(StringComparer.Ordinal);
        // Where the project puts each field: the first page that claims it, else the one it names. A field of the About
        // page is nothing of the user's layout, and one the layout had put there is back where the project has it.
        var ofAbout = new HashSet<string>(schema.Settings.Where(s => s.Page == AboutId).Select(s => s.Key), StringComparer.Ordinal);
        foreach (SpecPage page in spec.SpecPages.AsEnumerable().Reverse())
            foreach (string key in page.Fields.Concat(page.Tabs.SelectMany(t => t.Fields)).SelectMany(pattern => Match(pattern, schema.Settings)).Select(s => s.Key))
                if (page.Id == AboutId)
                    ofAbout.Add(key);
                else
                    ofAbout.Remove(key);
        if (customizing && layout != null)
            // The file is written in the mode: the field can be placed anew then.
            foreach (Setting stray in schema.Settings.Where(s => !ofAbout.Contains(s.Key) && layout.Field(s.Key)?.Page == AboutId))
                foreach (string property in new[] { "page", "tab", "section", "order", "row", "half" })
                    layout.SetField(stray.Key, property, null);
        LayoutField UserField(string key)
        {
            LayoutField its = ofAbout.Contains(key) ? null : layout?.Field(key);
            return its?.Page == AboutId ? new LayoutField { Label = its.Label, Hidden = its.Hidden, Style = its.Style } : its;
        }

        foreach (Setting declared in schema.Settings)
        {
            // A known key declared as another kind of value is most likely the game's own idea under a taken name:
            // it would still get the conventions' limits, old keys and translations.
            if (declared.Kind != null && conventions.Keys.TryGetValue(declared.Key, out Setting knownKey) && knownKey.Kind != null
                && KindFamily(declared.Kind) != KindFamily(knownKey.Kind))
                spec.Problems.Add($"'{declared.Key}' is a known key of the conventions ({Conventions.Default.Lang.Key(declared.Key).Label ?? declared.Key}, {knownKey.Kind}), " +
                    $"declared as '{declared.Kind}': it still takes the conventions' limits, old keys and translations. A key of the game's own fits another meaning.");
            Setting setting = conventions.Complete(declared);
            setting.Format = declared.Format;
            setting.RowsFrom = declared.RowsFrom;
            setting.RowNumbers = declared.RowNumbers;
            setting.FitWidth = declared.FitWidth;
            // A note with a label of its own folds under it; the label the conventions make up from the key does not count.
            setting.Folds = setting.Kind == "note" && !string.IsNullOrWhiteSpace(declared.Label);
            // A switch that sets an action holds no value of its own: it shows whether the action is enabled, and is
            // never saved and never a change.
            if (setting.Kind == "bool" && !string.IsNullOrWhiteSpace(setting.SetsAction))
                setting.Transient = true;
            // The rows of a list the project keeps come from the project alone: the window starts it empty.
            if (ProjectRows.Applies(setting))
                setting.Default = new JArray();
            // A list stored as pairs of text: the window works on rows, so its default is rows from here on,
            // whether it was declared as the text ("a:b,c:d") or as rows.
            if (PairList.Applies(setting))
                setting.Default = PairList.Rows(setting.Default, setting.Columns);
            // A value a Set Argument of the project's action sets, or one the project locks: shown, not edited.
            // A button, a note and a table hold no value to lock.
            if (setting.Kind != "action" && setting.Kind != "note" && setting.Kind != "table")
            {
                if (schema.Arguments.TryGetValue(setting.Key, out string argument))
                {
                    setting.Argument = argument;
                    setting.ReadOnly = true;
                }
                else if (schema.LockedFields.TryGetValue(setting.Key, out string why))
                {
                    setting.LockReason = why ?? "";
                    setting.ReadOnly = true;
                }
            }
            string declaredSection = setting.Section;
            if (declaredSection != null)
                declaredSections.Add(declaredSection);
            // Another language than the game's: the conventions (and the game's own translations, laid over
            // them) translate what they know; the rest stays as declared. The options are the setting's own copy.
            // In this order: the game's own text for the key (K); the game's translation of the wording it declared
            // (Tx), when that wording is its own and not the conventions' English; the conventions' text for the
            // key; the declared wording. A game that relabels a conventions key without translating the new label
            // so still gets the conventions' translation rather than its own English.
            if (lang.Translates)
            {
                (string Label, string Help) text = lang.Key(setting.Key);
                (string Label, string Help) own = lang.OwnKey(setting.Key);
                (string Label, string Help) english = lang.EnglishKey(setting.Key);
                string declaredLabel = declared.Label, declaredHelp = declared.Help;
                string ownLabel = declaredLabel != null && declaredLabel != english.Label ? lang.TextOrNull(setting.Label) : null;
                string ownHelp = declaredHelp != null && declaredHelp != english.Help ? lang.TextOrNull(setting.Help) : null;
                // The key's text where it is a translation: a language without a conventions file of its own has
                // the English one, which never replaces what the game worded itself.
                string keyLabel = text.Label != null && (declaredLabel == null || text.Label != english.Label) ? text.Label : null;
                string keyHelp = text.Help != null && (declaredHelp == null || text.Help != english.Help) ? text.Help : null;
                setting.Label = own.Label ?? ownLabel ?? keyLabel ?? lang.Text(setting.Label);
                setting.Help = own.Help ?? ownHelp ?? keyHelp ?? lang.Text(setting.Help);
                setting.Section = lang.Section(setting.Section);
                setting.Group = lang.Text(setting.Group);
                setting.Hint = lang.Text(setting.Hint);
                if (setting.Options != null)
                    foreach (SettingOption option in setting.Options)
                    {
                        option.Declared = option.Declared ?? option.Label;
                        option.Label = lang.Text(option.Label);
                    }
                foreach (string option in setting.OptionHelp?.Keys.ToList() ?? [])
                    setting.OptionHelp[option] = lang.Text(setting.OptionHelp[option]);
            }
            asDeclared.Add((setting.Key, setting.Page, setting.Order, declaredSection, setting.Hidden));
            declaredOrder[setting.Key] = setting.Order;
            if (setting.Hidden)
                hiddenByGame.Add(setting.Key);
            // The user's layout has the last word on where a field sits and what it is called. A section it names
            // by a name the game declared reads in the window's language, as the game's own sections do.
            LayoutField mine = UserField(setting.Key);
            setting.DeclaredRow = setting.Row;
            // "" is no section: the user put the field among those before the first heading.
            bool headless = mine?.Section is { Length: 0 };
            setting.SectionId = headless ? null : mine?.Section ?? declaredSection;
            setting.Headless = headless;
            if (mine != null)
            {
                setting.Page = mine.Page ?? setting.Page;
                setting.Label = mine.Label ?? setting.Label;
                setting.Section = headless ? null : mine.Section != null ? lang.Section(mine.Section) : setting.Section;
                if (mine.Hidden.HasValue)
                    setting.Hidden = mine.Hidden.Value;
                setting.Style = mine.Style ?? setting.Style;
                if (mine.Order.HasValue)
                {
                    setting.Order = mine.Order.Value;
                    placedByUser.Add(setting.Key);
                }
                PutOnLine(setting, mine);
            }
            // A section shown only on a condition: its fields carry it, the section they sit in after the user's
            // layout, by the declared name or its translation.
            string sectionName = headless ? null : mine?.Section != null
                ? spec.SectionConditions.Keys.FirstOrDefault(k => k == mine.Section || lang.Text(k) == mine.Section) ?? mine.Section
                : declaredSection;
            setting.SectionShowWhen = sectionName != null && spec.SectionConditions.TryGetValue(sectionName, out string sectionCondition) ? sectionCondition : null;
            settings.Add(setting);
        }
        // A section others are put into counts as declared, with fields and without.
        var sectionsWithFields = new HashSet<string>(declaredSections, StringComparer.Ordinal);
        declaredSections.UnionWith(spec.NestedSections.Select(n => n.Inside));
        // What a section is known by, told by the name it has in the schema or the layout file.
        string KeyOf(string id)
        {
            if (id == null || declaredSections.Contains(id))
                return id;
            string heading = lang.Section(id);
            return declaredSections.FirstOrDefault(d => (lang.Translates ? lang.Section(d) : d) == heading) ?? heading;
        }
        foreach (Setting setting in settings)
            setting.SectionKey = KeyOf(setting.SectionId);
        CheckGlobals(spec, settings);
        Shows(spec, settings);
        // A field with a condition is on its page either way: the condition and the user's Hide and Show switch it there
        // (HiddenState). One the project hides is not, until the user shows it.
        void FollowCondition(Setting setting)
        {
            if (setting.Condition == null)
                return;
            LayoutField mine = UserField(setting.Key);
            bool byProject = hiddenByGame.Contains(setting.Key);
            setting.ByHand = mine?.Hidden == true && !byProject ? true : mine?.Shown == true ? false : null;
            setting.Hidden &= byProject;
        }
        settings.ForEach(FollowCondition);
        spec.ResolvedSettings.Clear();
        spec.ResolvedSettings.AddRange(settings);
        Check(spec, settings, declaredSections, sectionsWithFields);
        CheckCooldowns(spec, schema, settings);
        foreach (HeaderPill pill in spec.HeaderPills)
            pill.Tooltip = lang.Text(pill.Declared);
        Currency(spec, schema, settings);

        // 2. Defaults and aliases for the store.
        spec.Defaults = [];
        spec.Aliases.Clear();
        spec.AliasFactors.Clear();
        spec.AliasesShared.Clear();
        foreach (Setting setting in settings)
        {
            if (setting.Kind != "table" && setting.Kind != "action" && setting.Kind != "note")
                spec.Defaults[setting.Key] = setting.Default?.DeepClone() ?? JValue.CreateNull();
            foreach (string alias in setting.Aliases)
            {
                if (!spec.Aliases.ContainsKey(alias))
                    spec.Aliases[alias] = setting.Key;
                else if (spec.Aliases[alias] != setting.Key)
                {
                    // One old key for two settings: both take its value on the move.
                    if (!spec.AliasesShared.TryGetValue(alias, out List<string> more))
                        spec.AliasesShared[alias] = more = [];
                    if (!more.Contains(setting.Key))
                        more.Add(setting.Key);
                }
            }
            foreach (KeyValuePair<string, double> factor in setting.AliasFactors)
                spec.AliasFactors[factor.Key] = factor.Value;
        }
        if (string.IsNullOrEmpty(spec.Version) && !string.IsNullOrEmpty(schema.Version))
            spec.Version = schema.Version;

        // 3. Sender switches exist only when the schema declares them and the game does not hide them: a hidden one,
        // like the Log page's switch, is a setting kept in the file without a field. The Messages and the Log page
        // drew them hidden or not.
        var keys = new HashSet<string>(settings.Select(s => s.Key), StringComparer.Ordinal);
        string Present(string key) => key != null && keys.Contains(key) && !hiddenByGame.Contains(key) ? key : null;
        spec.Senders.UseBot = Present(spec.Senders.UseBot);
        spec.Senders.SendAction = Present(spec.Senders.SendAction);
        spec.Senders.CooldownUseBot = Present(spec.Senders.CooldownUseBot);
        spec.Senders.CooldownSendAction = Present(spec.Senders.CooldownSendAction);
        spec.Senders.NumberSeparator = Present(spec.Senders.NumberSeparator);
        if (spec.Log.WriteLogKey != null && hiddenByGame.Contains(spec.Log.WriteLogKey))
            spec.Log.WriteLogKey = null;
        var senderKeys = new HashSet<string>(new[] { spec.Senders.UseBot, spec.Senders.SendAction, spec.Senders.CooldownUseBot, spec.Senders.CooldownSendAction, spec.Senders.NumberSeparator }.Where(k => k != null), StringComparer.Ordinal);

        // 4. Templates on the messages page become the picker's entries. Their groups are in the window's language,
        // so the cooldown group is looked for in that language too.
        spec.Senders.CooldownGroupShown = lang.Translates ? lang.Text(spec.Senders.CooldownGroup) : null;
        spec.Messages.Clear();
        foreach (Setting setting in settings.Where(s => s.Kind == "template" && s.Page == "messages" && !s.Hidden).OrderBy(s => s.Order))
            spec.Messages.Add(new MessageDef(setting.Group ?? lang.Page("messages") ?? "Messages", setting.Key, setting.Label, setting.Help ?? "", (setting.Placeholders ?? []).ToArray())
            {
                Percent = TokenStyle.IsPercent(setting.PlaceholderStyle ?? spec.PlaceholderStyle),
                LockNote = setting.Argument != null ? Text.T("field.setArgument.why", setting.Argument)
                    : setting.LockReason == null ? null : setting.LockReason.Trim().Length > 0 ? setting.LockReason : Text.T("field.locked")
            });
        if (spec.SampleValues == null)
            spec.SampleValues = ctx => SampleValues(ctx, settings);
        // Set again on every resolve, so a language switch reaches the placeholder chips' tooltips too.
        if (spec.TokenHelp == null || ReferenceEquals(spec.TokenHelp, spec.TokenHelpFromConventions))
            spec.TokenHelp = spec.TokenHelpFromConventions = (key, token) => lang.Placeholder(token);

        // 5. Pages: the spec's order first, then whatever the settings still need, standard pages last.
        var claimed = new HashSet<string>(StringComparer.Ordinal);
        var pageFields = new Dictionary<string, List<Setting>>(StringComparer.Ordinal);
        var pageOrder = new List<SpecPage>();
        // A page's claim on a sender switch waits until the Messages page's entries are known, and with them
        // whether it draws the switch.
        var senderClaims = new List<(SpecPage Page, string Pattern, Setting Setting)>();
        // The page that claims each field before the user's layout has its say: where the game puts it.
        var claimedByWindow = new Dictionary<string, string>(StringComparer.Ordinal);

        void Claim(SpecPage page, Setting setting, List<Setting> mine)
        {
            if (!claimedByWindow.ContainsKey(setting.Key))
                claimedByWindow[setting.Key] = page.Id;
            // The user's layout has the last word: a field the user moved to another page stays there.
            string moved = UserField(setting.Key)?.Page;
            if (moved != null && moved != page.Id)
                return;
            claimed.Add(setting.Key);
            // Where it sits now, for the customise mode's menu and everything else that asks.
            setting.Page = page.Id;
            // A message on another page than Messages is a field like any other.
            FollowCondition(setting);
            mine.Add(setting);
        }

        // The tab of a page that claims a field (T(id, title, fields…)), by page id and key: the first tab that names
        // it. The field it claims is the page's too, after the page's own claims.
        var tabClaims = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (SpecPage page in spec.SpecPages)
        {
            Dictionary<string, string> mineByTab = tabClaims[page.Id] = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (SpecTab tab in page.Tabs.Where(t => !string.IsNullOrEmpty(t.Id)))
                foreach (string pattern in tab.Fields)
                    foreach (Setting setting in Match(pattern, settings))
                        if (!mineByTab.ContainsKey(setting.Key))
                            mineByTab[setting.Key] = tab.Id;
        }

        foreach (SpecPage page in spec.SpecPages)
        {
            pageOrder.Add(page);
            var mine = new List<Setting>();
            IEnumerable<(string Pattern, SpecTab Tab)> claims = page.Fields.Select(pattern => (Pattern: pattern, Tab: (SpecTab)null))
                .Concat(page.Tabs.Where(t => !string.IsNullOrEmpty(t.Id)).SelectMany(t => t.Fields.Select(pattern => (Pattern: pattern, Tab: t))));
            foreach ((string pattern, SpecTab byTab) in claims)
            {
                if (!Match(pattern, settings).Any())
                    spec.Problems.Add(byTab == null ? $"Page '{page.Id}' names '{pattern}', which no setting matches."
                        : $"The tab '{byTab.Id}' of the page '{page.Id}' names '{pattern}', which no setting matches.");
                foreach (Setting setting in Match(pattern, settings).Where(s => !claimed.Contains(s.Key)))
                {
                    if (senderKeys.Contains(setting.Key))
                    {
                        senderClaims.Add((page, pattern, setting));
                        continue;
                    }
                    // The Log page builds its switch whatever a page claims: a second field for the key would have
                    // the last word on save. It stays there.
                    if (setting.Key == spec.Log.WriteLogKey)
                    {
                        if (pattern == setting.Key)
                            spec.Problems.Add($"Page '{page.Id}' names '{pattern}', which the Log page shows; it stays there.");
                        continue;
                    }
                    Claim(page, setting, mine);
                }
            }
            pageFields[page.Id] = mine;
        }

        // A template a page claimed by its key is that page's field, not also an entry of the Messages picker.
        spec.Messages.RemoveAll(m => claimed.Contains(m.Key) && settings.Any(s => s.Key == m.Key && s.Page != "messages"));

        // The sender switches the Messages page draws, as StandardPages.BuildMessages does: the game's while it has
        // entries, the cooldown pair while one of them is in the cooldown group and the bot switch for it is
        // declared. One it does not draw is a field like any other, on its page: a setting the game reads always has
        // one. Those it draws stay there whatever a page claims, since a second field would have the last word on save.
        var drawn = new HashSet<string>(StringComparer.Ordinal);
        if (spec.Messages.Count > 0)
        {
            drawn.UnionWith(new[] { spec.Senders.UseBot, spec.Senders.SendAction, spec.Senders.NumberSeparator }.Where(k => k != null));
            if (spec.Senders.CooldownUseBot != null && spec.Messages.Any(m => spec.Senders.IsCooldownGroup(m.Group)))
                drawn.UnionWith(new[] { spec.Senders.CooldownUseBot, spec.Senders.CooldownSendAction }.Where(k => k != null));
        }
        foreach ((SpecPage page, string pattern, Setting setting) in senderClaims)
        {
            if (drawn.Contains(setting.Key))
            {
                if (pattern == setting.Key)
                    spec.Problems.Add($"Page '{page.Id}' names '{pattern}', which the Messages page shows; it stays there.");
            }
            else if (!claimed.Contains(setting.Key))
                Claim(page, setting, pageFields[page.Id]);
        }
        // The tabs each page can show: those with an id, each id once, none on a page the framework or the host draws.
        var pageTabs = new Dictionary<string, List<SpecTab>>(StringComparer.Ordinal);
        foreach (SpecPage page in spec.SpecPages.Where(p => p.Tabs.Count > 0))
        {
            if (page.Custom || page.Id == "messages" || Array.IndexOf(TrailingPages, page.Id) >= 0)
            {
                string drawnBy = page.Custom ? "the host builds it" : "the framework draws it";
                spec.Problems.Add($"The page '{page.Id}' declares tabs, but {drawnBy}; its tabs are left out.");
                continue;
            }
            var usable = new List<SpecTab>();
            foreach (SpecTab tab in page.Tabs)
            {
                if (string.IsNullOrEmpty(tab.Id))
                {
                    string titled = string.IsNullOrWhiteSpace(tab.Title) ? "" : $" ('{tab.Title.Trim()}')";
                    spec.Problems.Add($"A tab of the page '{page.Id}'{titled} has no id; it is left out. Write T(\"id\", \"Title\").");
                }
                else if (usable.Any(t => t.Id == tab.Id))
                    spec.Problems.Add($"The page '{page.Id}' has two tabs with the id '{tab.Id}'; the second is left out.");
                else
                {
                    if (string.IsNullOrWhiteSpace(tab.Title))
                        spec.Problems.Add($"The tab '{tab.Id}' of the page '{page.Id}' has no title; it shows '{Conventions.Humanize(tab.Id)}'.");
                    usable.Add(tab);
                }
            }
            if (usable.Count > 0)
                pageTabs[page.Id] = usable;
        }
        var declaredTabs = settings.GroupBy(s => s.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Tab, StringComparer.Ordinal);
        // The tab the project puts a field on, on a page with tabs: the first tab that claims it, else the one it names, else the
        // page's first. Null on a page without tabs.
        string DeclaredTabOf(string key, string pageId)
        {
            if (pageId == null || !pageTabs.TryGetValue(pageId, out List<SpecTab> tabs))
                return null;
            if (tabClaims.TryGetValue(pageId, out Dictionary<string, string> byKey) && byKey.TryGetValue(key, out string claimedBy) && tabs.Any(t => t.Id == claimedBy))
                return claimedBy;
            string named = declaredTabs.TryGetValue(key, out string own) ? own : null;
            return named != null && tabs.Any(t => t.Id == named) ? named : tabs[0].Id;
        }
        // The tab it ends up on: the one the user's layout names, where the page has it, else the project's.
        string TabOf(string key, string pageId)
        {
            string byUser = UserField(key)?.Tab;
            return byUser != null && pageId != null && pageTabs.TryGetValue(pageId, out List<SpecTab> tabs) && tabs.Any(t => t.Id == byUser) ? byUser : DeclaredTabOf(key, pageId);
        }
        CheckSplitSections(spec, asDeclared, claimedByWindow, DeclaredTabOf);
        spec.TabOf = DeclaredTabOf;

        foreach (Setting setting in settings.OrderBy(s => s.Order))
        {
            if (claimed.Contains(setting.Key) || (setting.Hidden && !customizing) || drawn.Contains(setting.Key))
                continue;
            if (setting.Key == spec.Log.WriteLogKey)
                continue;
            if (setting.Kind == "template" && setting.Page == "messages")
                continue;
            string pageId = setting.Page;
            if (!pageFields.ContainsKey(pageId))
            {
                pageFields[pageId] = [];
                pageOrder.Add(new SpecPage { Id = pageId });
            }
            pageFields[pageId].Add(setting);
        }
        // The fields the user's layout puts on another page, tab or in another section than the project does: they say
        // nothing about where the project wants a field without an order.
        var movedByUser = new HashSet<string>(StringComparer.Ordinal);
        foreach ((Setting setting, (string Key, string Page, int Order, string Section, bool Hidden) home) in settings.Zip(asDeclared, (s, d) => (s, d)))
        {
            string homePage = claimedByWindow.TryGetValue(setting.Key, out string claimedBy) ? claimedBy : home.Page;
            if (setting.Page != homePage || setting.SectionKey != home.Section || TabOf(setting.Key, homePage) != DeclaredTabOf(setting.Key, homePage))
                movedByUser.Add(setting.Key);
        }
        // The line a field's section shares with others: the user's row, else the one the project declares; "" in the
        // file is a line of its own all the same.
        string RowOf(Setting setting, string tab)
        {
            LayoutSection its = setting.SectionId == null || setting.Page == AboutId ? null : layout?.SectionOf(setting.Page, tab, setting.SectionId);
            return its?.Row ?? (its?.OwnLine == true ? null : spec.DeclaredRowOf(setting.SectionId, setting.Page, tab));
        }
        // What a place among a tab's fields is once they are numbered anew, for the sections that have one of their own.
        var renumbered = new Dictionary<(string Page, string Tab), Func<int, int>>();
        // A field the user never placed on a page the user sorted: by the page the field ends up on, hidden ones
        // included, as the customise mode counts a page's fields; not by what the Messages and Log pages draw.
        foreach (IGrouping<string, Setting> page in settings.Where(s => !drawn.Contains(s.Key) && s.Key != spec.Log.WriteLogKey && !(s.Kind == "template" && s.Page == "messages"))
            .GroupBy(s => s.Page))
            PlaceUnsorted(page.ToList(), placedByUser, movedByUser, declaredOrder, s => TabOf(s.Key, s.Page), s => RowOf(s, TabOf(s.Key, s.Page)),
                (tab, placeOf) => renumbered[(page.Key, tab)] = placeOf);

        // The tab each field ends up on, by the page it ends up on: a field the user moved to another page goes on
        // that page's tab of its name, or its first.
        foreach (Setting setting in settings)
            setting.TabId = null;
        foreach (KeyValuePair<string, List<Setting>> pair in pageFields)
            foreach (Setting setting in pair.Value)
                setting.TabId = TabOf(setting.Key, pair.Key);
        // A tab a field names that the page it is declared on does not have: most likely a slip of the pen.
        foreach (Setting setting in settings.Where(s => s.Tab != null && !s.Hidden && UserField(s.Key)?.Page == null && pageFields.ContainsKey(s.Page ?? "")))
        {
            if (!pageTabs.TryGetValue(setting.Page, out List<SpecTab> tabs))
                spec.Problems.Add($"'{setting.Key}' names the tab '{setting.Tab}', but its page '{setting.Page}' has no tabs; the tab is not read.");
            else if (tabs.All(t => t.Id != setting.Tab))
                spec.Problems.Add($"'{setting.Key}' names the tab '{setting.Tab}', which the page '{setting.Page}' does not have; it shows on the tab '{setting.TabId}'.");
        }
        // A tab no setting is declared on shows nothing: left out, unless it has a preview of its own to offer.
        var declaredOn = new HashSet<(string Page, string Tab)>(asDeclared.Where(s => !s.Hidden)
            .Select(s => { string at = claimedByWindow.TryGetValue(s.Key, out string by) ? by : s.Page ?? "game"; return (at, DeclaredTabOf(s.Key, at)); }));
        foreach (KeyValuePair<string, List<SpecTab>> pair in pageTabs)
            foreach (SpecTab tab in pair.Value.Where(t => t.Preview == null && !declaredOn.Contains((pair.Key, t.Id))))
                spec.Problems.Add($"The tab '{tab.Id}' of the page '{pair.Key}' has no setting on it; it is left out.");

        // A section the user added before its page had tabs goes to those with something in it, an empty one to the first. So
        // does what the file says about one the project puts others into, which may have no field that tells its tab.
        var toTabs = new List<(string Page, string Id, List<string> Tabs)>();
        foreach (KeyValuePair<string, List<SpecTab>> pair in pageTabs.Where(p => layout != null && p.Value.Count > 0))
            foreach (string id in layout.SectionIds(pair.Key, null))
            {
                bool own = layout.SectionOf(pair.Key, id)?.Added == true;
                if (!own && !pair.Value.Any(t => spec.DeclaredHolder(id, pair.Key, t.Id)))
                    continue;
                bool Inside(Setting setting)
                {
                    var passed = new HashSet<string>(StringComparer.Ordinal);
                    for (string at = setting.SectionId; at != null && passed.Add(at); at = layout.SectionOf(pair.Key, setting.TabId, at)?.In ?? spec.DeclaredInsideOf(at, pair.Key, setting.TabId))
                        if (at == id)
                            return true;
                    return false;
                }
                var on = settings.Where(s => s.Page == pair.Key && s.TabId != null && Inside(s)).Select(s => s.TabId).Distinct(StringComparer.Ordinal).ToList();
                if (on.Count == 0 && own)
                    on.Add((pair.Value.Find(t => t.Preview != null || declaredOn.Contains((pair.Key, t.Id))) ?? pair.Value[0]).Id);
                toTabs.Add((pair.Key, id, on));
            }

        // The user's layout for the sections, by the page and the tab each field ended up on: the line a section
        // shares with others and its column there, whether its fields stay in it, and a heading of the user's where the names go into no
        // language of their own. In the customise mode, where every field has its tab and the file is written, what
        // the file says about a section of a page with tabs by the page alone goes to the section of that name on each
        // tab, so that two sections of one name on two tabs are kept apart from then on.
        if (customizing && layout != null)
        {
            foreach ((string page, string id, List<string> tabs) in toTabs)
                layout.SectionToTabs(page, id, tabs);
            foreach (IGrouping<(string Page, string Id), Setting> named in settings.Where(s => s.SectionId != null && s.TabId != null && s.Page != null)
                .GroupBy(s => (s.Page, s.SectionId)))
                layout.SectionToTabs(named.Key.Page, named.Key.Id, named.Select(s => s.TabId));
        }
        foreach (Setting setting in settings)
        {
            LayoutSection its = setting.SectionId == null || setting.Page == AboutId ? null : layout?.SectionOf(setting.Page, setting.TabId, setting.SectionId);
            setting.SectionRow = RowOf(setting, setting.TabId);
            // A row in the file says whether the section stands under another; without one, the project does.
            setting.SectionHalf = its?.Half == true;
            setting.SectionColumn = its?.Column;
            setting.SectionUnder = its?.Under == true || (its?.Row == null && its?.OwnLine != true && spec.DeclaredUnder(setting.SectionId, setting.Page, setting.TabId));
            setting.SectionKeepsFields = setting.SectionId != null
                && (its?.KeepFields ?? spec.KeptSections.Any(k => k.Is(setting.SectionId, setting.Page, setting.TabId)));
            setting.SectionStyle = its?.Style ?? spec.DeclaredStyleOf(setting.SectionId, setting.Page, setting.TabId);
            if (its?.Title != null)
                setting.Section = its.Title;
        }
        // The pinned sections in their places, on the pages drawn from their fields.
        var homes = new List<(string Page, string Tab, string Section, int Order)>();
        foreach ((Setting declared, Setting setting) in schema.Settings.Zip(settings, (d, s) => (d, s)).Where(p => p.d.Section != null))
        {
            string at = claimedByWindow.TryGetValue(setting.Key, out string by) ? by : asDeclared.First(d => d.Key == setting.Key).Page ?? "game";
            homes.Add((at, DeclaredTabOf(setting.Key, at), declared.Section, declaredOrder[setting.Key]));
        }
        foreach (string pageId in pageOrder.Select(p => p.Id).Concat(homes.Select(h => h.Page)).Where(p => p != null).Distinct(StringComparer.Ordinal).ToList())
        {
            if (!TakesPins(pageId) || spec.SpecPages.Any(p => p.Id == pageId && p.Custom))
                continue;
            List<string> tabs = pageTabs.TryGetValue(pageId, out List<SpecTab> has) ? has.Select(t => t.Id).ToList() : [null];
            var onPage = settings.Where(s => s.Page == pageId && !drawn.Contains(s.Key) && s.Key != spec.Log.WriteLogKey).ToList();
            foreach (string tab in tabs)
            {
                var sections = (layout?.SectionIds(pageId, tab) ?? []).Concat(toTabs.Where(t => t.Page == pageId && t.Tabs.Contains(tab)).Select(t => t.Id))
                    .Distinct(StringComparer.Ordinal).ToList();
                Func<int, int> placeOf = renumbered.TryGetValue((pageId, tab), out Func<int, int> moved) ? moved : order => order;
                foreach (Setting stub in Pinned(spec, layout, lang, pageId, tab, onPage.Where(s => TabOf(s.Key, pageId) == tab), homes, s => RowOf(s, tab), customizing ? null : hiddenByGame,
                    sections, placeOf, KeyOf))
                {
                    spec.ResolvedSettings.Add(stub);
                    if (!pageFields.TryGetValue(pageId, out List<Setting> shown))
                    {
                        pageFields[pageId] = shown = [];
                        if (pageOrder.All(p => p.Id != pageId))
                            pageOrder.Add(new SpecPage { Id = pageId });
                    }
                    shown.Add(stub);
                }
            }
        }

        // Standard pages the spec did not name: messages when there are templates, help when there are help
        // sections, custom triggers or methods to list, about always.
        if (spec.Messages.Count > 0 && pageOrder.All(p => p.Id != "messages"))
            pageOrder.Add(new SpecPage { Id = "messages" });
        if ((spec.Help.Count > 0 || spec.Triggers.Count > 0 || spec.Methods.Count > 0) && pageOrder.All(p => p.Id != "help"))
            pageOrder.Add(new SpecPage { Id = "help" });
        if (pageOrder.All(p => p.Id != "about"))
            pageOrder.Add(new SpecPage { Id = "about", Bottom = true });
        // Streamer.bot's log comes with its declaration (.StreamerBotLog(...)); naming "sblog" among the pages only
        // gives it a title or an icon of its own. Named without the declaration, it has nothing to show.
        if (spec.SbLog.Declared && pageOrder.All(p => p.Id != "sblog"))
            pageOrder.Add(new SpecPage { Id = "sblog", Bottom = true });
        else if (!spec.SbLog.Declared && pageOrder.Any(p => p.Id == "sblog"))
        {
            spec.Problems.Add("The window names the page 'sblog', but declares no Streamer.bot log: the page is left out. Add .StreamerBotLog(\"[My Project\") to the window.");
            pageOrder.RemoveAll(p => p.Id == "sblog");
        }
        // The Log page comes only where the window names it: a log declared with its folder and files (what the
        // settings action reads it by) but without the page has none, and its switch no field.
        if (!string.IsNullOrEmpty(spec.Log.Folder) && !string.IsNullOrEmpty(spec.Log.Files) && pageOrder.All(p => p.Id != "log"))
        {
            string noSwitch = string.IsNullOrEmpty(spec.Log.WriteLogKey) ? "" : $", and '{spec.Log.WriteLogKey}' has no switch";
            spec.Problems.Add($"The window declares a log, but its pages do not name 'log': there is no Log page{noSwitch}. Add \"log\" to the pages.");
        }

        // Pages the spec did not order: by convention order, trailing standard pages last.
        var explicitIds = new HashSet<string>(spec.SpecPages.Select(p => p.Id), StringComparer.Ordinal);
        int Rank(SpecPage p)
        {
            int trailing = Array.IndexOf(TrailingPages, p.Id);
            if (trailing >= 0)
                return 10000 + trailing;
            // A page of the game's own at the foot of the rail goes above Help, Log and About.
            if (p.Bottom)
                return 9000 + Math.Max(0, spec.SpecPages.FindIndex(x => x.Id == p.Id));
            if (explicitIds.Contains(p.Id))
                return spec.SpecPages.FindIndex(x => x.Id == p.Id);
            return 1000 + (conventions.Pages.TryGetValue(p.Id, out PageConvention c) ? c.Order : 500);
        }
        // Pages the user put in order come first, in that order; the rest follow by rank. The customise mode
        // writes an order for every page in the top group, so a drag never mixes the two.
        int? UserOrder(SpecPage p) => Array.IndexOf(TrailingPages, p.Id) >= 0 || p.Bottom ? null : layout?.Page(p.Id)?.Order;
        pageOrder = pageOrder.OrderBy(p => UserOrder(p).HasValue ? 0 : 1).ThenBy(p => UserOrder(p) ?? 0).ThenBy(Rank).ToList();

        // The groups of pages in the rail: a group sits where the first of its pages does, with all its pages under
        // its heading; a page in no group stays where the order above puts it.
        var groupOf = new Dictionary<string, string>(StringComparer.Ordinal);
        var declaredIn = new Dictionary<string, string>(StringComparer.Ordinal);
        pageOrder = Grouped(spec, pageOrder, layout, lang, UserOrder, groupOf, declaredIn);

        spec.Pages.Clear();
        foreach (SpecPage page in pageOrder)
        {
            LayoutPage userPage = page.Id == AboutId ? null : layout?.Page(page.Id);
            bool hidden = userPage?.Hidden == true;
            if (hidden && !customizing)
                continue;
            // The conventions' title for the id where it is a translation: a language without page titles of its own
            // has the English ones, which never replace what the game titled the page itself (as with a key's label).
            string idTitle = lang.Page(page.Id);
            if (page.Title != null && idTitle == Conventions.Default.Lang.Page(page.Id))
                idTitle = null;
            string title = userPage?.Title
                ?? (lang.Translates ? lang.OwnPage(page.Id) ?? lang.TextOrNull(page.Title) ?? idTitle ?? page.Title : page.Title ?? lang.Page(page.Id))
                ?? Conventions.Humanize(page.Id);
            string icon = userPage?.Icon != null ? IconGlyph(userPage.Icon) : page.Icon != null ? IconGlyph(page.Icon) : conventions.Pages.TryGetValue(page.Id, out PageConvention c) ? IconGlyph(c.Icon) : "•";
            if (page.Icon != null && UnknownIcon(page.Icon))
                spec.Problems.Add($"The page '{page.Id}' has the icon '{page.Icon}', which the framework does not know; it shows a dot. An emoji works, or one of gear, dice, coins, clock, shield, chat, trophy, monitor, list, book, info, cards, chart, gift.");
            // Help, Log and About sit in their own group at the bottom of the rail, apart from the settings pages.
            bool bottom = page.Bottom || Array.IndexOf(TrailingPages, page.Id) >= 0;
            List<Setting> fields = pageFields.TryGetValue(page.Id, out List<Setting> list) ? list : [];

            // A page the window names by its id alone that no setting is on and that is no standard page: an empty
            // page in the rail, and most likely a slip of the pen ("mesages").
            if (page.Title == null && page.Icon == null && page.Fields.Count == 0 && fields.Count == 0 && !page.Custom
                && explicitIds.Contains(page.Id) && page.Id != "messages" && Array.IndexOf(TrailingPages, page.Id) < 0
                && !settings.Any(s => s.Page == page.Id))
                spec.Problems.Add($"The window names the page '{page.Id}', which has no title and no setting on it; it shows empty. The standard pages are messages, log, sblog, help and about.");

            Func<PageContext, System.Windows.UIElement> build;
            if (page.Custom && !spec.HostBuildsPages)
            {
                string withFields = fields.Count > 0 ? ", and with it " + string.Join(", ", fields.Select(f => $"'{f.Key}'")) : "";
                spec.Problems.Add($"The page '{page.Id}' is marked custom, but a settings action builds no pages of its own: the page is left out{withFields}.");
            }
            if (page.Custom)
                build = null;
            else if (page.Id == "messages")
                build = StandardPages.BuildMessages;
            else if (page.Id == "log")
                build = StandardPages.BuildLog;
            else if (page.Id == "sblog")
                build = StandardPages.BuildStreamerBotLog;
            else if (page.Id == "help")
                build = StandardPages.BuildHelp;
            else if (page.Id == "about")
            {
                // Switches without a section go under the page's own, the other fields above it.
                var switches = fields.Where(Customize.AboutSwitch).ToList();
                fields = fields.Except(switches).ToList();
                build = ctx => StandardPages.BuildAbout(ctx, switches);
            }
            else
            {
                List<Setting> captured = fields;
                string pageId = page.Id;
                build = ctx => SchemaPage.Build(ctx, captured, pageId);
            }
            // Tabs and a preview button: a declared text each, in the window's language through the project's texts.
            SpecPreview Worded(SpecPreview declared) => declared == null ? null : new SpecPreview
            {
                Name = declared.Name,
                Title = lang.Translates ? lang.Text(declared.Title) : declared.Title,
                Help = lang.Translates ? lang.Text(declared.Help) : declared.Help
            };
            SpecPreview pagePreview = page.Custom || page.Id == "messages" || Array.IndexOf(TrailingPages, page.Id) >= 0 ? null : Worded(page.Preview);
            if (page.Preview != null && pagePreview == null)
            {
                string drawnBy = page.Custom ? "the host builds it" : "the framework draws it";
                spec.Problems.Add($"The page '{page.Id}' declares a preview, but {drawnBy}; the preview is left out.");
            }
            List<PageTab> shownTabs = [], allTabs = [];
            if (pageTabs.TryGetValue(page.Id, out List<SpecTab> declaredTabList))
                foreach (SpecTab tab in declaredTabList)
                {
                    string tabTitle = string.IsNullOrWhiteSpace(tab.Title) ? Conventions.Humanize(tab.Id) : lang.Translates ? lang.Text(tab.Title) : tab.Title;
                    var pageTab = new PageTab { Id = tab.Id, Title = tabTitle, Preview = Worded(tab.Preview) ?? pagePreview };
                    allTabs.Add(pageTab);
                    // A tab nothing ends up on (in the customise mode as well) shows only for a preview of its own.
                    if (tab.Preview != null || fields.Any(f => f.TabId == tab.Id))
                        shownTabs.Add(pageTab);
                }
            // The About page is the framework's own, its watermark with it: tabs would put a page of fields in its place.
            if (page.Id == "about" && shownTabs.Count > 0)
            {
                spec.Problems.Add("The page 'about' declares tabs, but the framework draws it; the tabs are left out.");
                shownTabs.Clear();
            }
            if (shownTabs.Count > 0 || pagePreview != null)
            {
                List<Setting> captured = fields;
                string pageId = page.Id;
                List<PageTab> tabs = shownTabs;
                SpecPreview preview = pagePreview;
                build = ctx => SchemaPage.Build(ctx, captured, pageId, tabs, preview);
            }
            // Fields the spec put on a standard page sit above its own content.
            if (build != null && fields.Count > 0 && (page.Id == "messages" || page.Id == "log" || page.Id == "sblog" || page.Id == "help" || page.Id == "about"))
            {
                Func<PageContext, UIElement> inner = build;
                List<Setting> captured = fields;
                build = ctx => SchemaPage.Prepend(ctx, captured, inner(ctx));
            }
            var pageSpec = new PageSpec(page.Id, title, icon, build, bottom)
            {
                Hidden = hidden,
                Group = groupOf.TryGetValue(page.Id, out string inGroup) ? inGroup : null,
                DeclaredGroup = declaredIn.TryGetValue(page.Id, out string declaredGroup) ? declaredGroup : null,
                Preview = pagePreview
            };
            pageSpec.Tabs.AddRange(shownTabs);
            if (page.Id != "about")
                pageSpec.AllTabs.AddRange(allTabs);
            spec.Pages.Add(pageSpec);
        }
    }

    /// <summary>Where on a line the user's layout puts a field: its row, its width and its place there.</summary>
    internal static void PutOnLine(Setting setting, LayoutField mine)
    {
        // "" is a line of its own: a row nobody else names.
        setting.Row = mine.Row == null ? setting.DeclaredRow : mine.Row.Length == 0 ? $"~{setting.Key}" : mine.Row;
        setting.Half = mine.Half;
        setting.FullWidth = mine.FullWidth;
        // Half the width on the right is the second of two places. A number no line has is none.
        setting.Cells = mine.Columns is >= 2 and <= SchemaPage.MostCells ? mine.Columns : mine.Columns == null && mine.Half && mine.Column == 1 ? 2 : null;
        setting.Cell = setting.Cells is int cells ? Math.Max(0, Math.Min(mine.Column ?? 0, cells - 1)) : 0;
    }

    /// <summary>The key of what stands for a section without fields, which no setting has.</summary>
    internal static string PlaceKey(string pageId, string tab, string id) => $"~{LayoutFile.SectionsOf(pageId, tab)}/{id}";

    /// <summary>Whether sections can be pinned on a page, and added: one the window draws from its fields.</summary>
    internal static bool TakesPins(string pageId) => pageId != "messages" && Array.IndexOf(TrailingPages, pageId) < 0;

    /// <summary>Puts the pinned sections of one tab (<paramref name="tab"/> null: of a page without tabs) in their places,
    /// by a new order for its fields, hidden ones included, so that a line counts the same in the customise mode and out of
    /// it; and those in a section the user added right behind that one. Nothing changes on a tab with neither. <paramref name="hiddenByProject"/>: the fields the project hides, null in
    /// the customise mode. Returns what stands for the pinned sections there that have no field to show, which stay all the
    /// same, and for those the user added. <paramref name="sections"/>: those the file has an entry for there.
    /// <paramref name="placeOf"/>: what the place the file gives a section is among the fields as they are numbered now.
    /// <paramref name="keyOf"/>: what a section is known by (<see cref="Setting.SectionKey"/>).</summary>
    private static List<Setting> Pinned(WindowSpec spec, LayoutFile layout, Lang lang, string pageId, string tab, IEnumerable<Setting> fields,
        List<(string Page, string Tab, string Section, int Order)> homes, Func<Setting, string> rowOf, HashSet<string> hiddenByProject,
        List<string> sections, Func<int, int> placeOf, Func<string, string> keyOf)
    {
        var here = fields.OrderBy(s => s.Order).ToList();
        foreach (Setting field in here)
            field.TabId = tab;
        LayoutSection Its(string id) => layout?.SectionOf(pageId, tab, id);
        var homesHere = homes.Where(h => h.Page == pageId && h.Tab == tab).ToList();
        // What the section of a field is like goes for one that names none and stands behind it.
        static void Join(Setting field, Setting first)
        {
            field.Section = first.Section;
            field.SectionRow = first.SectionRow;
            field.SectionUnder = first.SectionUnder;
            field.SectionHalf = first.SectionHalf;
            field.SectionKeepsFields = first.SectionKeepsFields;
        }
        // Where the project puts sections into others, their fields move up behind that one's place: a field that names no
        // section stays with the one it is declared behind.
        if (here.Any(s => spec.DeclaredInsideOf(s.SectionId, pageId, tab) != null))
            foreach (SectionRun run in SchemaPage.Runs(here).Where(r => r.Id != null))
                foreach (Setting field in run.Fields.Where(f => f.Section == null))
                {
                    Join(field, run.Fields[0]);
                    (field.SectionId, field.SectionKey) = (run.Id, run.Fields[0].SectionKey);
                }
        // The sections the user added here, each with a place of its own whether it has fields or not, and what stands
        // in them: a section in one that is not there, or in itself by way of others, stands on the page.
        var added = new HashSet<string>(sections.Where(id => Its(id)?.Added == true), StringComparer.Ordinal);
        bool Given(string id) => spec.DeclaredHolder(id, pageId, tab);
        // Those the project puts others into here, by the place of the first declared in them.
        var holders = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach ((string _, string _, string section, int order) in homesHere)
        {
            var passed = new HashSet<string>(StringComparer.Ordinal) { section };
            for (string at = spec.DeclaredInsideOf(section, pageId, tab); at != null && passed.Add(at); at = spec.DeclaredInsideOf(at, pageId, tab))
                holders[at] = holders.TryGetValue(at, out int known) ? Math.Min(known, order) : order;
        }
        // The sections with a field here, and those that stay without one.
        var there = new HashSet<string>(here.Select(s => s.SectionId).Where(id => id != null).Concat(added)
            .Concat(homesHere.Select(h => h.Section).Concat(holders.Keys).Concat(sections).Where(id => PinOf(id) != null)), StringComparer.Ordinal);
        // Where the file does not say what a section stands in, the project does. Not for one the user pinned, or put on a
        // line with one that stands elsewhere, before the project had it so: the mode names the section around those.
        string Alone(string id) => Its(id)?.In ?? (Its(id)?.Pin != null && PinOf(id) != null ? null : spec.DeclaredInsideOf(id, pageId, tab));
        string Around(string id)
        {
            LayoutSection its = Its(id);
            string around = Alone(id);
            bool beside = its?.In == null && its?.Row != null && there.Any(other => other != id && Its(other)?.Row == its.Row && Alone(other) != around);
            return beside ? null : around;
        }
        // One the project puts others into is there as long as it has a field or a section in it.
        foreach (string id in there.ToList())
        {
            var passed = new HashSet<string>(StringComparer.Ordinal);
            for (string at = id; at != null && passed.Add(at); at = Around(at))
                if (Given(at))
                    added.Add(at);
                else if (at != id && !added.Contains(at))
                    break;
        }
        string HolderOf(string id) => Around(id) is string holder && holder != id && added.Contains(holder) ? holder : null;
        string InOf(string id)
        {
            var passed = new HashSet<string>(StringComparer.Ordinal);
            for (string holder = HolderOf(id); holder != null && passed.Add(holder); holder = HolderOf(holder))
                if (holder == id)
                    return null;
            return HolderOf(id);
        }
        bool Keeps(string id) => Its(id)?.KeepFields ?? spec.KeptSections.Any(k => k.Is(id, pageId, tab));
        // Those around a section that keep what is in them, from the inside out.
        string KeptIn(string id)
        {
            var keepers = new List<string>();
            for (string holder = InOf(id); holder != null; holder = InOf(holder))
                if (Keeps(holder))
                    keepers.Add(holder);
            return keepers.Count == 0 ? null : string.Join("\n", keepers);
        }
        string PinOf(string id)
        {
            string pin = Its(id)?.Pin?.Trim().ToLowerInvariant() ?? spec.DeclaredPinOf(id, pageId, tab);
            return Array.IndexOf(PinnedSection.Places, pin) >= 0 ? pin : null;
        }
        void Fill(Setting setting, string id)
        {
            LayoutSection its = Its(id);
            setting.SectionId = id;
            setting.SectionKey = keyOf(id);
            setting.SectionAdded = added.Contains(id);
            setting.SectionGiven = setting.SectionAdded && Given(id);
            setting.SectionFramed = setting.SectionAdded && its?.Frame == true;
            setting.SectionPin = PinOf(id);
            setting.SectionAt = its?.At;
            setting.SectionColumn = its?.Column;
            setting.SectionColumns = its?.Columns;
            setting.SectionDepth = its?.Depth;
            setting.SectionStyle = its?.Style ?? spec.DeclaredStyleOf(id, pageId, tab);
        }
        Setting Stub(string id, string title, int order)
        {
            LayoutSection its = Its(id);
            var stub = new Setting
            {
                Key = PlaceKey(pageId, tab, id),
                Kind = "note",
                Label = title,
                Stub = true,
                Page = pageId,
                TabId = tab,
                Section = title,
                SectionId = id,
                Order = order,
                SectionHalf = its?.Half == true,
                SectionUnder = its?.Under == true || (its?.Row == null && its?.OwnLine != true && spec.DeclaredUnder(id, pageId, tab)),
                SectionKeepsFields = Keeps(id),
                SectionShowWhen = spec.SectionConditions.TryGetValue(id, out string condition) ? condition : null
            };
            stub.SectionRow = rowOf(stub);
            Fill(stub, id);
            return stub;
        }

        // The fields of a section and of those that stand in it.
        IEnumerable<Setting> Within(string id)
        {
            bool Holds(string section)
            {
                for (string at = section; at != null; at = InOf(at))
                    if (at == id)
                        return true;
                return false;
            }
            return here.Where(s => s.SectionId != null && Holds(s.SectionId));
        }

        // The sections without a field: pinned ones, and those the customise mode kept a place for.
        var places = new List<(int Place, Setting Stub)>();
        foreach (string id in homesHere.Select(h => h.Section).Concat(sections).Concat(added).Distinct(StringComparer.Ordinal).ToList())
        {
            int? order = Its(id)?.Order;
            if (!added.Contains(id) && (here.Any(s => s.SectionId == id) || (PinOf(id) == null && order == null)))
                continue;
            int place = order ?? (Given(id) ? Within(id).Select(s => (int?)s.Order).Min() ?? (holders.TryGetValue(id, out int home) ? home : null) : null) ?? (homesHere.Any(h => h.Section == id) ? homesHere.Where(h => h.Section == id).Min(h => h.Order) : int.MaxValue);
            places.Add((place, Stub(id, Its(id)?.Title ?? (lang.Translates ? lang.Section(id) : id), order is int own ? placeOf(own) : place)));
        }
        // Two with no field left between them keep the order they had.
        var stubs = places.OrderBy(p => p.Place).Select(p => p.Stub).ToList();
        if (added.Count == 0 && stubs.All(s => s.SectionPin == null) && here.All(s => s.SectionId == null || PinOf(s.SectionId) == null))
            return [];
        foreach (Setting field in here.Where(s => s.SectionId != null))
            Fill(field, field.SectionId);
        // One the user added stands where its own place is, its fields behind that.
        if (added.Count > 0)
        {
            ILookup<string, Setting> its = here.Where(s => s.SectionAdded).ToLookup(s => s.SectionId);
            int at = 0;
            foreach (Setting setting in stubs.Concat(here).OrderBy(s => s.Order).ToList())
            {
                if (setting.SectionAdded && !setting.Stub)
                    continue;
                setting.Order = at++;
                foreach (Setting field in setting.SectionAdded ? its[setting.SectionId] : [])
                    field.Order = at++;
            }
        }
        List<SectionRun> Runs() => SchemaPage.Runs(stubs.Concat(here).OrderBy(s => s.Order));
        // Without its pin and without a field a section is gone, unless the user added it.
        var loose = new HashSet<string>(Runs().Where(r => !r.Held && !r.Added).Select(r => r.Id).Where(id => id != null), StringComparer.Ordinal);
        stubs.RemoveAll(s => loose.Contains(s.SectionId));
        List<SectionRun> runs = Runs();
        foreach (SectionRun run in runs)
            foreach (Setting field in run.Fields.Where(f => f.Section == null))
            {
                // A field that names no section is in the one before it, or before every heading: said outright, as the
                // sections change places.
                if (run.Id == null)
                {
                    field.Headless = true;
                    continue;
                }
                Join(field, run.Fields[0]);
                Fill(field, run.Id);
            }
        // Each field knows its section now: those that stand in another one get lines of their own there.
        if (added.Count > 0)
        {
            foreach (Setting setting in stubs.Concat(here).Where(s => s.SectionId != null))
                (setting.SectionIn, setting.SectionKeptIn) = (InOf(setting.SectionId), KeptIn(setting.SectionId));
            runs = Runs();
        }
        // Told from all fields, so a pinned section is as wide with the one beside it hidden.
        void Hold(Setting setting, SectionRun run) => (setting.SectionColumn, setting.SectionColumns, setting.SectionDepth) = (run.Column, run.Columns, run.Depth);
        foreach (SectionRun run in runs.Where(r => r.Held))
            foreach (Setting field in run.Fields)
                Hold(field, run);
        int next = 0;
        var arranged = runs.GroupBy(r => r.In).SelectMany(space => SchemaPage.Arrange(space.GroupBy(r => r.Line).Select(l => l.ToList()).ToList())).SelectMany(l => l).ToList();
        foreach (SectionRun run in SchemaPage.Reading(arranged))
        {
            foreach (Setting field in run.Fields)
                field.Order = next++ * 10;
            // Outside the customise mode, which shows hidden fields: with every field of it hidden by the user, the
            // heading stays. A section the project hides does not show.
            if (hiddenByProject != null && run.Held && run.Id != null && run.Fields.All(f => f.Hidden) && run.Fields.Any(f => !f.Stub && !hiddenByProject.Contains(f.Key)))
            {
                Setting stub = Stub(run.Id, run.Title, run.Fields[0].Order);
                stub.SectionIn = run.In;
                Hold(stub, run);
                stubs.Add(stub);
            }
        }
        // Out of the mode, one the user added shows once something in it does, and while it is pinned, as every pinned one.
        if (hiddenByProject != null)
        {
            bool Shows(string id) => stubs.Concat(here).Any(s => (s.SectionId == id && !s.Hidden && (!s.Stub || s.SectionPin != null)) || (s.SectionIn == id && Shows(s.SectionId)));
            // Pinned, one the project puts others into goes all the same where the project hides all that is in it.
            bool Withheld(Setting stub) => stub.SectionGiven && Within(stub.SectionId).Any() && Within(stub.SectionId).All(s => s.Hidden && hiddenByProject.Contains(s.Key));
            stubs.RemoveAll(s => s.SectionAdded && (!Shows(s.SectionId) || Withheld(s)));
        }
        return stubs;
    }

    /// <summary>The pages in the rail's order with the window's groups (<see cref="WindowSpec.Groups"/>): each group
    /// where the first of its pages sits in <paramref name="pageOrder"/>, its pages together in the order the group
    /// names them (the user's order first, where the customise mode wrote one); a page in no group where it was; the
    /// pages at the foot last, in no group. The user's layout moves a page into another group or out of every group
    /// (<c>pages.&lt;id&gt;.group</c>) and renames a heading (<c>groups.&lt;id&gt;.title</c>). What a declaration gets
    /// wrong is named among the problems. Fills <see cref="WindowSpec.RailGroups"/>, and for every page in a group
    /// <paramref name="groupOf"/> (after the layout) and <paramref name="declaredIn"/> (as declared).</summary>
    private static List<SpecPage> Grouped(WindowSpec spec, List<SpecPage> pageOrder, LayoutFile layout, Lang lang, Func<SpecPage, int?> userOrder,
        Dictionary<string, string> groupOf, Dictionary<string, string> declaredIn)
    {
        spec.RailGroups.Clear();
        if (spec.Groups.Count == 0)
            return pageOrder;
        bool AtFoot(SpecPage p) => p.Bottom || Array.IndexOf(TrailingPages, p.Id) >= 0;
        var byId = new Dictionary<string, SpecPage>(StringComparer.Ordinal);
        foreach (SpecPage page in pageOrder)
            if (page.Id != null && !byId.ContainsKey(page.Id))
                byId[page.Id] = page;

        // The pages each group names, in its order, as far as they can be its pages.
        var named = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (PageGroup group in spec.Groups)
        {
            string id = (group.Id ?? "").Trim();
            if (id.Length == 0)
            {
                string titled = string.IsNullOrWhiteSpace(group.Title) ? "" : $" ('{group.Title.Trim()}')";
                spec.Problems.Add($"A group of pages{titled} has no id; it is left out, and its pages stay in no group. Write Group(\"id\", \"Title\", pages…).");
                continue;
            }
            if (named.ContainsKey(id))
            {
                spec.Problems.Add($"Two groups of pages have the id '{id}'; the second is left out, and its pages stay where they are.");
                continue;
            }
            if (string.IsNullOrWhiteSpace(group.Title))
                spec.Problems.Add($"The group '{id}' has no title; its heading shows '{Conventions.Humanize(id)}'.");
            List<string> pages = named[id] = [];
            foreach (string pageId in group.Pages)
            {
                if (pageId == null || !byId.TryGetValue(pageId, out SpecPage page))
                    spec.Problems.Add($"The group '{id}' names the page '{pageId}', which the window does not have.");
                else if (AtFoot(page))
                    spec.Problems.Add($"The group '{id}' names the page '{pageId}', which sits at the foot of the rail; it stays there, in no group.");
                else if (declaredIn.TryGetValue(pageId, out string other))
                {
                    if (other != id)
                        spec.Problems.Add($"The groups '{other}' and '{id}' both name the page '{pageId}'; it stays in '{other}'.");
                }
                else
                {
                    declaredIn[pageId] = id;
                    pages.Add(pageId);
                }
            }
            // A declared text, like a section's name: in another language through the project's texts. The user's
            // name for the heading has the last word.
            string title = string.IsNullOrWhiteSpace(group.Title) ? Conventions.Humanize(id) : lang.Translates ? lang.Text(group.Title) : group.Title;
            if (lang.Translates)
                title = lang.Group(id) ?? title;
            spec.RailGroups.Add(new PageGroup { Id = id, Title = layout?.Group(id)?.Title ?? title });
        }

        var top = pageOrder.Where(p => !AtFoot(p)).ToList();
        foreach (SpecPage page in top)
        {
            // "" is out of every group; a group the window no longer has is as if the user had said nothing.
            string mine = layout?.Page(page.Id)?.Group;
            if (mine != null && mine.Length > 0 && !named.ContainsKey(mine))
                mine = null;
            string group = mine ?? (declaredIn.TryGetValue(page.Id, out string declared) ? declared : null);
            if (!string.IsNullOrEmpty(group))
                groupOf[page.Id] = group;
        }
        int NamedAt(SpecPage p)
        {
            int at = named[groupOf[p.Id]].IndexOf(p.Id);
            return at < 0 ? int.MaxValue : at;
        }
        var members = top.Where(p => groupOf.ContainsKey(p.Id)).GroupBy(p => groupOf[p.Id], StringComparer.Ordinal).ToDictionary(g => g.Key,
            g => g.OrderBy(p => userOrder(p).HasValue ? 0 : 1).ThenBy(p => userOrder(p) ?? 0).ThenBy(NamedAt).ToList(), StringComparer.Ordinal);

        var rail = new List<SpecPage>();
        var placed = new HashSet<string>(StringComparer.Ordinal);
        foreach (SpecPage page in top)
        {
            if (!groupOf.TryGetValue(page.Id, out string group))
                rail.Add(page);
            else if (placed.Add(group))
                rail.AddRange(members[group]);
        }
        rail.AddRange(pageOrder.Where(AtFoot));
        foreach (PageGroup group in spec.RailGroups)
            if (members.TryGetValue(group.Id, out List<SpecPage> its))
                group.Pages.AddRange(its.Select(p => p.Id));
        return rail;
    }

    private static readonly HashSet<string> Kinds = new(StringComparer.Ordinal)
    {
        "bool", "int", "long", "duration", "double", "percent", "options", "namelist", "grouplist", "colour", "color",
        "path", "emote", "slider", "note", "text", "string", "template", "action", "table", "list", "multi", "time", "country"
    };

    private static readonly string[] PlatformNames = ["twitch", "youtube", "kick"];

    // "a slider", "an options field": the kind a declaration's mistake is named with.
    private static string Article(string kind)
    {
        kind = string.IsNullOrEmpty(kind) ? "text" : kind;
        string article = "aeiou".IndexOf(kind[0]) >= 0 ? "an " : "a ";
        return $"{article}{kind} field";
    }

    /// <summary>A dropdown's <c>shows</c> becomes a <c>showWhen</c> on every field it names: shown while one of the
    /// options naming it is picked. A field that has a condition already gets this one on top (both must hold).</summary>
    private static void Shows(WindowSpec spec, List<Setting> settings)
    {
        var byKey = settings.GroupBy(s => s.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        // Field -> dropdown -> values.
        var gathered = new Dictionary<string, Dictionary<string, List<string>>>(StringComparer.Ordinal);
        foreach (Setting dropdown in settings.Where(s => s.Shows != null))
            foreach (KeyValuePair<string, List<string>> option in dropdown.Shows)
                foreach (string key in option.Value)
                {
                    if (!byKey.ContainsKey(key))
                    {
                        spec.Problems.Add($"'{dropdown.Key}' shows '{key}' with '{option.Key}', which is not a setting.");
                        continue;
                    }
                    if (!gathered.TryGetValue(key, out Dictionary<string, List<string>> gates))
                        gathered[key] = gates = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                    if (!gates.TryGetValue(dropdown.Key, out List<string> values))
                        gates[dropdown.Key] = values = [];
                    if (!values.Contains(option.Key))
                        values.Add(option.Key);
                }
        foreach (KeyValuePair<string, Dictionary<string, List<string>>> entry in gathered)
        {
            Setting field = byKey[entry.Key];
            var conditions = entry.Value.Select(g => $"{g.Key}={string.Join("|", g.Value)}").ToList();
            if (!string.IsNullOrWhiteSpace(field.ShowWhen))
                conditions.Insert(0, field.ShowWhen);
            field.ShowWhen = string.Join(" && ", conditions);
        }
    }

    /// <summary>A condition's gates are settings, and a dropdown's wanted values are among its options.</summary>
    private static void CheckCondition(WindowSpec spec, Dictionary<string, Setting> byKey, string owner, string what, string condition)
    {
        string text = (condition ?? "").Trim();
        // "hide:" in front of a requirement hid the field instead of greying it, until showWhen did the same.
        if (text.StartsWith("hide:", StringComparison.OrdinalIgnoreCase))
        {
            spec.Problems.Add($"{owner} {what} '{text}': 'hide:' in front of a requirement is no longer read, and the field always shows. Hide it with showWhen: \"{text.Substring(5).Trim()}\".");
            return;
        }
        foreach (Requirement.Part part in Requirement.Parse(text))
        {
            if (part.Op != null && part.Key.StartsWith("!", StringComparison.Ordinal))
            {
                // "!mode=free" reads as a key "!mode", which no field has, so it would always hold.
                string bare = part.Key.TrimStart('!').Trim();
                string joined = string.Join("|", part.Values);
                string flipped = part.Op == "=" ? "!=" : part.Op == "!=" ? "=" : part.Op;
                string otherWay = part.Op == "=" || part.Op == "!=" ? "" : " the other way round";
                spec.Problems.Add($"{owner} {what} '{part.Key}{part.Op}{joined}': a '!' goes only in front of a key on its own; write '{bare}{flipped}{joined}'{otherWay}.");
                continue;
            }
            string key = part.Key.TrimStart('!').Trim();
            // A gate on an action of Streamer.bot: the window has to watch it, and it is on, off or missing.
            if (Requirement.ActionOf(key) is string watched)
            {
                if (!spec.Actions.Any(a => string.Equals(a.Name, watched, StringComparison.Ordinal)))
                    spec.Problems.Add($"{owner} {what} '{key}', but the window watches no action named '{watched}' (UiWindow.Actions, or \"actions\" in the schema); the condition always holds.");
                else if (part.Op != null && part.Op != "=" && part.Op != "!=")
                    spec.Problems.Add($"{owner} {what} '{key}{part.Op}{string.Join("|", part.Values)}': an action is on, off or missing; write '{key}=off' or '{key}!=on'.");
                else
                    foreach (string value in part.Values)
                        if (value != ActionWatch.On && value != ActionWatch.Off && value != ActionWatch.Missing)
                            spec.Problems.Add($"{owner} {what} '{key}{part.Op}{value}', but an action is on, off or missing, never '{value}'.");
                continue;
            }
            if (!byKey.TryGetValue(key, out Setting gate))
            {
                spec.Problems.Add($"{owner} {what} '{key}', which is not a setting.");
                continue;
            }
            // A dropdown the project names the options of (optionsFrom) may hold what it declares no option for.
            if ((part.Op == "=" || part.Op == "!=") && gate.Options != null && gate.Options.Count > 0 && (gate.Kind == "slider" || gate.Kind == "multi" || (gate.Kind == "options" && gate.OptionsFrom == null)))
                foreach (string value in part.Values)
                    if (!gate.Options.Any(o => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase)))
                        spec.Problems.Add($"{owner} {what} '{key}={value}', but '{key}' has no option '{value}'.");
            // <, <=, >, >= compare numbers: against text, or on a field that holds none, they never hold.
            if (part.Op != null && part.Op != "=" && part.Op != "!=")
            {
                string wanted = part.Values.FirstOrDefault() ?? "";
                if (!FieldBinding.TryParseInvariantDouble(wanted, out _))
                    spec.Problems.Add($"{owner} {what} '{key}{part.Op}{wanted}', but '{wanted}' is no number; such a comparison never holds.");
                else if (!HoldsNumber(gate))
                    spec.Problems.Add($"{owner} {what} '{key}{part.Op}{wanted}', but '{key}' holds no number; such a comparison never holds.");
            }
        }
    }

    /// <summary>Whether a setting holds a number a condition can compare with &lt; or &gt;: a number kind, a slider on a
    /// scale, or options whose values are all numbers.</summary>
    private static bool HoldsNumber(Setting s)
    {
        switch (s.Kind)
        {
            case "int":
            case "long":
            case "double":
            case "duration":
            case "percent":
                return true;
            case "slider":
            case "options":
                if (s.Kind == "options" && s.OptionsFrom != null)
                    // The project's options: not known here.
                    return true;
                return s.Options == null || s.Options.Count == 0 ? s.Kind == "slider" : s.Options.All(o => FieldBinding.TryParseInvariantDouble(o.Value, out _));
            default:
                return false;
        }
    }

    /// <summary>A number as a declaration writes it, whatever the system's decimal mark: 0.5.</summary>
    private static string Number(double value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Kinds that hold the same sort of value: a whole number, a decimal, text, a switch, a list, a colour.</summary>
    private static string KindFamily(string kind)
    {
        switch (kind)
        {
            case "int":
            case "long":
            case "duration":
                return "whole";
            case "double":
            case "percent":
                return "decimal";
            case "slider":
                return "slider";
            case "bool":
                return "bool";
            case "list":
            case "namelist":
            case "grouplist":
            case "multi":
            case "table":
                return "list";
            case "colour":
            case "color":
                return "colour";
            default:
                // String, options, text, template, path, emote, time, country, note, action.
                return "text";
        }
    }

    /// <summary>The cooldowns the window declares read settings: a key that is none would set nothing, and only the
    /// settings action's log line on every save would say so.</summary>
    private static void CheckCooldowns(WindowSpec spec, Schema schema, List<Setting> settings)
    {
        if (!(schema?.Window?["cooldowns"] is Newtonsoft.Json.Linq.JArray list))
            return;
        var keys = new HashSet<string>(settings.Select(s => s.Key), StringComparer.Ordinal);
        foreach (JObject item in list.OfType<Newtonsoft.Json.Linq.JObject>())
            foreach (string part in new[] { "global", "user" })
            {
                string key = item[part]?.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)item[part] : null;
                if (!string.IsNullOrWhiteSpace(key) && !keys.Contains(key))
                    spec.Problems.Add($"The cooldown of '{(string)item["command"]}' reads '{key}', which is not a setting: "
                        + $"declare it (S(\"{key}\", 0)) or put null in its place.");
            }
    }

    /// <summary>What a host's author got wrong, in words: an unknown kind, a requirement on a key that is not
    /// there, a page or pill naming a setting that does not exist.</summary>
    private static void Check(WindowSpec spec, List<Setting> settings, ISet<string> declaredSections, ISet<string> withFields)
    {
        var keys = new HashSet<string>(settings.Select(s => s.Key), StringComparer.Ordinal);
        var byKey = settings.GroupBy(s => s.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> section in spec.SectionConditions)
        {
            CheckCondition(spec, byKey, $"The section '{section.Key}'", "is shown when", section.Value);
            if (!withFields.Contains(section.Key))
                spec.Problems.Add($"The section '{section.Key}' has a condition, but no setting is in a section of that name.");
        }
        foreach (NestedSection nested in spec.NestedSections)
        {
            if (!declaredSections.Contains(nested.Name))
                spec.Problems.Add($"The section '{nested.Name}' stands inside '{nested.Inside}', but no setting is in a section of that name.");
            if (nested.Page != null && !TakesPins(nested.Page))
                spec.Problems.Add($"The section '{nested.Name}' stands inside '{nested.Inside}' on the page '{nested.Page}', which the framework draws; it stands there by itself.");
            var passed = new HashSet<string>(StringComparer.Ordinal) { nested.Name };
            string around = nested.Inside;
            while (around != null && passed.Add(around))
                around = spec.DeclaredInsideOf(around, nested.Page, nested.Tab);
            if (around == nested.Name)
                spec.Problems.Add($"The section '{nested.Name}' stands inside itself; it stands on the page.");
        }
        foreach (KeptSection kept in spec.KeptSections.Where(k => !declaredSections.Contains(k.Name)))
            spec.Problems.Add($"The section '{kept.Name}' keeps its fields, but no setting is in a section of that name.");
        foreach (string name in spec.SectionRows.Select(r => r.Name).Where(n => !declaredSections.Contains(n)).Distinct(StringComparer.Ordinal))
            spec.Problems.Add($"The section '{name}' has a row, but no setting is in a section of that name.");
        foreach (StyledSection styled in spec.StyledSections)
        {
            if (!declaredSections.Contains(styled.Name))
                spec.Problems.Add($"The section '{styled.Name}' has a style, but no setting is in a section of that name.");
            foreach (string word in LabelStyle.Unknown(styled.Style))
                spec.Problems.Add($"The section '{styled.Name}' has the style '{word}'; it is made of {string.Join(", ", LabelStyle.Names)}.");
        }
        foreach (PinnedSection pinned in spec.PinnedSections)
        {
            if (!declaredSections.Contains(pinned.Name))
                spec.Problems.Add($"The section '{pinned.Name}' is pinned, but no setting is in a section of that name.");
            if (Array.IndexOf(PinnedSection.Places, pinned.Pin) < 0)
                spec.Problems.Add($"The section '{pinned.Name}' has the pin '{pinned.Pin}'; it is one of {string.Join(", ", PinnedSection.Places)}. It is not pinned.");
            else if (pinned.Page != null && !TakesPins(pinned.Page))
                spec.Problems.Add($"The section '{pinned.Name}' is pinned on the page '{pinned.Page}', which the framework draws; it is not pinned.");
        }
        foreach (SectionTitle title in spec.SectionTitles)
        {
            CheckCondition(spec, byKey, $"The section '{title.Name}'", $"is titled '{title.Title}' when", title.When);
            if (!declaredSections.Contains(title.Name))
                spec.Problems.Add($"The section '{title.Name}' has another title on a condition, but no setting is in a section of that name.");
        }
        foreach (HeaderPill pill in spec.HeaderPills.Where(p => p.States != null))
            foreach (PillState state in pill.States)
            {
                if (!string.IsNullOrWhiteSpace(state.When))
                    CheckCondition(spec, byKey, $"The header pill '{state.Text}'", "is shown when", state.When);
                if (!string.IsNullOrWhiteSpace(state.Tone) && state.Style == PillStyle.Muted && !string.Equals(state.Tone.Trim(), "muted", StringComparison.OrdinalIgnoreCase))
                    spec.Problems.Add($"The header pill '{state.Text}' has the tone '{state.Tone}'; it is one of {string.Join(", ", PillState.Tones)}. It is shown muted.");
            }
        foreach (Setting s in settings)
        {
            if (s.Kind != null && !Kinds.Contains(s.Kind))
            {
                string kinds = string.Join(", ", Kinds.Where(k => k != "color").OrderBy(k => k, StringComparer.Ordinal));
                spec.Problems.Add($"'{s.Key}' has the kind '{s.Kind}', which the framework does not know; it is shown as text. The kinds are {kinds}.");
            }
            // What only one kind of field has does nothing on another, and nobody is told: said here.
            if (s.Kind != "action")
            {
                if (s.Auto)
                    spec.Problems.Add($"'{s.Key}' has auto, which only a button has (kind action); it does nothing on {Article(s.Kind)}.");
                else if (s.Panel)
                    spec.Problems.Add($"'{s.Key}' has panel, which only a button has (kind action); it does nothing on {Article(s.Kind)}.");
                if (s.Confirm != null)
                    spec.Problems.Add($"'{s.Key}' has confirm, which only a button has (kind action); it does nothing on {Article(s.Kind)}.");
                // With auto beside it, what is said of auto above says it: the kind is missing.
                if (s.Every.HasValue && !s.Auto)
                    spec.Problems.Add($"'{s.Key}' has every, which only an auto action has (kind action with auto); it does nothing on {Article(s.Kind)}.");
                if (s.SaveFirst)
                    spec.Problems.Add($"'{s.Key}' has saveFirst, which only a button has (kind action); it does nothing on {Article(s.Kind)}.");
            }
            else
            {
                // An interval belongs to the panel that asks by itself, a save before the question to the button
                // that is pressed.
                if (s.Every.HasValue && !s.Auto)
                    spec.Problems.Add($"'{s.Key}' has every, which only an auto action has; a button asks when it is pressed. Add auto for a panel that asks by itself.");
                else if (s.Every.HasValue && s.Every.Value < SchemaPage.ShortestEvery)
                    spec.Problems.Add($"'{s.Key}' asks every {s.Every.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)} seconds; the shortest is "
                        + $"{SchemaPage.ShortestEvery}, which it takes instead.");
                if (s.SaveFirst && s.Auto)
                    spec.Problems.Add($"'{s.Key}' has saveFirst, which only a button has; an auto action has none to press, and nothing is saved before it asks.");
            }
            if (s.Files != null && s.Kind != "path")
                spec.Problems.Add($"'{s.Key}' has files, which only a path has; it is {Article(s.Kind)}.");
            if (!string.IsNullOrEmpty(s.Style) && !SchemaPage.TakesStyle(s))
                spec.Problems.Add($"'{s.Key}' has a style, which is for the label of a field; {Article(s.Kind)} shows none here.");
            foreach (string word in LabelStyle.Unknown(s.Style))
                spec.Problems.Add($"'{s.Key}' has the style '{word}'; it is made of {string.Join(", ", LabelStyle.Names)}.");
            if (s.TwitchOnly && s.Kind == "note")
                spec.Problems.Add($"'{s.Key}' has twitchOnly, which a note cannot show: it has no label to carry the mark.");
            if (s.Placeholders != null && s.Placeholders.Count > 0 && s.Kind != "template" && !SchemaPage.TakesChips(s))
                spec.Problems.Add($"'{s.Key}' has placeholders, which only a message or a text has; they do nothing on {Article(s.Kind)}.");
            if (s.Platform != null && Array.IndexOf(PlatformNames, s.Platform.Trim().ToLowerInvariant()) < 0)
                spec.Problems.Add($"'{s.Key}' names the platform '{s.Platform}'; it is one of {string.Join(", ", PlatformNames)}.");
            foreach (SettingColumn column in s.Columns ?? [])
                if (column.Platform != null && Array.IndexOf(PlatformNames, column.Platform.Trim().ToLowerInvariant()) < 0)
                    spec.Problems.Add($"The column '{column.Key}' of '{s.Key}' names the platform '{column.Platform}'; it is one of {string.Join(", ", PlatformNames)}.");
            if (s.PlaceholderStyle != null && s.Kind != "template" && !SchemaPage.TakesChips(s))
                spec.Problems.Add($"'{s.Key}' has a placeholderStyle, which only a message has or a text with placeholders; it does nothing on {Article(s.Kind)}.");
            else if (!TokenStyle.Known(s.PlaceholderStyle))
                spec.Problems.Add($"'{s.Key}' has the placeholderStyle '{s.PlaceholderStyle}'; it is {TokenStyle.Braces} ({{name}}) or {TokenStyle.Percent} (%name%). Its placeholders are read as {{name}}.");
            // A placeholder in a message's or a text field's own text that its list lacks gets no chip, no help and no sample in
            // the preview, and is easily one the game does not fill. Read in the message's style: {name}, or %name%.
            if ((s.Kind == "template" || SchemaPage.TakesChips(s)) && s.Placeholders != null && s.Placeholders.Count > 0 && s.Default?.Type == Newtonsoft.Json.Linq.JTokenType.String)
            {
                bool percent = TokenStyle.IsPercent(s.PlaceholderStyle ?? spec.PlaceholderStyle);
                foreach (string token in TokenStyle.In((string)s.Default, percent))
                    if (!s.Placeholders.Contains(token, StringComparer.OrdinalIgnoreCase))
                        spec.Problems.Add($"'{s.Key}' uses {TokenStyle.Write(token, percent)} in its default text, which its placeholders do not list.");
            }
            // A dropdown that takes its options from the project (optionsFrom) needs none of its own.
            if (((s.Kind == "options" && s.OptionsFrom == null) || s.Kind == "multi" || (s.Kind == "slider" && !(s.Min.HasValue && s.Max.HasValue))) && (s.Options == null || s.Options.Count == 0))
            {
                string fieldKind = s.Kind == "slider" ? "a slider" : s.Kind == "multi" ? "a multi field" : "an options field";
                string ending = s.Kind == "multi" ? "; it is shown as text." : ".";
                spec.Problems.Add($"'{s.Key}' is {fieldKind} without options{ending}");
            }
            if (s.Kind == "multi")
                CheckMulti(spec, s);
            if (s.OptionHelp != null && s.Kind != "multi")
                spec.Problems.Add($"'{s.Key}' has optionHelp, which only a multi field shows; it does nothing on {Article(s.Kind)}.");
            if (s.Kind == "time")
                CheckTime(spec, s);
            if (s.Kind == "country")
                CheckCountry(spec, s);
            // The hint stands inside a one-line text box; no other field has one to show it in.
            if (s.Hint != null && !(s.Kind == "string" || (s.Kind == "options" && s.OptionsFrom == null && (s.Options == null || s.Options.Count == 0))))
                spec.Problems.Add($"'{s.Key}' has a hint, which only a one-line text field shows (kind string, masked or not); it does nothing on {Article(s.Kind)}.");
            if (s.OptionsFrom != null)
            {
                // What the project is asked again for is a field of the window; "groups" and the empty text name none.
                string from = s.OptionsFrom.Trim();
                if (s.Kind != "options")
                    spec.Problems.Add($"'{s.Key}' has optionsFrom, which only a dropdown has (kind options); it does nothing on {Article(s.Kind)}.");
                else if (from == s.Key)
                    spec.Problems.Add($"'{s.Key}' names itself in optionsFrom: its own choice does not change its options, so the project is asked for them once. Name the field they depend on, or \"\" to ask once.");
                else if (from == "groups" && keys.Contains(from))
                    spec.Problems.Add($"'{s.Key}' takes its options from 'groups' (optionsFrom), which stands for Streamer.bot's groups, not for the setting 'groups': the project is not asked. A setting of another key can be named.");
                else if (from.Length > 0 && from != "groups" && !keys.Contains(from))
                    spec.Problems.Add($"'{s.Key}' takes its options from '{from}' (optionsFrom), which is not a setting: the project is asked for them once and never again. It is a setting's key, \"groups\" for Streamer.bot's groups, or \"\" to ask once.");
            }
            if (s.Kind == "list" && (s.Columns == null || s.Columns.Count == 0))
                spec.Problems.Add($"'{s.Key}' is a list without columns.");
            CheckProjectList(spec, byKey, s);
            CheckFormat(spec, s);
            if (s.RowsFrom != null)
            {
                string rowsFrom = s.RowsFrom.Trim();
                if (s.Kind != "list")
                    spec.Problems.Add($"'{s.Key}' has rowsFrom, which only a list has (kind list); it does nothing on {Article(s.Kind)}.");
                else
                {
                    if (rowsFrom == s.Key)
                        spec.Problems.Add($"'{s.Key}' names itself in rowsFrom: its own rows do not change what the project hands it, so the project is asked once. Name the field the rows depend on, or \"\" to ask once.");
                    else if (rowsFrom.Length > 0 && !keys.Contains(rowsFrom))
                        spec.Problems.Add($"'{s.Key}' takes its rows by '{rowsFrom}' (rowsFrom), which is not a setting: the project is asked for them once and never again. It is a setting's key, or \"\" to ask once.");
                    if (!string.IsNullOrWhiteSpace(s.File))
                        spec.Problems.Add($"'{s.Key}' has rowsFrom and a file: the project keeps the rows of such a list, so the window reads and writes no file for it.");
                    if (s.Transient)
                        spec.Problems.Add($"'{s.Key}' has rowsFrom and is transient: the rows of such a list count as a change and are handed to the project on Save, which transient would not do. Leave transient out.");
                }
            }
            if (!string.IsNullOrWhiteSpace(s.Requires))
                CheckCondition(spec, byKey, $"'{s.Key}'", "requires", s.Requires);
            if (!string.IsNullOrWhiteSpace(s.ShowWhen))
                CheckCondition(spec, byKey, $"'{s.Key}'", "is shown when", s.ShowWhen);
            if (s.Min.HasValue && s.Max.HasValue && s.Min > s.Max)
                spec.Problems.Add($"'{s.Key}' has a minimum above its maximum.");
            // A slider over a range holds what its default is (docs/Schema.md): a whole number keeps it on whole numbers,
            // so a place a step, minimum or maximum with a fraction gives it is saved rounded (0.5 as 0, 1.5 as 2), the
            // same as the place beside it.
            if (s.Kind == "slider" && (s.Options == null || s.Options.Count == 0) && s.Default?.Type == Newtonsoft.Json.Linq.JTokenType.Integer)
            {
                bool Fraction(double? v) => v.HasValue && v.Value != Math.Floor(v.Value);
                string limit = Fraction(s.Step) ? $"step {Number(s.Step.Value)}" : Fraction(s.Min) ? $"minimum {Number(s.Min.Value)}"
                    : Fraction(s.Max) ? $"maximum {Number(s.Max.Value)}" : null;
                if (limit != null)
                    spec.Problems.Add($"'{s.Key}' has the {limit}, but its default {FieldBinding.Invariant(s.Default)} is a whole number, so the slider"
                        + $" holds whole numbers and saves a place between two of them rounded. Write the default as {FieldBinding.Invariant(s.Default)}.0 for a slider of decimals.");
            }
            foreach (string alias in s.Aliases)
                if (alias != s.Key && keys.Contains(alias))
                    spec.Problems.Add($"'{s.Key}' has the old key '{alias}', which is a setting of its own; that old key is not moved.");
        }
        if (!string.IsNullOrEmpty(spec.Log.WriteLogKey) && !keys.Contains(spec.Log.WriteLogKey))
            spec.Problems.Add($"The log page's switch '{spec.Log.WriteLogKey}' is not a setting.");
        foreach (string key in spec.HeaderPillKeys)
            if (!keys.Contains(key))
                spec.Problems.Add($"The header pill '{key}' is not a setting.");
        if (!TokenStyle.Known(spec.PlaceholderStyle))
            spec.Problems.Add($"The window has the placeholderStyle '{spec.PlaceholderStyle}'; it is {TokenStyle.Braces} ({{name}}) or {TokenStyle.Percent} (%name%). The placeholders are read as {{name}}.");
        // A field the project locks (locked: in UiHost.Handle) has to be one: a key that is none locks nothing.
        if (spec.Schema != null)
            foreach (string key in spec.Schema.LockedFields.Keys)
                if (!keys.Contains(key))
                    spec.Problems.Add($"The project locks '{key}' (locked: in UiHost.Handle, or \"lockedFields\" in the schema), which is not a setting.");
        // The Log page's declared colours: a style the framework does not have is not applied.
        foreach (KeyValuePair<string, string> style in spec.Log.Styles)
            if (!LogPage.TryStyle(style.Value, out _))
                spec.Problems.Add($"The log colours '{style.Key}' as '{style.Value}'; a style is one of {string.Join(", ", LogPage.StyleNames)}.");
        // The tour: a stop names a setting, a page or a part of the window; one naming nothing known is skipped.
        var pageIds = new HashSet<string>(spec.SpecPages.Select(p => p.Id).Concat(settings.Select(s => s.Page)).Where(id => id != null), StringComparer.Ordinal)
            { "messages", "log", "sblog", "help", "about" };
        foreach (TourStop stop in spec.Tour)
        {
            if (stop.Target == null)
                continue;
            if (stop.Target.StartsWith("page:", StringComparison.Ordinal))
            {
                if (!pageIds.Contains(stop.Target.Substring(5)))
                    spec.Problems.Add($"The tour points at the page '{stop.Target.Substring(5)}', which the window does not have; that stop is skipped.");
            }
            else if (!keys.Contains(stop.Target) && Array.IndexOf(TourStop.Parts, stop.Target) < 0)
                spec.Problems.Add($"The tour points at '{stop.Target}', which is neither a setting nor a part of the window ({string.Join(", ", TourStop.Parts)}); that stop is skipped.");
        }
        // The actions the window watches: each a name of its own and the id Streamer.bot has it under. A switch bound
        // to one names an action the window watches, and only a switch can be bound.
        foreach (WatchedAction action in spec.Actions)
        {
            if (action.Name.Length == 0)
                spec.Problems.Add("The window watches an action without a name (UiWindow.Actions, or \"actions\" in the schema); no condition and no switch can name it.");
            else if (spec.Actions.Count(a => a.Name == action.Name) > 1 && spec.Actions.First(a => a.Name == action.Name) == action)
                spec.Problems.Add($"The window watches two actions named '{action.Name}'; the first counts.");
            if (!Guid.TryParse(action.Id, out _))
                spec.Problems.Add($"The window watches the action '{(action.Name.Length > 0 ? action.Name : action.Id)}' by '{action.Id}', which is no action id: Streamer.bot's are GUIDs (36 characters with four dashes), and an action is not found by its name.");
        }
        foreach (Setting s in spec.ResolvedSettings)
        {
            if (s.FollowsAction != null && s.SetsAction != null)
                spec.Problems.Add($"'{s.Key}' has followsAction and setsAction; a switch either follows an action or sets it, and setsAction counts.");
            foreach ((string, string) bound in new[] { ("followsAction", s.FollowsAction), ("setsAction", s.SetsAction) })
            {
                if (bound.Item2 == null)
                    continue;
                if (s.Kind != "bool")
                    spec.Problems.Add($"'{s.Key}' has {bound.Item1}, but only a switch can be bound to an action; it is ignored.");
                else if (!spec.Actions.Any(a => string.Equals(a.Name, bound.Item2.Trim(), StringComparison.Ordinal)))
                    spec.Problems.Add($"'{s.Key}' has {bound.Item1} '{bound.Item2}', but the window watches no action of that name (UiWindow.Actions, or \"actions\" in the schema); the switch is an ordinary one.");
            }
        }
        // The old values the window takes over: an action is found by its id, and a mapping leads to a setting that
        // takes a value. An old argument the table does not know is no mistake; it is simply not taken.
        foreach (AdoptSource source in spec.Adopt)
        {
            string id = (source.ActionId ?? "").Trim();
            if (id.Length == 0)
            {
                spec.Problems.Add("The window takes over old values (UiWindow.Adopt, or \"adopt\" in the schema) from an action without an id; nothing is taken over from it.");
                continue;
            }
            string owner = $"The old values of the action '{id}'";
            if (!Guid.TryParse(id, out _))
                spec.Problems.Add($"The window takes over old values from the action '{id}', which is no action id: Streamer.bot's are GUIDs (36 characters with four dashes), and an action is not found by its name.");
            foreach (string declared in source.Map)
            {
                if (!Adoption.TryMapping(declared, out bool text, out string old, out string key))
                {
                    spec.Problems.Add($"{owner} have the mapping '{declared}', which is neither \"old>new\" nor \"#subActionId>key\"; it is left out.");
                    continue;
                }
                string what = text ? $" take the text of the sub-action '{old}' into '{key}'" : $" map '{old}' to '{key}'";
                if (!byKey.TryGetValue(key, out Setting target))
                    spec.Problems.Add($"{owner}{what}, which is not a setting; that value is not taken over.");
                else if (!Adoption.TakesValue(target))
                    spec.Problems.Add($"{owner}{what}, {Article(target.Kind)}, which takes no value from an old action; that value is not taken over.");
                // One the project locks now, or a Set Argument sets, is declared right: it only takes no value this time.
                else if (target.Transient || (target.ReadOnly && target.LockReason == null && target.Argument == null))
                    spec.Problems.Add($"{owner}{what}, which the window never saves ({(target.ReadOnly ? "readOnly" : "transient")}); that value is not taken over.");
            }
        }
        // What is left out of them: a text that names no value, or every value, leaves out none.
        foreach (string except in spec.AdoptExcept)
            if (except.Trim().Trim('*').Length == 0)
                spec.Problems.Add($"The window leaves out old values that read like '{except}' (UiWindow.AdoptExcept, or \"adoptExcept\" in the schema), which names "
                    + $"{(except.Trim().Length == 0 ? "none" : "every one")}; it is ignored.");
        if (spec.AdoptExcept.Count > 0 && spec.Adopt.Count == 0)
            spec.Problems.Add("The window leaves out old values (UiWindow.AdoptExcept, or \"adoptExcept\" in the schema) but takes over none: there is no UiWindow.Adopt, or \"adopt\" in the schema.");
    }

    /// <summary>A multi field stores its ticked values as one text, separated by commas, in the options' own spelling:
    /// an option that cannot be stored so, and a default that names what no option has or is written another way.</summary>
    private static void CheckMulti(WindowSpec spec, Setting s)
    {
        foreach (SettingOption option in s.Options ?? [])
            if (string.IsNullOrWhiteSpace(option.Value) || option.Value.Contains(","))
                spec.Problems.Add($"'{s.Key}' has the option '{option.Value}', which a multi field cannot store: its ticked values are kept as one text, separated by commas, so a value is neither empty nor holds a comma. That option is left out.");
        foreach (string option in (s.OptionHelp?.Keys ?? Enumerable.Empty<string>()).Where(option => !Fields.MultiChoices(s.Options).Any(o => string.Equals(o.Value, option, StringComparison.OrdinalIgnoreCase))))
            spec.Problems.Add($"'{s.Key}' has optionHelp for '{option}', but it has no option '{option}'.");
        if (s.Default == null || s.Default.Type == JTokenType.Null)
            return;
        if (s.Default.Type != JTokenType.String)
        {
            spec.Problems.Add($"'{s.Key}' is a multi field whose default is no text: it is the ticked values, separated by commas (\"a,b\"), or \"\" for none.");
            return;
        }
        string[] choices = Fields.MultiChoices(s.Options).Select(o => o.Value).ToArray();
        if (choices.Length == 0)
            // Without options it is shown as text, which is said already.
            return;
        List<string> values = FieldBinding.MultiValues(choices, (string)s.Default);
        var unknown = values.Where(value => !choices.Contains(value, StringComparer.OrdinalIgnoreCase)).ToList();
        foreach (string value in unknown)
            spec.Problems.Add($"'{s.Key}' has '{value}' in its default, but it has no option '{value}'.");
        // The project reads the default as it is declared (UiSettings.String), the window writes the options' spelling.
        if (unknown.Count == 0 && string.Join(",", values) != (string)s.Default)
            spec.Problems.Add($"'{s.Key}' has the default '{(string)s.Default}', which the window writes as '{string.Join(",", values)}': "
                + "the options' own spelling, in their order, no blanks. Declare it so, since the project reads the default as it is declared.");
    }

    /// <summary>A time field holds "HH:mm": limits do nothing on it, and its default is such a time or empty.</summary>
    private static void CheckTime(WindowSpec spec, Setting s)
    {
        if (s.Min.HasValue || s.Max.HasValue)
        {
            string limits = s.Min.HasValue && s.Max.HasValue ? "a min and a max, which do" : s.Min.HasValue ? "a min, which does" : "a max, which does";
            spec.Problems.Add($"'{s.Key}' has {limits} nothing on a time field: it takes any time of day, 00:00 to 23:59.");
        }
        if (s.Default == null || s.Default.Type == JTokenType.Null)
            return;
        string text = s.Default.Type == JTokenType.String ? (string)s.Default : null;
        if (text == null)
            spec.Problems.Add($"'{s.Key}' is a time field whose default is no text: it is a time of day written \"HH:mm\" (\"09:00\"), or \"\" for none.");
        else if (text.Trim().Length == 0)
            return;
        else if (!FieldBinding.TryTime(text, out string time))
            spec.Problems.Add($"'{s.Key}' has the default '{text}', which is no time of day: a time field's default is written \"HH:mm\" (\"09:00\"), or \"\" for none. The field starts empty and has to be filled in before a save.");
        else if (time != text)
            spec.Problems.Add($"'{s.Key}' has the default '{text}', which the window writes as '{time}'. Declare it so, since the project reads the default as it is declared.");
    }

    /// <summary>A country field holds a two-letter code, or nothing: its default is one of the two, and so is every
    /// option that narrows the list.</summary>
    private static void CheckCountry(WindowSpec spec, Setting s)
    {
        if (s.Default != null && s.Default.Type != JTokenType.Null)
        {
            string text = s.Default.Type == JTokenType.String ? ((string)s.Default).Trim() : null;
            if (text == null)
                spec.Problems.Add($"'{s.Key}' is a country field whose default is no text: it is a two-letter code (\"DE\"), or \"\" for no country.");
            else if (text.Length > 0 && !Countries.IsCode(text))
                spec.Problems.Add($"'{s.Key}' has the default '{text}', which is no country code: it is two letters as ISO 3166 has them (\"DE\", \"US\"), or \"\" for no country.");
            else if (text.Length > 0 && text != text.ToUpperInvariant())
                spec.Problems.Add($"'{s.Key}' has the default '{text}', which the window writes as '{text.ToUpperInvariant()}'. Declare it so, since the project reads the default as it is declared.");
        }
        foreach (SettingOption option in s.Options ?? [])
            if (!string.IsNullOrWhiteSpace(option.Value) && !Countries.IsCode(option.Value))
                spec.Problems.Add($"'{s.Key}' offers '{option.Value}', which is no country code; it is listed as it is written.");
    }

    /// <summary>A setting kept in a persisted global of Streamer.bot (<c>global</c>, see <see cref="Globals"/>). One
    /// declared so that it cannot work is named, and so that its value never falls back to the settings file its
    /// field is locked and the value neither read nor saved. So is every such field while the host has no globals
    /// (a settings action before stub 0.3.3, a preview), with the reason in the window's language.</summary>
    private static void CheckGlobals(WindowSpec spec, List<Setting> settings)
    {
        const string locked = " The field is locked, and its value is neither read nor saved.";
        // The first setting that names each global: a second one would show the same value and write over it.
        var namedBy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Setting s in Globals.Of(settings))
        {
            if (s.Kind == "action" || s.Kind == "note" || s.Kind == "table")
            {
                // Nothing to lock: it holds no value.
                s.GlobalOff = true;
                string what = s.Kind == "action" ? "a button" : $"a {s.Kind}";
                spec.Problems.Add($"'{s.Key}' has global, which only a field that holds a value has; it does nothing on {what}.");
                continue;
            }
            string wrong = null;
            if (KindFamily(s.Kind) == "list")
                wrong = $"'{s.Key}' has global, which {Article(s.Kind)} cannot have: a global holds one text, not rows.";
            else if (string.IsNullOrWhiteSpace(s.Global))
                wrong = $"'{s.Key}' has global without a name; write the global's name, global: \"MyExtension_token\".";
            else if (!string.IsNullOrWhiteSpace(s.File))
                wrong = $"'{s.Key}' has global and file: a value kept in a global is in no file, so one of the two has to go.";
            else if (namedBy.TryGetValue(s.Global, out string first))
                wrong = $"'{s.Key}' names the global '{s.Global}', which '{first}' names already: two fields cannot share one.";
            else
                namedBy[s.Global] = s.Key;
            if (wrong != null)
                spec.Problems.Add(wrong + locked);
            else if (spec.HostHasGlobals)
                continue;
            s.GlobalOff = true;
            s.ReadOnly = true;
            // A Set Argument's lock and the project's own say why already.
            if (!s.Locked)
                s.LockReason = wrong != null ? "" : Text.T("field.global.locked");
        }
    }

    /// <summary>The oldest UIFramework the window works with (<c>requires</c>). A settings action from stub 0.3.3 on
    /// offers the update instead of opening the window with an older DLL; one before it opens the window all the
    /// same, and the window says here what that means.</summary>
    private static void CheckRequires(WindowSpec spec)
    {
        if (string.IsNullOrWhiteSpace(spec.Requires))
            return;
        Version needs = VersionOf(spec.Requires);
        Version own = VersionOf(Entry.FrameworkVersion);
        if (needs == null)
            spec.Problems.Add($"The window requires UIFramework '{spec.Requires.Trim()}', which is no version number like 2.1.0; it is not checked.");
        else if (own != null && needs > own)
            spec.Problems.Add($"The window requires UIFramework {spec.Requires.Trim().TrimStart('v', 'V')} or newer, and this is {Entry.FrameworkVersion.TrimStart('v')}: "
                + "what it declares for the newer one may not work. A settings action from stub 0.3.3 on offers the update instead of opening the window; update the extension.");
    }

    /// <summary>A version as the settings action reads one: numbers with dots, a leading v dropped, a number alone
    /// as "2.0", missing parts as 0. Null for anything else ("soon", "2.1-beta").</summary>
    private static Version VersionOf(string text)
    {
        text = (text ?? "").Trim().TrimStart('v', 'V');
        if (!Version.TryParse(text.Contains(".") ? text : $"{text}.0", out Version version))
            return null;
        return new Version(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));
    }

    /// <summary>A list's <c>format</c>: only a list has one, the only one is <c>pairs</c>, and that one is a list
    /// of two columns of plain values (a key and its value) that keeps no file's rows apart by a key.</summary>
    private static void CheckFormat(WindowSpec spec, Setting s)
    {
        if (s.Format == null)
            return;
        if (s.Kind != "list")
        {
            spec.Problems.Add($"'{s.Key}' has a format, which only a list has (kind list); it does nothing on {Article(s.Kind)}.");
            return;
        }
        if (!PairList.Named(s.Format))
        {
            spec.Problems.Add($"'{s.Key}' has the format '{s.Format}'; the only one is {PairList.Format} (a list of two columns stored as \"a:b,c:d\"). The list is stored as rows.");
            return;
        }
        List<SettingColumn> columns = s.Columns ?? [];
        if (columns.Count != 2)
            spec.Problems.Add($"'{s.Key}' is stored as pairs, which takes two columns, a key and its value; it has {columns.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)}. The list is stored as rows.");
        else
        {
            foreach (SettingColumn column in columns.Where(c => c.Kind == "text" || c.Kind == "bool" || c.Kind == "emote"))
            {
                string holds = column.Kind == "bool" ? "a switch" : column.Kind == "emote" ? "an emote" : "a text of several lines";
                spec.Problems.Add($"The column '{column.Key}' of '{s.Key}' is {holds}, which a pair cannot hold: a list stored as pairs has columns of the kind string, int, long or double.");
            }
            if (!string.IsNullOrWhiteSpace(s.RowKey))
                spec.Problems.Add($"'{s.Key}' is stored as pairs and has a rowKey: a line of text is written whole, so nothing is merged by a key.");
        }
    }

    /// <summary>A list the project fills as well: <c>rowKey</c>, <c>fixedRows</c> and <c>filter</c> belong to a list,
    /// a key column is one of its columns, no two default rows share a key, and a filter condition has an operator,
    /// a left side that is a column or a setting, and only settings as <c>{key}</c>.</summary>
    private static void CheckProjectList(WindowSpec spec, Dictionary<string, Setting> byKey, Setting s)
    {
        List<string> keys = ListMerge.KeyColumns(s.RowKey);
        var filter = ListFilter.Parse(s.Filter);
        if (s.Kind != "list")
        {
            if (keys.Count > 0)
                spec.Problems.Add($"'{s.Key}' has a rowKey, which only a list has (kind list); it does nothing on {Article(s.Kind)}.");
            if (s.FixedRows)
                spec.Problems.Add($"'{s.Key}' has fixedRows, which only a list has (kind list); it does nothing on {Article(s.Kind)}.");
            if (!s.RowNumbers)
                spec.Problems.Add($"'{s.Key}' has rowNumbers, which only a list has (kind list); it does nothing on {Article(s.Kind)}.");
            if (s.FitWidth.HasValue && s.Kind != "table")
                spec.Problems.Add($"'{s.Key}' has fitWidth, which only a list or a table has; it does nothing on {Article(s.Kind)}.");
            if (filter != null)
                spec.Problems.Add($"'{s.Key}' has a filter, which only a list has (kind list); it does nothing on {Article(s.Kind)}.");
            return;
        }
        List<SettingColumn> columns = s.Columns ?? [];
        foreach (string key in keys.Where(k => !columns.Any(c => c.Key == k)).Distinct(StringComparer.Ordinal))
            spec.Problems.Add($"'{s.Key}' has the rowKey '{s.RowKey.Trim()}', but the list has no column '{key}'. A row that lacks a part of its key is told from the others by all its cells.");
        foreach (string twice in ListMerge.Duplicates(s.Default as JArray, keys, columns))
            spec.Problems.Add($"'{s.Key}' has two default rows with the key '{twice}' (rowKey '{s.RowKey.Trim()}'); a save tells rows of one key apart by their order only.");
        foreach (ListFilter.Condition condition in filter?.Conditions ?? [])
        {
            const string shows = " That condition counts as holding, so every row shows.";
            if (condition.Op == null)
            {
                spec.Problems.Add($"'{s.Key}' has the filter condition '{condition.Text}', which has no operator (=, != or ~).{shows}");
                continue;
            }
            if (!columns.Any(c => c.Key == condition.Left) && !byKey.ContainsKey(condition.Left))
                spec.Problems.Add($"'{s.Key}' filters by '{condition.Left}' in '{condition.Text}', which is neither a column of the list nor a setting.{shows}");
            foreach (string key in ListFilter.Keys(condition.Value).Where(k => !byKey.ContainsKey(k)).Distinct(StringComparer.Ordinal))
                spec.Problems.Add($"'{s.Key}' has {{{key}}} in its filter condition '{condition.Text}', which is not a setting.{shows}");
        }
    }

    /// <summary>A section whose fields are not one after the other gets its heading twice: said, so the game can order
    /// them. As the game placed them, on its own page or the one the window's pages claim it for: where the user's
    /// layout moved a field is not the game author's to fix.</summary>
    private static void CheckSplitSections(WindowSpec spec, List<(string Key, string Page, int Order, string Section, bool Hidden)> asDeclared,
        Dictionary<string, string> claimedByWindow, Func<string, string, string> tabOf)
    {
        string PageOf((string Key, string Page, int Order, string Section, bool Hidden) s) => claimedByWindow.TryGetValue(s.Key, out string claimedBy) ? claimedBy : s.Page ?? "game";
        // Each tab of a page draws its own sections: one of the same name on another tab is no split.
        foreach (IGrouping<(string Page, string Tab), (string Key, string Page, int Order, string Section, bool Hidden)> page in asDeclared.Where(s => !s.Hidden).GroupBy(s => (Page: PageOf(s), Tab: tabOf(s.Key, PageOf(s)))))
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var told = new HashSet<string>(StringComparer.Ordinal);
            string previous = null;
            foreach ((string Key, string Page, int Order, string Section, bool Hidden) s in page.OrderBy(x => x.Order))
            {
                if (s.Section == null || s.Section == previous)
                {
                    previous = s.Section ?? previous;
                    continue;
                }
                if (!seen.Add(s.Section) && told.Add(s.Section))
                {
                    string place = page.Key.Tab == null ? $"page '{page.Key.Page}'" : $"tab '{page.Key.Tab}' of the page '{page.Key.Page}'";
                    spec.Problems.Add($"The section '{s.Section}' on the {place} is split by another section, so its heading shows twice; declare its settings one after the other.");
                }
                previous = s.Section;
            }
        }
    }

    /// <summary>A page the user sorted in the customise mode has an order in the layout for every field it showed then
    /// (0, 10, 20 ...). A field without one, which the project added in an update or "Reset this field" gave back, goes
    /// where the project declares it, tab by tab (<see cref="PlaceOf"/>), and the page's fields are numbered in that
    /// order. What the user sorted keeps its order, and no section is split.</summary>
    /// <param name="page">The page's fields.</param>
    /// <param name="placed">The keys the user's layout gives an order.</param>
    /// <param name="moved">The keys the user's layout puts on another page or in another section.</param>
    /// <param name="declared">Each key's order as the project declares it.</param>
    /// <param name="tabOf">The tab a field is on; null on a page without tabs.</param>
    /// <param name="rowOf">The line a field's section shares with others; null for a line of its own.</param>
    /// <param name="renumbered">Told for each tab what a place among its fields is in the new numbers: in front of the same
    /// sorted field as before, and of those that came above it in its section.</param>
    private static void PlaceUnsorted(List<Setting> page, ISet<string> placed, ISet<string> moved, IDictionary<string, int> declared,
        Func<Setting, string> tabOf, Func<Setting, string> rowOf, Action<string, Func<int, int>> renumbered)
    {
        if (!page.Any(s => placed.Contains(s.Key)) || page.All(s => placed.Contains(s.Key)))
            return;
        int number = 0;
        foreach (IGrouping<string, Setting> tab in page.GroupBy(tabOf))
        {
            var order = tab.Where(s => placed.Contains(s.Key)).OrderBy(s => s.Order).ToList();
            // The fields declared so far that are where the project put them, in the order it declares them.
            var before = new List<Setting>();
            foreach (Setting setting in tab.OrderBy(s => declared[s.Key]))
            {
                bool byUser = moved.Contains(setting.Key);
                if (!placed.Contains(setting.Key))
                {
                    // Moved by hand in the file, without an order: to the end of the section it was given.
                    int last = setting.SectionKey == null ? -1 : order.FindLastIndex(s => s.SectionKey == setting.SectionKey);
                    order.Insert(!byUser ? PlaceOf(setting, order, before, rowOf) : last >= 0 ? last + 1 : order.Count, setting);
                }
                if (!byUser)
                    before.Add(setting);
            }
            var sorted = new List<(int Was, int Now)>();
            for (int i = 0; i < order.Count; i++)
            {
                if (!placed.Contains(order[i].Key))
                    continue;
                int first = i;
                while (first > 0 && order[i].SectionKey != null && order[first - 1].SectionKey == order[i].SectionKey && !placed.Contains(order[first - 1].Key))
                    first--;
                sorted.Add((order[i].Order, number + first));
            }
            foreach (Setting setting in order)
                setting.Order = number++;
            int end = number;
            renumbered(tab.Key, place => sorted.Where(s => s.Was >= place).Select(s => s.Now).DefaultIfEmpty(end).First());
        }
    }

    /// <summary>Where a field without an order goes among the sorted ones of its tab. In its section: behind the
    /// nearest field the project declares before it there, or on top when there is none. A section the tab does not
    /// have yet goes behind the one the project declares before it, or above the first when there is none. A field
    /// without a section goes behind the field declared before it and takes the section it lands in.</summary>
    private static int PlaceOf(Setting setting, List<Setting> order, List<Setting> before, Func<Setting, string> rowOf)
    {
        // The section each field shows in: a field without one is in that of the field above it.
        var showsIn = new Dictionary<Setting, string>();
        string section = null;
        foreach (Setting field in order)
            showsIn[field] = section = field.SectionKey ?? section;

        Setting above = before.LastOrDefault(s => setting.SectionKey == null || showsIn[s] == setting.SectionKey);
        if (above != null)
        {
            int at = order.IndexOf(above) + 1;
            // Not between two fields that share a line.
            if (!string.IsNullOrEmpty(above.Row) && above.Row != setting.Row)
                while (at < order.Count && order[at].Row == above.Row)
                    at++;
            return at;
        }
        if (setting.SectionKey == null)
            return 0;
        int top = order.FindIndex(s => s.SectionKey == setting.SectionKey);
        if (top >= 0)
            return top;

        // A new section. Fields without a heading at the top of the tab stay without one.
        if (before.Count == 0)
        {
            int headed = order.FindIndex(s => s.SectionKey != null);
            return headed >= 0 ? headed : order.Count;
        }
        Setting last = before[before.Count - 1];
        section = showsIn[last];
        string row = section == null ? null : rowOf(order.First(s => s.SectionKey == section));
        // Behind the whole section, and behind those beside it when the new one is not on their line.
        bool passesLine = !string.IsNullOrEmpty(row) && rowOf(setting) != row;
        int end = order.IndexOf(last) + 1;
        while (end < order.Count && (order[end].SectionKey == null || order[end].SectionKey == section || (passesLine && rowOf(order[end]) == row)))
        {
            section = order[end].SectionKey ?? section;
            end++;
        }
        return end;
    }

    /// <summary>A points system the game found installed: a pill in the header, and the two points settings say
    /// they are the fallback while it is there. Every describe answer names an installed system, so a project that
    /// declares neither setting, and has no points of its own, shows nothing about it.</summary>
    private static void Currency(WindowSpec spec, Schema schema, List<Setting> settings)
    {
        if (spec.CurrencyPill != null)
        {
            spec.HeaderPills.Remove(spec.CurrencyPill);
            spec.CurrencyPill = null;
        }
        string source = (string)schema.Currency?["source"];
        var fallbacks = settings.Where(s => s.Key is "pointsVariable" or "pointsName").ToList();
        if (string.IsNullOrWhiteSpace(source) || fallbacks.Count == 0)
            return;
        string variable = (string)schema.Currency["variable"] ?? "", name = (string)schema.Currency["name"] ?? "";
        // In the window's language, like the help it is appended to (it was English in every language).
        string Said(string key, string english)
        {
            Dictionary<string, string> ui = spec.Conventions?.Lang?.Ui;
            return Text.Fill(ui != null && ui.TryGetValue(key, out string own) ? own : english, source, variable, name);
        }
        string note = Said("currency.note", "{0} is installed: the points live in the user variable '{1}' and are called '{2}'. This setting is used only without it.");
        foreach (Setting s in fallbacks)
            s.Help = string.IsNullOrEmpty(s.Help) ? note : $"{s.Help} {note}";
        string text = $"{source}: {variable}";
        string tooltip = Said("currency.pill", "Points by {0}, in the user variable '{1}', called '{2}'. The Points variable and Points name settings are not used while it is installed.");
        spec.CurrencyPill = new HeaderPill(tooltip, ctx => (text, PillStyle.Accent));
        spec.HeaderPills.Add(spec.CurrencyPill);
    }

    private static IEnumerable<Setting> Match(string pattern, List<Setting> settings)
    {
        if (!pattern.Contains("*"))
            return settings.Where(s => string.Equals(s.Key, pattern, StringComparison.Ordinal));
        var regex = new Regex($"^{Regex.Escape(pattern).Replace("\\*", ".*")}$", RegexOptions.IgnoreCase);
        // A wildcard never pulls a message template off the Messages page; name it to move it.
        return settings.Where(s => regex.IsMatch(s.Key) && !(s.Kind == "template" && s.Page == "messages")).OrderBy(s => s.Order);
    }

    /// <summary>The emoji for a convention icon name, so a spec may name either.</summary>
    public static string IconGlyph(string name)
    {
        switch ((name ?? "").ToLowerInvariant())
        {
            case "gear":
                return "⚙️";
            case "dice":
                return "🎲";
            case "coins":
                // 🪙 (Unicode 13) is missing from the emoji font WPF draws with.
                return "💰";
            case "clock":
                return "⏱️";
            case "shield":
                return "👥";
            case "chat":
                return "💬";
            case "trophy":
                return "🏆";
            case "monitor":
                return "📺";
            case "list":
                return "📜";
            case "book":
                return "📖";
            case "info":
                return "ℹ️";
            case "cards":
                return "🃏";
            case "chart":
                return "📊";
            case "gift":
                return "🎁";
            case "":
                return "•";
            // A word the framework does not know shows a dot, not the word; anything else is taken as an emoji.
            default:
                return IsIconName(name) ? "•" : name;
        }
    }

    /// <summary>A name rather than an emoji: letters, digits, '-' and '_' only.</summary>
    private static bool IsIconName(string name) => name.Length > 1 && name.All(c => c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '_'));

    /// <summary>An icon that is a word the framework does not know (it shows as a dot).</summary>
    public static bool UnknownIcon(string name) => !string.IsNullOrEmpty(name) && IsIconName(name) && IconGlyph(name) == "•";

    private static Dictionary<string, string> SampleValues(PageContext ctx, List<Setting> settings)
    {
        Fields f = ctx.Fields;
        var keys = new HashSet<string>(settings.Select(s => s.Key), StringComparer.Ordinal);
        string separator = ctx.Spec.Senders.NumberSeparator ?? "numberSeparator";
        string Amount(double value) => f.Amount(value, separator);
        string pointsName = keys.Contains("pointsName") ? f.LiveText("pointsName", "Points").Trim() : "Points";
        var samples = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "user", "alice" }, { "target", "bob" }, { "pointsName", pointsName }, { "points", pointsName }, { "currency", pointsName },
            { "amount", Amount(1500) }, { "currentPoints", Amount(11500) },
            { "min", Amount(keys.Contains("minBet") ? f.LiveNumber("minBet", 50) : 50) },
            { "max", Amount(keys.Contains("maxBet") ? Math.Max(1, f.LiveNumber("maxBet", 10000)) : 10000) },
            { "remaining", "12" }, { "reason", "not enough points" }, { "rank", "1" }, { "score", Amount(2500) },
            { "medal", "🥇" }, { "count", "5" }, { "latestTag", "v2.0.0" }, { "error", "timeout" },
            { "addictedCut", (keys.Contains("addictedPayoutCut") ? f.LiveNumber("addictedPayoutCut", 50) : 50).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) }
        };
        foreach (KeyValuePair<string, string> fixedSample in ctx.Spec.Samples)
            samples[fixedSample.Key] = fixedSample.Value;
        return samples;
    }
}
