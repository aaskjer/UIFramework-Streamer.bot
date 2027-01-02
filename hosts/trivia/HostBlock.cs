// --- UIFramework host block (keep identical in every action of this host that reads the settings) ---
public static class UiSchema
{
    public sealed class Setting
    {
        public string Key; public object Default; public string Kind, Page, Section, Group, Label, Help, Unit, Requires, Confirm, Platform, Row;
        public double? Min, Max, Factor; public bool UnlimitedAtZero, Hidden;
        public string[] Options, Placeholders, Aliases; public double? AliasFactor;
        public string PlaceholderStyle;
        public string[] Columns; public string File, Field;
        public string Global, OptionsFrom;
        public int? Every; public bool SaveFirst;
        public string RowKey, Filter; public bool FixedRows, RowNumbers = true;
        public bool? FitWidth;
        public bool Transient, Live, Panel, Auto, Ask;
        public bool TwitchOnly;
        public string FollowsAction, SetsAction;
        public bool Masked;
        public string Hint, Style, Files;
        public string Format;
        public string RowsFrom;
        public string ShowWhen; public string[] Shows;
        public string[] OptionHelp;
        public bool ReadOnly; public double? Step;
        public string Tab;
    }

    public static Setting S(string key, object @default, string page = null, string label = null, string help = null, string kind = null,
        string section = null, double? min = null, double? max = null, string unit = null, double? factor = null, bool unlimitedAtZero = false,
        string[] options = null, string requires = null, string confirm = null, bool hidden = false, string[] aliases = null, double? aliasFactor = null,
        string[] columns = null, string file = null, string field = null, bool transient = false, bool live = false, bool panel = false, bool auto = false,
        string platform = null, bool twitchOnly = false, string row = null, bool masked = false, string showWhen = null, string[] shows = null,
        bool readOnly = false, double? step = null, string group = null, bool ask = false,
        string global = null, string optionsFrom = null, int? every = null, bool saveFirst = false,
        string rowKey = null, bool fixedRows = false, string filter = null, string hint = null, string format = null, string rowsFrom = null,
        bool rowNumbers = true, bool? fitWidth = null, string followsAction = null, string setsAction = null, string tab = null, string style = null, string files = null,
        string[] placeholders = null, string[] optionHelp = null)
    {
        return new Setting
        {
            Tab = tab, Style = style, Files = files, Placeholders = placeholders, OptionHelp = optionHelp,
            Key = key, Default = @default, Page = page, Label = label, Help = help, Kind = kind, Section = section, Min = min, Max = max,
            Unit = unit, Factor = factor, UnlimitedAtZero = unlimitedAtZero, Options = options, Requires = requires, Confirm = confirm,
            Hidden = hidden, Aliases = aliases, AliasFactor = aliasFactor, Columns = columns, File = file, Field = field,
            Transient = transient, Live = live, Panel = panel, Auto = auto, Platform = platform, TwitchOnly = twitchOnly, Row = row, Masked = masked,
            ShowWhen = showWhen, Shows = shows, ReadOnly = readOnly, Step = step, Group = group, Ask = ask,
            Global = global, OptionsFrom = optionsFrom, Every = every, SaveFirst = saveFirst,
            RowKey = rowKey, FixedRows = fixedRows, Filter = filter, Hint = hint, Format = format, RowsFrom = rowsFrom, RowNumbers = rowNumbers,
            FitWidth = fitWidth, FollowsAction = followsAction, SetsAction = setsAction
        };
    }

    public static Setting Msg(string group, string key, string @default, string label, string help, string[] placeholders, string alias = null,
        string file = null, string field = null, string placeholderStyle = null)
        => new Setting { Key = key, Default = @default, Kind = "template", Page = "messages", Group = group, Label = label, Help = help,
                         Placeholders = placeholders, Aliases = alias == null ? null : new[] { alias }, File = file, Field = field,
                         PlaceholderStyle = placeholderStyle };

    public static string ToJson(string host, string version, string settingsFile) => ToJson(host, version, settingsFile, null);

    public static string ToJson(string host, string version, string settingsFile, UiCurrency currency) => ToJson(host, version, settingsFile, currency, null, null);

    public static string ToJson(string host, string version, string settingsFile, UiCurrency currency,
        System.Collections.Generic.IDictionary<string, string> arguments, string locked)
    {
        var settings = new Newtonsoft.Json.Linq.JArray();
        foreach (var s in Table)
            settings.Add(ToJson(s));
        var root = new Newtonsoft.Json.Linq.JObject { ["host"] = host, ["version"] = version, ["settingsFile"] = settingsFile, ["settings"] = settings };
        if (Window != null) root["window"] = Window.ToJson();
        if (Window != null && Window.LangMap.Count > 0) root["lang"] = Window.LangMap;
        if (currency != null && currency.Detected) root["currency"] = currency.ToJson();
        if (arguments != null && arguments.Count > 0)
        {
            var map = new Newtonsoft.Json.Linq.JObject();
            foreach (var pair in arguments) map[pair.Key] = pair.Value;
            root["arguments"] = map;
        }
        if (!string.IsNullOrWhiteSpace(locked))
        {
            var map = new Newtonsoft.Json.Linq.JObject();
            foreach (var line in locked.Split('\n'))
            {
                string entry = line.Trim();
                int bar = entry.IndexOf('|');
                string key = (bar < 0 ? entry : entry.Substring(0, bar)).Trim();
                if (key.Length > 0) map[key] = bar < 0 ? "" : entry.Substring(bar + 1).Trim();
            }
            if (map.Count > 0) root["lockedFields"] = map;
        }
        return root.ToString(Newtonsoft.Json.Formatting.None);
    }

    public static Newtonsoft.Json.Linq.JObject ToJson(Setting s)
    {
        var item = new Newtonsoft.Json.Linq.JObject { ["key"] = s.Key, ["default"] = s.Default == null ? Newtonsoft.Json.Linq.JValue.CreateNull() : Newtonsoft.Json.Linq.JToken.FromObject(s.Default) };
        if (s.Kind != null) item["kind"] = s.Kind;
        if (s.Page != null) item["page"] = s.Page;
        if (s.Tab != null) item["tab"] = s.Tab;
        if (s.Section != null) item["section"] = s.Section;
        if (s.Group != null) item["group"] = s.Group;
        if (s.Label != null) item["label"] = s.Label;
        if (s.Help != null) item["help"] = s.Help;
        if (s.Min.HasValue) item["min"] = s.Min.Value;
        if (s.Max.HasValue) item["max"] = s.Max.Value;
        if (s.Unit != null) item["unit"] = s.Unit;
        if (s.Platform != null) item["platform"] = s.Platform;
        if (s.Factor.HasValue) item["factor"] = s.Factor.Value;
        if (s.UnlimitedAtZero) item["unlimitedAtZero"] = true;
        if (s.Hidden) item["hidden"] = true;
        if (s.Requires != null) item["requires"] = s.Requires;
        if (s.Confirm != null) item["confirm"] = s.Confirm;
        if (s.Options != null)
        {
            var options = new Newtonsoft.Json.Linq.JArray();
            foreach (var option in s.Options)
            {
                int bar = option.IndexOf('|');
                options.Add(bar < 0 ? (Newtonsoft.Json.Linq.JToken)option : new Newtonsoft.Json.Linq.JObject { ["value"] = option.Substring(0, bar), ["label"] = option.Substring(bar + 1) });
            }
            item["options"] = options;
        }
        if (s.Placeholders != null) item["placeholders"] = new Newtonsoft.Json.Linq.JArray(s.Placeholders);
        if (s.PlaceholderStyle != null) item["placeholderStyle"] = s.PlaceholderStyle;
        if (s.Columns != null)
        {
            var columns = new Newtonsoft.Json.Linq.JArray();
            foreach (var column in s.Columns)
            {
                var parts = new System.Collections.Generic.List<string>(column.Split('|'));
                var cell = new Newtonsoft.Json.Linq.JObject { ["key"] = parts[0], ["kind"] = parts.Count > 1 ? parts[1] : "string" };
                while (parts.Count > 3 || (parts.Count == 3 && (parts[2] == "readonly" || parts[2] == "twitch" || parts[2] == "youtube" || parts[2] == "kick")))
                {
                    string last = parts[parts.Count - 1];
                    if (last == "readonly") cell["readOnly"] = true;
                    else if (last == "twitch" || last == "youtube" || last == "kick") cell["platform"] = last;
                    else break;
                    parts.RemoveAt(parts.Count - 1);
                }
                cell["label"] = parts.Count > 2 ? string.Join("|", parts.GetRange(2, parts.Count - 2).ToArray()) : parts[0];
                columns.Add(cell);
            }
            item["columns"] = columns;
        }
        if (s.File != null) item["file"] = s.File;
        if (s.Transient) item["transient"] = true;
        if (s.Live || (s.Ask && s.Kind != "action")) item["live"] = true;
        if (s.Ask) item["ask"] = true;
        if (s.Panel) item["panel"] = true;
        if (s.Auto) item["auto"] = true;
        if (s.TwitchOnly) item["twitchOnly"] = true;
        if (s.Style != null) item["style"] = s.Style;
        if (s.Files != null) item["files"] = s.Files;
        if (s.FollowsAction != null) item["followsAction"] = s.FollowsAction;
        if (s.SetsAction != null) item["setsAction"] = s.SetsAction;
        if (s.Masked) item["masked"] = true;
        if (s.Hint != null) item["hint"] = s.Hint;
        if (s.ReadOnly) item["readOnly"] = true;
        if (s.Step.HasValue) item["step"] = s.Step.Value;
        if (s.ShowWhen != null) item["showWhen"] = s.ShowWhen;
        if (s.Shows != null)
        {
            var shows = new Newtonsoft.Json.Linq.JObject();
            foreach (var entry in s.Shows)
            {
                int colon = entry.IndexOf(':');
                if (colon <= 0) continue;
                var keys = shows[entry.Substring(0, colon).Trim()] as Newtonsoft.Json.Linq.JArray;
                if (keys == null) shows[entry.Substring(0, colon).Trim()] = keys = new Newtonsoft.Json.Linq.JArray();
                foreach (var key in entry.Substring(colon + 1).Split(','))
                    if (key.Trim().Length > 0) keys.Add(key.Trim());
            }
            item["shows"] = shows;
        }
        if (s.OptionHelp != null)
        {
            var optionHelp = new Newtonsoft.Json.Linq.JObject();
            foreach (var entry in s.OptionHelp)
            {
                int colon = entry.IndexOf(':');
                if (colon > 0) optionHelp[entry.Substring(0, colon).Trim()] = entry.Substring(colon + 1).Trim();
            }
            item["optionHelp"] = optionHelp;
        }
        if (s.Row != null) item["row"] = s.Row;
        if (s.Global != null) item["global"] = s.Global;
        if (s.OptionsFrom != null) item["optionsFrom"] = s.OptionsFrom;
        if (s.Every.HasValue) item["every"] = s.Every.Value;
        if (s.SaveFirst) item["saveFirst"] = true;
        if (s.RowKey != null) item["rowKey"] = s.RowKey;
        if (s.FixedRows) item["fixedRows"] = true;
        if (!s.RowNumbers) item["rowNumbers"] = false;
        if (s.FitWidth.HasValue) item["fitWidth"] = s.FitWidth.Value;
        if (s.Filter != null) item["filter"] = s.Filter;
        if (s.Format != null) item["format"] = s.Format;
        if (s.RowsFrom != null) item["rowsFrom"] = s.RowsFrom;
        if (s.Field != null) item["field"] = s.Field;
        if (s.Aliases != null) item["aliases"] = new Newtonsoft.Json.Linq.JArray(s.Aliases);
        if (s.AliasFactor.HasValue && s.Aliases != null && s.Aliases.Length > 0) item["aliasFactors"] = new Newtonsoft.Json.Linq.JObject { [s.Aliases[0]] = s.AliasFactor.Value };
        return item;
    }

    public static UiPage P(string id, string title = null, string icon = null, params string[] fields) => new UiPage(id, title, icon, fields);
    public static UiTab T(string id, string title = null, params string[] fields) => new UiTab(id, title, fields);
    public static UiSection H(string heading, params object[] lines) => new UiSection(heading, lines);
    public static UiLine Cmd(string command, string what) => new UiLine(new Newtonsoft.Json.Linq.JObject { ["command"] = command, ["what"] = what });
    public static UiLine Note(string note) => new UiLine(new Newtonsoft.Json.Linq.JObject { ["note"] = note });
    public static UiLine Link(string text, string url) => new UiLine(new Newtonsoft.Json.Linq.JObject { ["link"] = text, ["url"] = url });
    public static UiLine Credit(string label, string text) => new UiLine(new Newtonsoft.Json.Linq.JObject { ["credit"] = label, ["text"] = text });
    public static string[] C(string command, string globalKey, string userKey) => new[] { command, globalKey, userKey };
    public static string[] State(string when, string text, string tone = null, string tooltip = null) => new[] { when, text, tone, tooltip };
    public static string[] Tr(string name, string code, string what = null, params string[] args)
    {
        var parts = new System.Collections.Generic.List<string> { name, code, what };
        if (args != null) parts.AddRange(args);
        return parts.ToArray();
    }
    public static string[] Act(string name, string actionId, string title = null) => new[] { name, actionId, title };
    public static string[] Old(string actionId, params string[] map)
    {
        var parts = new System.Collections.Generic.List<string> { actionId };
        if (map != null) parts.AddRange(map);
        return parts.ToArray();
    }
    public static UiLine Tip(string target, string title = null, string text = null, bool act = false)
    {
        var tip = new Newtonsoft.Json.Linq.JObject();
        if (target != null) tip["target"] = target;
        if (title != null) tip["title"] = title;
        if (text != null) tip["text"] = text;
        if (act) tip["act"] = true;
        return new UiLine(tip);
    }

    public static UiText K(string key, string label, string help = null) => new UiText("keys", key, help == null ? (Newtonsoft.Json.Linq.JToken)label : new Newtonsoft.Json.Linq.JObject { ["label"] = label, ["help"] = help });
    public static UiText Pg(string id, string title) => new UiText("pages", id, title);
    public static UiText Tx(string declared, string translation) => new UiText("texts", declared, translation);
    public static UiText Ui(string key, string text) => new UiText("ui", key, text);
    public static UiText Ph(string placeholder, string help) => new UiText("placeholders", placeholder, help);

    public static string Var(string actionName) => "uiframework.schema." + Clean(actionName);

    public static string Clean(string actionName)
    {
        var chars = (actionName ?? "").Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_' && chars[i] != ' ' && chars[i] != '.' && chars[i] != '-') chars[i] = '_';
        return new string(chars);
    }

    public static Setting Find(string key)
    {
        foreach (var s in Table)
            if (s.Key == key) return s;
        return null;
    }

