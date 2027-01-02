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
    public static readonly UiWindow Window = new UiWindow("High-Low Game", releases: "aaskjer/High-Low-Game", logPrefix: "[High-Low Game/Settings]")
        .Pages(P("game", "Game", "🎲"), P("channelPoints", "Channel points", "💜"), P("cooldowns", "Cooldowns", "⏳"), P("access", "Access", "👥"), P("leaderboard", "Scoreboard", "🏆"), P("messages", "Messages", "💬"), P("log", "Log", "📜"), P("help", "How to play", "📖"), P("about", "About", "ℹ️"))
        .Senders(useBot: "useBot", sendAction: "sendAction", cooldownUseBot: "cooldownUseBot", cooldownSendAction: "cooldownSendAction", numberSeparator: "numberSeparator", cooldownGroup: "Cooldown")
        .Pill("freeGame", "Free mode on", "Free mode off", tooltip: "Free mode, from the Game page or !SetFreeHighLow. While it is on, nobody wins or loses points.")
        .Pill("isChannelPointsTrigger", "Channel points", "Chat commands", tooltip: "How guesses come in on Twitch. YouTube and Kick always use the chat commands.")
        // German: the game's own keys and texts; the conventions already carry the shared keys, sections and pages.
        .Lang("de",
            K("awardPoints", "Punkte vergeben", "Aus, und es wird zum Spaß gespielt: niemand gewinnt oder verliert Punkte, die Tipps zählen trotzdem für die Bestenlisten."),
            K("freeGame", "Freier Modus", "Niemand gewinnt oder verliert Punkte, Kanalpunkt-Einlösungen eingeschlossen, und die Tipps zählen weiter für die Bestenlisten. !SetFreeHighLow und !EndFreeHighLow schalten ihn aus dem Chat (Moderatoren), mit den Nachrichten Gestartet und Beendet."),
            K("freeGameStartMessage", "Gestartet", "Einmal gesendet, wenn !SetFreeHighLow den freien Modus einschaltet, in den Chat, aus dem der Befehl kam. Anders eingeschaltet, etwa per Execute C# Method auf StartFreeGame in einer eigenen Action, geht sie an jede Plattform mit einem Konto in Streamer.bot - an YouTube nur, solange eine Übertragung beobachtet wird."),
            K("freeGameEndMessage", "Beendet", "Einmal gesendet, wenn !EndFreeHighLow den freien Modus ausschaltet, in den Chat, aus dem der Befehl kam. Anders ausgeschaltet, etwa per Execute C# Method auf EndFreeGame, geht sie an jede Plattform mit einem Konto in Streamer.bot - an YouTube nur, solange eine Übertragung beobachtet wird."),
            Tx("Free mode", "Freier Modus"), Tx("Free mode on", "Freier Modus an"), Tx("Free mode off", "Freier Modus aus"),
            Tx("Free mode, from the Game page or !SetFreeHighLow. While it is on, nobody wins or loses points.", "Freier Modus, von der Seite Spiel oder !SetFreeHighLow. Solange er an ist, gewinnt und verliert niemand Punkte."),
            K("wonPoints", "Gewinnbetrag", "Wird für ein richtiges !high oder !low im Chat gezahlt. Ein richtiges !equal zahlt das Doppelte, ein falsches !equal kostet diesen Betrag. Ein falsches !high oder !low kostet nichts."),
            K("equalChance", "Chance auf Gleichstand", "Wie oft ein !equal-Tipp dieselbe Zahl noch einmal zieht. Jede andere Ziehung ist eine freie Wahl von 1 bis 100."),
            K("rewardIdHigh", "Belohnungs-ID für höher", "Die ID der Belohnung, die auf höher tippt. Einlösungen anderer Belohnungen bleiben unberührt."),
            K("rewardIdLow", "Belohnungs-ID für niedriger", "Die ID der Belohnung, die auf niedriger tippt."),
            K("rewardIdEqual", "Belohnungs-ID für gleich", "Die ID der Belohnung, die auf dieselbe Zahl tippt."),
            K("highGlobalCooldown", "Alle", "Wird beim Speichern auf den Befehl geschrieben und für die passende Belohnung übernommen. 0 schaltet sie ab."),
            K("highUserCooldown", "Pro Zuschauer"),
            K("lowGlobalCooldown", "Alle", "Wird beim Speichern auf den Befehl geschrieben und für die passende Belohnung übernommen. 0 schaltet sie ab."),
            K("lowUserCooldown", "Pro Zuschauer"),
            K("equalGlobalCooldown", "Alle", "Wird beim Speichern auf den Befehl geschrieben und für die passende Belohnung übernommen. 0 schaltet sie ab."),
            K("equalUserCooldown", "Pro Zuschauer"),
            K("alltimeGlobalCooldown", "Alle", "Wird beim Speichern auf den Befehl geschrieben. 0 schaltet sie ab."),
            K("alltimeUserCooldown", "Pro Zuschauer"),
            K("sessionGlobalCooldown", "Alle", "Wird beim Speichern auf den Befehl geschrieben. 0 schaltet sie ab."),
            K("sessionUserCooldown", "Pro Zuschauer"),
            K("personalGlobalCooldown", "Alle", "Wird beim Speichern auf den Befehl geschrieben. 0 schaltet sie ab."),
            K("personalUserCooldown", "Pro Zuschauer"),
            K("fixedBetAmount", "Fester Einsatz", "Der Einsatz im Modus Fest, was auch immer die Belohnung kostet."),
            K("minBet", "Mindesteinsatz", "Nur bei Eingabe und Fest: Einsätze darunter werden abgelehnt und erstattet. 0 schaltet die Untergrenze ab."),
            K("leaderboardSize", "Angezeigte Plätze", "Wie viele Spieler !hlgsession und !hlgalltime auflisten."),
            K("leaderboardExcludeBroadcaster", "Broadcaster auslassen", "Deine eigenen Tipps zählen weiterhin; du wirst nur nicht gelistet."),
            K("isChannelPointsTrigger", "Mit Kanalpunkten tippen", "Nur Twitch. Tipps kommen aus den drei Belohnungen unten, und auf Twitch tun die Chat-Befehle !high, !low und !equal nichts. YouTube und Kick spielen weiter im Chat."),
            K("cpBetMode", "Einsatz", "Kosten: der Preis der Belohnung ist der Einsatz. Fest: der feste Einsatz unten. In beiden Fällen sind die Kanalpunkte ausgegeben, ein richtiger Tipp zahlt den Einsatz in Punkten (doppelt bei !equal), ein falscher kostet nichts weiter. Eingabe: der Zuschauer tippt in die Einlösung einen Einsatz in eigenen Punkten (eine Zahl, all, half, third, quarter oder random); nur ein falsches !equal nimmt ihn. Frei: spielt wie die Chat-Befehle mit dem Gewinnbetrag."),
            K("maxBet", "Höchsteinsatz", "Nur bei Eingabe und Fest: Einsätze darüber werden abgelehnt und erstattet. 0 schaltet die Obergrenze ab."),
            K("refundFailedRedemptions", "Einlösungen ohne Tipp erstatten", "Eine Einlösung, die ohne Tipp endet (blockierter Zuschauer, Abklingzeit, abgelehnter Einsatz, Fehler), bekommt ihre Kanalpunkte zurück. Twitch erstattet nur, solange die Einlösung in der Warteschlange steht; die Belohnungen dürfen sie also nicht überspringen."),
            Tx("Cost of the reward", "Kosten der Belohnung"), Tx("Fixed bet", "Fester Einsatz"), Tx("Viewer types a bet", "Zuschauer tippt einen Einsatz"), Tx("Free, like chat", "Frei, wie im Chat"),
            K("logToFile", "Protokolldatei pro Tag schreiben", "Schreibt jeden entschiedenen Tipp, jede neue Zahl und jede erstattete Einlösung in eine datierte 'HLG-log-yyyy-MM-dd.txt' im Ordner Chat Games\\Logs, eine Datei pro Tag."),
            K("wordCorrect", "Richtiger Tipp", "Was {result} nach einem richtigen Tipp sagt."),
            K("wordIncorrect", "Falscher Tipp", "Was {result} nach einem falschen Tipp sagt."),
            K("emojiCorrect", "Emoji, richtig", "Was {emoji} nach einem richtigen Tipp zeigt."),
            K("emojiIncorrect", "Emoji, falsch", "Was {emoji} nach einem falschen Tipp zeigt."),
            K("wordWon", "Punkte gewonnen", "Was {sign} sagt, wenn der Tipp Punkte gewonnen hat."),
            K("wordLost", "Punkte verloren", "Was {sign} sagt, wenn der Tipp Punkte gekostet hat."),
            K("pointsSectionTemplate", "Punkte-Teil", "Was {pointsSection} liest, wenn sich Punkte geändert haben; ohne Änderung bleibt es leer."),
            Tx("Outcome words", "Wörter im Ergebnis"),
            Tx("Player", "Spieler"), Tx("Guess", "Tipp"), Tx("Previous", "Vorher"), Tx("New", "Neu"), Tx("Change", "Änderung"),
            Tx("How guesses come in on Twitch. YouTube and Kick always use the chat commands.", "Wie Tipps auf Twitch ankommen. YouTube und Kick nutzen immer die Chat-Befehle."))
        .Samples("guess", "!high", "result", "correct", "emoji", "🙂", "previousNumber", "42", "newNumber", "77", "number", "42", "sessionGuesses", "3", "alltimeGuesses", "57", "sign", "won", "pointsDelta", "1.234", "pointsSection", " won 1.234 Points", "currency", "Points", "seconds", "12", "amount", "500")
        .Cooldowns(
            C("dc2d4f17-d5f1-4228-923e-5c03652bb30f", "highGlobalCooldown", "highUserCooldown"),
            C("2b7f7ba1-b8a6-4b45-b2ef-31b1ee61f7be", "lowGlobalCooldown", "lowUserCooldown"),
            C("36a22b8f-5e63-4df7-ae8f-3439dd7d6475", "equalGlobalCooldown", "equalUserCooldown"),
            C("68f97444-4f77-4bab-8277-2a920fcdfddf", "alltimeGlobalCooldown", "alltimeUserCooldown"),
            C("5911cfbc-32cb-4749-bb40-3fce8eb76a1a", "sessionGlobalCooldown", "sessionUserCooldown"),
            C("df94341a-8b15-4c6c-9e1a-6af383915f8b", "personalGlobalCooldown", "personalUserCooldown"))
        .Log("Chat Games/Logs", "HLG-log*.txt", writeLogKey: "logToFile",
            columns: new[] { "Player|User", "Guess|Guess", "Previous|Previous", "New|New", "Change|Change" },
            results: new[] { "WIN", "LOSS", "REFUND", "NEW-NUMBER" }, platforms: new[] { "twitch", "youtube", "kick" })
        .Help(
            H("Guessing",
                Note("There is always a number from 1 to 100 waiting; it is drawn once and kept, also when Streamer.bot restarts. Viewers guess whether the next number will be higher, lower or the same. The answer names both numbers, and the new one is what the next guess is measured against."),
                Cmd("!high", "the next number is higher. Right pays the win amount, wrong costs nothing."),
                Cmd("!low", "the next number is lower. Same payout as !high."),
                Cmd("!equal", "the next number is the same. Right pays double, wrong costs the win amount."),
                Cmd("!highlowsetup", "draws a fresh number and announces it. Optional; moderators only, set on the command itself."),
                Cmd("!SetFreeHighLow", "moderators: turns Free mode on, nobody wins or loses points. !EndFreeHighLow turns it off.")),
            H("Scoreboards",
                Cmd("!hlgsession", "the best players of this Streamer.bot session."),
                Cmd("!hlgalltime", "the best players of all time."),
                Cmd("!hlgpersonal", "your own session and all-time stats.")),
            H("Channel points (Twitch)",
                Note("Create one reward each for high, low and equal and paste their IDs on the Channel points page. The game listens to every redemption and plays only those three. Leave 'Skip Reward Requests Queue' off on the rewards, or Twitch cannot refund a redemption that does not play."),
                Note("Cost and Fixed spend the channel points as the stake: a correct guess pays the stake in points, double on equal. Input lets the viewer type a bet in their own points; only a wrong equal costs it. Free plays like the chat commands.")),
            H("For your own actions",
                Note("Every settled guess fires a custom trigger - HLG: Guess Won or HLG: Guess Lost, and HLG: Guess Settled always (Custom > Chat Game > High-Low Game) - with the guess as arguments: guessOutcome, guessUser, guessUserId, guessPlatform, guessGuess, guessPreviousNumber, guessNewNumber, guessMode, guessStake, guessAmount, guessPreviousPoints, guessNewPoints, guessCurrency, guessFree, guessSessionGuesses and guessAlltimeGuesses. GetLastGuessResult, run with an Execute C# Method sub-action on the game action, hands the same arguments to any other action."),
                Note("HLG: New Number fires when !highlowsetup draws one (numberNew, numberUser, numberPlatform). HLG: Free Game Start and HLG: Free Game End fire when Free mode is switched from chat or by an Execute C# Method on StartFreeGame or EndFreeGame.")),
            H("Where things are kept",
                Cmd("HLG-Settings.json", "everything on these pages."),
                Cmd("uiframework.layout.json", "your layout of this window: theme, renamed or hidden pages and fields."),
                Cmd("HLG-log-yyyy-MM-dd.txt", "one file per day in Chat Games\\Logs: every settled guess, new number and refunded redemption, what the Log page shows."),
                Note("The first two sit in Streamer.bot's folder under Chat Games\\High-Low Game. Permissions and the cooldowns themselves live on the commands; saving writes the Cooldowns page onto them.")))
        .About(credits: "High-Low Game by aaskjer", links: new[] { Link("Repository", "https://github.com/aaskjer/High-Low-Game"), Link("Releases", "https://github.com/aaskjer/High-Low-Game/releases"), Link("Extension page", "https://extensions.streamer.bot/t/high-low-game/2781"), Link("StreamUP - Currency Core", "https://streamup.tips/product/currency-core"), Link("aaskjer on Twitch", "https://twitch.tv/aaskjer") })
        // The tour on the window's first open (the ? in the header shows it again); the framework brings the texts.
        .Tour(Tip("start"), Tip("rail"), Tip("save"), Tip("customise"), Tip("end"));

    // ---- The table: every setting the host reads, in page order. ----
    public static readonly Setting[] Table =
    {
        // ---- (conventions) ----
        S("useBot", true, aliases: new[] { "UseBot" }),
        S("sendAction", false, aliases: new[] { "SendAction" }),
        S("cooldownUseBot", true, aliases: new[] { "UseBotCD" }),
        S("cooldownSendAction", false, aliases: new[] { "SendActionCD" }),
        S("numberSeparator", ".", aliases: new[] { "NumberSeparator" }),
        // ---- game ----
        S("awardPoints", true, page: "game", label: "Award points", help: "Off, and the game is played for fun: nobody wins or loses points, the guesses still count for the scoreboards.", section: "Points", aliases: new[] { "AwardPoints" }),
        S("freeGame", false, page: "game", label: "Free mode", help: "Nobody wins or loses points, channel point redemptions included, and the guesses still count for the scoreboards. !SetFreeHighLow and !EndFreeHighLow switch it from chat (moderators), with the Started and Ended messages.", section: "Points"),
        S("wonPoints", 1234, page: "game", label: "Win amount", help: "Paid for a correct !high or !low in chat. A correct !equal pays double and a wrong !equal costs this amount. A wrong !high or !low costs nothing.", section: "Points", min: 0.0, requires: "awardPoints", aliases: new[] { "WonPoints" }),
        S("equalChance", 10, page: "game", label: "Equal chance", help: "How often an !equal guess draws the same number again. Every other draw is a free pick from 1 to 100.", kind: "percent", section: "Numbers", min: 0.0, max: 100.0),
        S("pointsVariable", "points", page: "game", help: "The Streamer.bot user variable that winnings are added to and losses taken from. Currency Core by StreamUP and LOYALTY POINTS by tawmae are found on their own and override this; the window shows which one is installed.", section: "Currency", aliases: new[] { "PointsVar" }),
        S("pointsName", "Points", page: "game", help: "What your currency is called in chat; it fills {currency} and {pointsName}. Overridden by Currency Core or LOYALTY POINTS when one of them is installed.", section: "Currency", aliases: new[] { "PointsName" }),
        // ---- channel points ----
        S("isChannelPointsTrigger", false, page: "channelPoints", label: "Guess with channel points", help: "Twitch only. Guesses come from the three rewards below, and on Twitch the !high, !low and !equal chat commands do nothing. YouTube and Kick keep playing in chat.", section: "Rewards", aliases: new[] { "IsChannelPointsTrigger" }),
        S("rewardIdHigh", "", page: "channelPoints", label: "Reward ID for high", help: "The ID of the custom reward that guesses higher. Redemptions of any other reward are left alone.", section: "Rewards", requires: "isChannelPointsTrigger", aliases: new[] { "TargetRewardIdHigh" }),
        S("rewardIdLow", "", page: "channelPoints", label: "Reward ID for low", help: "The ID of the custom reward that guesses lower.", section: "Rewards", requires: "isChannelPointsTrigger", aliases: new[] { "TargetRewardIdLow" }),
        S("rewardIdEqual", "", page: "channelPoints", label: "Reward ID for equal", help: "The ID of the custom reward that guesses the same number.", section: "Rewards", requires: "isChannelPointsTrigger", aliases: new[] { "TargetRewardIdEqual" }),
        S("cpBetMode", "cost", page: "channelPoints", label: "Stake", help: "Cost: the reward's price is the stake. Fixed: the fixed bet below is. Either way the channel points are spent, a correct guess pays the stake in points (double on !equal) and a wrong one costs nothing more. Input: the viewer types a bet in their own points into the redemption (a number, all, half, third, quarter or random); only a wrong !equal takes it. Free: plays like the chat commands with the win amount.", kind: "options", section: "Bets", requires: "isChannelPointsTrigger", options: new[] { "cost|Cost of the reward", "fixed|Fixed bet", "input|Viewer types a bet", "free|Free, like chat" }, aliases: new[] { "ChannelPointsBetArg", "CPBetMode" }),
        S("fixedBetAmount", 100, page: "channelPoints", label: "Fixed bet", help: "The stake in Fixed mode, whatever the reward costs.", section: "Bets", min: 0.0, requires: "isChannelPointsTrigger", aliases: new[] { "FixedBetAmount" }),
        S("minBet", 0, page: "channelPoints", help: "Input and Fixed only: bets below this are refused and refunded. 0 turns the floor off.", section: "Bets", min: 0.0, requires: "isChannelPointsTrigger", aliases: new[] { "MinBet" }),
        S("maxBet", 0, page: "channelPoints", help: "Input and Fixed only: bets above this are refused and refunded. 0 turns the ceiling off.", section: "Bets", min: 0.0, requires: "isChannelPointsTrigger", aliases: new[] { "MaxBet" }),
        S("refundFailedRedemptions", true, page: "channelPoints", label: "Refund redemptions that don't play", help: "A redemption that ends without a guess (blocked viewer, cooldown, refused bet, error) gets its channel points back. Twitch only refunds while the redemption waits in the request queue, so the rewards must not skip it.", section: "Refunds", requires: "isChannelPointsTrigger", aliases: new[] { "RefundFailedRedemptions" }),
        // ---- cooldowns ----
        S("highGlobalCooldown", 0, page: "cooldowns", label: "Everyone", help: "Written onto the command when you save, and kept for the matching reward. 0 turns it off.", kind: "duration", section: "!high", min: 0.0, aliases: new[] { "CooldownHighGlobalSeconds" }),
        S("highUserCooldown", 0, page: "cooldowns", label: "Per viewer", kind: "duration", section: "!high", min: 0.0, aliases: new[] { "CooldownHighUserSeconds" }),
        S("lowGlobalCooldown", 0, page: "cooldowns", label: "Everyone", help: "Written onto the command when you save, and kept for the matching reward. 0 turns it off.", kind: "duration", section: "!low", min: 0.0, aliases: new[] { "CooldownLowGlobalSeconds" }),
        S("lowUserCooldown", 0, page: "cooldowns", label: "Per viewer", kind: "duration", section: "!low", min: 0.0, aliases: new[] { "CooldownLowUserSeconds" }),
        S("equalGlobalCooldown", 0, page: "cooldowns", label: "Everyone", help: "Written onto the command when you save, and kept for the matching reward. 0 turns it off.", kind: "duration", section: "!equal", min: 0.0, aliases: new[] { "CooldownEqualGlobalSeconds" }),
        S("equalUserCooldown", 0, page: "cooldowns", label: "Per viewer", kind: "duration", section: "!equal", min: 0.0, aliases: new[] { "CooldownEqualUserSeconds" }),
        S("alltimeGlobalCooldown", 0, page: "cooldowns", label: "Everyone", help: "Written onto the command when you save. 0 turns it off.", kind: "duration", section: "!hlgalltime", min: 0.0, aliases: new[] { "CooldownAlltimeLBGlobalSeconds" }),
        S("alltimeUserCooldown", 0, page: "cooldowns", label: "Per viewer", kind: "duration", section: "!hlgalltime", min: 0.0, aliases: new[] { "CooldownAlltimeLBUserSeconds" }),
        S("sessionGlobalCooldown", 0, page: "cooldowns", label: "Everyone", help: "Written onto the command when you save. 0 turns it off.", kind: "duration", section: "!hlgsession", min: 0.0, aliases: new[] { "CooldownSessionLBGlobalSeconds" }),
        S("sessionUserCooldown", 0, page: "cooldowns", label: "Per viewer", kind: "duration", section: "!hlgsession", min: 0.0, aliases: new[] { "CooldownSessionLBUserSeconds" }),
        S("personalGlobalCooldown", 0, page: "cooldowns", label: "Everyone", help: "Written onto the command when you save. 0 turns it off.", kind: "duration", section: "!hlgpersonal", min: 0.0, aliases: new[] { "CooldownPersonalLBGlobalSeconds" }),
        S("personalUserCooldown", 0, page: "cooldowns", label: "Per viewer", kind: "duration", section: "!hlgpersonal", min: 0.0, aliases: new[] { "CooldownPersonalLBUserSeconds" }),
        // ---- access ----
        S("blockedUsers", "", page: "access", help: "These names are ignored when they guess or start a round, with no reply in chat. A blocked redemption is refunded.", section: "Who may not play", aliases: new[] { "BlockedUsers" }),
        S("blockedGroups", "", page: "access", help: "Everyone in these Streamer.bot groups is ignored the same way (Settings > Groups). A group that does not exist is skipped and logged.", section: "Who may not play", aliases: new[] { "BlockedGroups" }),
        // ---- leaderboard ----
        S("leaderboardSize", 5, page: "leaderboard", label: "Places shown", help: "How many players !hlgsession and !hlgalltime list.", section: "Scoreboards", min: 1.0, max: 25.0),
        S("leaderboardExcludeBroadcaster", true, page: "leaderboard", label: "Leave the broadcaster out", help: "Your own guesses still count; you are just not ranked.", section: "Scoreboards"),
        S("leaderboardExcludeBot", true, page: "leaderboard", label: "Leave the bot account out", section: "Scoreboards"),
        // ---- messages ----
        Msg("Game", "outcomeTemplate", "Hey {user}! Previous: {previousNumber}, New: {newNumber}. Your guess '{guess}' was {result} {emoji} {pointsSection}. Session: {sessionGuesses} guesses, All-time: {alltimeGuesses}.", "Outcome", "Sent after every guess. {pointsSection} reads like ' won 1.234 Points' or ' lost 1.234 Points' and stays empty when no points changed; {result}, {emoji}, {sign} and {pointsSection} come from the Outcome words below.", new[] { "user", "guess", "result", "emoji", "previousNumber", "newNumber", "sessionGuesses", "alltimeGuesses", "pointsSection", "sign", "pointsDelta", "currency" }, alias: "OutcomeTemplate"),
        Msg("Outcome words", "wordCorrect", "correct", "Right guess", "What {result} says after a right guess.", new string[0]),
        Msg("Outcome words", "wordIncorrect", "incorrect", "Wrong guess", "What {result} says after a wrong guess.", new string[0]),
        Msg("Outcome words", "emojiCorrect", "🙂", "Emoji, right", "What {emoji} shows after a right guess.", new string[0]),
        Msg("Outcome words", "emojiIncorrect", "😥", "Emoji, wrong", "What {emoji} shows after a wrong guess.", new string[0]),
        Msg("Outcome words", "wordWon", "won", "Points won", "What {sign} says when the guess won points.", new string[0]),
        Msg("Outcome words", "wordLost", "lost", "Points lost", "What {sign} says when the guess cost points.", new string[0]),
        Msg("Outcome words", "pointsSectionTemplate", "{sign} {pointsDelta} {currency}", "Points part", "What {pointsSection} reads when points changed; it stays empty when none did.", new[] { "sign", "pointsDelta", "currency", "pointsName" }),
        Msg("Game", "startMessage", "🎲 High-Low game started! The current number is {number}. Please type '!high', '!low' or '!equal' to guess whether the next number will be higher, lower, or equal.", "New round", "Sent when a moderator runs !highlowsetup. A number is ready from the start, so the game also runs without it.", new[] { "number", "user" }),
        Msg("Free mode", "freeGameStartMessage", "🎲 Free mode is ON! Guess for free - no {currency} at stake!", "Started", "Sent once when Free mode is turned on by !SetFreeHighLow, in the chat the command came from. Turned on another way, say by an Execute C# Method on StartFreeGame in an action of your own, it goes to every platform with an account in Streamer.bot - to YouTube only while a broadcast is monitored.", new[] { "currency" }),
        Msg("Free mode", "freeGameEndMessage", "⏹️ Free mode has ended. Guesses count for {currency} again!", "Ended", "Sent once when Free mode is turned off by !EndFreeHighLow, in the chat the command came from. Turned off another way, say by an Execute C# Method on EndFreeGame, it goes to every platform with an account in Streamer.bot - to YouTube only while a broadcast is monitored.", new[] { "currency" }),
        Msg("Channel points", "redemptionRefunded", "↩️ @{user}, your channel point redemption was refunded.", "Redemption refunded", "Sent when a redemption gets its channel points back. Empty it to refund quietly.", new[] { "user" }),
        Msg("Channel points", "reasonNoInput", "@{user}, type how many {pointsName} you want to bet into the redemption.", "Bet: nothing typed", "Input mode: the redemption came without a bet.", new[] { "user", "pointsName" }),
        Msg("Channel points", "reasonNegativeAmount", "@{user}, '{amount}' is not a bet. Use a number above 0, all, half, third, quarter or random.", "Bet: not a number", "Input mode: the typed bet could not be read or is not above zero.", new[] { "user", "amount", "pointsName" }),
        Msg("Channel points", "reasonInsufficientFunds", "@{user}, you only have {currentPoints} {pointsName}.", "Bet: not enough points", "Input mode: the bet is more than the viewer has.", new[] { "user", "amount", "currentPoints", "pointsName" }),
        Msg("Channel points", "reasonBelowMinimum", "@{user}, the minimum bet is {min} {pointsName}.", "Bet: under the minimum", "Input and Fixed mode: the bet is below the minimum.", new[] { "user", "amount", "min", "pointsName" }),
        Msg("Channel points", "reasonAboveMaximum", "@{user}, the maximum bet is {max} {pointsName}.", "Bet: over the maximum", "Input and Fixed mode: the bet is above the maximum.", new[] { "user", "amount", "max", "pointsName" }),
        Msg("Cooldown", "globalCooldownMessage", "Please wait {seconds} seconds before trying again ⏳", "Everyone's cooldown", "Sent while a command or reward is on cooldown for the whole chat.", new[] { "user", "seconds" }, alias: "GlobalMessage"),
        Msg("Cooldown", "userCooldownMessage", "@{user}, please wait {seconds} seconds before trying again ⏳", "A viewer's cooldown", "Sent while a command or reward is on cooldown for that one viewer.", new[] { "user", "seconds" }, alias: "UserMessage"),
        // ---- log ----
        S("logToFile", true, page: "log", label: "Write a log file per day", help: "Writes every settled guess (win or loss), every new number and every refunded redemption to a dated 'HLG-log-yyyy-MM-dd.txt' in Chat Games\\Logs, one file per day.", aliases: new[] { "LogToFile" }),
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