    // ---- The window: title, pages, help, about, log. Null: the settings action carries a spec of its own. ----
    public static readonly UiWindow Window = new UiWindow("Trivia Game", releases: "aaskjer/Trivia-Game", logo: "https://github.com/aaskjer/Trivia-Game/blob/main/Assets/TG/Trivia-Game.png?raw=true", logPrefix: "[Trivia Game/Settings]", width: 860.0, height: 720.0)
        .Trigger("Trivia: Round Started", "trivia_onRoundStart", "A question went out to chat.")
        .Triggers(new[] { "roundOutcome=WIN", "roundPlatform=twitch", "roundId=12", "roundBlitz=false", "roundQuestion=What is the capital of Australia?", "roundCorrectAnswer=Canberra", "roundCategory=Geography", "roundDifficulty=medium", "roundSource=opentdb", "roundAnswers=7", "roundWinners=alice, bob", "roundWinnerCount=2", "roundPoints=300", "roundCurrency=Points" },
            Tr("Trivia: Round Won", "trivia_onWin", "A round ended with at least one right answer."),
            Tr("Trivia: Round Timeout", "trivia_onTimeout", "The time ran out and nobody had it right.", "roundOutcome=NO-WINNER", "roundWinners=", "roundWinnerCount=0", "roundPoints=0"),
            Tr("Trivia: Round Skipped", "trivia_onSkip", "The question was skipped.", "roundOutcome=SKIPPED", "roundWinners=", "roundWinnerCount=0", "roundPoints=0"),
            Tr("Trivia: Round ForceEnd", "trivia_onForceEnd", "A moderator ended the round.", "roundOutcome=FORCE-END", "roundWinners=", "roundWinnerCount=0", "roundPoints=0"))
        .Trigger("Trivia: Ad Break Started", "trivia_onAdBreak", "A Twitch ad break started; with 'Start a round when ads start' on, a round starts with it.", "adLength=90", "adRounds=1")
        .Trigger("Trivia: Ad Break Ended", "trivia_onAdBreakEnd", "The ad break's length has passed.", "adLength=90")
        .Method("StartRound", "Starts a round, with no cooldown and no moderator check. Returns false when none started.", "triviaPlatform=in: twitch, youtube, kick or all", "triviaRounds=in: how many rounds", "triviaCategory=in: a category by name", "triviaStarted=out: whether a round began", "triviaStartedOn=out: the platforms it began on")
        .Method("GetLastRoundResult", "Sets the round arguments of the last settled round, the same the triggers carry.")
        .Pages(P("game", "Game", "❓"), P("automation", "Automation", "⏱️"), P("questions", "Questions", "📝"), P("sources", "Sources", "🌐"), P("suggestions", "Suggestions", "💡"), P("access", "Access", "👥"), P("messages", "Messages", "💬"), P("overlay", "Overlay", "📺"), P("log", "Log", "📜"), P("help", "How to play", "📖"), P("about", "About", "ℹ️"))
        .Senders(cooldownGroup: "Cooldown")
        .Pill("overlayEnabled", "Overlay on", "Overlay off", tooltip: "Whether rounds reach the OBS overlay, from the Overlay page.")
        .Pill("autoStartEnabled", "Auto start on", "Auto start off", tooltip: "Whether rounds start themselves on Streamer.bot's timed action, from the Automation page.")
        .Pill("isChannelPointsTrigger", "Channel points", "Chat command", tooltip: "How rounds start on Twitch, from the Access page. YouTube and Kick always use the chat command.")
        .Samples("userName", "mirabel_tv", "targetUser", "kjell_plays", "winners", "@mirabel_tv, @nova_rae", "answer", "Ada Lovelace", "correctAnswer", "Ada Lovelace", "index", "2",
                 "difficulty", "MEDIUM", "category", "Science: Computers", "categories", "history, music, film", "seconds", "20", "minutes", "15", "points", "2.159", "pointsName", "Points",
                 "total", "18.420", "rounds", "3", "current", "2", "remaining", "2", "requested", "9", "count", "3", "max", "200", "answerMax", "60",
                 "rank", "1", "user", "mirabel_tv", "wins", "42", "blitzwins", "17", "blitzpoints", "9.300", "topn", "5", "platform", "Twitch", "target", "kjell_plays", "medal", "🥇")
        .Answer("checkSource", "opentdb answered - questions can be fetched.")
        .Answer("difficulty", "{\"set\":{\"answerTimeSeconds\":60,\"normalCountdownStartSeconds\":30,\"blitzAnswerTimeSeconds\":20,\"blitzCountdownStartSeconds\":10,\"fuzzyTolerance\":2,\"minLengthForFuzzy\":4},\"status\":\"Standard filled in; save to keep it.\"}")
        .Answer("difficultyNow", "{\"set\":{\"difficulty\":\"standard\"},\"lines\":[{\"text\":\"Standard · 60 s to answer, first reminder at 30 s\",\"big\":true},\"Blitz rounds: 20 s to answer, first reminder at 10 s.\",\"Spelling: up to 2 characters may differ, in answers of 4 characters or more.\"]}")
        .Answer("setupObsOverlay", "OBS is not connected on connection #0. Connect it in Streamer.bot under Stream Apps, OBS Studio, then try again.")
        .Answer("overlaySample", "Sent. If nothing shows in OBS within a few seconds, check that Streamer.bot's WebSocket server is running on the port above.")
        .Answer("copyOverlayUrl", "Copied. Paste it into the URL of a Browser source in OBS.")
        .Answer("overlayDemo", "The demo opened in your browser. To place the source in OBS, use Show a sample round.")
        .Answer("openOverlayFolder", "Opened Chat Games\\Trivia Game\\Overlay.")
        .Answer("openQuestionsFolder", "Opened Chat Games\\Trivia Game.")
        .Log("Chat Games/Logs", "Trivia-log*.txt",
            columns: new[] { "User|User", "Platform|Platform", "Round|RoundId", "Blitz|Blitz", "Source|Source", "Answer|Answer", "Match|Match", "Correct|CorrectAnswer", "Change|Change", "Total|Total", "Reason|Reason" },
            results: new[] { "AUTO-START", "ROUND-START", "ROUND-END", "ANSWER", "ANSWER-DUP", "WIN", "BLITZ-WIN", "NO-WINNER", "AWARD", "SERIES", "FORCE-END", "SUGGEST", "ADDICTED", "REFUND", "STALE-TIMEOUT", "CACHE", "SOURCE-LOAD" },
            platforms: new[] { "twitch", "youtube", "kick" },
            emptyText: "No rounds logged yet. Every round, answer, payout and suggestion lands here; one Trivia-log-YYYY-MM-DD.txt per day, kept until you delete it.")
        .Help(
            H("A round",
                Note("A question is posted with its answer options numbered. Viewers answer in chat before the timer runs out. In a normal round everyone who got it right wins; in a blitz round the first correct answer ends it immediately."),
                Cmd("!trivia", "starts a round. Restricted to moderators while 'Only moderators may start' is on, and replaced by a channel point redemption while rounds start from channel points."),
                Cmd("!trivia <category>", "starts a round on a named category: '!trivia history', '!trivia video games'. Short forms work too: tv, movies, anime, maths. With Wikidata as the source the topics are geography, science, art, literature, film and music. Needs 'Let chat pick the category' on the Game page."),
                Cmd("!trivia <n> <category>", "both at once: '!trivia 3 science' plays three science rounds. The category sticks for the whole run."),
                Cmd("<answer>", "just type in chat: the option number, the option text, a near-enough spelling, whichever of those you allow on the Game page."),
                Cmd("!suggest q | correct | wrong | wrong", "adds a question of the viewer's own to the pool, guarded by a channel point reward or a Streamer.bot group. Set it up on the Suggestions page."),
                Cmd("!skiptrivia", "throws the current question away without scoring it. The answer is not revealed."),
                Cmd("!forceendtrivia", "ends the round early but still scores it: answers already submitted count, and the answer is revealed. Stops a back-to-back series too. Always mod-only."),
                Cmd("!ta add|remove <user>", "adds or removes a viewer from the Addicted list, whose wins pay out less (the cut is set on the Access page). Writes straight to the Access page."),
                Cmd("!triviascoreboard", "posts the top players for the platform the command came from."),
                Cmd("!tstats  ·  !tss <user>", "your own trivia stats, or somebody else's if you name them."),
                Note("These are the commands' default names; you may have bound them to other words in Streamer.bot.")),
            H("How answers are matched",
                Note("Each answer is checked against the options in a fixed order, and the first rule that matches wins. Only a viewer's first answer counts; answering again just gets a reminder of what they already submitted."),
                Cmd("1. Exact text", "the option typed out, ignoring capitalisation."),
                Cmd("2. Option number", "1, 2, 3 or 4. Skipped when an option is itself that number, so a question whose answers are numbers still behaves."),
                Cmd("3. Normalized text", "the same answer ignoring spacing, punctuation and case."),
                Cmd("4. Close spelling", "within the Fuzzy tolerance. The closest option wins, and a genuine tie is thrown away rather than guessed at. Numbers never count as close: 1995 is not 1994.")),
            H("For your own actions",
                Note("Every round fires a custom trigger (Custom > Chat Game > Trivia Game): Trivia: Round Started when the question goes out, then Trivia: Round Won, Trivia: Round Timeout, Trivia: Round Skipped or Trivia: Round ForceEnd when it ends, with the round as arguments: roundOutcome, roundPlatform, roundId, roundBlitz, roundQuestion, roundCorrectAnswer, roundCategory, roundDifficulty, roundSource, roundAnswers, roundWinners, roundWinnerCount, roundPoints and roundCurrency. GetLastRoundResult, run with an Execute C# Method sub-action on the game action, hands the same arguments to any other action.")),
            H("Where things are kept",
                Cmd("configs.json", "everything on these pages, the messages included, under Chat Games\\Trivia Game."),
                Cmd("Trivia-Questions.json", "your own questions, next to it; the Questions page edits it."),
                Cmd("Sources\\", "what Wikidata, OdeNet, PokeAPI and IGDB answered, kept so a round needs no new request."),
                Cmd("Overlay\\trivia-overlay.html", "the overlay page OBS loads, written whenever you copy its URL or save with the overlay on."),
                Cmd("Logs\\Trivia-log-YYYY-MM-DD.txt", "the action log the Log page reads, one file per day."),
                Cmd("uiframework.layout.json", "your layout of this window: theme, language, renamed or hidden pages and fields.")))
        .About(credits: "Responsible: aaskjer\nCredits: nate1280 / Streamer.bot, opentdb, Wikidata, OdeNet, PokeAPI, IGDB and YOU ♡",
            sections: new[]
            {
                H("Needs a points system",
                    Note("Winners are paid with the points of a currency system. These two are picked up without any setup:"),
                    Link("Currency Core by StreamUP", "https://streamup.tips/product/currency-core"),
                    Link("LOYALTY POINTS by tawmae", "https://tawmae.xyz/loyalty-points"),
                    Note("Anything else works too: name its variable on the Game page. With 'Pay out points' off, rounds are played for the answer alone.")),
                H("Question sources",
                    Link("opentdb, the Open Trivia Database", "https://opentdb.com/"),
                    Link("Wikidata", "https://www.wikidata.org/"),
                    Link("OdeNet, the Open German WordNet", "https://github.com/hdaSprachtechnologie/odenet"),
                    Link("PokeAPI", "https://pokeapi.co/"),
                    Link("IGDB", "https://www.igdb.com/"),
                    Note("opentdb is an independent open-source project used through its free API; if you like it, support it or contribute questions. Wikidata's facts are free for any use (CC0). OdeNet by Melanie Siegel and Francis Bond is licensed CC BY-SA 4.0, and the definitions shown in chat are taken from it. Pokémon data comes from PokeAPI; Pokémon and its names are trademarks of Nintendo, Creatures and GAME FREAK. Video game data is provided by IGDB.com. None of these projects is affiliated with or endorses Trivia Game."))
            },
            links: new[] { Link("Trivia Game on the Streamer.bot Discord", "https://discord.com/channels/834650675224248362/1519697548791644241/1519697548791644241"), Link("aaskjer on Twitch", "https://twitch.tv/aaskjer") })
        .Cooldowns(C("0137a7a6-79b0-46a2-937f-71e23479c140", "globalCooldown", "userCooldown"))   // !trivia
        // German: the game's own keys and texts; sections, pages and the shared keys come from the conventions.
        .Lang("de",
                Pg("automation", "Automatisierung"),
                Pg("questions", "Fragen"),
                Pg("sources", "Quellen"),
                Pg("suggestions", "Vorschläge"),
                K("difficulty", "Schwierigkeit", "Setzt Antwortzeiten, Countdown-Erinnerungen und Schreibtoleranz auf einmal, von Entspannt (zwei Minuten und die lockerste Schreibprüfung) bis Brutal (eine halbe Minute, keine unscharfe Zuordnung). Jede dieser Zahlen lässt sich unten weiter von Hand ändern; Eigene sind deine eigenen Zahlen."),
                K("difficultyNote", null, "Eine Stufe des Reglers füllt die sechs Zahlen aus, für die sie steht; gespeichert wird erst, wenn du speicherst. Das Spiel liest nur die Zahlen, du kannst sie danach also feinjustieren: der Regler zeigt dann Eigene oder die Stufe, zu der sie passen."),
                K("difficultyNow", "So läuft eine Runde", "Was eine Runde mit den sechs Zahlen ergibt, wie sie auf dieser Seite stehen, gespeichert oder nicht. Der Regler folgt ihnen: er zeigt die Stufe, zu der sie passen, oder Eigene."),
                K("answerTimeSeconds", "Antwortzeit", "Wie lange eine normale Runde Antworten annimmt, in Sekunden."),
                K("normalCountdownStartSeconds", "Erste Erinnerung bei", "Verbleibende Sekunden, bei denen der Chat die erste Countdown-Erinnerung bekommt. Die zweite kommt bei der Hälfte davon, die dritte bei der Hälfte davon, höchstens 5. Nur die Rundenlänge begrenzt das. 0 schickt keine Erinnerungen."),
                K("delayBetweenRoundsSeconds", "Pause zwischen Runden", "Die Pause zwischen dem Ergebnis einer Runde und der Frage der nächsten, in einer Serie. Mit eingeschaltetem Overlay mindestens so lange, wie es das Ergebnis und die Bestenliste danach zeigt."),
                K("defaultDifficulty", "Schwierigkeit", "Wie schwer die Fragen von opentdb, Wikidata, OdeNet, PokeAPI und IGDB sind. Deine eigenen Fragen werden auf der Seite Fragen gefiltert."),
                K("defaultQuestionType", "Fragetyp", "Welche Form von Frage von opentdb, Wikidata, OdeNet, PokeAPI und IGDB gezogen werden darf."),
                K("defaultCategoryId", "Kategorie-ID", "Die opentdb-Kategorie jeder Runde. 0 heißt jede Kategorie. Namen und Nummern stehen auf opentdb.com/api_config.php. Die anderen Quellen ignorieren sie."),
                K("allowCategoryChoice", "Chat darf die Kategorie wählen", "Zuschauer dürfen beim Start eine Kategorie nennen, etwa '!trivia history'. Angeboten werden nur Kategorien, aus denen eine Runde gezogen werden könnte."),
                K("showDetails", "Schwierigkeit und Kategorie zur Frage zeigen", "Aus, und die Fußzeile der Frage nennt nur die Antwortzeit."),
                K("autoStartNextRoundAfterSkip", "Nach einem Skip die nächste Runde starten", "Ein Skip holt eine neue Frage, statt den Lauf zu beenden. Eine gewählte Kategorie bleibt."),
                K("allowMultipleRounds", "Mehrere Runden nacheinander erlauben", "'!trivia 3' stellt drei Runden in die Reihe. Aus, und jeder Start spielt genau eine."),
                K("maxRoundsPerCommand", "Höchstens je Befehl", "Die Obergrenze für eine in den Startbefehl getippte Zahl."),
                K("blitzNote", null, "Eine Blitzrunde endet mit der ersten richtigen Antwort, statt die Uhr ablaufen zu lassen. Welche Runden eine werden, ist Zufall."),
                K("enableBlitzTrivia", "Blitzrunden erlauben", "Aus, und jede Runde läuft ihre volle Antwortzeit."),
                K("blitzChance", "Chance", "Wie oft eine Runde zur Blitzrunde wird, in Prozent."),
                K("blitzAnswerTimeSeconds", "Antwortzeit", "Wie lange eine Blitzrunde Antworten annimmt, in Sekunden."),
                K("blitzCountdownStartSeconds", "Erste Erinnerung bei", "Verbleibende Sekunden, bei denen eine Blitzrunde ihre erste Erinnerung bekommt. 0 schickt keine Erinnerungen."),
                K("matchingNote", null, "Alle vier aus, und keine Antwort kann je angenommen werden."),
                K("allowNumericAnswers", "Per Optionsnummer", "'2' tippen wählt die zweite Option."),
                K("allowExactTextAnswers", "Genau wie geschrieben", "Der Antworttext, ohne Groß- und Kleinschreibung."),
                K("allowNormalizedTextAnswers", "Ohne Satzzeichen und Akzente", "'Paris.' und 'paris' zählen beide."),
                K("allowFuzzyTextAnswers", "Ähnliche Schreibweisen", "Ein echter Tippfehler zählt noch, innerhalb der Toleranz darunter."),
                K("fuzzyTolerance", "Unschärfe-Toleranz", "Wie viele Zeichen abweichen dürfen, bevor eine Antwort abgelehnt wird."),
                K("minLengthForFuzzy", "Mindestlänge für Unschärfe", "Kurze Antworten werden nie unscharf zugeordnet. Halte das über der Toleranz, sonst zählen wirklich verschiedene Wörter."),
                K("autoStartNote", null, "Eine zeitgesteuerte Streamer.bot-Aktion bietet nach ihrem eigenen Takt jeder Plattform eine Runde an, auf der du live bist, jede beurteilt nach ihrem eigenen Chat und ihrer eigenen laufenden Runde. Lässt sich nicht feststellen, ob du live bist, entscheidet der Chat der letzten Minuten."),
                K("autoStartEnabled", "Runden automatisch starten", "Schaltet die zeitgesteuerte Aktion in Streamer.bot von hier aus an und aus."),
                K("autoStartIntervalMinutes", "Alle (min)", "Wie lange zwischen automatischen Runden. Mit zufälliger Zeit die kürzeste Wartezeit."),
                K("autoStartRandom", "Zufällige Zeit", "Jede Wartezeit wird neu gezogen, zwischen Alle und Höchstens, sodass der Chat nicht weiß, wann die nächste Runde kommt."),
                K("autoStartIntervalMaxMinutes", "Höchstens (min)", "Die längste Wartezeit einer zufälligen Zeit."),
                K("adBreakNote", null, "Nur Twitch. Während Werbung läuft, sehen die Zuschauer den Stream nicht, aber der Chat funktioniert wie immer: ein guter Moment für eine Runde. Streamer.bot sagt dem Spiel, wann ein Werbeblock startet und wie lange er läuft; das Spiel betrachtet ihn als beendet, sobald diese Zeit um ist."),
                K("adBreakStart", "Runde starten, wenn Werbung startet", "Startet auf deinem Twitch-Kanal ein Werbeblock, startet mit ihm eine Runde, so viele Runden nacheinander, wie in den Block passen (innerhalb von 'Höchstens je Befehl', und eine, solange 'Mehrere Runden nacheinander erlauben' aus ist). Dafür braucht es keine Abklingzeit und keinen Moderator. Eine laufende Runde bleibt unberührt."),
                K("adBreakAnnounce", "Vor der Werbung ankündigen", "Eine Zeile im Chat vor dem Werbeblock, damit die Zuschauer wissen, dass mit ihm eine Runde kommt. Die Zeile steht auf der Seite Nachrichten."),
                K("adBreakAnnounceMinutes", "Minuten vorher", "Wie lange vor der Werbung die Zeile gesendet wird, 1 bis 5. Twitch meldet einen Werbeblock ab fünf Minuten vorher."),
                K("adBreakBonusPercent", "Bonus während der Werbung", "Wie viel mehr eine Twitch-Runde zahlt, die während eines Werbeblocks gestartet wurde, in Prozent, egal wer sie gestartet hat. 0 für keinen. Zählt vor dem Abzug für Süchtige."),
                K("adBreakOnly", "Runden nur während der Werbung", "Auf Twitch können Zuschauer eine Runde nur starten, während Werbung läuft; Moderatoren und der Broadcaster immer, ebenso der Timer oben und deine eigenen Actions. YouTube und Kick sind nicht betroffen."),
                K("autoStartMinChatLines", "Erst nach Chat-Zeilen", "Wie viele Zeilen der Chat einer Plattform seit ihrer letzten automatischen Runde geschrieben haben muss. Sind es zu wenige, wartet die Runde auf den nächsten Durchgang des Timers. 0 verlangt keine."),
                K("autoStartRounds", "Runden je Durchgang", "Wie viele Runden ein Durchgang des Timers spielt. Immer eine, solange 'Mehrere Runden nacheinander erlauben' aus ist."),
                K("autoStartChatActivityMinutes", "Chat innerhalb (min)", "Wie frisch der Chat sein muss, damit die automatische Runde stattfindet."),
                K("autoStartRequireChatActivity", "Nur wenn der Chat aktiv war", "Aus, und eine Runde wird nach Plan angeboten, ob jemand da ist oder nicht, auf jeder Plattform, auf der du live bist."),
                K("awardPoints", "Punkte auszahlen", "Aus, und Runden werden um nichts als die Antwort gespielt."),
                K("baseWinPoints", "Basisgewinn", "Was ein Gewinn vor den Multiplikatoren darunter zahlt."),
                K("pointsVariable", "Punkte-Variable", "Die Variable, in der deine Punkte liegen. Currency Core von StreamUP und LOYALTY POINTS von tawmae werden von selbst gefunden; ändere das nur für ein eigenes Punktesystem."),
                K("pointsName", "Im Chat genannt als", "Was {pointsName} im Chat sagt, etwa 'Coins' oder 'Gems'. Nur die Wortwahl ändert sich."),
                K("payoutNote", null, "Auf den Basisgewinn angewandt, je nach Frage. Die Online-Quellen kennen nur leicht, mittel und schwer; Sehr schwer gibt es für Fragen, die du selbst schreibst."),
                K("easyMultiplier", "Leicht", "Multiplikator für eine leichte Frage."),
                K("mediumMultiplier", "Mittel", "Multiplikator für eine mittlere Frage."),
                K("hardMultiplier", "Schwer", "Multiplikator für eine schwere Frage."),
                K("veryHardMultiplier", "Sehr schwer", "Multiplikator für eine sehr schwere eigene Frage."),
                K("blitzMultiplier", "Blitz", "Kommt bei einer Blitzrunde obendrauf."),
                K("subscriberBoostEnabled", "Abonnenten-Bonus", "Zahlt Abonnenten mehr. Boni addieren sich und gelten nach den Multiplikatoren oben."),
                K("subscriberBoostPercent", "Abonnenten", "Wie viel mehr ein Abonnent gewinnt, in Prozent."),
                K("vipBoostEnabled", "VIP-Bonus", "Zahlt VIPs mehr. Boni addieren sich und gelten nach den Multiplikatoren oben."),
                K("vipBoostPercent", "VIP", "Wie viel mehr ein VIP gewinnt, in Prozent."),
                K("addictedNote", null, "Zuschauern auf der Süchtigen-Liste wird von dem, was oben herauskommt, der Abzug für Süchtige abgezogen. Liste und Abzug sind auf der Seite Zugriff."),
                K("scoreboardTopN", "Angezeigte Plätze", "Wie viele Zuschauer die Bestenliste nennt."),
                K("broadcasterAllowed", "Den Broadcaster aufnehmen", "Aus, und dein eigenes Konto erscheint nie auf der Liste."),
                K("botAllowed", "Den Bot aufnehmen", "Aus, und dein Bot-Konto erscheint nie auf der Liste."),
                K("blockedFromBoard", "Von der Liste ausgeschlossen", "Konten, die von der Bestenliste bleiben, was die beiden Schalter oben auch sagen; andere Bots zum Beispiel."),
                K("resetNote", null, "Einen Reset einzuschalten scharft ihn nur: der erste Wisch kommt an der nächsten Monatsgrenze, nie mitten im Monat. Einen Tag, den der Monat nicht hat, den 31. im Februar, nimmt sein letzter Tag."),
                K("resetAllMonthly", "Jede Plattform monatlich zurücksetzen", "Setzt die Statistik jedes Zuschauers einmal im Monat auf allen drei Plattformen auf null."),
                K("resetTwitchMonthly", "Twitch", "Die Twitch-Liste monatlich zurücksetzen."),
                K("resetTwitchDay", "Tag", "Tag des Monats, an dem der Twitch-Reset kommt."),
                K("resetYouTubeMonthly", "YouTube", "Die YouTube-Liste monatlich zurücksetzen."),
                K("resetYouTubeDay", "Tag", "Tag des Monats, an dem der YouTube-Reset kommt."),
                K("resetKickMonthly", "Kick", "Die Kick-Liste monatlich zurücksetzen."),
                K("resetKickDay", "Tag", "Tag des Monats, an dem der Kick-Reset kommt."),
                K("questionsNote", null, "Eine Zeile je Frage: die Frage, ihre richtige Antwort, die falschen Antworten durch | getrennt (der Chat sieht sie gemischt mit der richtigen), eine Kategorie und eine Schwierigkeit (easy, medium, hard oder very hard). Vorgeschlagen von sagt, wer eine Frage aus dem Chat geschickt hat. Leere Zeilen fallen beim Speichern weg; Standardwerte wiederherstellen bringt die Beispielfragen zurück."),
                K("customQuestions", "Fragen", "Liegen in Trivia-Questions.json neben der Einstellungsdatei. Welche davon gezogen werden dürfen, steht darunter; die Fragenquelle auf der Seite Quellen entscheidet, ob sie überhaupt genutzt werden."),
                K("openQuestionsFolder", "Fragen-Ordner öffnen", "Öffnet den Ordner mit Trivia-Questions.json im Explorer."),
                K("ownFiltersNote", null, "Getrennt von den Filtern auf der Seite Spiel, damit das Einengen des einen den anderen nicht still leert."),
                K("customDifficulty", "Schwierigkeit", "Nur deine Fragen dieser Schwierigkeit werden gezogen."),
                K("customQuestionType", "Fragetyp", "Eine Frage zählt als Wahr/Falsch, wenn ihre einzigen zwei Optionen 'True' und 'False' sind."),
                K("customCategories", "Kategorien im Spiel", "Nur deine Fragen unter diesen Kategorien werden gezogen. Leer heißt alle."),
                K("questionSource", "Fragenquelle", "Woher die Frage jeder Runde kommt. Deine eigenen Fragen lassen sich darunter in jede Quelle mischen oder mit 'Nur meine Fragen' allein spielen."),
                K("sourcesNote", null, "opentdb: tausende englische Fragen in zwei Dutzend Kategorien, gefiltert auf der Seite Spiel."),
                K("sourceNoteWikidata", null, "Wikidata: Fragen aus Wikidatas Fakten (Hauptstädte, Währungen, Elemente, Monde, Gemälde, Bücher, Filme); der Chat kann ein Thema wählen."),
                K("sourceNoteOdenet", null, "OdeNet: deutscher Wortschatz aus dem Open German WordNet, immer auf Deutsch; die Wortliste (etwa 4 MB) wird einmal heruntergeladen."),
                K("sourceNotePokeapi", null, "PokeAPI: Pokémon-Typen, Generationen, Pokédex-Einträge und Entwicklungen."),
                K("sourceNoteIgdb", null, "IGDB: Erscheinungsjahre, Studios und Plattformen von Videospielen; braucht eine eigene Twitch-Entwickleranwendung, siehe unten."),
                K("sourceNoteCustom", null, "Nur deine eigene Liste auf der Seite Fragen, in der Sprache, in der du sie geschrieben hast."),
                K("customQuestionChance", "Anteil meiner", "Wie wahrscheinlich jede Runde aus deiner eigenen Liste kommt, solange 'Meine Fragen einmischen' an ist. 50 ist etwa jede zweite Runde."),
                K("mixOwnQuestions", "Meine Fragen einmischen", "Zieht einen Teil der Runden aus deiner eigenen Liste auf der Seite Fragen statt aus der Quelle darüber, egal welche Quelle das ist. Wie viele, steht daneben."),
                K("cacheSize", "Vorrat", "Wie viele opentdb-Fragen auf einmal geholt und für spätere Runden behalten werden. Mehr heißt weniger API-Aufrufe. Die anderen Quellen behalten ohnehin auf der Platte, was sie holen, unter Chat Games\\Trivia Game\\Sources."),
                K("questionLanguage", "Fragensprache", "Die Sprache, in der Wikidata-, PokeAPI- und IGDB-Fragen geschrieben sind, Namen eingeschlossen, wo die Quelle sie hat. opentdb ist englisch und OdeNet deutsch, was auch hier steht; deine eigenen Fragen sind, wie du sie geschrieben hast."),
                K("customFallback", "Auf die andere Quelle ausweichen", "Kann eine Seite keine Frage liefern, eine leere Liste, Filter, die nichts treffen, oder eine Quelle, die nicht antwortet, nimmt die Runde sie von der anderen, statt zu scheitern: deine eigene Liste und die Quelle darüber beim Einmischen, opentdb bei 'Nur meine Fragen'."),
                K("igdbNote", null, "IGDB gehört Twitch und antwortet nur einer bei Twitch registrierten Anwendung. Registriere eine auf https://dev.twitch.tv/console/apps: beliebiger Name, http://localhost als OAuth-Redirect-URL, Kategorie Application Integration, Client-Typ Confidential. Dann die Client-ID hierher kopieren und mit New Secret ein Client Secret anlegen."),
                K("igdbClientId", "Client-ID", "Die Client-ID deiner Twitch-Entwickleranwendung."),
                K("igdbClientSecret", "Client Secret", "Das Client Secret dieser Anwendung. Es liegt in configs.json auf diesem PC und geht nur an Twitch, für IGDBs Zugangstoken."),
                K("checkSource", "Prüfen", "Fragt die daneben gewählte Quelle, ob sie gerade antwortet: opentdb, Wikidata, PokeAPI, GitHub für OdeNets Wortliste oder Twitch für die IGDB-Schlüssel. Nichts wird gespeichert."),
                K("suggestNote", null, "Zuschauer schreiben dir Fragen mit !suggest. Eine Nachricht trägt die ganze Frage, getrennt durch senkrechte Striche: !suggest What year did Twitch launch? | 2011 | 2007 | 2014, erst die Frage, dann die richtige Antwort, dann bis zu drei falsche."),
                K("allowQuestionSuggestions", "Fragenvorschläge erlauben", "Aus, und !suggest antwortet mit der Nachricht 'Vorschläge aus'."),
                K("whoSuggestsNote", null, "Ein Vorschlag wird angenommen von jemandem, der die Belohnung eingelöst hat, zu einer der Gruppen gehört oder Moderator ist, solange das an ist. Alle anderen bekommen die Nachricht 'Keine Berechtigung'."),
                K("suggestRewardId", "Belohnungs-ID", "Eine Kanalpunkte-Belohnung, mit der der Einlösende eine Frage vorschlagen darf. Nur Twitch. Leer lassen, um dich auf Gruppen und Moderatoren zu verlassen."),
                K("suggestAllowModerators", "Moderatoren dürfen immer vorschlagen", "Moderatoren und der Broadcaster können ohne Belohnung oder Gruppe vorschlagen."),
                K("suggestAllowedGroups", "Erlaubte Gruppen", "Mitglieder dieser Streamer.bot-Gruppen dürfen Fragen vorschlagen."),
                K("suggestCategory", "Abgelegt unter", "Die Kategorie, unter der vorgeschlagene Fragen auf der Seite Fragen abgelegt werden."),
                K("suggestDifficulty", "Schwierigkeit", "Die Schwierigkeit, mit der vorgeschlagene Fragen ankommen. Ändere sie später auf der Seite Fragen."),
                K("suggestMaxPerUser", "Höchstens je Zuschauer", "Wie viele Fragen eines Zuschauers zugleich im Pool liegen dürfen. Eine zu löschen macht einen Platz frei."),
                K("suggestMaxQuestionLength", "Fragenlänge", "Wie lang eine vorgeschlagene Frage höchstens sein darf, in Zeichen."),
                K("suggestMaxAnswerLength", "Antwortlänge", "Wie lang jede einzelne Antwort höchstens sein darf, in Zeichen."),
                K("suggestEnabledOnArrival", "Sofort spielbar", "Aus, und sie landen ausgeschaltet auf der Seite Fragen, damit du sie erst ansiehst."),
                K("arriveNote", null, "Was keine spielbare Frage ergäbe, wird abgewiesen statt gespeichert: eine fehlende Antwort, eine falsche Antwort gleich der richtigen, alles über den Längen oben und jede Frage, die schon im Pool ist. Was der Chat erfährt, steht auf der Seite Nachrichten."),
                K("platformsNote", null, "Twitch, YouTube und Kick spielen alle, und jede Antwort geht in den Chat, aus dem der Befehl oder die Einlösung kam. Um eine Plattform auszulassen, hake sie bei den Trivia-Befehlen in Streamer.bot ab, etwa 'Kick Message'."),
                K("isChannelPointsTrigger", "Kanalpunkte starten eine Runde", "Auf Twitch startet eine Einlösung der Belohnung darunter eine Runde statt !trivia, das dann auf Twitch aus ist. Einlösungen kommen nur von Twitch, auf YouTube und Kick starten Zuschauer Runden also weiter mit !trivia. Preis, Abklingzeiten und Texteingabe der Belohnung werden bei Twitch eingestellt, nicht hier."),
                K("targetRewardId", "Belohnungs-ID (eine Runde)", "Die ID der Kanalpunkte-Belohnung, die eine Runde spielt. Andere Belohnungen werden ignoriert. Ohne eine startet keine Einlösung eine Runde. https://ayrtonalexis.com/reward_checker/reward_check.html listet deine Belohnungen mit ihren IDs."),
                K("multiRoundRewardId", "Belohnungs-ID (mehrere Runden)", "Eine optionale zweite Belohnung, die mehrere Runden aus einer Einlösung spielt. Leer lassen, wenn du nur einzelne Runden willst. Sie wird ignoriert, solange 'Mehrere Runden nacheinander erlauben' auf der Seite Spiel aus ist."),
                K("maxRoundsPerRedeem", "Höchstens je Einlösung", "Die Obergrenze für diese Belohnung. Schalte bei der Twitch-Belohnung 'Require Viewer to Enter Text' ein, und Zuschauer tippen die Zahl selbst, begrenzt hierauf. Lass es aus, und jede Einlösung spielt die Obergrenze."),
                K("refundFailedRedemptions", "Einlösungen erstatten, die keine Runde starten", "Eine laufende Runde, eine Abklingzeit oder keine Frage zu haben: die Einlösung wird abgebrochen und die Kanalpunkte gehen zurück. Geht nur, solange die Einlösung noch in der Warteschlange steht; eine Belohnung, die die Warteschlange überspringt, lässt sich nicht erstatten."),
                K("requireModeratorForStart", "Nur Moderatoren dürfen starten", "Aus, und jeder im Chat kann eine Runde starten. Der Broadcaster kann immer starten, was auch hier steht."),
                K("requireModeratorForSkip", "Nur Moderatoren dürfen überspringen", "Aus, und jeder im Chat kann die laufende Frage überspringen. Das erzwungene Ende bleibt immer Moderatoren vorbehalten."),
                K("globalCooldown", "Alle", "Wie lange alle warten, nachdem eine Runde gestartet wurde, etwa '60'. 0 schaltet es aus. Es bremst den Befehl, der einen Lauf startet; die Runden einer Serie laufen glatt durch."),
                K("userCooldown", "Je Zuschauer", "Wie lange ein Zuschauer wartet, bevor er eine weitere Runde startet, etwa '60'. 0 schaltet es aus."),
                K("cooldownNote", null, "0 schaltet eine Abklingzeit aus. Speichern schreibt beide auf den Befehl !trivia in Streamer.bot. Was der Chat derweil erfährt, steht auf der Seite Nachrichten."),
                K("blockedUsers", "Gesperrte Zuschauer", "Zuschauer, deren Antworten und Befehle ignoriert werden, ohne ein Wort zurück."),
                K("blockedGroups", "Gesperrte Gruppen", "Streamer.bot-Gruppen, deren Mitglieder ignoriert werden. Die Namen müssen den Gruppen genau entsprechen."),
                K("addictedUsers", "Süchtige Zuschauer", "Sie spielen weiter, aber ihre Gewinne werden um den Abzug für Süchtige darunter gekürzt. Der Befehl !TA bearbeitet diese Liste aus dem Chat."),
                K("addictedGroups", "Süchtige Gruppen", "Mitglieder dieser Streamer.bot-Gruppen zählen auch als süchtig."),
                K("addictedPayoutCut", "Abzug für Süchtige", "Wie viel vom Gewinn eines süchtigen Zuschauers abgezogen wird, von 0 (nichts) bis 100 (alles). 50 heißt, er bekommt die Hälfte. Wird zuletzt angewandt, kürzt also auch einen Abonnenten- oder VIP-Bonus."),
                K("announceEachAnswer", "Jede Antwort im Chat bestätigen", "Aus, und die Nachrichten unter Antworten werden nie gesendet. In einem vollen Chat ist das eine Zeile je Antwort."),
                K("overlayNote", null, "Eine Browserquelle, die die laufende Frage mit ihrem Countdown zeigt, dann die richtige Antwort, die Gewinner und die Bestenliste. Sie hört auf Streamer.bots eigenen WebSocket-Server, es ist also nichts weiter zu installieren."),
                K("overlayEnabled", "Runden ans Overlay senden", "Aus, und das Spiel sendet dem Overlay nichts, es bleibt also leer."),
                K("websocketNote", null, "Schalte ihn in Streamer.bot unter Servers/Clients, WebSocket Server, ein und hake Auto Start an. Port und Passwort müssen die dort gezeigten sein."),
                K("overlayPort", "Port", "Der Port von Streamer.bots WebSocket-Server. 8080, sofern du ihn dort nicht geändert hast."),
                K("overlayPassword", "Passwort", "Nur, wenn du beim WebSocket-Server die Authentifizierung eingeschaltet hast; sonst leer lassen. Es kommt in die URL des Overlays in OBS, weil das Overlay sich damit anmeldet."),
                K("obsNote", null, "Fügt der Szene darunter eine Browserquelle in Leinwandgröße hinzu, die aufs Overlay zeigt. OBS muss in Streamer.bot unter Stream Apps, OBS Studio verbunden sein. Lass die Szene leer, um die zu nehmen, die in OBS gerade live ist. Eine Quelle gleichen Namens wird wieder aufs Overlay gerichtet statt verdoppelt."),
                K("overlayObsConnection", "Verbindung Nr.", "Welche der OBS-Verbindungen von Streamer.bot genutzt wird, falls du mehr als eine hast. 0 ist die erste."),
                K("overlayObsScene", "Szene", "Die Szene, der die Quelle hinzugefügt wird. Sie wird angelegt, falls es sie noch nicht gibt. Leer: die Szene, die in OBS live ist, wenn du den Knopf drückst."),
                K("overlayObsSource", "Quelle", "Der Name der Browserquelle. Hat OBS schon eine Browserquelle dieses Namens, wird sie wieder aufs Overlay gerichtet; eine Quelle anderer Art mit diesem Namen bleibt, wie sie ist."),
                K("setupObsOverlay", "In OBS einrichten", "Schreibt die Overlay-Seite und fügt dann die Browserquelle in OBS hinzu, oder richtet eine Quelle dieses Namens wieder aufs Overlay. Nutzt die gespeicherten Einstellungen, also erst speichern."),
                K("overlaySample", "Beispielrunde zeigen", "Spielt eine erfundene Runde auf jedem offenen Overlay, dem in OBS eingeschlossen, damit du siehst, wo es sitzt und wie es aussieht. Bist du live, sehen es auch deine Zuschauer. Nutzt die gespeicherten Einstellungen."),
                K("byHandNote", null, "Oder von Hand: eine Browserquelle anlegen, 'Lokale Datei' abhaken, die URL einfügen, die URL kopieren in die Zwischenablage legt, und die Größe auf deine Leinwand setzen, meist 1920 x 1080. Die Seite dahinter wird nach Chat Games\\Trivia Game\\Overlay geschrieben, wann immer du die URL kopierst oder mit eingeschaltetem Overlay speicherst."),
                K("copyOverlayUrl", "URL kopieren", "Schreibt die Overlay-Seite und kopiert ihre Adresse, Port und Passwort eingeschlossen, für eine Browserquelle in OBS."),
                K("overlayDemo", "Demo ansehen", "Öffnet das Overlay im Browser und spielt Beispielrunden, wie die gespeicherten Einstellungen es sagen, ohne Streamer.bot."),
                K("openOverlayFolder", "Overlay-Ordner öffnen", "Öffnet den Ordner mit der Overlay-Seite im Explorer."),
                K("overlayShowAnswerCount", "Wie viele geantwortet haben", "Zählt die Antworten, solange eine Runde läuft. Nur die Zahl, nie welche Option jemand gewählt hat."),
                K("overlayShowDetails", "Kategorie und Schwierigkeit", "Die Chips über der Frage. Getrennt von 'Schwierigkeit und Kategorie zur Frage zeigen' auf der Seite Spiel, das für den Chat ist, sodass jedes ohne das andere gehen kann."),
                K("overlayShowPlatform", "Von welcher Plattform sie kam", "Ein Chip vor der Frage, der Twitch, YouTube oder Kick nennt. Für Streams auf mehreren Plattformen zugleich, wo jede ihre eigene Frage spielt."),
                K("overlayShowTimer", "Der Countdown", "Die Uhr und der ablaufende Balken. Aus, und die Runde endet trotzdem pünktlich, es wird nur nicht gezeigt."),
                K("overlayShowWinners", "Wer gewonnen hat", "Die Namen der Gewinner mit ihren Punkten unter dem Ergebnis. Aus, und das Ergebnis sagt nur, wie viele richtig lagen."),
                K("overlayShowLeaderboard", "Die Bestenliste nach einer Runde", "Lässt auf das Ergebnis die Spitze der Bestenliste folgen, gereiht wie !TTB und mit denselben Ausnahmen."),
                K("overlayResultSeconds", "Ergebnis anzeigen für", "Wie lange Antwort und Gewinner stehen bleiben, und die Bestenliste danach. Die nächste Frage einer Serie wartet darauf."),
                K("overlayLeaderboardPlaces", "Plätze der Bestenliste", "Wie viele Zuschauer die Bestenliste des Overlays nennt, bis zu 10."),
                K("overlayPosition", "Frage", "Wo die Frage auf der Leinwand sitzt. Die Bestenliste erscheint immer oben rechts, nachdem die Frage weg ist."),
                K("overlayScale", "Größe", "Skaliert Frage und Bestenliste zusammen. 100 ist die normale Größe, von 50 bis 150."),
                K("overlayAnimations", "Animationen", "Das Ein- und Ausblenden von Frage, Ergebnis und Bestenliste. Aus, und sie erscheinen einfach."),
                K("overlayAccentColor", "Akzent", "Die Optionsnummern und der Countdown-Balken."),
                K("overlayCorrectColor", "Richtige Antwort", "Die richtige Option, die Gewinner und der Rand einer gewonnenen Runde."),
                K("overlayBlitzColor", "Blitz", "Rand, Chip und Countdown-Balken einer Blitzrunde."),
                K("overlayTextColor", "Text", "Der ganze Text. Chips, Optionskacheln und Linien werden auch darin gezeichnet, blass."),
                K("overlayPanelColor", "Fläche", "Der Hintergrund hinter Frage und Bestenliste."),
                K("overlayPanelOpacity", "Deckkraft der Fläche", "0 lässt deine Szene ganz durchscheinen, 100 ist deckend."),
                K("lookNote", null, "Gespeicherte Änderungen erreichen ein in OBS offenes Overlay sofort. Zeig eine Beispielrunde, um sie dort zu sehen."),
                K("cssNote", null, "Alles andere kommt ins Custom CSS der Browserquelle in OBS, das auch über die Farben oben gewinnt, etwa :root { --tg-width: 980px; --tg-radius: 8px; }. Häng &platform=twitch an die URL, um nur die Runden einer Plattform zu zeigen, und &debug=1, um zu sehen, ob es Streamer.bot erreicht hat."),
                K("questionPrefixNormal", "Präfix (normal)", "Erste Zeile der Fragenachricht einer normalen Runde."),
                K("questionPrefixBlitz", "Präfix (Blitz)", "Erste Zeile der Fragenachricht einer Blitzrunde. Sollte auffallen: es ist die einzige Warnung, dass die Runde mit der ersten richtigen Antwort endet."),
                K("questionOptionFormat", "Optionsformat", "Aufbau jeder Antwortoption, einmal je Option wiederholt."),
                K("questionFooterDetailed", "Fußzeile (ausführlich)", "Letzte Zeile der Fragenachricht, solange 'Schwierigkeit und Kategorie zur Frage zeigen' an ist."),
                K("categoryChosen", "Kategorie gewählt", "Einmal gesendet, wenn ein Zuschauer beim Start eine Kategorie genannt hat. Leer lassen, um still zu starten."),
                K("questionFooterSimple", "Fußzeile (einfach)", "Letzte Zeile der Fragenachricht, solange 'Schwierigkeit und Kategorie zur Frage zeigen' aus ist."),
                K("firstCountdownReminder", "Countdown 1", "Erste Zeit-Erinnerung, beim Wert 'Erste Erinnerung bei' des Rundentyps."),
                K("secondCountdownReminder", "Countdown 2", "Zweite Erinnerung, bei der Hälfte der ersten."),
                K("lastCountdownReminder", "Countdown 3", "Letzte Erinnerung, bei der Hälfte der zweiten, höchstens 5 Sekunden."),
                K("seriesStarted", "Serie gestartet", "Einmal gesendet, wenn ein Startbefehl mehrere Runden einreiht."),
                K("seriesRoundHeader", "Rundenkopf", "Direkt vor jeder Frage einer Serie gesendet, damit der Chat sieht, wie weit sie ist. Nie bei einer einzelnen Runde."),
                K("seriesFinished", "Serie beendet", "Einmal gesendet, nachdem die letzte Runde einer Serie aufgelöst ist."),
                K("seriesCancelled", "Serie abgebrochen", "Gesendet, wenn eingereihte Runden wegfallen: ein Moderator hat die Serie erzwungen beendet, oder es gab keine Frage."),
                K("seriesClamped", "Zu viele angefragt", "Gesendet, wenn jemand mehr Runden will, als 'Höchstens je Befehl' erlaubt. Die Serie läuft trotzdem, an der Grenze."),
                K("skipNotice", "Skip-Hinweis", "Gesendet, wenn eine Runde übersprungen wird. Die Frage wird ohne Wertung verworfen, die Antwort nicht verraten."),
                K("forceEndNotice", "Hinweis erzwungenes Ende", "Gesendet, wenn ein Moderator eine Runde erzwungen beendet. Anders als beim Skip zählen abgegebene Antworten, und die richtige wird verraten."),
                K("fetchFailed", "Abruf fehlgeschlagen", "Gesendet, wenn keine Frage zu haben war: Quelle nicht erreichbar oder gedrosselt, IGDB ohne Schlüssel, oder nichts passt zu Kategorie und Schwierigkeit. Das Streamer.bot-Protokoll sagt, was."),
                K("answerAccepted", "Antwort angenommen", "Gesendet, wenn eine Antwort normal notiert wird."),
                K("answerRecognizedVariation", "Abweichung erkannt", "Ersetzt 'Antwort angenommen', wenn die Antwort erst ohne Groß-/Kleinschreibung, Leerzeichen und Satzzeichen passte. Braucht 'Ohne Satzzeichen und Akzente' auf der Seite Spiel."),
                K("answerAcceptedFuzzy", "Angenommen (unscharf)", "Ersetzt 'Antwort angenommen', wenn die Antwort über eine ähnliche Schreibweise passte. Braucht 'Ähnliche Schreibweisen' auf der Seite Spiel."),
                K("alreadyAnswered", "Schon geantwortet", "Gesendet, wenn ein Zuschauer in einer Runde zweimal antwortet. Nur die erste Antwort zählt."),
                K("winners", "Gewinner (normale Runde)", "Am Ende einer normalen Runde gesendet, wenn mindestens ein Zuschauer richtig lag. Alle Richtigen gewinnen, das deckt also einen oder viele ab."),
                K("blitzWinner", "Gewinner (Blitzrunde)", "Gesendet, wenn eine Blitzrunde gewonnen wird. Blitz endet, sobald jemand richtig liegt, es gibt also nur je einen Gewinner."),
                K("noCorrectAnswer", "Niemand richtig", "Gesendet, wenn eine Runde endet und niemand richtig lag."),
                K("pointsAwarded", "Punkte vergeben", "Gesendet, wenn genau ein Zuschauer ausgezahlt wird."),
                K("pointsAwardedGrouped", "Punkte vergeben (mehrere)", "Statt 'Punkte vergeben', wenn eine Runde mehrere Gewinner hat, damit der Bot unter seinem Chat-Limit bleibt. Gewinner werden nach Betrag gruppiert, ein Abo- oder VIP-Bonus ergibt also eine zweite Zeile statt einer falschen Zahl."),
                K("scoreboardHeader", "Kopfzeile", "Titelzeile der Bestenliste. Zeilen werden in so wenige Chat-Nachrichten gepackt wie möglich, sie kann sich also eine Nachricht mit den ersten Einträgen teilen."),
                K("scoreboardEntry", "Eintrag", "Eine Zeile der Bestenliste, je gereihtem Zuschauer wiederholt."),
                K("scoreboardEntryBlitz", "Eintrag (Blitz)", "An eine Zeile der Bestenliste angehängt, aber nur bei Zuschauern mit mindestens einem Blitz-Sieg oder Blitz-Punkt."),
                K("scoreboardEmpty", "Liste leer", "Gesendet, wenn noch niemand eine Statistik hat oder alle mit Statistik von der Liste ausgeschlossen sind."),
                K("personalStats", "Eigene Statistik", "Antwort, wenn ein Zuschauer die eigene Statistik abfragt."),
                K("targetStats", "Statistik eines anderen", "Antwort, wenn ein Zuschauer die Statistik eines anderen abfragt."),
                K("noStats", "Noch keine Statistik", "Antwort, wenn der abgefragte Zuschauer existiert, aber nie gewonnen oder gepunktet hat."),
                K("userNotFound", "Nutzer nicht gefunden", "Antwort, wenn der abgefragte Name zu niemandem mit Trivia-Statistik passt."),
                K("noInputUsage", "Kein Name angegeben", "Antwort, wenn der Statistik-Befehl ohne Nutzernamen benutzt wird."),
                K("callerNotOnBoard", "Nicht auf der Liste", "Nach der Bestenliste gesendet, wenn der Fragende eine Statistik hat, aber nicht unter den ersten N ist."),
                K("callerFooter", "Seine eigenen Zahlen", "Folgt auf 'Nicht auf der Liste' mit den eigenen Zahlen dieses Zuschauers."),
                K("monthlyReset", "Monatlicher Reset", "Einmal angekündigt, wenn der automatische Reset die Bestenliste wischt."),
                K("addictedUsage", "Verwendung", "Gesendet, wenn der Süchtigen-Befehl ohne Ziel benutzt wird."),
                K("addictedAdded", "Hinzugefügt", "Gesendet, wenn ein Zuschauer auf die Süchtigen-Liste kommt. Seine Gewinne werden dann um den Abzug für Süchtige gekürzt."),
                K("addictedAlreadyOnList", "Schon auf der Liste", "Gesendet, wenn ein Zuschauer hinzugefügt wird, der schon auf der Süchtigen-Liste steht."),
                K("addictedRemoved", "Entfernt", "Gesendet, wenn ein Zuschauer von der Süchtigen-Liste genommen wird."),
                K("addictedNotOnList", "Nicht auf der Liste", "Gesendet, wenn ein Zuschauer entfernt wird, der nicht auf der Süchtigen-Liste stand."),
                K("suggestAccepted", "Angenommen", "Gesendet, wenn ein Vorschlag gespeichert wurde."),
                K("suggestNotAllowed", "Keine Berechtigung", "Gesendet, wenn jemand ohne Belohnung, Gruppe oder Moderatorstatus vorschlagen will."),
                K("suggestDisabled", "Vorschläge aus", "Gesendet, wenn der Befehl benutzt wird, während 'Fragenvorschläge erlauben' aus ist."),
                K("suggestTooMany", "Schon zu viele", "Gesendet, wenn der Zuschauer schon an der Grenze 'Höchstens je Zuschauer' ist."),
                K("suggestUsage", "Verwendung", "Gesendet, wenn die Nachricht keine Frage, keine richtige Antwort und mindestens eine falsche trug."),
                K("suggestBadAnswers", "Braucht bessere Antworten", "Gesendet, wenn nach dem Streichen falscher Antworten, die der richtigen gleichen, nichts Brauchbares blieb."),
                K("suggestTooLong", "Zu lang", "Gesendet, wenn die Frage oder eine der Antworten über den Längenbegrenzungen liegt."),
                K("suggestDuplicate", "Schon im Pool", "Gesendet, wenn dieselbe Frage schon in der Liste ist, ohne Groß-/Kleinschreibung und Satzzeichen."),
                K("suggestFailed", "Konnte nicht speichern", "Gesendet, wenn die Fragendatei nicht geschrieben werden konnte. Das Protokoll nennt den Grund."),
                K("globalCooldownMessage", "Globale Abklingzeit", "Gesendet, wenn der Startbefehl benutzt wird, während die globale Abklingzeit noch läuft."),
                K("userCooldownMessage", "Nutzer-Abklingzeit", "Gesendet, wenn ein Zuschauer den Startbefehl benutzt, während seine eigene Abklingzeit noch läuft."),
                K("redemptionRefunded", "Einlösung erstattet", "Gesendet, wenn eine Einlösung keine Runde starten konnte und die Kanalpunkte zurückgingen. Leer lassen, um still zu erstatten."),
                K("adBreakAnnouncement", "Werbung kommt", "Auf Twitch vor einem Werbeblock gesendet, wenn 'Vor der Werbung ankündigen' an ist. Leer lassen, um nichts zu sagen."),
                K("adBreakOnlyMessage", "Nur während der Werbung", "Auf Twitch gesendet, wenn ein Zuschauer außerhalb eines Werbeblocks eine Runde starten will, während 'Runden nur während der Werbung' an ist."),
                K("autoStartAnnouncement", "Hinweis Autostart", "Direkt vor der Frage einer automatischen Runde gesendet, damit der Chat sie von einer angefragten unterscheidet. Leer lassen, um still zu starten."),
                K("categoryUnknown", "Unbekannte Kategorie", "Gesendet, wenn ein Zuschauer eine Kategorie nennt, die nicht spielbar ist. Die Runde fällt so oder so aus, statt still etwas anderes zu fragen; leer lassen macht das nur still."),
                K("modOnlyStart", "Nur Mods: Start", "Gesendet, wenn ein Zuschauer eine Runde starten will, während 'Nur Moderatoren dürfen starten' an ist."),
                K("modOnlySkip", "Nur Mods: Skip", "Gesendet, wenn ein Zuschauer überspringen will, während 'Nur Moderatoren dürfen überspringen' an ist."),
                K("modOnlyForceEnd", "Nur Mods: erzwungenes Ende", "Gesendet, wenn ein Zuschauer eine Runde erzwungen beenden will. Das ist immer Moderatoren vorbehalten."),
                K("alreadyActive", "Schon aktiv", "Gesendet, wenn jemand eine Runde startet, während schon eine läuft."),
                K("cannotSkip", "Kein Skip möglich", "Gesendet, wenn Skip benutzt wird, aber keine Runde gerade Antworten annimmt."),
                K("cannotForceEnd", "Kein erzwungenes Ende möglich", "Gesendet, wenn das erzwungene Ende benutzt wird, aber keine Runde gerade Antworten annimmt."),
                Tx("Add it to OBS", "In OBS einbauen"),
                Tx("Addicted", "Süchtige"),
                Tx("Answer matching", "Antwortzuordnung"),
                Tx("Answers", "Antworten"),
                Tx("Any", "Beliebig"),
                Tx("Auto start", "Automatischer Start"),
                Tx("Auto start off", "Autostart aus"),
                Tx("Auto start on", "Autostart an"),
                Tx("Blitz rounds", "Blitzrunden"),
                Tx("Bottom centre", "Unten mittig"),
                Tx("Brutal", "Brutal"),
                Tx("Channel points", "Kanalpunkte"),
                Tx("Chat command", "Chat-Befehl"),
                Tx("Cooldown", "Abklingzeit"),
                Tx("Cooldowns", "Abklingzeiten"),
                Tx("Custom", "Eigene"),
                Tx("Deutsch", "Deutsch"),
                Tx("Difficulty", "Schwierigkeit"),
                Tx("Easy", "Leicht"),
                Tx("English", "Englisch"),
                Tx("Errors", "Fehler"),
                Tx("Gentle", "Sanft"),
                Tx("Hard", "Schwer"),
                Tx("How rounds start on Twitch, from the Access page. YouTube and Kick always use the chat command.", "Wie Runden auf Twitch starten, von der Seite Zugriff. YouTube und Kick nutzen immer den Chat-Befehl."),
                Tx("How viewers play", "Wie Zuschauer spielen"),
                Tx("IGDB", "IGDB"),
                Tx("IGDB access", "IGDB-Zugang"),
                Tx("Is the source reachable?", "Ist die Quelle erreichbar?"),
                Tx("Kept out", "Ausgeschlossen"),
                Tx("Look", "Aussehen"),
                Tx("Make it your own", "Anpassen"),
                Tx("Medium", "Mittel"),
                Tx("Monthly reset", "Monatlicher Reset"),
                Tx("Multiple Choice only", "Nur Multiple Choice"),
                Tx("Only my questions", "Nur meine Fragen"),
                Tx("OBS overlay", "OBS-Overlay"),
                Tx("OdeNet (German WordNet)", "OdeNet (deutsches WordNet)"),
                Tx("Overlay off", "Overlay aus"),
                Tx("Overlay on", "Overlay an"),
                Tx("Payouts", "Auszahlungen"),
                Tx("Platforms", "Plattformen"),
                Tx("Points", "Punkte"),
                Tx("PokeAPI", "PokeAPI"),
                Tx("Questions from chat", "Fragen aus dem Chat"),
                Tx("Relaxed", "Entspannt"),
                Tx("Results", "Ergebnisse"),
                Tx("Round", "Runde"),
                Tx("Rounds", "Runden"),
                Tx("Rounds that start themselves", "Runden, die sich selbst starten"),
                Tx("Scoreboard", "Bestenliste"),
                Tx("Sharp", "Scharf"),
                Tx("Standard", "Standard"),
                Tx("Streamer.bot's WebSocket server", "Streamer.bots WebSocket-Server"),
                Tx("Suggestions", "Vorschläge"),
                Tx("Top centre", "Oben mittig"),
                Tx("True/False + Multiple Choice", "Wahr/Falsch + Multiple Choice"),
                Tx("True/False only", "Nur Wahr/Falsch"),
                Tx("Very hard", "Sehr schwer"),
                Tx("What arrives", "Was ankommt"),
                Tx("What it shows", "Was es zeigt"),
                Tx("Where questions come from", "Woher die Fragen kommen"),
                Tx("Whether rounds reach the OBS overlay, from the Overlay page.", "Ob Runden das OBS-Overlay erreichen, von der Seite Overlay."),
                Tx("Whether rounds start themselves on Streamer.bot's timed action, from the Automation page.", "Ob Runden sich über Streamer.bots zeitgesteuerte Aktion selbst starten, von der Seite Automatisierung."),
                Tx("Ad breaks", "Werbepausen"),
                Tx("Which of your own questions may be drawn", "Welche deiner Fragen gezogen werden dürfen"),
                Tx("Who may run a round", "Wer eine Runde leiten darf"),
                Tx("Who may suggest", "Wer vorschlagen darf"),
                Tx("Wikidata (SPARQL)", "Wikidata (SPARQL)"),
                Tx("Your own questions", "Deine eigenen Fragen")
            )
        // The tour on the window's first open (the ? in the header shows it again); the framework brings the texts.
        .Tour(Tip("start"), Tip("rail"), Tip("save"), Tip("customise"), Tip("end"));

    // ---- The table: every setting the host reads, in page order. ----
    public static readonly Setting[] Table =
    {
        S("difficulty", "standard", page: "game", label: "Difficulty", help: "Sets the answer times, the countdown reminders and the spelling tolerance in one go, from Relaxed (two minutes and the loosest spelling check) to Brutal (half a minute, no fuzzy matching). Every one of those numbers can still be changed by hand below; Custom is your own numbers.", kind: "slider", section: "Difficulty", options: new[] { "relaxed|Relaxed", "gentle|Gentle", "standard|Standard", "sharp|Sharp", "brutal|Brutal", "custom|Custom" }, transient: true, live: true),
        S("difficultyNote", null, page: "game", help: "A stop of the slider fills in the six numbers it stands for; nothing is saved until you save. The game only reads the numbers, so you can fine-tune them afterwards: the slider then shows Custom, or the stop they match.", kind: "note", section: "Difficulty"),
        S("difficultyNow", null, page: "game", label: "How a round plays", help: "What a round gives with the six numbers as they stand on this page, saved or not. The slider follows them: it shows the stop they match, or Custom.", kind: "action", section: "Difficulty", live: true, panel: true, auto: true),
        S("answerTimeSeconds", 60, page: "game", label: "Answer time", help: "How long a normal round accepts answers, in seconds.", kind: "duration", section: "Rounds", min: 1.0, unit: "s", row: "roundTimes", aliases: new[] { "AnswerTimeSeconds" }),
        S("normalCountdownStartSeconds", 30, page: "game", label: "First reminder at", help: "Seconds left when chat gets the first countdown reminder. The second lands at half of it, the third at half again, capped at 5. Only the round's own length caps this. 0 sends no reminders.", kind: "duration", section: "Rounds", min: 0.0, unit: "s", row: "roundTimes", aliases: new[] { "NormalCountdownStartSeconds" }),
        S("delayBetweenRoundsSeconds", 5, page: "game", label: "Delay between rounds", help: "The pause between the result of one round and the question of the next, in a back-to-back run. With the overlay on, at least as long as it shows the result and the leaderboard after it.", kind: "duration", section: "Rounds", min: 0.0, unit: "s", row: "roundTimes", aliases: new[] { "DelayBetweenRoundsSeconds" }),
        S("defaultDifficulty", "any", page: "game", label: "Difficulty", help: "How hard the questions drawn from opentdb, Wikidata, OdeNet, PokeAPI and IGDB are. Your own questions are filtered on the Questions page instead.", kind: "options", section: "Rounds", options: new[] { "any|Any", "easy|Easy", "medium|Medium", "hard|Hard" }, row: "roundDefaults", aliases: new[] { "DefaultDifficulty" }),
        S("defaultQuestionType", "both", page: "game", label: "Question type", help: "Which shape of question may be drawn from opentdb, Wikidata, OdeNet, PokeAPI and IGDB.", kind: "options", section: "Rounds", options: new[] { "both|True/False + Multiple Choice", "boolean|True/False only", "multiple|Multiple Choice only" }, row: "roundDefaults", aliases: new[] { "DefaultQuestionType" }),
        S("defaultCategoryId", "0", page: "game", label: "Category ID", help: "The opentdb category every round uses. 0 means any category. The names and their numbers are on opentdb.com/api_config.php. The other sources ignore it.", section: "Rounds", row: "roundDefaults", aliases: new[] { "DefaultCategoryId" }),
        S("allowCategoryChoice", true, page: "game", label: "Let chat pick the category", help: "Viewers may name a category when they start a round, like '!trivia history'. Only categories a round could actually be drawn from are offered.", section: "Rounds", aliases: new[] { "AllowCategoryChoice" }),
        S("showDetails", true, page: "game", label: "Show difficulty and category with the question", help: "Off, and the question's footer only says how long there is to answer.", section: "Rounds", aliases: new[] { "ShowDetails" }),
        S("autoStartNextRoundAfterSkip", true, page: "game", label: "Start the next round after a skip", help: "A skip asks for another question rather than ending the run. A chosen category carries over.", section: "Rounds", aliases: new[] { "AutoStartNextRoundAfterSkip" }),
        S("allowMultipleRounds", true, page: "game", label: "Allow several rounds in a row", help: "'!trivia 3' queues three rounds. Off, and every start plays exactly one.", section: "Rounds", row: "series", aliases: new[] { "AllowMultipleRounds" }),
        S("maxRoundsPerCommand", 10, page: "game", label: "Max per command", help: "The ceiling for a number typed into the start command.", section: "Rounds", min: 1.0, row: "series", aliases: new[] { "MaxRoundsPerCommand" }),
        S("blitzNote", null, page: "game", help: "A blitz round ends on the first correct answer instead of running out the clock. Which rounds turn into one is down to chance.", kind: "note", section: "Blitz rounds"),
        S("enableBlitzTrivia", true, page: "game", label: "Enable blitz rounds", help: "Off, and every round runs its full answer time.", section: "Blitz rounds", aliases: new[] { "EnableBlitzTrivia" }),
        S("blitzChance", 10, page: "game", label: "Chance", help: "How often a round becomes a blitz round, as a percentage.", kind: "percent", section: "Blitz rounds", min: 0.0, max: 100.0, row: "blitz", aliases: new[] { "BlitzChance" }),
        S("blitzAnswerTimeSeconds", 20, page: "game", label: "Answer time", help: "How long a blitz round accepts answers, in seconds.", kind: "duration", section: "Blitz rounds", min: 1.0, unit: "s", row: "blitz", aliases: new[] { "BlitzAnswerTimeSeconds" }),
        S("blitzCountdownStartSeconds", 10, page: "game", label: "First reminder at", help: "Seconds left when a blitz round gets its first reminder. 0 sends no reminders.", kind: "duration", section: "Blitz rounds", min: 0.0, unit: "s", row: "blitz", aliases: new[] { "BlitzCountdownStartSeconds" }),
        S("matchingNote", null, page: "game", help: "Switch all four off and no answer can ever be accepted.", kind: "note", section: "Answer matching"),
        S("allowNumericAnswers", true, page: "game", label: "By option number", help: "Typing '2' picks the second option.", section: "Answer matching", aliases: new[] { "AllowNumericAnswers" }),
        S("allowExactTextAnswers", true, page: "game", label: "Exactly as written", help: "The answer text, ignoring case.", section: "Answer matching", aliases: new[] { "AllowExactTextAnswers" }),
        S("allowNormalizedTextAnswers", true, page: "game", label: "Ignoring punctuation and accents", help: "'Paris.' and 'paris' both count.", section: "Answer matching", aliases: new[] { "AllowNormalizedTextAnswers" }),
        S("allowFuzzyTextAnswers", true, page: "game", label: "Close spellings", help: "A genuine typo still counts, within the tolerance below.", section: "Answer matching", aliases: new[] { "AllowFuzzyTextAnswers" }),
        S("fuzzyTolerance", 2, page: "game", label: "Fuzzy tolerance", help: "How many characters may differ before an answer is turned away.", section: "Answer matching", min: 0.0, row: "fuzzy", aliases: new[] { "FuzzyTolerance" }),
        S("minLengthForFuzzy", 4, page: "game", label: "Min. length for fuzzy", help: "Short answers are never matched loosely. Keep this above the tolerance, or genuinely different words start counting.", section: "Answer matching", min: 1.0, row: "fuzzy", aliases: new[] { "MinLengthForFuzzy" }),
        S("autoStartNote", null, page: "automation", help: "A Streamer.bot timed action offers a round on its own schedule to every platform you are live on, each judged on its own chat and its own running round. Where it cannot be told whether you are live, recent chat decides.", kind: "note", section: "Rounds that start themselves"),
        S("autoStartEnabled", false, page: "automation", label: "Start rounds automatically", help: "Switches the Streamer.bot timed action on and off from here.", section: "Rounds that start themselves", aliases: new[] { "AutoStartEnabled" }),
        S("autoStartIntervalMinutes", 15, page: "automation", label: "Every (min)", help: "How long between automatic rounds. With a random time, the shortest wait.", section: "Rounds that start themselves", min: 1.0, unit: "min", row: "auto", aliases: new[] { "AutoStartIntervalMinutes" }),
        S("autoStartRounds", 1, page: "automation", label: "Rounds each time", help: "How many rounds one turn of the timer plays. Always one while 'Allow several rounds in a row' is off.", section: "Rounds that start themselves", min: 1.0, row: "auto", aliases: new[] { "AutoStartRounds" }),
        S("autoStartChatActivityMinutes", 10, page: "automation", label: "Chat within (min)", help: "How recent chat has to be for the automatic round to go ahead.", section: "Rounds that start themselves", min: 1.0, unit: "min", row: "auto", aliases: new[] { "AutoStartChatActivityMinutes" }),
        S("autoStartRandom", false, page: "automation", label: "Random time", help: "Each wait is drawn anew, between Every and At most, so chat cannot tell when the next round comes.", section: "Rounds that start themselves", requires: "autoStartEnabled", aliases: new[] { "AutoStartRandom" }),
        S("autoStartIntervalMaxMinutes", 30, page: "automation", label: "At most (min)", help: "The longest wait of a random time.", section: "Rounds that start themselves", min: 1.0, unit: "min", requires: "autoStartRandom", row: "autoMore", aliases: new[] { "AutoStartIntervalMaxMinutes" }),
        S("autoStartMinChatLines", 0, page: "automation", label: "Only after chat lines", help: "How many lines a platform's chat must have written since its last automatic round. Too few, and the round waits for the next turn of the timer. 0 asks for none.", section: "Rounds that start themselves", min: 0.0, requires: "autoStartEnabled", row: "autoMore", aliases: new[] { "AutoStartMinChatLines" }),
        S("autoStartRequireChatActivity", true, page: "automation", label: "Only when chat has been active", help: "Off, and a round is offered on the schedule whether or not anybody is there, on every platform you are live on.", section: "Rounds that start themselves", aliases: new[] { "AutoStartRequireChatActivity" }),
        S("adBreakNote", null, page: "automation", help: "Twitch only. While ads run, viewers cannot see the stream, but chat works as ever: a good moment for a round. Streamer.bot tells the game when an ad break starts and how long it runs; the game takes the break as over once that time has passed.", kind: "note", section: "Ad breaks"),
        S("adBreakStart", false, page: "automation", label: "Start a round when ads start", help: "When an ad break starts on your Twitch channel, a round starts with it, as many rounds in a row as fit the break (within 'Max per command', and one while 'Allow several rounds in a row' is off). No cooldown and no moderator is needed. A round already under way is left alone.", section: "Ad breaks", aliases: new[] { "AdBreakStart" }),
        S("adBreakAnnounce", true, page: "automation", label: "Announce it before the ads", help: "A line in chat ahead of the ad break, so viewers know a round comes with it. The line is on the Messages page.", section: "Ad breaks", requires: "adBreakStart", row: "adAnnounce", aliases: new[] { "AdBreakAnnounce" }),
        S("adBreakAnnounceMinutes", 1, page: "automation", label: "Minutes before", help: "How long before the ads the line is sent, 1 to 5. Twitch tells of an ad break from five minutes ahead.", section: "Ad breaks", min: 1.0, max: 5.0, unit: "min", requires: "adBreakStart && adBreakAnnounce", row: "adAnnounce", aliases: new[] { "AdBreakAnnounceMinutes" }),
        S("adBreakBonusPercent", 0.0, page: "automation", label: "Bonus during ads", help: "How much more a Twitch round started during an ad break pays, as a percentage, whoever started it. 0 for none. It counts before the Addicted cut.", kind: "percent", section: "Ad breaks", min: 0.0, max: 1000.0, aliases: new[] { "AdBreakBonusPercent" }),
        S("adBreakOnly", false, page: "automation", label: "Rounds only during ads", help: "On Twitch, viewers can start a round only while ads run; moderators and the broadcaster always can, and so can the timer above and your own actions. YouTube and Kick are not affected.", section: "Ad breaks", aliases: new[] { "AdBreakOnly" }),
        S("awardPoints", true, page: "game", label: "Pay out points", help: "Off, and rounds are played for nothing but the answer.", section: "Points", aliases: new[] { "AwardPoints" }),
        S("baseWinPoints", 1234, page: "game", label: "Base win", help: "What a win pays before the multipliers below.", section: "Points", min: 0.0, row: "points", aliases: new[] { "BaseWinPoints" }),
        S("pointsVariable", "points", page: "game", label: "Points variable", help: "The variable your points live in. Currency Core by StreamUP and LOYALTY POINTS by tawmae are found on their own; only change this for a points system of your own.", section: "Points", row: "points", aliases: new[] { "VarName" }),
        S("pointsName", "Points", page: "game", label: "Shown in chat as", help: "What {pointsName} says in chat, like 'Coins' or 'Gems'. Only the wording changes.", section: "Points", row: "points", aliases: new[] { "PointsName" }),
        S("payoutNote", null, page: "game", help: "Applied to the base win according to the question. The online sources only report easy, medium and hard; Very hard is there for questions you write yourself.", kind: "note", section: "Payouts"),
        S("easyMultiplier", 1.0, page: "game", label: "Easy", help: "Multiplier for an easy question.", section: "Payouts", min: 0.0, row: "mult1", aliases: new[] { "EasyMultiplier" }),
        S("mediumMultiplier", 1.75, page: "game", label: "Medium", help: "Multiplier for a medium question.", section: "Payouts", min: 0.0, row: "mult1", aliases: new[] { "MediumMultiplier" }),
        S("hardMultiplier", 2.5, page: "game", label: "Hard", help: "Multiplier for a hard question.", section: "Payouts", min: 0.0, row: "mult1", aliases: new[] { "HardMultiplier" }),
        S("veryHardMultiplier", 3.0, page: "game", label: "Very hard", help: "Multiplier for a very hard question of your own.", section: "Payouts", min: 0.0, row: "mult2", aliases: new[] { "VeryHardMultiplier" }),
        S("blitzMultiplier", 2.0, page: "game", label: "Blitz", help: "Stacked on top for a blitz round.", section: "Payouts", min: 0.0, row: "mult2", aliases: new[] { "BlitzMultiplier" }),
        S("subscriberBoostEnabled", false, page: "game", label: "Subscriber boost", help: "Pays subscribers more. Boosts stack with each other and apply after the multipliers above.", section: "Payouts", twitchOnly: true, row: "sub", aliases: new[] { "SubscriberBoostEnabled" }),
        S("subscriberBoostPercent", 10.0, page: "game", label: "Subscriber", help: "How much more a subscriber wins, as a percentage.", kind: "percent", section: "Payouts", min: 0.0, row: "sub", aliases: new[] { "SubscriberBoostPercent" }),
        S("vipBoostEnabled", false, page: "game", label: "VIP boost", help: "Pays VIPs more. Boosts stack with each other and apply after the multipliers above.", section: "Payouts", twitchOnly: true, row: "vip", aliases: new[] { "VipBoostEnabled" }),
        S("vipBoostPercent", 20.0, page: "game", label: "VIP", help: "How much more a VIP wins, as a percentage.", kind: "percent", section: "Payouts", min: 0.0, row: "vip", aliases: new[] { "VipBoostPercent" }),
        S("addictedNote", null, page: "game", help: "Viewers on the addicted list have the Addicted cut taken off whatever the above works out to. The list and the cut are on the Access page.", kind: "note", section: "Payouts"),
        S("scoreboardTopN", 5, page: "game", label: "Places shown", help: "How many viewers the leaderboard lists.", section: "Scoreboard", min: 1.0, aliases: new[] { "ScoreboardTopN" }),
        S("broadcasterAllowed", false, page: "game", label: "Include the broadcaster", help: "Off, and your own account never appears on the board.", section: "Scoreboard", aliases: new[] { "BroadcasterAllowed" }),
        S("botAllowed", false, page: "game", label: "Include the bot", help: "Off, and your bot account never appears on the board.", section: "Scoreboard", aliases: new[] { "BotAllowed" }),
        S("blockedFromBoard", "", page: "game", label: "Blocked from the board", help: "Accounts kept off the leaderboard whatever the two switches above say , other bots, for example.", kind: "namelist", section: "Scoreboard", aliases: new[] { "BlockedFromBoard" }),
        S("resetNote", null, page: "game", help: "Switching a reset on only arms it: the first wipe lands at the next month boundary, never mid-month. A day the month does not have, 31 in February, falls on that month's last day.", kind: "note", section: "Monthly reset"),
        S("resetAllMonthly", false, page: "game", label: "Reset every platform monthly", help: "Zeroes every viewer's stats once a month on all three platforms.", section: "Monthly reset", aliases: new[] { "ResetAllMonthly" }),
        S("resetTwitchMonthly", false, page: "game", label: "Twitch", help: "Reset the Twitch board monthly.", section: "Monthly reset", row: "resetTwitch", aliases: new[] { "ResetTwitchMonthly" }),
        S("resetTwitchDay", 0, page: "game", label: "Day", help: "Day of the month the Twitch reset lands on.", section: "Monthly reset", min: 0.0, max: 31.0, row: "resetTwitch", aliases: new[] { "ResetTwitchDay" }),
        S("resetYouTubeMonthly", false, page: "game", label: "YouTube", help: "Reset the YouTube board monthly.", section: "Monthly reset", row: "resetYouTube", aliases: new[] { "ResetYouTubeMonthly" }),
        S("resetYouTubeDay", 0, page: "game", label: "Day", help: "Day of the month the YouTube reset lands on.", section: "Monthly reset", min: 0.0, max: 31.0, row: "resetYouTube", aliases: new[] { "ResetYouTubeDay" }),
        S("resetKickMonthly", false, page: "game", label: "Kick", help: "Reset the Kick board monthly.", section: "Monthly reset", row: "resetKick", aliases: new[] { "ResetKickMonthly" }),
        S("resetKickDay", 0, page: "game", label: "Day", help: "Day of the month the Kick reset lands on.", section: "Monthly reset", min: 0.0, max: 31.0, row: "resetKick", aliases: new[] { "ResetKickDay" }),
        S("questionsNote", null, page: "questions", help: "One row per question: the question, its correct answer, the wrong answers separated by | (chat sees them shuffled together with the correct one), a category and a difficulty (easy, medium, hard or very hard). Suggested by says who sent a question in from chat. Rows with nothing in them are dropped when you save; Restore defaults puts the example questions back.", kind: "note", section: "Your own questions"),
        S("customQuestions", JArray.Parse("[{\"Enabled\":true,\"Question\":\"What is the name of this channel's chat bot?\",\"CorrectAnswer\":\"Streamer.bot\",\"WrongAnswers\":\"Nightbot | Moobot | Fossabot\",\"Category\":\"This Stream\",\"Difficulty\":\"easy\"},{\"Enabled\":true,\"Question\":\"What do you call the short recorded moment taken from a live stream?\",\"CorrectAnswer\":\"A clip\",\"WrongAnswers\":\"A snip | A frame | A cut\",\"Category\":\"Streaming\",\"Difficulty\":\"easy\"},{\"Enabled\":true,\"Question\":\"On Twitch, what is a raid?\",\"CorrectAnswer\":\"Sending your viewers to another channel\",\"WrongAnswers\":\"Banning a group of users | Starting a subathon | Hosting a giveaway\",\"Category\":\"Streaming\",\"Difficulty\":\"easy\"},{\"Enabled\":true,\"Question\":\"True or False: a VOD is the recording of a past stream.\",\"CorrectAnswer\":\"True\",\"WrongAnswers\":\"False\",\"Category\":\"Streaming\",\"Difficulty\":\"easy\"},{\"Enabled\":true,\"Question\":\"Which of these is NOT a Twitch chat badge?\",\"CorrectAnswer\":\"Curator\",\"WrongAnswers\":\"Moderator | VIP | Subscriber\",\"Category\":\"Streaming\",\"Difficulty\":\"medium\"},{\"Enabled\":true,\"Question\":\"What does the abbreviation 'OBS' stand for?\",\"CorrectAnswer\":\"Open Broadcaster Software\",\"WrongAnswers\":\"Online Broadcast System | Optical Bitrate Streaming | Overlay Build Studio\",\"Category\":\"Tech\",\"Difficulty\":\"medium\"},{\"Enabled\":true,\"Question\":\"Which unit measures how much data a stream sends per second?\",\"CorrectAnswer\":\"Bitrate\",\"WrongAnswers\":\"Framerate | Latency | Resolution\",\"Category\":\"Tech\",\"Difficulty\":\"medium\"},{\"Enabled\":true,\"Question\":\"In video, what does 60fps stand for?\",\"CorrectAnswer\":\"60 frames per second\",\"WrongAnswers\":\"60 files per stream | 60 fades per scene | 60 filters per source\",\"Category\":\"Tech\",\"Difficulty\":\"easy\"},{\"Enabled\":true,\"Question\":\"What is the delay between something happening and a viewer seeing it called?\",\"CorrectAnswer\":\"Latency\",\"WrongAnswers\":\"Buffering | Throttling | Drift\",\"Category\":\"Tech\",\"Difficulty\":\"medium\"},{\"Enabled\":true,\"Question\":\"True or False: dropped frames are usually caused by the viewer's connection, never the streamer's.\",\"CorrectAnswer\":\"False\",\"WrongAnswers\":\"True\",\"Category\":\"Tech\",\"Difficulty\":\"hard\"},{\"Enabled\":true,\"Question\":\"Which video codec is most commonly used for live streaming to Twitch?\",\"CorrectAnswer\":\"H.264\",\"WrongAnswers\":\"ProRes | VP9 | AV1\",\"Category\":\"Tech\",\"Difficulty\":\"hard\"},{\"Enabled\":true,\"Question\":\"What is the maximum number of characters a single Twitch chat message may contain?\",\"CorrectAnswer\":\"500\",\"WrongAnswers\":\"200 | 280 | 1000\",\"Category\":\"Streaming\",\"Difficulty\":\"very hard\"}]"), page: "questions", label: "Questions", help: "Kept in Trivia-Questions.json next to the settings file. Which of them may be drawn is set below; the question source on the Sources page decides whether they are used at all.", kind: "list", section: "Your own questions", file: "Trivia-Questions.json", columns: new[] { "Enabled|bool|On", "Question|text|Question", "CorrectAnswer|string|Correct answer", "WrongAnswers|string|Wrong answers (a | b | c)", "Category|string|Category", "Difficulty|string|Difficulty", "SuggestedBy|string|Suggested by|readonly" }),
        S("openQuestionsFolder", null, page: "questions", label: "Open the questions folder", help: "Opens the folder holding Trivia-Questions.json in Explorer.", kind: "action", section: "Your own questions"),
        S("ownFiltersNote", null, page: "questions", help: "Kept apart from the filters on the Game page, so narrowing one cannot silently empty the other.", kind: "note", section: "Which of your own questions may be drawn"),
        S("customDifficulty", "any", page: "questions", label: "Difficulty", kind: "options", section: "Which of your own questions may be drawn", options: new[] { "any|Any", "easy|Easy", "medium|Medium", "hard|Hard", "very hard|Very hard" }, row: "ownFilters", aliases: new[] { "CustomDifficulty" }),
        S("customQuestionType", "both", page: "questions", label: "Question type", help: "A question counts as True/False when its only two options are 'True' and 'False'.", kind: "options", section: "Which of your own questions may be drawn", options: new[] { "both|True/False + Multiple Choice", "boolean|True/False only", "multiple|Multiple Choice only" }, row: "ownFilters", aliases: new[] { "CustomQuestionType" }),
        S("customCategories", "", page: "questions", label: "Categories in play", help: "Only your questions filed under these categories are drawn. Empty means all of them.", kind: "namelist", section: "Which of your own questions may be drawn", aliases: new[] { "CustomCategories" }),
        S("questionSource", "opentdb", page: "sources", label: "Question source", help: "Where each round's question comes from. Your own questions can be mixed into any of them below, or played alone with 'Only my questions'.", kind: "options", section: "Where questions come from", options: new[] { "opentdb|opentdb", "wikidata|Wikidata (SPARQL)", "odenet|OdeNet (German WordNet)", "pokeapi|PokeAPI", "igdb|IGDB", "custom|Only my questions" }, row: "source", aliases: new[] { "QuestionSource" }),
        S("questionLanguage", "en", page: "sources", label: "Question language", help: "The language Wikidata, PokeAPI and IGDB questions are written in, names included where the source has them. opentdb is English and OdeNet German whatever this says; your own questions are as you wrote them.", kind: "options", section: "Where questions come from", options: new[] { "en|English", "de|Deutsch" }, row: "source", aliases: new[] { "QuestionLanguage" }),
        S("checkSource", null, page: "sources", label: "Check", help: "Asks the source picked beside it whether it answers right now: opentdb, Wikidata, PokeAPI, GitHub for OdeNet's word list, or Twitch for the IGDB keys. Nothing is saved.", kind: "action", section: "Where questions come from", live: true, panel: true, row: "source"),
        S("sourcesNote", null, page: "sources", help: "opentdb: thousands of English questions in two dozen categories, filtered on the Game page.", kind: "note", section: "Where questions come from", showWhen: "questionSource=opentdb"),
        S("sourceNoteWikidata", null, page: "sources", help: "Wikidata: questions built from Wikidata's facts (capitals, currencies, elements, moons, paintings, books, films); chat can pick a topic.", kind: "note", section: "Where questions come from", showWhen: "questionSource=wikidata"),
        S("sourceNoteOdenet", null, page: "sources", help: "OdeNet: German vocabulary from the Open German WordNet, always German; the word list (about 4 MB) is downloaded once.", kind: "note", section: "Where questions come from", showWhen: "questionSource=odenet"),
        S("sourceNotePokeapi", null, page: "sources", help: "PokeAPI: Pokémon types, generations, Pokédex entries and evolutions.", kind: "note", section: "Where questions come from", showWhen: "questionSource=pokeapi"),
        S("sourceNoteIgdb", null, page: "sources", help: "IGDB: video game release years, studios and platforms; needs a Twitch developer application of your own, see below.", kind: "note", section: "Where questions come from", showWhen: "questionSource=igdb"),
        S("sourceNoteCustom", null, page: "sources", help: "Only your own list on the Questions page, in the language you wrote it.", kind: "note", section: "Where questions come from", showWhen: "questionSource=custom"),
        S("mixOwnQuestions", false, page: "sources", label: "Mix in my questions", help: "Draws some rounds from your own list on the Questions page instead of the source above, whichever source that is. How many is set beside it.", section: "Where questions come from", showWhen: "questionSource!=custom", row: "mix", aliases: new[] { "MixOwnQuestions" }),
        S("customQuestionChance", 50, page: "sources", label: "Share of mine", help: "How likely each round is to come from your own list while 'Mix in my questions' is on. 50 is roughly every other round.", kind: "percent", section: "Where questions come from", min: 0.0, max: 100.0, requires: "mixOwnQuestions", showWhen: "questionSource!=custom", row: "mix", aliases: new[] { "CustomQuestionChance" }),
        S("cacheSize", 5, page: "sources", label: "Fetch ahead", help: "How many opentdb questions are fetched at once and kept for later rounds. Larger means fewer API calls. The other sources keep what they fetch on disk anyway, under Chat Games\\Trivia Game\\Sources.", section: "Where questions come from", min: 1.0, showWhen: "questionSource=opentdb", row: "mix", aliases: new[] { "CacheSize" }),
        S("customFallback", true, page: "sources", label: "Fall back to the other source", help: "When one side cannot produce a question, an empty list, filters that match nothing or a source that does not answer, the round takes it from the other instead of failing: your own list and the source above while mixing, opentdb with 'Only my questions'.", section: "Where questions come from", aliases: new[] { "CustomFallback" }),
        S("igdbNote", null, page: "sources", help: "IGDB is run by Twitch and only answers an application registered with Twitch. Register one at https://dev.twitch.tv/console/apps: any name, http://localhost as the OAuth redirect URL, category Application Integration, client type Confidential. Then copy its Client ID here and create a Client Secret with New Secret.", kind: "note", section: "IGDB access", showWhen: "questionSource=igdb"),
        S("igdbClientId", "", page: "sources", label: "Client ID", help: "The Client ID of your Twitch developer application.", section: "IGDB access", showWhen: "questionSource=igdb", row: "igdb", aliases: new[] { "IgdbClientId" }),
        S("igdbClientSecret", "", page: "sources", label: "Client Secret", help: "The Client Secret of that application. It is stored in configs.json on this PC and sent to Twitch only, to get IGDB's access token.", section: "IGDB access", showWhen: "questionSource=igdb", row: "igdb", masked: true, aliases: new[] { "IgdbClientSecret" }),
        S("suggestNote", null, page: "suggestions", help: "Viewers write trivia for you with !suggest. One message carries the whole question, separated by pipes: !suggest What year did Twitch launch? | 2011 | 2007 | 2014, the question first, then the correct answer, then up to three wrong ones.", kind: "note", section: "Questions from chat"),
        S("allowQuestionSuggestions", false, page: "suggestions", label: "Allow question suggestions", help: "Off, and !suggest answers with the 'Suggestions off' message.", section: "Questions from chat", aliases: new[] { "AllowQuestionSuggestions" }),
        S("whoSuggestsNote", null, page: "suggestions", help: "A suggestion is accepted from somebody who redeemed the reward, belongs to one of the groups, or is a moderator while that is on. Anyone else gets the 'No permission' message.", kind: "note", section: "Who may suggest"),
        S("suggestRewardId", "", page: "suggestions", label: "Reward ID", help: "A channel point reward that lets the redeemer suggest a question. Twitch only. Leave it blank to rely on groups and moderators.", section: "Who may suggest", twitchOnly: true, aliases: new[] { "SuggestRewardId" }),
        S("suggestAllowModerators", true, page: "suggestions", label: "Moderators may always suggest", help: "Moderators and the broadcaster can suggest without the reward or a group.", section: "Who may suggest", aliases: new[] { "SuggestAllowModerators" }),
        S("suggestAllowedGroups", "", page: "suggestions", label: "Allowed groups", help: "Members of these Streamer.bot groups may suggest questions.", kind: "grouplist", section: "Who may suggest", aliases: new[] { "SuggestAllowedGroups" }),
        S("suggestCategory", "Suggested", page: "suggestions", label: "Filed under", help: "The category suggested questions are filed under on the Questions page.", section: "What arrives", row: "arrive", aliases: new[] { "SuggestCategory" }),
        S("suggestDifficulty", "medium", page: "suggestions", label: "Difficulty", kind: "options", section: "What arrives", options: new[] { "easy|Easy", "medium|Medium", "hard|Hard", "very hard|Very hard" }, row: "arrive", aliases: new[] { "SuggestDifficulty" }),
        S("suggestMaxPerUser", 3, page: "suggestions", label: "Max per viewer", help: "How many of one viewer's questions may sit in the pool at once. Deleting one frees a slot.", section: "What arrives", min: 0.0, row: "limits", aliases: new[] { "SuggestMaxPerUser" }),
        S("suggestMaxQuestionLength", 200, page: "suggestions", label: "Question length", help: "Longest a suggested question may be, in characters.", section: "What arrives", min: 1.0, row: "limits", aliases: new[] { "SuggestMaxQuestionLength" }),
        S("suggestMaxAnswerLength", 60, page: "suggestions", label: "Answer length", help: "Longest each individual answer may be, in characters.", section: "What arrives", min: 1.0, row: "limits", aliases: new[] { "SuggestMaxAnswerLength" }),
        S("suggestEnabledOnArrival", true, page: "suggestions", label: "Playable the moment they arrive", help: "Off, and they land switched off on the Questions page for you to look over first.", section: "What arrives", aliases: new[] { "SuggestEnabledOnArrival" }),
        S("arriveNote", null, page: "suggestions", help: "Anything that would not make a playable question is turned away rather than stored: a missing answer, a wrong answer identical to the correct one, anything over the lengths above, and any question already in the pool. What chat is told is on the Messages page.", kind: "note", section: "What arrives"),
        S("platformsNote", null, page: "access", help: "Twitch, YouTube and Kick all play, and every reply goes to the chat the command or redemption came from. To leave a platform out, untick it on the Trivia commands in Streamer.bot, for example 'Kick Message'.", kind: "note", section: "Platforms"),
        S("isChannelPointsTrigger", false, page: "access", label: "Channel points start a round", help: "On Twitch, a redemption of the reward below starts a round instead of !trivia, which is then off on Twitch. Redemptions only come from Twitch, so on YouTube and Kick viewers keep starting rounds with !trivia. The reward's cost, cooldowns and text prompt are all configured on Twitch, not here.", section: "How viewers play", twitchOnly: true, aliases: new[] { "IsChannelPointsTrigger" }),
        S("targetRewardId", "", page: "access", label: "Reward ID (single round)", help: "The ID of the channel point reward that plays one round. Other rewards are ignored. Without one, no redemption starts a round.", section: "How viewers play", requires: "isChannelPointsTrigger", twitchOnly: true, aliases: new[] { "TargetRewardId" }),
        S("multiRoundRewardId", "", page: "access", label: "Reward ID (multi round)", help: "An optional second reward that plays several rounds from one redemption. Leave it blank if you only want single rounds. It is ignored while 'Allow several rounds in a row' is off on the Game page.", section: "How viewers play", requires: "isChannelPointsTrigger", twitchOnly: true, row: "multi", aliases: new[] { "MultiRoundRewardId" }),
        S("maxRoundsPerRedeem", 3, page: "access", label: "Max per redeem", help: "The ceiling for that reward. Turn on 'Require Viewer to Enter Text' on the Twitch reward and viewers type the number themselves, clamped to this. Leave it off and every redemption plays the ceiling.", section: "How viewers play", min: 1.0, requires: "isChannelPointsTrigger", row: "multi", aliases: new[] { "MaxRoundsPerRedeem" }),
        S("refundFailedRedemptions", true, page: "access", label: "Refund redemptions that don't start a round", help: "A round already running, a cooldown, or no question to be had: the redemption is cancelled and the channel points go back. Only works while the redemption is still queued, a reward that skips the request queue can't be refunded.", section: "How viewers play", requires: "isChannelPointsTrigger", twitchOnly: true, aliases: new[] { "RefundFailedRedemptions" }),
        S("requireModeratorForStart", true, page: "access", label: "Only moderators may start", help: "Off, and anybody in chat can start a round. The broadcaster can always start, whatever this says.", section: "Who may run a round", aliases: new[] { "RequireModeratorForStart" }),
        S("requireModeratorForSkip", true, page: "access", label: "Only moderators may skip", help: "Off, and anybody in chat can skip the running question. Force end is always moderators only.", section: "Who may run a round", aliases: new[] { "RequireModeratorForSkip" }),
        S("globalCooldown", 0, page: "access", label: "Everyone", help: "How long everyone waits after a round is started, for example '60'. 0 turns it off. It gates the command that starts a run, the rounds of a back-to-back series run straight through it.", kind: "duration", section: "Cooldowns", min: 0.0, unit: "s", row: "cooldowns", aliases: new[] { "CooldownGlobalSeconds" }),
        S("userCooldown", 0, page: "access", label: "Per viewer", help: "How long one viewer waits before starting another round, for example '60'. 0 turns it off.", kind: "duration", section: "Cooldowns", min: 0.0, unit: "s", row: "cooldowns", aliases: new[] { "CooldownUserSeconds" }),
        S("cooldownNote", null, page: "access", help: "0 turns a cooldown off. Saving writes both onto the !trivia command in Streamer.bot. What chat is told meanwhile is on the Messages page.", kind: "note", section: "Cooldowns"),
        S("blockedUsers", "", page: "access", label: "Blocked viewers", help: "Viewers whose answers and commands are ignored, without a word back.", kind: "namelist", section: "Kept out", aliases: new[] { "BlockedUsers" }),
        S("blockedGroups", "", page: "access", label: "Blocked groups", help: "Streamer.bot user groups whose members are ignored. Names must match the groups exactly.", kind: "grouplist", section: "Kept out", aliases: new[] { "BlockedGroups" }),
        S("addictedUsers", "", page: "access", label: "Addicted viewers", help: "They still play, but their winnings are cut by the Addicted cut below. The addicted command edits this list from chat.", kind: "namelist", section: "Addicted", aliases: new[] { "AddictedUsers" }),
        S("addictedGroups", "", page: "access", label: "Addicted groups", help: "Members of these Streamer.bot groups count as addicted too.", kind: "grouplist", section: "Addicted", aliases: new[] { "AddictedGroups" }),
        S("addictedPayoutCut", 50.0, page: "access", label: "Addicted cut", help: "How much of an addicted viewer's winnings is held back, from 0 (nothing) to 100 (all of it). 50 means they earn half. Applied last, so it cuts a subscriber or VIP boost too.", kind: "percent", section: "Addicted", min: 0.0, max: 100.0, aliases: new[] { "AddictedPayoutCut" }),
        S("useBot", true, aliases: new[] { "UseBot" }),
        S("sendAction", false, aliases: new[] { "SendAction" }),
        S("cooldownUseBot", true, aliases: new[] { "UseBotCD" }),
        S("cooldownSendAction", false, aliases: new[] { "SendActionCD" }),
        S("numberSeparator", ".", aliases: new[] { "NumberSeparator" }),
        S("announceEachAnswer", true, page: "messages", label: "Confirm every answer in chat", help: "Off, and the Answers messages are never sent. On a busy channel that is one line per answer.", aliases: new[] { "AnnounceEachAnswer" }),
        S("overlayNote", null, page: "overlay", help: "A browser source that shows the running question with its countdown, then the right answer, the winners and the leaderboard. It listens to Streamer.bot's own WebSocket server, so there is nothing else to install.", kind: "note", section: "OBS overlay"),
        S("overlayEnabled", false, page: "overlay", label: "Send rounds to the overlay", help: "Off, and the game sends the overlay nothing, so it stays empty.", section: "OBS overlay", aliases: new[] { "OverlayEnabled" }),
        S("websocketNote", null, page: "overlay", help: "Switch it on in Streamer.bot under Servers/Clients, WebSocket Server, and tick Auto Start. Port and password have to be the ones shown there.", kind: "note", section: "Streamer.bot's WebSocket server"),
        S("overlayPort", 8080, page: "overlay", label: "Port", help: "The port of Streamer.bot's WebSocket server. 8080 unless you changed it there.", section: "Streamer.bot's WebSocket server", min: 1.0, max: 65535.0, row: "server", aliases: new[] { "OverlayPort" }),
        S("overlayPassword", "", page: "overlay", label: "Password", help: "Only if you switched on authentication for the WebSocket server; leave it empty otherwise. It goes into the overlay's URL in OBS, because the overlay signs in with it.", section: "Streamer.bot's WebSocket server", row: "server", masked: true, aliases: new[] { "OverlayPassword" }),
        S("obsNote", null, page: "overlay", help: "Adds a browser source the size of your canvas to the scene below, pointed at the overlay. OBS has to be connected in Streamer.bot under Stream Apps, OBS Studio. Leave the scene empty to use the one that is live in OBS right now. A source of the same name is pointed at the overlay again instead of doubled up.", kind: "note", section: "Add it to OBS"),
        S("overlayObsConnection", 0, page: "overlay", label: "Connection #", help: "Which of Streamer.bot's OBS connections to use, if you have more than one. 0 is the first.", section: "Add it to OBS", min: 0.0, row: "obs", aliases: new[] { "OverlayObsConnection" }),
        S("overlayObsScene", "Trivia", page: "overlay", label: "Scene", help: "The scene the source is added to. It is created if it doesn't exist yet. Empty: the scene that is live in OBS when you press the button.", section: "Add it to OBS", row: "obs", aliases: new[] { "OverlayObsScene" }),
        S("overlayObsSource", "Trivia Overlay", page: "overlay", label: "Source", help: "The browser source's name. If OBS already has a browser source of this name, it is pointed at the overlay again instead; a source of another kind with this name is left alone.", section: "Add it to OBS", row: "obs", aliases: new[] { "OverlayObsSource" }),
        S("setupObsOverlay", null, page: "overlay", label: "Set it up in OBS", help: "Writes the overlay page, then adds the browser source in OBS, or points a source of that name at the overlay again. Uses the settings as saved, so save first.", kind: "action", section: "Add it to OBS", confirm: "This adds a browser source to OBS, covering the whole canvas, on the OBS connection, scene and source named above. Go ahead?", row: "obsButtons"),
        S("overlaySample", null, page: "overlay", label: "Show a sample round", help: "Plays one made-up round on every overlay that is open, the one in OBS included, so you can see where it sits and how it looks. If you are live, your viewers see it too. Uses the settings as saved.", kind: "action", section: "Add it to OBS", row: "obsButtons"),
        S("byHandNote", null, page: "overlay", help: "Or by hand: add a Browser source, untick 'Local file', paste the URL that Copy URL puts on the clipboard and set the size to your canvas, usually 1920 x 1080. The page behind it is written to Chat Games\\Trivia Game\\Overlay whenever you copy the URL or save with the overlay on.", kind: "note", section: "Add it to OBS"),
        S("copyOverlayUrl", null, page: "overlay", label: "Copy URL", help: "Writes the overlay page and copies its address, port and password included, for a Browser source in OBS.", kind: "action", section: "Add it to OBS", row: "urlButtons"),
        S("overlayDemo", null, page: "overlay", label: "Try the demo", help: "Opens the overlay in your browser, playing sample rounds the way the saved settings say, without Streamer.bot.", kind: "action", section: "Add it to OBS", row: "urlButtons"),
        S("openOverlayFolder", null, page: "overlay", label: "Open the overlay folder", help: "Opens the folder holding the overlay page in Explorer.", kind: "action", section: "Add it to OBS", row: "urlButtons"),
        S("overlayShowAnswerCount", true, page: "overlay", label: "How many have answered", help: "Counts the answers while a round runs. Only the number, never which option anybody picked.", section: "What it shows", aliases: new[] { "OverlayShowAnswerCount" }),
        S("overlayShowDetails", true, page: "overlay", label: "Category and difficulty", help: "The chips above the question. Separate from 'Show difficulty and category with the question' on the Game page, which is for chat, so either can go without the other.", section: "What it shows", aliases: new[] { "OverlayShowDetails" }),
        S("overlayShowPlatform", true, page: "overlay", label: "Which platform it came from", help: "A chip naming Twitch, YouTube or Kick in front of the question, for streaming to more than one at once, where every platform plays a question of its own.", section: "What it shows", aliases: new[] { "OverlayShowPlatform" }),
        S("overlayShowTimer", true, page: "overlay", label: "The countdown", help: "The clock and the bar running down. Off, the round still ends on time, it just isn't shown.", section: "What it shows", aliases: new[] { "OverlayShowTimer" }),
        S("overlayShowWinners", true, page: "overlay", label: "Who won", help: "The winners' names with their points under the result. Off, the result only says how many were right.", section: "What it shows", aliases: new[] { "OverlayShowWinners" }),
        S("overlayShowLeaderboard", true, page: "overlay", label: "The leaderboard after a round", help: "Follows the result with the top of the leaderboard, ranked like !TTB and leaving out the same viewers.", section: "What it shows", aliases: new[] { "OverlayShowLeaderboard" }),
        S("overlayResultSeconds", 10, page: "overlay", label: "Result shown for", help: "How long the answer and the winners stay up, and the leaderboard after them. The next question of a back-to-back run waits for them.", kind: "duration", section: "What it shows", min: 1.0, unit: "s", row: "overlayTiming", aliases: new[] { "OverlayResultSeconds" }),
        S("overlayLeaderboardPlaces", 5, page: "overlay", label: "Leaderboard places", help: "How many viewers the overlay's leaderboard lists, up to 10.", section: "What it shows", min: 1.0, max: 10.0, row: "overlayTiming", aliases: new[] { "OverlayLeaderboardPlaces" }),
        S("overlayPosition", "bottom", page: "overlay", label: "Question", kind: "options", section: "Look", options: new[] { "bottom|Bottom centre", "top|Top centre" }, row: "placing", aliases: new[] { "OverlayPosition" }),
        S("overlayScale", 100, page: "overlay", label: "Size", help: "Scales the question and the leaderboard together. 100 is the normal size, from 50 to 150.", kind: "percent", section: "Look", min: 50.0, max: 150.0, row: "placing", aliases: new[] { "OverlayScale" }),
        S("overlayAnimations", true, page: "overlay", label: "Animations", help: "The fade and slide when the question, the result and the leaderboard come and go. Off, they simply appear.", section: "Look", aliases: new[] { "OverlayAnimations" }),
        S("overlayAccentColor", "#9B8CFF", page: "overlay", label: "Accent", help: "The option numbers and the countdown bar.", kind: "colour", section: "Look", row: "colours1", aliases: new[] { "OverlayAccentColor" }),
        S("overlayCorrectColor", "#3DDC97", page: "overlay", label: "Right answer", help: "The right option, the winners and the border of a won round.", kind: "colour", section: "Look", row: "colours1", aliases: new[] { "OverlayCorrectColor" }),
        S("overlayBlitzColor", "#FF5C5C", page: "overlay", label: "Blitz", help: "A blitz round's border, chip and countdown bar.", kind: "colour", section: "Look", row: "colours1", aliases: new[] { "OverlayBlitzColor" }),
        S("overlayTextColor", "#FFFFFF", page: "overlay", label: "Text", help: "All the text. The chips, the option tiles and the lines are drawn in it too, faintly.", kind: "colour", section: "Look", row: "colours2", aliases: new[] { "OverlayTextColor" }),
        S("overlayPanelColor", "#101016", page: "overlay", label: "Panel", help: "The background behind the question and the leaderboard.", kind: "colour", section: "Look", row: "colours2", aliases: new[] { "OverlayPanelColor" }),
        S("overlayPanelOpacity", 90, page: "overlay", label: "Panel opacity", help: "0 lets your scene show through completely, 100 is solid.", kind: "percent", section: "Look", min: 0.0, max: 100.0, row: "colours2", aliases: new[] { "OverlayPanelOpacity" }),
        S("lookNote", null, page: "overlay", help: "Saved changes reach an overlay that is open in OBS straight away. Show a sample round to see them there.", kind: "note", section: "Look"),
        S("cssNote", null, page: "overlay", help: "Anything else goes into the Browser source's Custom CSS in OBS, which also wins over the colours above, for example :root { --tg-width: 980px; --tg-radius: 8px; }. Add &platform=twitch to the URL to show only one platform's rounds, and &debug=1 to see whether it reached Streamer.bot.", kind: "note", section: "Make it your own"),
        Msg("Round", "questionPrefixNormal", "❓", "Prefix (Normal)", "First line of a normal round's question message.", new string[0], alias: "QuestionPrefixNormal"),
        Msg("Round", "questionPrefixBlitz", "⚡ Blitz Trivia ⚡", "Prefix (Blitz)", "First line of a blitz round's question message. Worth making visually distinct , it is the only warning viewers get that the round ends on the first correct answer.", new string[0], alias: "QuestionPrefixBlitz"),
        Msg("Round", "questionOptionFormat", "▶ {index}. {answer}", "Option Format", "Layout of each answer option, repeated once per option.", new[] { "index", "answer" }, alias: "QuestionOptionFormat"),
        Msg("Round", "questionFooterDetailed", "| 🌟 {difficulty} | 📚 {category} | ⏳ {seconds}s to answer!", "Footer (Detailed)", "Last line of the question message while 'Show difficulty and category with the question' is on.", new[] { "difficulty", "category", "seconds" }, alias: "QuestionFooterDetailed"),
        Msg("Round", "categoryChosen", "📚 Category for this round: {category}", "Category Chosen", "Sent once when a viewer named a category while starting a round. Clear this box to start silently.", new[] { "category" }, alias: "CategoryChosen"),
        Msg("Round", "questionFooterSimple", "| ⏳ {seconds}s to answer!", "Footer (Simple)", "Last line of the question message while 'Show difficulty and category with the question' is off.", new[] { "seconds" }, alias: "QuestionFooterSimple"),
        Msg("Round", "firstCountdownReminder", "⏰ {seconds} seconds left!", "Countdown 1", "First time reminder, fired at the 'First reminder at' value for that round type.", new[] { "seconds" }, alias: "FirstCountdownReminder"),
        Msg("Round", "secondCountdownReminder", "⏰ {seconds} seconds left!", "Countdown 2", "Second reminder, fired at half of the first one.", new[] { "seconds" }, alias: "SecondCountdownReminder"),
        Msg("Round", "lastCountdownReminder", "⏰ Hurry! {seconds} seconds left!", "Countdown 3", "Final reminder, fired at half of the second one and capped at 5 seconds.", new[] { "seconds" }, alias: "LastCountdownReminder"),
        Msg("Round", "seriesStarted", "🎬 Starting {rounds} trivia rounds back to back!", "Series Started", "Sent once when a start command queues several rounds.", new[] { "rounds" }, alias: "SeriesStarted"),
        Msg("Round", "seriesRoundHeader", "📍 Round {current} of {total}", "Round Header", "Sent immediately before each question in a series, so chat can see how far along it is. Never used for a single round.", new[] { "current", "total" }, alias: "SeriesRoundHeader"),
        Msg("Round", "seriesFinished", "🏁 That's all {total} rounds — thanks for playing!", "Series Finished", "Sent once after the last round of a series resolves.", new[] { "total" }, alias: "SeriesFinished"),
        Msg("Round", "seriesCancelled", "🛑 The remaining {remaining} round(s) were cancelled.", "Series Cancelled", "Sent when queued rounds are dropped , a moderator force ended the series, or no question could be fetched.", new[] { "remaining" }, alias: "SeriesCancelled"),
        Msg("Round", "seriesClamped", "@{userName}, {requested} is above the limit — running {rounds} rounds instead.", "Too Many Requested", "Sent when somebody asks for more rounds than Max per command allows. The series still runs, just at the limit.", new[] { "userName", "requested", "rounds" }, alias: "SeriesClamped"),
        Msg("Round", "skipNotice", "⏭️ Question skipped!", "Skip Notice", "Sent when a round is skipped. The question is discarded without being scored, and no answer is revealed.", new string[0], alias: "SkipNotice"),
        Msg("Round", "forceEndNotice", "🛑 Forcefully ending the current question!", "Force End Notice", "Sent when a moderator force ends a round. Unlike skip, answers already submitted are still scored and the correct answer is revealed.", new string[0], alias: "ForceEndNotice"),
        Msg("Round", "fetchFailed", "❌ Failed to fetch a trivia question. Please try again later.", "Fetch Failed", "Sent when no question could be had , the source was unreachable or rate limited, IGDB is missing its keys, or nothing matches the category and difficulty. The Streamer.bot log says which.", new string[0], alias: "FetchFailed"),
        Msg("Answers", "answerAccepted", "@{userName}, your answer ‘{answer}’ is noted! ✅", "Answer Accepted", "Sent when an answer is recorded normally.", new[] { "userName", "answer" }, alias: "AnswerAccepted"),
        Msg("Answers", "answerRecognizedVariation", "@{userName}, answer recognized with slight variation: ‘{answer}’.", "Recognized Variation", "Replaces 'Answer Accepted' when the answer only matched after ignoring case, spacing and punctuation. Needs 'Ignoring punctuation and accents' on the Game page.", new[] { "userName", "answer" }, alias: "AnswerRecognizedVariation"),
        Msg("Answers", "answerAcceptedFuzzy", "@{userName}, ‘{answer}’ is close enough to ‘{correctAnswer}’ — recorded! ✅", "Accepted (Fuzzy)", "Replaces 'Answer Accepted' when the answer matched by close spelling. Needs 'Close spellings' on the Game page.", new[] { "userName", "answer", "correctAnswer" }, alias: "AnswerAcceptedFuzzy"),
        Msg("Answers", "alreadyAnswered", "@{userName}, you already submitted: ‘{answer}’ ⚠️", "Already Answered", "Sent when a viewer answers twice in one round. Only their first answer counts.", new[] { "userName", "answer" }, alias: "AlreadyAnswered"),
        Msg("Results", "winners", "🎉 Winners: {winners}! The correct answer was: ‘{correctAnswer}’. 🏆", "Winners (Normal Round)", "Sent at the end of a normal round when at least one viewer was right. Everyone correct wins, so this covers one winner or many.", new[] { "winners", "correctAnswer" }, alias: "Winners"),
        Msg("Results", "blitzWinner", "🎉 Winner: @{userName}! The correct answer was: ‘{correctAnswer}’. 🏆", "Winner (Blitz Round)", "Sent when a blitz round is won. Blitz ends the instant somebody is right, so there is only ever one winner.", new[] { "userName", "correctAnswer" }, alias: "BlitzWinner"),
        Msg("Results", "noCorrectAnswer", "❌ Nobody answered correctly. The answer was: ‘{correctAnswer}’.", "Nobody Correct", "Sent when a round ends with nobody correct.", new[] { "correctAnswer" }, alias: "NoCorrectAnswer"),
        Msg("Results", "pointsAwarded", "🏅 @{userName} earned {points} {pointsName}! Total: {total} {pointsName}.", "Points Awarded", "Sent when exactly one viewer is paid out.", new[] { "userName", "points", "pointsName", "total" }, alias: "PointsAwarded"),
        Msg("Results", "pointsAwardedGrouped", "🏅 {winners} each earned {points} {pointsName}!", "Points Awarded (Multiple)", "Used instead of 'Points Awarded' when a round has several winners, to keep the bot under its chat rate limit. Winners are grouped by amount, so a sub or VIP boost produces a second line rather than a wrong figure.", new[] { "winners", "points", "pointsName" }, alias: "PointsAwardedGrouped"),
        Msg("Scoreboard", "scoreboardHeader", "🏆 {platform} Trivia Leaderboard 🏆", "Header", "Title line of the leaderboard. Rows are packed into as few chat messages as fit, so this may share a message with the first entries.", new[] { "platform" }, alias: "ScoreboardHeader"),
        Msg("Scoreboard", "scoreboardEntry", " {medal}{rank}. @{user} — Wins: {wins}, Points: {points}", "Entry", "One leaderboard row, repeated for each ranked viewer.", new[] { "medal", "rank", "user", "wins", "points" }, alias: "ScoreboardEntry"),
        Msg("Scoreboard", "scoreboardEntryBlitz", "  ⚡ Blitz: {blitzwins} wins, {blitzpoints} pts", "Entry (Blitz)", "Appended to a leaderboard row, but only for viewers with at least one blitz win or blitz point.", new[] { "blitzwins", "blitzpoints" }, alias: "ScoreboardEntryBlitz"),
        Msg("Scoreboard", "scoreboardEmpty", "The leaderboard is currently empty. Be the first to appear! 🌟", "Board Empty", "Sent when nobody has any stats yet, or everyone with stats is excluded from the board.", new string[0], alias: "ScoreboardEmpty"),
        Msg("Scoreboard", "personalStats", "@{user}, your {platform} Trivia stats: {wins} wins, {points} pts. ⚡ Blitz: {blitzwins} wins, {blitzpoints} pts.", "Own Stats", "Reply when a viewer looks up their own stats.", new[] { "user", "platform", "wins", "points", "blitzwins", "blitzpoints" }, alias: "PersonalStats"),
        Msg("Scoreboard", "targetStats", "@{user}'s {platform} Trivia stats: {wins} wins, {points} pts. ⚡ Blitz: {blitzwins} wins, {blitzpoints} pts.", "Someone Else's Stats", "Reply when a viewer looks up somebody else's stats.", new[] { "user", "platform", "wins", "points", "blitzwins", "blitzpoints" }, alias: "TargetStats"),
        Msg("Scoreboard", "noStats", "@{user} has no Trivia stats yet. 📭", "No Stats Yet", "Reply when the viewer looked up exists but has never won or scored.", new[] { "user" }, alias: "NoStats"),
        Msg("Scoreboard", "userNotFound", "❓ Could not find user '{target}'.", "User Not Found", "Reply when the name looked up matches nobody with trivia stats.", new[] { "target" }, alias: "UserNotFound"),
        Msg("Scoreboard", "noInputUsage", "@{user}, please specify a username. Usage: !TSS @Username", "No Username Given", "Reply when the stats lookup command is used without a username.", new[] { "user" }, alias: "NoInputUsage"),
        Msg("Scoreboard", "callerNotOnBoard", "@{user}, you are not in the top {topn}.", "Not On The Board", "Sent after the leaderboard when the viewer who asked for it has stats but did not make the top N.", new[] { "user", "topn" }, alias: "CallerNotOnBoard"),
        Msg("Scoreboard", "callerFooter", "🌟 Your stats: {wins} wins, {points} pts  ⚡ Blitz: {blitzwins} wins, {blitzpoints} pts", "Their Own Numbers", "Follows 'Not On The Board' with that viewer's own figures.", new[] { "wins", "points", "blitzwins", "blitzpoints" }, alias: "CallerFooter"),
        Msg("Scoreboard", "monthlyReset", "🔄 Trivia {platform} leaderboard has been reset for the new month!", "Monthly Reset", "Announced once when the leaderboard is wiped by the auto reset.", new[] { "platform" }, alias: "MonthlyReset"),
        Msg("Addicted", "addictedUsage", "@{userName}, usage: !TA add <user>  or  !TA remove <user>", "Usage", "Sent when the addicted command is used with no target.", new[] { "userName" }, alias: "AddictedUsage"),
        Msg("Addicted", "addictedAdded", "@{userName}, {targetUser} added to the addicted list — {addictedCut}% win penalty applied. 🙏", "Added", "Sent when a viewer is added to the addicted list. Their winnings are then cut by the Addicted cut on the Access page.", new[] { "userName", "targetUser", "addictedCut" }, alias: "AddictedAdded"),
        Msg("Addicted", "addictedAlreadyOnList", "@{userName}, {targetUser} is already on the addicted list.", "Already On List", "Sent when adding a viewer who is already on the addicted list.", new[] { "userName", "targetUser" }, alias: "AddictedAlreadyOnList"),
        Msg("Addicted", "addictedRemoved", "@{userName}, {targetUser} removed from the addicted list.", "Removed", "Sent when a viewer is taken off the addicted list.", new[] { "userName", "targetUser" }, alias: "AddictedRemoved"),
        Msg("Addicted", "addictedNotOnList", "@{userName}, {targetUser} is not on the addicted list.", "Not On List", "Sent when removing a viewer who was not on the addicted list.", new[] { "userName", "targetUser" }, alias: "AddictedNotOnList"),
        Msg("Suggestions", "suggestAccepted", "✅ Thanks @{userName} — your question joined the {category} pool!", "Accepted", "Sent when a suggestion has been stored.", new[] { "userName", "category" }, alias: "SuggestAccepted"),
        Msg("Suggestions", "suggestNotAllowed", "@{userName}, you cannot suggest questions — that needs the channel point reward or the right group.", "No Permission", "Sent when somebody without the reward, the group or moderator status tries to suggest.", new[] { "userName" }, alias: "SuggestNotAllowed"),
        Msg("Suggestions", "suggestDisabled", "@{userName}, question suggestions are switched off right now.", "Suggestions Off", "Sent when the command is used while 'Allow question suggestions' is off.", new[] { "userName" }, alias: "SuggestDisabled"),
        Msg("Suggestions", "suggestTooMany", "@{userName}, you already have {count} question(s) in the pool — that is the limit.", "Too Many Already", "Sent when the viewer is already at the 'Max per viewer' limit.", new[] { "userName", "count" }, alias: "SuggestTooMany"),
        Msg("Suggestions", "suggestUsage", "@{userName}, usage: !suggest <question> | <correct answer> | <wrong answer> | <wrong answer>", "Usage", "Sent when the message did not carry a question, a correct answer and at least one wrong answer.", new[] { "userName" }, alias: "SuggestUsage"),
        Msg("Suggestions", "suggestBadAnswers", "@{userName}, a suggestion needs a correct answer plus at least one different wrong answer.", "Needs Better Answers", "Sent when nothing usable was left after dropping wrong answers that repeat the correct one.", new[] { "userName" }, alias: "SuggestBadAnswers"),
        Msg("Suggestions", "suggestTooLong", "@{userName}, keep the question under {max} characters and every answer under {answerMax}.", "Too Long", "Sent when the question or one of the answers is over the length limits.", new[] { "userName", "max", "answerMax" }, alias: "SuggestTooLong"),
        Msg("Suggestions", "suggestDuplicate", "@{userName}, that question is already in the pool.", "Already In The Pool", "Sent when the same question is already in the list, ignoring case and punctuation.", new[] { "userName" }, alias: "SuggestDuplicate"),
        Msg("Suggestions", "suggestFailed", "@{userName}, your suggestion could not be saved — please try again later.", "Could Not Save", "Sent when the question file could not be written. The action log carries the reason.", new[] { "userName" }, alias: "SuggestFailed"),
        Msg("Cooldown", "globalCooldownMessage", "Please wait {seconds} seconds before trying again ⏳", "Global Cooldown", "Sent when the start command is used while the global cooldown is still running.", new[] { "seconds" }, alias: "GlobalCooldownMessage"),
        Msg("Cooldown", "userCooldownMessage", "@{userName}, please wait {seconds} seconds before trying again ⏳", "User Cooldown", "Sent when a viewer uses the start command while their personal cooldown is still running.", new[] { "userName", "seconds" }, alias: "UserCooldownMessage"),
        Msg("Channel points", "redemptionRefunded", "↩️ @{userName}, your channel point redemption was refunded.", "Redemption Refunded", "Sent when a redemption could not start a round and the viewer's channel points were given back. Clear this box to refund silently.", new[] { "userName" }, alias: "RedemptionRefunded"),
        Msg("Auto start", "autoStartAnnouncement", "🎲 Trivia time! Here comes a question — next one in about {minutes} minutes.", "Auto Start Notice", "Sent just before the question of an automatic round, so chat can tell it apart from one somebody asked for. Clear this box to start silently.", new[] { "minutes", "rounds" }, alias: "AutoStartAnnouncement"),
        Msg("Ad breaks", "adBreakAnnouncement", "📺 Ads in about {minutes} min, {seconds} seconds of them. A trivia round starts with them, so stay in chat!", "Ads Coming", "Sent on Twitch ahead of an ad break, with 'Announce it before the ads' on. Clear this box to say nothing.", new[] { "minutes", "seconds" }, alias: "AdBreakAnnouncement"),
        Msg("Ad breaks", "adBreakOnlyMessage", "@{userName}, rounds only start during an ad break.", "Only During Ads", "Sent on Twitch when a viewer tries to start a round outside an ad break while 'Rounds only during ads' is on.", new[] { "userName" }, alias: "AdBreakOnlyMessage"),
        Msg("Errors", "categoryUnknown", "@{userName}, I have no category called ‘{category}’. Available: {categories}", "Unknown Category", "Sent when a viewer names a category that cannot be played. The round is cancelled either way rather than quietly asking about something else; clearing this box only makes that happen silently.", new[] { "userName", "category", "categories" }, alias: "CategoryUnknown"),
        Msg("Errors", "modOnlyStart", "@{userName}, only moderators or the broadcaster can start a new game.", "Mod Only — Start", "Sent when a viewer tries to start a round while 'Only moderators may start' is on.", new[] { "userName" }, alias: "ModOnlyStart"),
        Msg("Errors", "modOnlySkip", "@{userName}, only moderators or the broadcaster can skip the running game.", "Mod Only — Skip", "Sent when a viewer tries to skip while 'Only moderators may skip' is on.", new[] { "userName" }, alias: "ModOnlySkip"),
        Msg("Errors", "modOnlyForceEnd", "@{userName}, only moderators or the broadcaster can use this command.", "Mod Only — Force End", "Sent when a viewer tries to force end a round. Force end is always mod-only.", new[] { "userName" }, alias: "ModOnlyForceEnd"),
        Msg("Errors", "alreadyActive", "⚠️ A trivia round is already active.", "Already Active", "Sent when someone starts a round while one is already running.", new string[0], alias: "AlreadyActive"),
        Msg("Errors", "cannotSkip", "⚠️ Cannot skip — no round is currently accepting answers.", "Cannot Skip", "Sent when skip is used but no round is currently accepting answers.", new string[0], alias: "CannotSkip"),
        Msg("Errors", "cannotForceEnd", "⚠️ Cannot force end — no round is currently accepting answers.", "Cannot Force End", "Sent when force end is used but no round is currently accepting answers.", new string[0], alias: "CannotForceEnd"),
    };
}

public sealed class UiWindow
{
    public string Title, Releases, Logo, LogPrefix, Language, PlaceholderStyle, Requires;
    public bool Locked;
    public readonly Newtonsoft.Json.Linq.JArray GroupList = new Newtonsoft.Json.Linq.JArray();
    public double? Width, Height, MinWidth, MaxWidth, FixedWidth;
    public readonly System.Collections.Generic.List<object> PageList = new System.Collections.Generic.List<object>();
    public readonly Newtonsoft.Json.Linq.JObject SampleMap = new Newtonsoft.Json.Linq.JObject(), AnswerMap = new Newtonsoft.Json.Linq.JObject();
    public Newtonsoft.Json.Linq.JObject SenderMap, LogMap, AboutMap, StreamerBotLogMap;
    public Newtonsoft.Json.Linq.JObject UpdateOptions;
    public readonly Newtonsoft.Json.Linq.JArray PillList = new Newtonsoft.Json.Linq.JArray(), CooldownList = new Newtonsoft.Json.Linq.JArray(), HelpList = new Newtonsoft.Json.Linq.JArray(), SectionList = new Newtonsoft.Json.Linq.JArray();
    public readonly Newtonsoft.Json.Linq.JObject LangMap = new Newtonsoft.Json.Linq.JObject();
    public readonly Newtonsoft.Json.Linq.JArray TourList = new Newtonsoft.Json.Linq.JArray();
    public readonly Newtonsoft.Json.Linq.JArray TriggerList = new Newtonsoft.Json.Linq.JArray(), MethodList = new Newtonsoft.Json.Linq.JArray();
    public readonly Newtonsoft.Json.Linq.JArray AdoptList = new Newtonsoft.Json.Linq.JArray(), AdoptExceptList = new Newtonsoft.Json.Linq.JArray();
    public readonly Newtonsoft.Json.Linq.JArray ActionList = new Newtonsoft.Json.Linq.JArray();

    public UiWindow Actions(params string[][] actions)
    {
        if (actions == null) return this;
        foreach (var a in actions)
        {
            if (a == null || a.Length < 2) continue;
            var entry = new Newtonsoft.Json.Linq.JObject { ["name"] = a[0], ["id"] = a[1] };
            if (a.Length > 2 && a[2] != null) entry["title"] = a[2];
            ActionList.Add(entry);
        }
        return this;
    }

    public UiWindow Adopt(params string[][] old)
    {
        if (old == null) return this;
        foreach (var o in old)
        {
            if (o == null) continue;
            var entry = new Newtonsoft.Json.Linq.JObject { ["action"] = o.Length > 0 ? o[0] : null };
            if (o.Length > 1)
            {
                var map = new Newtonsoft.Json.Linq.JArray();
                for (int i = 1; i < o.Length; i++) map.Add(o[i]);
                entry["map"] = map;
            }
            AdoptList.Add(entry);
        }
        return this;
    }

    public UiWindow AdoptExcept(params string[] values)
    {
        if (values != null)
            foreach (var value in values)
                if (value != null) AdoptExceptList.Add(value);
        return this;
    }

    public UiWindow Trigger(string name, string code, string what = null, params string[] args)
    {
        TriggerList.Add(Declared(name, code, what, args));
        return this;
    }

    public UiWindow Triggers(string[] shared, params string[][] triggers)
    {
        foreach (var t in triggers)
        {
            if (t == null || t.Length < 2) continue;
            var args = new System.Collections.Generic.List<string>(shared ?? new string[0]);
            for (int i = 3; i < t.Length; i++)
            {
                string name = ArgName(t[i]);
                int at = args.FindIndex(a => ArgName(a) == name);
                if (at >= 0) args[at] = t[i]; else args.Add(t[i]);
            }
            TriggerList.Add(Declared(t[0], t[1], t.Length > 2 ? t[2] : null, args.ToArray()));
        }
        return this;
    }

    public UiWindow StandardTriggers(string name, string code, bool saved = true, bool update = true, bool adBreaks = false)
    {
        if (saved)
            Standard("saved", name + ": Settings Saved", code + "_onSettingsSaved", "The settings were saved in the settings window.",
                "settingsProject=" + Title, "settingsFile=" + Title + "/settings.json");
        if (update && !string.IsNullOrWhiteSpace(Releases))
            Standard("update", name + ": Update Available", code + "_onUpdateAvailable", "A newer version is out. Fires once per Streamer.bot start.",
                "updateProject=" + Title, "updateVersion=v1.1.0", "updateInstalled=v1.0.0", "updatePrerelease=false", "updateUrl=https://github.com/" + Releases.Trim() + "/releases");
        if (adBreaks)
        {
            Standard("adBreak", name + ": Ad Break Started", code + "_onAdBreak", "A Twitch ad break started.", "adLength=90");
            Standard("adBreakEnd", name + ": Ad Break Ended", code + "_onAdBreakEnd", "The ad break's length has passed.", "adLength=90");
        }
        return this;
    }

    private void Standard(string on, string name, string code, string what, params string[] args)
    {
        var entry = Declared(name, code, what, args);
        entry["on"] = on;
        TriggerList.Add(entry);
    }

    private static string ArgName(string arg) { int eq = (arg ?? "").IndexOf('='); return (eq < 0 ? arg ?? "" : arg.Substring(0, eq)).Trim(); }

    public UiWindow Method(string name, string what = null, params string[] args)
    {
        MethodList.Add(Declared(name, null, what, args));
        return this;
    }

    private static Newtonsoft.Json.Linq.JObject Declared(string name, string code, string what, string[] args)
    {
        var entry = new Newtonsoft.Json.Linq.JObject { ["name"] = name };
        if (code != null) entry["code"] = code;
        if (what != null) entry["what"] = what;
        if (args != null && args.Length > 0)
        {
            var list = new Newtonsoft.Json.Linq.JArray();
            foreach (var arg in args)
            {
                if (string.IsNullOrWhiteSpace(arg)) continue;
                int eq = arg.IndexOf('=');
                var item = new Newtonsoft.Json.Linq.JObject { ["name"] = (eq < 0 ? arg : arg.Substring(0, eq)).Trim() };
                if (eq >= 0) item["text"] = arg.Substring(eq + 1).Trim();
                list.Add(item);
            }
            entry["args"] = list;
        }
        return entry;
    }

    public UiWindow(string title, string releases = null, string logo = null, string logPrefix = null, double? width = null, double? height = null,
        string placeholderStyle = null, string requires = null, double? minWidth = null, double? maxWidth = null, double? fixedWidth = null)
    {
        Title = title; Releases = releases; Logo = logo; LogPrefix = logPrefix; Width = width; Height = height; PlaceholderStyle = placeholderStyle;
        Requires = requires; MinWidth = minWidth; MaxWidth = maxWidth; FixedWidth = fixedWidth;
    }

    public UiWindow Group(string id, string title, params string[] pages)
    {
        GroupList.Add(new Newtonsoft.Json.Linq.JObject { ["id"] = id, ["title"] = title, ["pages"] = new Newtonsoft.Json.Linq.JArray(pages ?? new string[0]) });
        return this;
    }

    public UiWindow Lang(string code, params UiText[] texts)
    {
        var lang = LangMap[code] as Newtonsoft.Json.Linq.JObject;
        if (lang == null) LangMap[code] = lang = new Newtonsoft.Json.Linq.JObject();
        foreach (var t in texts)
        {
            var section = lang[t.Section] as Newtonsoft.Json.Linq.JObject;
            if (section == null) lang[t.Section] = section = new Newtonsoft.Json.Linq.JObject();
            section[t.Name] = t.Value;
        }
        return this;
    }

    public UiWindow Lock(bool locked = true) { Locked = locked; return this; }

    public UiWindow InLanguage(string code) { Language = code; return this; }

    public UiWindow Pages(params object[] pages) { PageList.AddRange(pages); return this; }

    public UiWindow Log(string folder, string files, string writeLogKey = null, string writeLogHelp = null, string[] columns = null, string[] results = null,
        string[] platforms = null, string emptyText = null, string writeLogLabel = null, string[] styles = null, string[] outcome = null,
        bool? fitWidth = null)
    {
        LogMap = new Newtonsoft.Json.Linq.JObject { ["folder"] = folder, ["files"] = files };
        if (fitWidth.HasValue) LogMap["fitWidth"] = fitWidth.Value;
        if (writeLogKey != null) LogMap["writeLogKey"] = writeLogKey;
        if (writeLogLabel != null) LogMap["writeLogLabel"] = writeLogLabel;
        if (writeLogHelp != null) LogMap["writeLogHelp"] = writeLogHelp;
        if (emptyText != null) LogMap["emptyText"] = emptyText;
        if (columns != null)
        {
            var list = new Newtonsoft.Json.Linq.JArray();
            foreach (var column in columns)
            {
                int bar = column.IndexOf('|');
                list.Add(bar < 0 ? (Newtonsoft.Json.Linq.JToken)column : new Newtonsoft.Json.Linq.JObject { ["header"] = column.Substring(0, bar), ["field"] = column.Substring(bar + 1) });
            }
            LogMap["columns"] = list;
        }
        if (results != null) LogMap["results"] = new Newtonsoft.Json.Linq.JArray(results);
        if (platforms != null) LogMap["platforms"] = new Newtonsoft.Json.Linq.JArray(platforms);
        if (styles != null) LogMap["styles"] = LogPairs(styles);
        if (outcome != null) LogMap["outcome"] = LogPairs(outcome);
        return this;
    }

    private static Newtonsoft.Json.Linq.JObject LogPairs(string[] pairs)
    {
        var map = new Newtonsoft.Json.Linq.JObject();
        foreach (var pair in pairs)
        {
            int bar = (pair ?? "").LastIndexOf('|');
            if (bar > 0) map[pair.Substring(0, bar).Trim()] = pair.Substring(bar + 1).Trim();
        }
        return map;
    }

    public UiWindow StreamerBotLog(params string[] match)
    {
        var texts = new Newtonsoft.Json.Linq.JArray();
        if (match != null)
            foreach (var text in match)
                if (!string.IsNullOrEmpty(text)) texts.Add(text);
        StreamerBotLogMap = new Newtonsoft.Json.Linq.JObject { ["match"] = texts };
        return this;
    }

    public UiWindow StreamerBotLog(bool fitWidth, params string[] match)
    {
        StreamerBotLog(match);
        StreamerBotLogMap["fitWidth"] = fitWidth;
        return this;
    }

    public UiWindow Cooldowns(params string[][] cooldowns)
    {
        foreach (var c in cooldowns)
            CooldownList.Add(new Newtonsoft.Json.Linq.JObject { ["command"] = c[0], ["global"] = c.Length > 1 ? c[1] : null, ["user"] = c.Length > 2 ? c[2] : null });
        return this;
    }

    public UiWindow Section(string name, string showWhen = null, string title = null, string titleWhen = null, string page = null, bool keepFields = false,
        string tab = null, string row = null, bool under = false, string pin = null, string style = null, string inside = null)
    {
        var section = new Newtonsoft.Json.Linq.JObject { ["name"] = name };
        if (showWhen != null) section["showWhen"] = showWhen;
        if (title != null) section["title"] = title;
        if (titleWhen != null) section["titleWhen"] = titleWhen;
        if (page != null) section["page"] = page;
        if (keepFields) section["keepFields"] = true;
        if (tab != null) section["tab"] = tab;
        if (row != null) section["row"] = row;
        if (under) section["under"] = true;
        if (pin != null) section["pin"] = pin;
        if (style != null) section["style"] = style;
        if (inside != null) section["inside"] = inside;
        SectionList.Add(section);
        return this;
    }

    public UiWindow Pill(params string[][] states)
    {
        var list = new Newtonsoft.Json.Linq.JArray();
        foreach (var state in states)
        {
            if (state == null || state.Length < 2 || state[1] == null) continue;
            var item = new Newtonsoft.Json.Linq.JObject { ["text"] = state[1] };
            if (state[0] != null) item["when"] = state[0];
            if (state.Length > 2 && state[2] != null) item["tone"] = state[2];
            if (state.Length > 3 && state[3] != null) item["tooltip"] = state[3];
            list.Add(item);
        }
        PillList.Add(new Newtonsoft.Json.Linq.JObject { ["states"] = list });
        return this;
    }

    public UiWindow Pill(string key, string on, string off = null, string tooltip = null)
    {
        var pill = new Newtonsoft.Json.Linq.JObject { ["key"] = key, ["on"] = on };
        if (off != null) pill["off"] = off;
        if (tooltip != null) pill["tooltip"] = tooltip;
        PillList.Add(pill);
        return this;
    }

    public UiWindow Senders(string useBot = "", string sendAction = "", string cooldownUseBot = "", string cooldownSendAction = "", string numberSeparator = "", string cooldownGroup = "")
    {
        SenderMap = SenderMap ?? new Newtonsoft.Json.Linq.JObject();
        if (useBot != "") SenderMap["useBot"] = useBot;
        if (sendAction != "") SenderMap["sendAction"] = sendAction;
        if (cooldownUseBot != "") SenderMap["cooldownUseBot"] = cooldownUseBot;
        if (cooldownSendAction != "") SenderMap["cooldownSendAction"] = cooldownSendAction;
        if (numberSeparator != "") SenderMap["numberSeparator"] = numberSeparator;
        if (cooldownGroup != "") SenderMap["cooldownGroup"] = cooldownGroup;
        return this;
    }

    public UiWindow Samples(params string[] pairs)
    {
        for (int i = 0; i + 1 < pairs.Length; i += 2) SampleMap[pairs[i]] = pairs[i + 1];
        return this;
    }

    public UiWindow Answer(string action, string answer)
    {
        Newtonsoft.Json.Linq.JToken value;
        try { value = answer != null && answer.TrimStart().StartsWith("{") ? Newtonsoft.Json.Linq.JObject.Parse(answer) : (Newtonsoft.Json.Linq.JToken)answer; }
        catch (System.Exception) { value = answer; }
        AnswerMap[action] = value;
        return this;
    }

    public UiWindow Updates(bool chat = true, string chatText = null, bool toast = true, bool toastAlways = false, string toastTitle = null, string toastText = null)
    {
        UpdateOptions = new Newtonsoft.Json.Linq.JObject { ["chat"] = chat, ["toast"] = toast, ["toastAlways"] = toastAlways };
        if (chatText != null) UpdateOptions["chatText"] = chatText;
        if (toastTitle != null) UpdateOptions["toastTitle"] = toastTitle;
        if (toastText != null) UpdateOptions["toastText"] = toastText;
        return this;
    }

    public UiWindow Tour(params UiLine[] tips)
    {
        foreach (var tip in tips) TourList.Add(tip.Json);
        return this;
    }

    public UiWindow Help(params UiSection[] sections)
    {
        foreach (var section in sections) HelpList.Add(section.ToJson());
        return this;
    }

    public UiWindow About(string credits = null, UiSection[] sections = null, UiLine[] links = null, bool streamerBotLink = true, bool defaultLinks = true, string description = null)
    {
        AboutOf(sections, links, streamerBotLink, defaultLinks, description);
        if (credits != null) AboutMap["credits"] = credits;
        return this;
    }

    public UiWindow About(UiLine[] credits, string description = null, UiSection[] sections = null, UiLine[] links = null, bool streamerBotLink = true, bool defaultLinks = true)
    {
        AboutOf(sections, links, streamerBotLink, defaultLinks, description);
        var rows = new Newtonsoft.Json.Linq.JArray();
        foreach (var c in credits) rows.Add(new Newtonsoft.Json.Linq.JObject { ["label"] = c.Json["credit"], ["text"] = c.Json["text"] ?? c.Json["note"] });
        AboutMap["creditRows"] = rows;
        return this;
    }

    private void AboutOf(UiSection[] sections, UiLine[] links, bool streamerBotLink, bool defaultLinks, string description)
    {
        AboutMap = new Newtonsoft.Json.Linq.JObject();
        if (description != null) AboutMap["description"] = description;
        if (sections != null)
        {
            var list = new Newtonsoft.Json.Linq.JArray();
            foreach (var s in sections) list.Add(s.ToJson());
            AboutMap["sections"] = list;
        }
        if (links != null)
        {
            var list = new Newtonsoft.Json.Linq.JArray();
            foreach (var l in links) list.Add(new Newtonsoft.Json.Linq.JObject { ["text"] = l.Json["link"], ["url"] = l.Json["url"] });
            AboutMap["links"] = list;
        }
        if (!streamerBotLink) AboutMap["streamerBotLink"] = false;
        if (!defaultLinks) AboutMap["defaultLinks"] = false;
    }

    public Newtonsoft.Json.Linq.JObject ToJson()
    {
        var root = new Newtonsoft.Json.Linq.JObject { ["title"] = Title };
        if (Releases != null) root["releases"] = Releases;
        if (Logo != null) root["logo"] = Logo;
        if (LogPrefix != null) root["logPrefix"] = LogPrefix;
        if (Language != null) root["language"] = Language;
        if (Locked) root["locked"] = true;
        if (PlaceholderStyle != null) root["placeholderStyle"] = PlaceholderStyle;
        if (Requires != null) root["requires"] = Requires;
        if (GroupList.Count > 0) root["groups"] = GroupList;
        if (Width.HasValue) root["width"] = Width.Value;
        if (Height.HasValue) root["height"] = Height.Value;
        if (MinWidth.HasValue) root["minWidth"] = MinWidth.Value;
        if (MaxWidth.HasValue) root["maxWidth"] = MaxWidth.Value;
        if (FixedWidth.HasValue) root["fixedWidth"] = FixedWidth.Value;
        if (PageList.Count > 0)
        {
            var pages = new Newtonsoft.Json.Linq.JArray();
            foreach (var p in PageList) pages.Add(p is UiPage ? ((UiPage)p).ToJson() : (Newtonsoft.Json.Linq.JToken)p.ToString());
            root["pages"] = pages;
        }
        if (SenderMap != null) root["senders"] = SenderMap;
        if (SampleMap.Count > 0) root["samples"] = SampleMap;
        if (AnswerMap.Count > 0) root["answers"] = AnswerMap;
        if (PillList.Count > 0) root["headerPills"] = PillList;
        if (SectionList.Count > 0) root["sections"] = SectionList;
        if (CooldownList.Count > 0) root["cooldowns"] = CooldownList;
        if (UpdateOptions != null) root["updates"] = UpdateOptions;
        if (LogMap != null) root["log"] = LogMap;
        if (StreamerBotLogMap != null) root["streamerBotLog"] = StreamerBotLogMap;
        if (HelpList.Count > 0) root["help"] = HelpList;
        if (AboutMap != null) root["about"] = AboutMap;
        if (TourList.Count > 0) root["tour"] = TourList;
        if (TriggerList.Count > 0) root["triggers"] = TriggerList;
        if (MethodList.Count > 0) root["methods"] = MethodList;
        if (AdoptList.Count > 0) root["adopt"] = AdoptList;
        if (AdoptExceptList.Count > 0) root["adoptExcept"] = AdoptExceptList;
        if (ActionList.Count > 0) root["actions"] = ActionList;
        return root;
    }
}

public sealed class UiPage
{
    public string Id, Title, Icon; public string[] Fields; public bool Bottom;
    public readonly System.Collections.Generic.List<UiTab> TabList = new System.Collections.Generic.List<UiTab>();
    public Newtonsoft.Json.Linq.JObject PreviewMap;
    public UiPage(string id, string title, string icon, string[] fields) { Id = id; Title = title; Icon = icon; Fields = fields; }
    public UiPage AtBottom(bool bottom = true) { Bottom = bottom; return this; }
    public UiPage Tabs(params UiTab[] tabs)
    {
        if (tabs != null)
            foreach (var tab in tabs)
                if (tab != null) TabList.Add(tab);
        return this;
    }
    public UiPage Preview(string name, string title, string help = null) { PreviewMap = UiTab.PreviewJson(name, title, help); return this; }
    public Newtonsoft.Json.Linq.JObject ToJson()
    {
        var page = new Newtonsoft.Json.Linq.JObject { ["id"] = Id };
        if (Title != null) page["title"] = Title;
        if (Icon != null) page["icon"] = Icon;
        if (Fields != null && Fields.Length > 0) page["fields"] = new Newtonsoft.Json.Linq.JArray(Fields);
        if (Bottom) page["bottom"] = true;
        if (TabList.Count > 0)
        {
            var tabs = new Newtonsoft.Json.Linq.JArray();
            foreach (var tab in TabList) tabs.Add(tab.ToJson());
            page["tabs"] = tabs;
        }
        if (PreviewMap != null) page["preview"] = PreviewMap;
        return page;
    }
}

public sealed class UiTab
{
    public string Id, Title; public string[] Fields;
    public Newtonsoft.Json.Linq.JObject PreviewMap;
    public UiTab(string id, string title, string[] fields) { Id = id; Title = title; Fields = fields; }
    public UiTab Preview(string name, string title, string help = null) { PreviewMap = PreviewJson(name, title, help); return this; }
    internal static Newtonsoft.Json.Linq.JObject PreviewJson(string name, string title, string help)
    {
        var preview = new Newtonsoft.Json.Linq.JObject { ["name"] = name, ["title"] = title };
        if (help != null) preview["help"] = help;
        return preview;
    }
    public Newtonsoft.Json.Linq.JObject ToJson()
    {
        var tab = new Newtonsoft.Json.Linq.JObject { ["id"] = Id };
        if (Title != null) tab["title"] = Title;
        if (Fields != null && Fields.Length > 0) tab["fields"] = new Newtonsoft.Json.Linq.JArray(Fields);
        if (PreviewMap != null) tab["preview"] = PreviewMap;
        return tab;
    }
}

public sealed class UiSection
{
    public string Heading; public object[] Lines;
    public bool? IsWide;
    public UiSection(string heading, object[] lines) { Heading = heading; Lines = lines; }
    public UiSection Wide(bool wide = true) { IsWide = wide; return this; }
    public Newtonsoft.Json.Linq.JObject ToJson()
    {
        var lines = new Newtonsoft.Json.Linq.JArray();
        foreach (var l in Lines) lines.Add(l is UiLine ? ((UiLine)l).Json : (Newtonsoft.Json.Linq.JToken)l.ToString());
        var json = new Newtonsoft.Json.Linq.JObject { ["heading"] = Heading, ["lines"] = lines };
        if (IsWide.HasValue) json["wide"] = IsWide.Value;
        return json;
    }
}

public sealed class UiText
{
    public readonly string Section, Name; public readonly Newtonsoft.Json.Linq.JToken Value;
    public UiText(string section, string name, Newtonsoft.Json.Linq.JToken value) { Section = section; Name = name; Value = value; }
}

public sealed class UiLine
{
    public readonly Newtonsoft.Json.Linq.JObject Json;
    public UiLine(Newtonsoft.Json.Linq.JObject json) { Json = json; }
}

public static class UiHost
{
    public static string AnswerVar(string actionName) => "uiframework.answer." + UiSchema.Clean(actionName);

    internal const string RowsRequest = "uiframework.rows:";
    internal const string SaveRowsRequest = "uiframework.saveRows:";
    internal const string PreviewRequest = "uiframework.preview:";

    private static string PreviewAnswer(string name, UiSettings values, System.Func<string, UiSettings, string> preview)
    {
        if (preview == null)
            return "This project names no handler for the preview '" + name + "' (preview: in UiHost.Handle).";
        string target = preview(name, values);
        return string.IsNullOrWhiteSpace(target) ? "" : new Newtonsoft.Json.Linq.JObject { ["open"] = target.Trim() }.ToString(Newtonsoft.Json.Formatting.None);
    }

    private static string RowsAnswer(string key, UiSettings values, System.Func<string, UiSettings, string> rows, System.Func<string, UiSettings, string, string> saveRows)
    {
        var answer = new Newtonsoft.Json.Linq.JObject();
        try
        {
            string named;
            if (saveRows != null)
            {
                var loaded = values.Token(key + "@loaded") as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray();
                named = saveRows(key, values, loaded.ToString(Newtonsoft.Json.Formatting.None));
            }
            else if (rows != null) named = rows(key, values);
            else { answer["error"] = "This project names no handler for the rows of '" + key + "' (rows: and saveRows: in UiHost.Handle)."; return answer.ToString(Newtonsoft.Json.Formatting.None); }
            var array = string.IsNullOrWhiteSpace(named) ? new Newtonsoft.Json.Linq.JArray() : Newtonsoft.Json.Linq.JToken.Parse(named) as Newtonsoft.Json.Linq.JArray;
            if (array == null) answer["error"] = "The rows of '" + key + "' are no JSON array.";
            else answer["rows"] = array;
        }
        catch (System.Exception ex) { answer["error"] = ex.Message; }
        return answer.ToString(Newtonsoft.Json.Formatting.None);
    }

    public static bool Handle(System.Collections.Generic.IDictionary<string, object> args, IInlineInvokeProxy CPH, string actionName, string host, string version, string settingsFile,
        System.Func<string, UiSettings, string> test = null, System.Func<UiSettings, string> validate = null, System.Action<UiSettings> saved = null,
        System.Func<string, string> table = null, System.Func<string> emotes = null, bool arguments = false, System.Func<UiSettings, string> locked = null,
        System.Func<string, UiSettings, string[]> options = null,
        System.Func<string, UiSettings, string> rows = null, System.Func<string, UiSettings, string, string> saveRows = null,
        System.Func<string, UiSettings, string> preview = null)
    {
        string request = Arg(args, "uiframework.request");
        if (request == null && args != null && args.ContainsKey("uiframework.describe")) request = "describe";
        if (string.IsNullOrEmpty(request))
            return false;
        if (string.IsNullOrEmpty(actionName)) actionName = Arg(args, "actionName") ?? "";
        string var = Arg(args, "uiframework.var");
        if (request == "describe")
        {
            var currency = UiCurrency.Detect(CPH, null);
            var set = arguments ? UiSettings.Arguments(args, Arg(args, "uiframework.callerArgs")) : null;
            string lockedNow = null;
            if (locked != null)
                try { lockedNow = locked(UiSettings.Load(settingsFile)); }
                catch (System.Exception ex) { CPH.LogError("[" + actionName + "] The locked fields could not be told: " + ex.Message); }
            CPH.SetGlobalVar(string.IsNullOrEmpty(var) ? UiSchema.Var(actionName) : var, UiSchema.ToJson(host, version, settingsFile, currency, set, lockedNow), false);
            CPH.LogInfo("[" + actionName + "] Settings described for the window" + (currency.Detected ? " (" + currency.Source + ": '" + currency.Variable + "')." : "."));
            return true;
        }
        string name = Arg(args, "uiframework.name") ?? "";
        var values = UiSettings.Parse(Arg(args, "uiframework.values"));
        foreach (var key in new[] { "uiframework.request", "uiframework.describe", "uiframework.name", "uiframework.values", "uiframework.var" })
            if (args != null && args.ContainsKey(key)) CPH.SetArgument(key, "");
        string answer = null;
        System.Threading.Volatile.Write(ref _answering, var);
        try
        {
            switch (request)
            {
                case "test":
                    if (name.StartsWith(UiTriggers.FireRequest)) answer = UiTriggers.Fire(CPH, name.Substring(UiTriggers.FireRequest.Length));
                    else if (name.StartsWith(RowsRequest)) answer = RowsAnswer(name.Substring(RowsRequest.Length), values, rows, null);
                    else if (name.StartsWith(SaveRowsRequest)) answer = RowsAnswer(name.Substring(SaveRowsRequest.Length), values, null, saveRows);
                    else if (name.StartsWith(PreviewRequest)) answer = PreviewAnswer(name.Substring(PreviewRequest.Length), values, preview);
                    else answer = test?.Invoke(name, values);
                    break;
                case "validate": answer = validate?.Invoke(values); break;
                case "saved":
                    try { saved?.Invoke(values); }
                    finally { UiTriggers.FireStandard(CPH, "saved", "settingsProject", UiSchema.Window?.Title ?? actionName, "settingsFile", settingsFile); }
                    break;
                case "table": answer = table?.Invoke(name); break;
                case "emotes": answer = emotes?.Invoke(); break;
                case "options":
                {
                    var offered = options?.Invoke(name, values);
                    answer = offered == null ? null : new Newtonsoft.Json.Linq.JArray(offered).ToString(Newtonsoft.Json.Formatting.None);
                    break;
                }
                default: CPH.LogWarn("[" + actionName + "] The settings window asked for '" + request + "', which this game does not know."); break;
            }
        }
        catch (System.Exception ex)
        {
            CPH.LogError("[" + actionName + "] The settings window's request '" + request + "' failed: " + ex.Message);
            answer = request == "saved" ? null : "The game could not answer: " + ex.Message;
        }
        finally { System.Threading.Interlocked.CompareExchange(ref _answering, null, var); }
        CPH.SetGlobalVar(string.IsNullOrEmpty(var) ? AnswerVar(actionName) : var, answer ?? "", false);
        return true;
    }

    private static string _answering;

    public static void StillWorking()
    {
        string var = System.Threading.Volatile.Read(ref _answering);
        if (!string.IsNullOrEmpty(var)) System.AppDomain.CurrentDomain.SetData(WorkingKey(var), System.DateTime.UtcNow.Ticks);
    }

    public static string WorkingKey(string var) => var + ".working";

    private static string Arg(System.Collections.Generic.IDictionary<string, object> args, string key) => args != null && args.TryGetValue(key, out var value) ? value as string : null;
}

public static class UiUpdateNotice
{
    private static readonly object Gate = new object();
    private static bool _started;
    private static int _connectTries = 12;

    public static void Startup(IInlineInvokeProxy CPH, string actionName, string host, string version, string settingsFile)
    {
        lock (Gate)
        {
            if (_started) return;
            _started = true;
        }
        System.Threading.Tasks.Task.Run(() =>
        {
            Deliver(CPH, actionName, host, version, settingsFile);
            FireUpdate(CPH, actionName, host);
        });
    }

    private static void FireUpdate(IInlineInvokeProxy CPH, string actionName, string host)
    {
        try
        {
            if (!UiTriggers.HasStandard("update")) return;
            var notices = FrameworkType();
            var own = notices == null ? null : notices.GetMethod("OwnUpdateJson", new[] { typeof(string) });
            if (own == null) return;
            string answer = "";
            for (int i = 0; i < 120 && answer == ""; i++)
            {
                if (i > 0) System.Threading.Thread.Sleep(5000);
                answer = own.Invoke(null, new object[] { host }) as string;
            }
            if (string.IsNullOrEmpty(answer)) return;
            var update = Newtonsoft.Json.Linq.JObject.Parse(answer);
            bool twitch, youtube, kick;
            Accounts(CPH, out twitch, out youtube, out kick);
            UiTriggers.FireStandard(CPH, "update", "updateProject", (string)update["project"], "updateVersion", (string)update["version"],
                "updateInstalled", (string)update["installed"], "updatePrerelease", (bool?)update["prerelease"] == true, "updateUrl", (string)update["url"]);
        }
        catch (System.Exception ex)
        {
            CPH.LogWarn("[" + actionName + "] The update trigger failed: " + (ex.InnerException ?? ex).Message);
        }
    }

    private static bool Accounts(IInlineInvokeProxy CPH, out bool twitch, out bool youtube, out bool kick)
    {
        twitch = youtube = kick = false;
        for (int i = 0; i < _connectTries; i++)
        {
            try { twitch = CPH.TwitchGetBroadcaster() != null; } catch (System.Exception) { twitch = false; }
            try { youtube = CPH.YouTubeGetBroadcaster() != null; } catch (System.Exception) { youtube = false; }
            try { kick = CPH.KickGetBroadcaster() != null; } catch (System.Exception) { kick = false; }
            if (twitch || youtube || kick || i + 1 >= _connectTries) break;
            System.Threading.Thread.Sleep(5000);
        }
        return twitch || youtube || kick;
    }

    private static void Deliver(IInlineInvokeProxy CPH, string actionName, string host, string version, string settingsFile)
    {
        try
        {
            var notices = FrameworkType();
            var due = notices == null ? null : notices.GetMethod("DueJson", new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(string) });
            if (due == null) return;
            var window = UiSchema.Window;
            string title = window != null && window.Title != null ? window.Title : actionName;
            string options = window != null && window.UpdateOptions != null ? window.UpdateOptions.ToString(Newtonsoft.Json.Formatting.None) : null;
            string answer = "";
            for (int i = 0; i < 120 && answer == ""; i++)
            {
                if (i > 0) System.Threading.Thread.Sleep(5000);
                answer = due.Invoke(null, new object[] { host, title, version, window != null ? window.Releases : null, settingsFile, options }) as string;
                if (answer == null) return;
            }
            if (string.IsNullOrEmpty(answer)) return;
            var notice = Newtonsoft.Json.Linq.JObject.Parse(answer);
            var log = notice["log"] as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray();
            var names = notice["logNames"] as Newtonsoft.Json.Linq.JArray;
            for (int i = 0; i < log.Count; i++)
                CPH.LogInfo("[" + (names != null && i < names.Count ? (string)names[i] : actionName) + "] Update: " + (string)log[i]);

            bool twitch, youtube, kick;
            bool connected = Accounts(CPH, out twitch, out youtube, out kick);
            var settings = UiSettings.Load(settingsFile);
            bool bot = settings.Token("useBot") == null || settings.Bool("useBot");
            foreach (var line in notice["chat"] as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray())
            {
                string text = (string)line;
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (twitch) try { Send(CPH, "twitch", text, bot); } catch (System.Exception) { }
                if (youtube) try { Send(CPH, "youtube", text, bot); } catch (System.Exception) { }
                if (kick) try { Send(CPH, "kick", text, bot); } catch (System.Exception) { }
            }
            foreach (var item in notice["toast"] as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray())
                if (item is Newtonsoft.Json.Linq.JObject toast && ((bool?)toast["always"] == true || !connected))
                    CPH.ShowToastNotification((string)toast["title"] ?? "UIFramework", (string)toast["text"] ?? "", "UIFramework", "");
        }
        catch (System.Exception ex)
        {
            CPH.LogWarn("[" + actionName + "] The update notice failed: " + (ex.InnerException ?? ex).Message);
        }
    }

    private static void Send(IInlineInvokeProxy CPH, string platform, string text, bool bot)
    {
        if (platform == "youtube") CPH.SendYouTubeMessageToLatestMonitored(text, bot, true);
        else if (platform == "kick") CPH.SendKickMessage(text, bot, true);
        else CPH.SendMessage(text, bot, true);
    }

    internal const string StubVersion = "1.2.0";

    internal static System.Type FrameworkType()
    {
        bool anyLoaded = false;
        System.Type loaded = null;
        System.Version loadedVersion = null;
        foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName();
            if (name.Name != "UIFramework") continue;
            anyLoaded = true;
            var type = assembly.GetType("UIFramework.UpdateNotices", false);
            if (type != null && (loadedVersion == null || Full(name.Version) > loadedVersion)) { loaded = type; loadedVersion = Full(name.Version); }
        }
        if (anyLoaded) return loaded;
        string lib = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "UIFramework", "lib");
        var installed = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<System.Version, string>>();
        if (System.IO.Directory.Exists(lib))
            foreach (var dir in System.IO.Directory.GetDirectories(lib))
            {
                System.Version version;
                string file = System.IO.Path.Combine(dir, "UIFramework.dll");
                string folder = System.IO.Path.GetFileName(dir).TrimStart('v', 'V');
                if (System.Version.TryParse(folder, out version) && System.IO.File.Exists(file))
                    installed.Add(new System.Collections.Generic.KeyValuePair<System.Version, string>(Full(version), file));
            }
        installed.Sort((a, b) => b.Key.CompareTo(a.Key));
        foreach (var candidate in installed)
        {
            string file = candidate.Value, seen;
            try { seen = file + "|" + System.IO.File.GetLastWriteTimeUtc(file).Ticks; }
            catch (System.Exception) { continue; }
            lock (Refused) if (Refused.ContainsKey(seen)) continue;
            try
            {
                if (NeedsNewerStub(file) || !Intact(file)) { Refuse(seen); continue; }
                return System.Reflection.Assembly.UnsafeLoadFrom(file).GetType("UIFramework.UpdateNotices", false);
            }
            catch (System.Exception) { Refuse(seen); }
        }
        return null;
    }

    private static readonly System.Collections.Generic.Dictionary<string, bool> Refused = new System.Collections.Generic.Dictionary<string, bool>(System.StringComparer.OrdinalIgnoreCase);

    private static void Refuse(string seen) { lock (Refused) Refused[seen] = true; }

    internal static bool Intact(string dll)
    {
        string hashFile = dll + ".sha256";
        if (!System.IO.File.Exists(hashFile)) return true;
        string expected = System.IO.File.ReadAllText(hashFile).Trim().ToLowerInvariant();
        var text = new System.Text.StringBuilder();
        using (var sha = System.Security.Cryptography.SHA256.Create())
        using (var stream = System.IO.File.OpenRead(dll))
            foreach (byte b in sha.ComputeHash(stream))
                text.Append(b.ToString("x2"));
        return text.ToString() == expected;
    }

    internal static bool NeedsNewerStub(string dll)
    {
        try
        {
            var info = System.Type.GetType("System.Diagnostics.FileVersionInfo, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", true)
                .GetMethod("GetVersionInfo", new[] { typeof(string) }).Invoke(null, new object[] { dll });
            string product = info.GetType().GetProperty("ProductVersion").GetValue(info, null) as string ?? "";
            int at = product.IndexOf("+stub.", System.StringComparison.Ordinal);
            if (at < 0) return false;
            string named = product.Substring(at + 6).Trim().TrimStart('v', 'V');
            System.Version needs;
            return System.Version.TryParse(named.Contains(".") ? named : named + ".0", out needs) && Full(needs) > Full(System.Version.Parse(StubVersion));
        }
        catch (System.Exception) { return false; }
    }

    private static System.Version Full(System.Version v) => new System.Version(v.Major, v.Minor, System.Math.Max(0, v.Build), System.Math.Max(0, v.Revision));
}

public static class UiTriggers
{
    public const string FireRequest = "uiframework.trigger:";

    public static void Register(IInlineInvokeProxy CPH, params string[] categories) => RegisterFrom(UiSchema.Window, CPH, categories);

    public static void RegisterFrom(UiWindow window, IInlineInvokeProxy CPH, params string[] categories)
    {
        if (window == null) return;
        foreach (var item in window.TriggerList)
        {
            string name = (string)item["name"], code = (string)item["code"];
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code)) continue;
            try { CPH.RegisterCustomTrigger(name, code, categories ?? new string[0]); }
            catch (System.Exception ex) { CPH.LogError("The custom trigger " + name + " could not be registered: " + ex.Message); }
        }
    }

    public static string Fire(IInlineInvokeProxy CPH, string code) => FireFrom(UiSchema.Window, CPH, code);

    public static string FireFrom(UiWindow window, IInlineInvokeProxy CPH, string code)
    {
        if (window != null)
            foreach (var item in window.TriggerList)
            {
                if ((string)item["code"] != code) continue;
                var args = item["args"] as Newtonsoft.Json.Linq.JArray;
                if (args != null)
                    foreach (var arg in args)
                        CPH.SetArgument((string)arg["name"], Sample((string)arg["text"]));
                CPH.TriggerCodeEvent(code, true);
                return "fired";
            }
        return "unknown";
    }

    internal static bool HasStandard(string on) => StandardCode(on) != null;

    private static string StandardCode(string on)
    {
        if (UiSchema.Window != null)
            foreach (var item in UiSchema.Window.TriggerList)
                if ((string)item["on"] == on) return (string)item["code"];
        return null;
    }

    internal static void FireStandard(IInlineInvokeProxy CPH, string on, params object[] args)
    {
        string code = StandardCode(on);
        if (code == null) return;
        var values = new System.Collections.Generic.Dictionary<string, object>();
        for (int i = 0; i + 1 < args.Length; i += 2) values[(string)args[i]] = args[i + 1] ?? "";
        try { CPH.TriggerCodeEvent(code, values); }
        catch (System.Exception ex) { CPH.LogError("The custom trigger " + code + " could not be fired: " + ex.Message); }
    }

    public static object Sample(string text)
    {
        if (text == null) return "";
        long number;
        if (long.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out number)) return number;
        if (text == "true") return true;
        if (text == "false") return false;
        return text;
    }
}

public static class UiAdBreak
{
    private static readonly object Gate = new object();
    private static System.DateTime _until = System.DateTime.MinValue, _announced = System.DateTime.MinValue;
    private static int _length, _generation;

    public static System.Func<System.DateTime> Now = () => System.DateTime.UtcNow;

    public static int Begin(System.Collections.Generic.IDictionary<string, object> args, System.Action ended = null)
    {
        int seconds = Number(args, "adLength");
        if (seconds <= 0) return 0;
        int mine;
        lock (Gate)
        {
            _length = seconds;
            _until = Now().AddSeconds(seconds);
            mine = ++_generation;
        }
        if (ended != null)
            System.Threading.Tasks.Task.Delay(System.TimeSpan.FromSeconds(seconds)).ContinueWith(t =>
            {
                lock (Gate) { if (mine != _generation) return; }
                try { ended(); } catch (System.Exception) { }
            });
        return seconds;
    }

    public static int Begin(IInlineInvokeProxy CPH, System.Collections.Generic.IDictionary<string, object> args, System.Action ended = null)
    {
        int length = Number(args, "adLength");
        int seconds = Begin(args, () =>
        {
            try { if (ended != null) ended(); }
            finally { UiTriggers.FireStandard(CPH, "adBreakEnd", "adLength", length); }
        });
        if (seconds > 0) UiTriggers.FireStandard(CPH, "adBreak", "adLength", seconds);
        return seconds;
    }

    public static bool Active { get { lock (Gate) return Now() < _until; } }

    public static int SecondsLeft { get { lock (Gate) return Now() < _until ? (int)System.Math.Ceiling((_until - Now()).TotalSeconds) : 0; } }

    public static int Length { get { lock (Gate) return _length; } }

    public static void End() { lock (Gate) { _until = System.DateTime.MinValue; _generation++; } }

    public static bool Announce(System.Collections.Generic.IDictionary<string, object> args, int minutesBefore, out int minutes, out int seconds)
    {
        minutes = Number(args, "minutes");
        seconds = Number(args, "adLength");
        if (minutes > System.Math.Max(1, System.Math.Min(5, minutesBefore))) return false;
        lock (Gate)
        {
            if ((Now() - _announced).TotalMinutes < 6) return false;
            _announced = Now();
            return true;
        }
    }

    public static int RoundsThatFit(int adSeconds, int roundSeconds, int gapSeconds, int most)
    {
        int each = System.Math.Max(1, roundSeconds) + System.Math.Max(0, gapSeconds);
        int fit = (System.Math.Max(0, adSeconds) + System.Math.Max(0, gapSeconds)) / each;
        return System.Math.Max(1, System.Math.Min(fit, System.Math.Max(1, most)));
    }

    public static double WithBonus(double factor, double bonusPercent) => bonusPercent > 0 ? factor * (1.0 + bonusPercent / 100.0) : factor;

    private static int Number(System.Collections.Generic.IDictionary<string, object> args, string name)
    {
        object value;
        if (args == null || !args.TryGetValue(name, out value) || value == null) return 0;
        double number;
        if (!double.TryParse(System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out number)) return 0;
        return number > 0 && number < int.MaxValue ? (int)System.Math.Round(number) : 0;
    }
}

public enum UiLiveState { Unknown, Offline, Live }

public static class UiLive
{
    private static readonly object Gate = new object();
    private static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.KeyValuePair<System.DateTime, UiLiveState>> Kept =
        new System.Collections.Generic.Dictionary<string, System.Collections.Generic.KeyValuePair<System.DateTime, UiLiveState>>(System.StringComparer.OrdinalIgnoreCase);

    private static bool _saidNoDll;

    public static UiLiveState Of(IInlineInvokeProxy CPH, string platform, System.Action<string> log = null)
    {
        string key = (platform ?? "").Trim().ToLowerInvariant();
        lock (Gate)
        {
            System.Collections.Generic.KeyValuePair<System.DateTime, UiLiveState> kept;
            if (Kept.TryGetValue(key, out kept) && (System.DateTime.UtcNow - kept.Key).TotalSeconds < 30) return kept.Value;
        }
        UiLiveState state = UiLiveState.Unknown;
        try
        {
            if (key == "youtube")
            {
                var broadcasts = CPH.YouTubeGetMonitoredBroadcasts();
                System.Collections.Generic.List<string> statuses = null;
                if (broadcasts != null)
                {
                    statuses = new System.Collections.Generic.List<string>();
                    foreach (object broadcast in broadcasts)
                        if (broadcast != null) statuses.Add(Text(broadcast, "Status"));
                }
                state = YouTubeFromStatuses(statuses);
            }
            else if (key == "kick")
            {
                object broadcaster = CPH.KickGetBroadcaster();
                string login = Text(broadcaster, "UserLogin") ?? Text(broadcaster, "UserName");
                if (!string.IsNullOrWhiteSpace(login)) state = Ask(log, "Kick", login);
            }
            else
            {
                string id = Text(CPH.TwitchGetBroadcaster(), "UserId"), clientId = CPH.TwitchClientId, token = CPH.TwitchOAuthToken;
                if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(token))
                    state = Ask(log, "Twitch", id, clientId, token);
            }
        }
        catch (System.Exception ex)
        {
            if (log != null) log("Could not tell whether you are live on " + key + ": " + ex.Message);
        }
        lock (Gate) Kept[key] = new System.Collections.Generic.KeyValuePair<System.DateTime, UiLiveState>(System.DateTime.UtcNow, state);
        return state;
    }

    public static string SkipReason(UiLiveState live, bool recentChat)
    {
        if (live == UiLiveState.Offline) return "you are not live there.";
        if (live == UiLiveState.Unknown && !recentChat) return "it could not be told whether you are live there, and chat has been quiet.";
        return null;
    }

    public static UiLiveState YouTubeFromStatuses(System.Collections.Generic.IEnumerable<string> statuses)
    {
        if (statuses == null) return UiLiveState.Unknown;
        var offline = new[] { "complete", "completed", "created", "ready", "revoked", "testing", "teststarting", "upcoming", "ended", "offline" };
        bool unknown = false;
        foreach (string status in statuses)
        {
            string s = (status ?? "").Trim();
            if (s.Equals("live", System.StringComparison.OrdinalIgnoreCase) || s.Equals("liveStarting", System.StringComparison.OrdinalIgnoreCase) || s.Equals("active", System.StringComparison.OrdinalIgnoreCase))
                return UiLiveState.Live;
            if (System.Array.IndexOf(offline, (s ?? "").ToLowerInvariant()) < 0) unknown = true;
        }
        return unknown ? UiLiveState.Unknown : UiLiveState.Offline;
    }

    private static UiLiveState Ask(System.Action<string> log, string method, params string[] args)
    {
        var notices = UiUpdateNotice.FrameworkType();
        var live = notices == null ? null : notices.Assembly.GetType("UIFramework.Live", false);
        var ask = live == null ? null : live.GetMethod(method);
        if (ask == null)
        {
            bool first;
            lock (Gate) { first = !_saidNoDll; _saidNoDll = true; }
            if (first && log != null) log("Twitch and Kick cannot be asked whether you are live: that needs UIFramework.dll 1.6.0 or newer. Open the game's settings once to get it; until then recent chat decides.");
            return UiLiveState.Unknown;
        }
        object[] values = new object[args.Length];
        for (int i = 0; i < args.Length; i++) values[i] = args[i];
        string answer = ask.Invoke(null, values) as string;
        return answer == "Live" ? UiLiveState.Live : answer == "Offline" ? UiLiveState.Offline : UiLiveState.Unknown;
    }

    private static string Text(object model, string property)
    {
        if (model == null) return null;
        var p = model.GetType().GetProperty(property);
        object value = p == null ? null : p.GetValue(model, null);
        return value == null ? null : value.ToString();
    }
}

public static class UiTimer
{
    private static readonly object Gate = new object();
    private static readonly System.Random Rng = new System.Random();
    private static readonly System.Collections.Generic.Dictionary<string, int> Lines =
        new System.Collections.Generic.Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);

    public static void NoteLine(string scope)
    {
        lock (Gate)
        {
            int n;
            Lines.TryGetValue(scope ?? "", out n);
            if (n < int.MaxValue) Lines[scope ?? ""] = n + 1;
        }
    }

    public static int LinesSince(string scope)
    {
        lock (Gate)
        {
            int n;
            return Lines.TryGetValue(scope ?? "", out n) ? n : 0;
        }
    }

    public static bool TakeLines(string scope, int minLines)
    {
        lock (Gate)
        {
            int n;
            Lines.TryGetValue(scope ?? "", out n);
            if (minLines > 0 && n < minLines) return false;
            Lines[scope ?? ""] = 0;
            return true;
        }
    }

    public static int NextSeconds(int minutes, bool random, int maxMinutes)
    {
        int low = System.Math.Max(1, System.Math.Min(minutes, 1440)) * 60;
        int high = System.Math.Max(low, System.Math.Max(1, System.Math.Min(maxMinutes, 1440)) * 60);
        if (!random || high == low) return low;
        lock (Gate) return Rng.Next(low, high + 1);
    }

    public static void Sync(IInlineInvokeProxy CPH, string timerId, bool enabled, int minutes, bool random, int maxMinutes,
        bool restart = false, System.Action<string> log = null)
    {
        lock (Switching) SyncLocked(CPH, timerId, enabled, minutes, random, maxMinutes, restart, log);
    }

    private static readonly object Switching = new object();

    private static void SyncLocked(IInlineInvokeProxy CPH, string timerId, bool enabled, int minutes, bool random, int maxMinutes,
        bool restart, System.Action<string> log)
    {
        try
        {
            bool running = CPH.GetTimerState(timerId);
            if (!enabled)
            {
                if (running) CPH.DisableTimerById(timerId);
                return;
            }
            if (running && !restart)
            {
                if (!random) CPH.SetTimerInterval(timerId, NextSeconds(minutes, false, maxMinutes));
                return;
            }
            CPH.SetTimerInterval(timerId, NextSeconds(minutes, random, maxMinutes));
            if (running) CPH.DisableTimerById(timerId);
            CPH.EnableTimerById(timerId);
        }
        catch (System.Exception ex)
        {
            if (log != null) log("The timed action " + timerId + " could not be set: " + ex.Message);
        }
    }

    public static void Rearm(IInlineInvokeProxy CPH, string timerId, int minutes, bool random, int maxMinutes, System.Action<string> log = null)
    {
        if (!random) return;
        try
        {
            lock (Switching)
            {
                if (!CPH.GetTimerState(timerId)) return;
                CPH.SetTimerInterval(timerId, NextSeconds(minutes, true, maxMinutes));
                CPH.DisableTimerById(timerId);
                CPH.EnableTimerById(timerId);
            }
        }
        catch (System.Exception ex)
        {
            if (log != null) log("The timed action " + timerId + " could not be set: " + ex.Message);
        }
    }
}

public sealed class UiCurrency
{
    public string Variable = "points";
    public string Name = "Points";
    public string Source;
    public bool Detected => Source != null;

    public static UiCurrency Detect(IInlineInvokeProxy CPH, UiSettings settings)
    {
        var currency = new UiCurrency();
        string variable = settings?.String("pointsVariable"), name = settings?.String("pointsName");
        if (!string.IsNullOrWhiteSpace(variable)) currency.Variable = variable.Trim();
        if (!string.IsNullOrWhiteSpace(name)) currency.Name = name.Trim();
        if (!currency.Read(CPH, "currency_ProductSettings", "pointsVar", "pointsName", "Currency Core"))
            currency.Read(CPH, "tawmae_Settings_LOYALTY POINTS", "globalVariableName", "pointsName", "LOYALTY POINTS");
        return currency;
    }

    private bool Read(IInlineInvokeProxy CPH, string global, string variableKey, string nameKey, string source)
    {
        string json;
        try { json = CPH.GetGlobalVar<string>(global, true); }
        catch (System.Exception) { return false; }
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            var settings = Newtonsoft.Json.Linq.JObject.Parse(json);
            string variable = (string)settings[variableKey];
            if (string.IsNullOrWhiteSpace(variable)) return false;
            Variable = variable.Trim();
            string name = (string)settings[nameKey];
            if (!string.IsNullOrWhiteSpace(name)) Name = name.Trim();
            Source = source;
            return true;
        }
        catch (System.Exception ex)
        {
            CPH.LogWarn("[UIFramework] The settings of " + source + " (" + global + ") could not be read: " + ex.Message);
            return false;
        }
    }

    public Newtonsoft.Json.Linq.JObject ToJson() => new Newtonsoft.Json.Linq.JObject { ["source"] = Source, ["variable"] = Variable, ["name"] = Name };
}

public sealed class UiSettings
{
    private readonly Newtonsoft.Json.Linq.JObject _root;

    private UiSettings(Newtonsoft.Json.Linq.JObject root) { _root = root; }

    public static UiSettings Parse(string json)
    {
        try
        {
            using (var reader = new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(string.IsNullOrWhiteSpace(json) ? "{}" : json)) { DateParseHandling = Newtonsoft.Json.DateParseHandling.None })
                return new UiSettings(Newtonsoft.Json.Linq.JObject.Load(reader));
        }
        catch (System.Exception)
        {
            return new UiSettings(new Newtonsoft.Json.Linq.JObject());
        }
    }

    public Newtonsoft.Json.Linq.JObject Raw => _root;

    public string Problem { get; private set; }
    public bool FromBackup { get; private set; }

    public static UiSettings Load(string path, System.Action<string> log = null)
    {
        if (string.IsNullOrEmpty(path)) return new UiSettings(new Newtonsoft.Json.Linq.JObject());
        try
        {
            if (!System.IO.Path.IsPathRooted(path)) path = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, path);
            for (int attempt = 1; !System.IO.File.Exists(path); attempt++)
            {
                bool backup = System.IO.File.Exists(path + ".bak"), saving = System.IO.File.Exists(path + ".tmp");
                if (!backup && (attempt >= 5 || !saving)) return new UiSettings(new Newtonsoft.Json.Linq.JObject());
                if (attempt >= 5 || (!saving && !System.IO.File.Exists(path))) throw new System.IO.FileNotFoundException("it is missing", path);
                if (saving) System.Threading.Thread.Sleep(40);
            }
            return new UiSettings(Read(path));
        }
        catch (System.Exception ex)
        {
            string file;
            try { file = System.IO.Path.GetFileName(path); } catch (System.Exception) { file = path; }
            string why = file + " could not be read (" + ex.Message + ")";
            UiSettings stand;
            try { stand = System.IO.File.Exists(path + ".bak") ? new UiSettings(Read(path + ".bak")) { FromBackup = true, Problem = why + "; the backup of the last save is used." } : null; }
            catch (System.Exception) { stand = null; }
            if (stand == null) stand = new UiSettings(new Newtonsoft.Json.Linq.JObject()) { Problem = why + "; the defaults are used." };
            if (log != null) try { log(stand.Problem); } catch (System.Exception) { }
            return stand;
        }
    }

    public UiSettings With(System.Collections.Generic.IDictionary<string, object> args)
    {
        if (args == null || args.Count == 0) return this;
        Newtonsoft.Json.Linq.JObject root = null;
        foreach (var s in UiSchema.Table)
        {
            string name; Newtonsoft.Json.Linq.JToken value;
            if (!Argument(args, s, out name, out value)) continue;
            if (root == null) root = (Newtonsoft.Json.Linq.JObject)_root.DeepClone();
            root[s.Key] = value;
        }
        return root == null ? this : new UiSettings(root) { Problem = Problem, FromBackup = FromBackup };
    }

    public static System.Collections.Generic.Dictionary<string, string> Arguments(System.Collections.Generic.IDictionary<string, object> args, string callerArgs = null)
    {
        var found = new System.Collections.Generic.Dictionary<string, string>();
        if (args == null) return found;
        var handedOn = new System.Collections.Generic.Dictionary<string, bool>();
        foreach (var handed in (callerArgs ?? "").Split('\n')) handedOn[handed] = true;
        foreach (var s in UiSchema.Table)
        {
            string name; Newtonsoft.Json.Linq.JToken value;
            if (Argument(args, s, out name, out value) && !handedOn.ContainsKey(name)) found[s.Key] = name;
        }
        return found;
    }

    private static bool Argument(System.Collections.Generic.IDictionary<string, object> args, UiSchema.Setting s, out string name, out Newtonsoft.Json.Linq.JToken value)
    {
        name = null; value = null;
        if (s.Transient || s.Kind == "action" || s.Kind == "note" || s.Kind == "table" || s.Kind == "list") return false;
        var names = new System.Collections.Generic.List<string> { s.Key };
        if (s.Aliases != null)
            foreach (var alias in s.Aliases)
                if (UiSchema.Find(alias) == null) names.Add(alias);
        foreach (var candidate in names)
        {
            object raw;
            if (!args.TryGetValue(candidate, out raw) || raw == null) continue;
            if (raw is string && ((string)raw).Trim().Length == 0) continue;
            value = FromArgument(raw, s.Default);
            if (value == null) continue;
            name = candidate;
            return true;
        }
        return false;
    }

    private static Newtonsoft.Json.Linq.JToken FromArgument(object raw, object shape)
    {
        string text = raw is bool ? ((bool)raw ? "true" : "false") : System.Convert.ToString(raw, System.Globalization.CultureInfo.InvariantCulture).Trim();
        if (shape is bool)
        {
            switch (text.ToLowerInvariant())
            {
                case "true": case "yes": case "on": case "1": case "ja": return true;
                case "false": case "no": case "off": case "0": case "nein": return false;
                default: return null;
            }
        }
        bool whole = shape is int || shape is long || shape is short || shape is byte;
        if (whole || shape is double || shape is float || shape is decimal)
        {
            double number;
            if (raw is bool || !double.TryParse(text.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out number)
                || double.IsNaN(number) || double.IsInfinity(number)) return null;
            if (!whole) return number;
            number = System.Math.Round(number);
            return number >= long.MaxValue ? long.MaxValue : number <= long.MinValue ? long.MinValue : (long)number;
        }
        return shape == null || shape is string ? (Newtonsoft.Json.Linq.JToken)text : null;
    }

    private static Newtonsoft.Json.Linq.JObject Read(string path)
    {
        using (var reader = new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(ReadWithRetry(path))) { DateParseHandling = Newtonsoft.Json.DateParseHandling.None })
            return Newtonsoft.Json.Linq.JObject.Load(reader);
    }

    private static string ReadWithRetry(string path)
    {
        for (int attempt = 1; ; attempt++)
        {
            try { return System.IO.File.ReadAllText(path); }
            catch (System.IO.IOException) when (attempt < 5) { System.Threading.Thread.Sleep(40); }
        }
    }

    public Newtonsoft.Json.Linq.JToken Token(string key)
    {
        var token = _root[key];
        if (token != null && token.Type != Newtonsoft.Json.Linq.JTokenType.Null) return token;
        var setting = UiSchema.Find(key);
        if (setting?.Aliases != null)
            for (int i = 0; i < setting.Aliases.Length; i++)
            {
                string alias = setting.Aliases[i];
                if (UiSchema.Find(alias) != null) continue;
                int dot = alias.IndexOf('.');
                var old = dot > 0 ? (_root[alias.Substring(0, dot)] as Newtonsoft.Json.Linq.JObject)?[alias.Substring(dot + 1)] : _root[alias];
                if (old == null || old.Type == Newtonsoft.Json.Linq.JTokenType.Null) continue;
                if (i == 0 && setting.AliasFactor.HasValue && (old.Type == Newtonsoft.Json.Linq.JTokenType.Integer || old.Type == Newtonsoft.Json.Linq.JTokenType.Float))
                    return System.Math.Round(System.Convert.ToDouble(((Newtonsoft.Json.Linq.JValue)old).Value, System.Globalization.CultureInfo.InvariantCulture) * setting.AliasFactor.Value, 10);
                return old;
            }
        return setting?.Default == null ? null : Newtonsoft.Json.Linq.JToken.FromObject(setting.Default);
    }

    public bool Bool(string key) { var t = Token(key); return t != null && t.Type == Newtonsoft.Json.Linq.JTokenType.Boolean && (bool)t; }

    public long Long(string key)
    {
        var t = Token(key);
        if (t != null && t.Type == Newtonsoft.Json.Linq.JTokenType.Integer)
        {
            try { return (long)t; }
            catch (System.Exception) { return t.ToString().TrimStart().StartsWith("-") ? long.MinValue : long.MaxValue; }
        }
        double d = Double(key);
        if (d >= long.MaxValue) return long.MaxValue;
        if (d <= long.MinValue) return long.MinValue;
        return (long)System.Math.Round(d);
    }

    public int Int(string key) { long l = Long(key); return l > int.MaxValue ? int.MaxValue : l < int.MinValue ? int.MinValue : (int)l; }

    public double Double(string key)
    {
        var t = Token(key);
        if (t == null) return 0;
        double d;
        var number = (t.Type == Newtonsoft.Json.Linq.JTokenType.Integer || t.Type == Newtonsoft.Json.Linq.JTokenType.Float) ? ((Newtonsoft.Json.Linq.JValue)t).Value : null;
        if (number is System.IConvertible) d = System.Convert.ToDouble(number, System.Globalization.CultureInfo.InvariantCulture);
        else if (!double.TryParse(t.ToString().Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return 0;
        return double.IsNaN(d) || double.IsInfinity(d) ? 0 : d;
    }

    public string String(string key)
    {
        var t = Token(key);
        if (t == null || t.Type == Newtonsoft.Json.Linq.JTokenType.Null) return "";
        if (t.Type == Newtonsoft.Json.Linq.JTokenType.String) return (string)t;
        if (t.Type == Newtonsoft.Json.Linq.JTokenType.Float) return System.Convert.ToDouble(((Newtonsoft.Json.Linq.JValue)t).Value, System.Globalization.CultureInfo.InvariantCulture).ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (t.Type == Newtonsoft.Json.Linq.JTokenType.Integer) return System.Convert.ToString(((Newtonsoft.Json.Linq.JValue)t).Value, System.Globalization.CultureInfo.InvariantCulture);
        if (t.Type == Newtonsoft.Json.Linq.JTokenType.Boolean) return (bool)t ? "true" : "false";
        return t.ToString(Newtonsoft.Json.Formatting.None);
    }

    public Newtonsoft.Json.Linq.JArray Rows(string key)
    {
        return Token(key) as Newtonsoft.Json.Linq.JArray ?? new Newtonsoft.Json.Linq.JArray();
    }

    public System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>> Pairs(string key)
    {
        var pairs = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>();
        var t = Token(key);
        if (t is Newtonsoft.Json.Linq.JArray)
        {
            foreach (var row in (Newtonsoft.Json.Linq.JArray)t)
            {
                var cells = row as Newtonsoft.Json.Linq.JObject;
                if (cells == null) continue;
                string name = "", value = "";
                int cellAt = 0;
                foreach (var cell in cells.Properties())
                {
                    string text = cell.Value == null || cell.Value.Type == Newtonsoft.Json.Linq.JTokenType.Null ? ""
                        : cell.Value.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)cell.Value : cell.Value.ToString(Newtonsoft.Json.Formatting.None);
                    if (cellAt == 0) name = text.Trim(); else if (cellAt == 1) value = text.Trim();
                    cellAt++;
                }
                if (name.Length > 0 || value.Length > 0) pairs.Add(new System.Collections.Generic.KeyValuePair<string, string>(name, value));
            }
            return pairs;
        }
        if (t is Newtonsoft.Json.Linq.JContainer) return pairs;
        foreach (string entry in String(key).Split(new[] { ',', ';', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            string pair = entry.Trim();
            if (pair.Length == 0) continue;
            int at = pair.IndexOfAny(new[] { ':', '=' });
            pairs.Add(new System.Collections.Generic.KeyValuePair<string, string>(at < 0 ? pair : pair.Substring(0, at).Trim(), at < 0 ? "" : pair.Substring(at + 1).Trim()));
        }
        return pairs;
    }

    public string[] Values(string key)
    {
        var named = new System.Collections.Generic.List<string>();
        var t = Token(key);
        if (t == null) return named.ToArray();
        var parts = new System.Collections.Generic.List<string>();
        if (t is Newtonsoft.Json.Linq.JArray)
        {
            foreach (var item in (Newtonsoft.Json.Linq.JArray)t)
                if (item is Newtonsoft.Json.Linq.JValue && item.Type != Newtonsoft.Json.Linq.JTokenType.Null)
                    parts.Add(item.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)item : item.ToString(Newtonsoft.Json.Formatting.None));
        }
        else if (!(t is Newtonsoft.Json.Linq.JContainer)) parts.AddRange(String(key).Split(','));
        foreach (var part in parts)
        {
            string value = part.Trim();
            if (value.Length > 0 && Named(named, value) == null) named.Add(value);
        }
        var options = UiSchema.Find(key)?.Options;
        if (options == null || options.Length == 0) return named.ToArray();
        var values = new System.Collections.Generic.List<string>();
        foreach (var option in options)
        {
            int bar = option.IndexOf('|');
            string own = (bar < 0 ? option : option.Substring(0, bar)).Trim();
            if (own.Length > 0 && Named(named, own) != null && Named(values, own) == null) values.Add(own);
        }
        foreach (var value in named)
            if (Named(values, value) == null) values.Add(value);
        return values.ToArray();
    }

    private static string Named(System.Collections.Generic.List<string> values, string value)
    {
        foreach (var have in values)
            if (string.Equals(have, value, System.StringComparison.OrdinalIgnoreCase)) return have;
        return null;
    }

    public long Ceiling(string key) { long l = Long(key); return l <= 0 ? long.MaxValue : l; }
    public int CeilingInt(string key) { long l = Long(key); return l <= 0 || l > int.MaxValue ? int.MaxValue : (int)l; }
    public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
    public static long Clamp(long value, long min, long max) => value < min ? min : value > max ? max : value;
    public static double Clamp(double value, double min, double max) => value < min ? min : value > max ? max : value;
}
// --- end UIFramework host block ---
