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
        public static readonly UiWindow Window = new UiWindow("Classic Chat Gamble", releases: "aaskjer/Classic-Chat-Gamble", logo: "https://github.com/aaskjer/Classic-Chat-Gamble/blob/main/Assets/CCG/Classic-Chat-Gamble-Logo.png?raw=true", logPrefix: "[Classic Chat Gamble/Settings]")
            .Pages(P("game", "Game", "🎲"), P("access", "Access", "👥"), P("messages", "Messages", "💬"), P("log", "Log", "📜"), P("help", "How to play", "📖"), P("about", "About", "ℹ️"))
            .Senders(useBot: "useBot", sendAction: "sendAction", cooldownUseBot: "cooldownUseBot", cooldownSendAction: "cooldownSendAction", numberSeparator: "numberSeparator", cooldownGroup: "Cooldown")
            .Pill("freeGame", "Free game on", "Free game off", tooltip: "Free Game Mode, from the Game page or !SetFreeGamble. While it is on, nobody pays or wins anything.")
            .Pill("isChannelPointsTrigger", "Channel points", "!gamble in chat", tooltip: "How viewers play on Twitch, from the Access page. YouTube and Kick always use !gamble.")
            .Cooldowns(C("df4181fc-651f-4fc3-98ea-4dec9b242836", "globalCooldown", "userCooldown"))   // !gamble, where the cooldowns live
            // German: the game's own keys and texts; sections, pages and the shared keys come from the conventions.
            .Lang("de",
                K("fairness", "Voreinstellung", "Ein Regler für die Chancen, von Streng, wo das Haus gewinnt und Punkte versickern, bis Klassisch, dem Standard mit seltenen, riesigen Jackpots, bei dem Punkte schnell wachsen. Eine Stufe füllt die fünf Zahlen darunter aus; gespeichert wird erst, wenn du speicherst. Eigene zeigt der Regler, wenn die Zahlen deine eigenen sind."),
                K("presetNote", null, "Eine Stufe des Reglers setzt Jackpot- und Gewinnchance, den Jackpot-Multiplikator und den Bereich des Gewinn-Multiplikators auf einmal. Das Spiel liest nur diese fünf Zahlen, du kannst sie also weiter feinjustieren: der Regler zeigt dann Eigene oder die Stufe, zu der sie passen."),
                K("jackpotPercent", "Jackpot-Chance", "Chance in Prozent, von 0 (nie) bis 100 (immer), dass ein Gamble den Jackpot trifft. Klein halten, damit Jackpots selten bleiben: '1' ist 1 von 100."),
                K("jackpotMultiplier", "Jackpot ×", "Multiplikator, der bei einem Jackpot auf den Gewinnwurf draufkommt. Mit '43' zahlt ein 2×-Wurf 2 × 43 = das 86-Fache des Einsatzes."),
                K("winPercent", "Gewinnchance", "Chance in Prozent, dass ein Gamble ein normaler Gewinn ist, zusätzlich zur Jackpot-Chance. Jackpot '1' und Gewinn '30' lassen 69 % Verlustchance."),
                K("rndMin", "Min ×", "Der kleinste Gewinn-Multiplikator. Jeder Gewinn würfelt einen Multiplikator zwischen Min und Max, ein Jackpot kommt auf diesen Wurf drauf."),
                K("rndMax", "Max ×", "Der größte Gewinn-Multiplikator."),
                K("odds", "Was wirklich rauskommt", "Die Chance auf Jackpot, Gewinn und Verlust und was ein Einsatz von 100 im Schnitt zurückbringt, aus den fünf Zahlen, wie sie stehen, für einen Zuschauer ohne Abonnenten-/VIP-Bonus oder Süchtigen-Kürzung."),
                K("previousDefaultBet", null, "Ein Standardeinsatz, den !SetFreeGamble vor 25.2.2 auf 0 gesetzt hat und den !EndFreeGamble zurückbringt."),
                K("tryRoll", "Würfeln", "Spielt ein Gamble mit den Einstellungen, wie sie auf dieser Seite stehen, gespeichert oder nicht, und zeigt den Wurf und die Nachricht, die der Chat bekäme. Nichts wird gesendet, nichts gespeichert."),
                K("platformsNote", null, "Twitch, YouTube und Kick spielen alle, und jede Antwort geht in den Chat, aus dem der Befehl oder die Einlösung kam. Um eine Plattform auszulassen, entferne den Haken am Befehl !gamble in Streamer.bot, zum Beispiel 'Kick Message'."),
                K("cooldownNote", null, "Was der Chat während einer Abklingzeit erfährt, steht auf der Seite Nachrichten unter Abklingzeit."),
                K("minBet", "Mindesteinsatz", "Der kleinste erlaubte Einsatz. 0 schaltet die Grenze ab. Gilt auch für Kanalpunkte in den Modi 'Eingegebener Betrag' und 'Fest'."),
                K("subscriberBoostEnabled", "Abonnenten-Bonus", "Gibt Twitch-Abonnenten eine höhere Auszahlung bei Gewinnen und Jackpots. Nur Twitch: auf YouTube und Kick prüft das Spiel nicht auf Abonnenten."),
                K("vipBoostEnabled", "VIP-Bonus", "Gibt Twitch-VIPs eine höhere Auszahlung bei Gewinnen und Jackpots. Nur Twitch: auf YouTube und Kick prüft das Spiel nicht auf VIPs."),
                K("subscriberBoostPercent", "Abonnenten-Bonus", "Um wie viel größer der Gewinn eines Abonnenten ist: '10' macht aus 100 110. Addiert sich mit dem VIP-Bonus, wenn jemand beides ist."),
                K("vipBoostPercent", "VIP-Bonus", "Um wie viel größer der Gewinn eines VIPs ist: '20' macht aus 100 120. Addiert sich mit dem Abonnenten-Bonus, wenn jemand beides ist."),
                K("tryBet", "Einsatz zum Ausprobieren", "Ein Einsatz, um Chancen und Nachrichten auszuprobieren. Wird nicht gespeichert."),
                K("tryRole", "Spielen als", "Wer spielt: Boni und die Süchtigen-Kürzung ändern, was ein Gewinn zahlt."),
                K("cpBetMode", "Was gesetzt wird", "Preis der Belohnung: der Preis ist der Einsatz, Zuschauer tippen nichts; ein Verlust rührt ihre Punkte nicht an, ein Gewinn wird in Punkten gezahlt. Eingegebener Betrag: Zuschauer tippen einen Einsatz in die Belohnung, gezahlt aus eigenen Punkten und gegen den Kontostand geprüft; ohne genug Punkte wird die Einlösung erstattet. Fest: jede Einlösung setzt den festen Betrag unten, Preis und Text werden ignoriert, ein Verlust rührt die Punkte nicht an. Frei: nichts wird gewonnen oder verloren. Mindest- und Höchsteinsatz gelten für Eingegebener Betrag und Fest."),
                K("fixedBetAmount", "Fester Einsatz", "Was jede Einlösung im Modus Fest setzt. Muss mehr als 0 sein."),
                K("userCooldown", "Pro Zuschauer", "Wie lange ein Zuschauer bis zum nächsten Gamble wartet, in Sekunden. 0 schaltet sie ab. Speichern schreibt sie auf den Befehl !gamble. Eine Kanalpunkte-Einlösung während der Abklingzeit wird erstattet."),
                K("addictedGroups", "Süchtigen-Gruppen", "Mitglieder dieser Streamer.bot-Gruppen zählen auch als süchtig."),
                K("winMessage", "Gewinn", "Bei einem normalen Gewinn gesendet."),
                K("lossMessage", "Verlust", "Bei einem Verlust gesendet."),
                K("jackpotMessage", "Jackpot", "Bei einem Jackpot gesendet."),
                K("freeGameMessage", "Hinweis, einmal je Zuschauer", "Einmal an jeden Zuschauer gesendet, der im Freispiel-Modus spielt."),
                K("freeGameWinMessage", "Gewinn", "Bei einem Gewinn im Freispiel-Modus gesendet."),
                K("freeGameLossMessage", "Verlust", "Bei einem Verlust im Freispiel-Modus gesendet. Nichts wird abgezogen."),
                K("freeGameJackpotMessage", "Jackpot", "Bei einem Jackpot im Freispiel-Modus gesendet."),
                K("freeGameStartMessage", "Gestartet", "Einmal gesendet, wenn der Freispiel-Modus eingeschaltet wird, in den Chat, aus dem der Befehl oder die Einlösung kam. Anders gestartet, etwa per Execute C# Method auf StartFreeGame in einer eigenen Action, geht sie an jede Plattform mit Konto in Streamer.bot, an YouTube nur während ein Stream überwacht wird."),
                K("freeGameEndMessage", "Beendet", "Einmal gesendet, wenn der Freispiel-Modus endet und der Standardeinsatz zurück ist, in den Chat, aus dem der Befehl oder die Einlösung kam. Anders beendet, etwa per Execute C# Method auf EndFreeGame in einer eigenen Action, geht sie an jede Plattform mit Konto in Streamer.bot, an YouTube nur während ein Stream überwacht wird."),
                K("addictedWinMessage", "Gewinn", "Statt der Gewinn-Nachricht an Zuschauer auf der Süchtigen-Liste gesendet."),
                K("addictedJackpotMessage", "Jackpot", "Statt der Jackpot-Nachricht an Zuschauer auf der Süchtigen-Liste gesendet."),
                K("addictedAdded", "Hinzugefügt", "Gesendet, wenn !gambleaddict jemanden auf die Liste setzt."),
                K("addictedRemoved", "Entfernt", "Gesendet, wenn !gambleaddict remove jemanden von der Liste nimmt."),
                K("addictedAlreadyOnList", "Schon auf der Liste", "Gesendet, wenn !gambleaddict jemanden nennt, der schon auf der Liste steht."),
                K("addictedNotOnList", "Nicht auf der Liste", "Gesendet, wenn !gambleaddict remove jemanden nennt, der nicht auf der Liste steht."),
                K("addictedUsage", "Verwendung", "Gesendet, wenn !gambleaddict ohne Namen kommt."),
                K("invalidBetMessage", "Einsatz abgelehnt", "Der Rahmen um die fünf Gründe darunter; {reason} wird durch den zutreffenden ersetzt."),
                K("reasonNegativeAmount", "Grund: kein gültiger Betrag", "Füllt {reason}, wenn der Betrag negativ, keine Zahl, mit Nachkommastellen oder zu groß ist."),
                K("reasonInsufficientFunds", "Grund: nicht genug Punkte", "Füllt {reason}, wenn der Einsatz mehr ist, als der Zuschauer hat."),
                K("reasonBelowMinimum", "Grund: unter dem Minimum", "Füllt {reason}, wenn der Einsatz unter dem Minimum auf der Seite Spiel liegt."),
                K("reasonAboveMaximum", "Grund: über dem Maximum", "Füllt {reason}, wenn der Einsatz über dem Maximum auf der Seite Spiel liegt."),
                K("reasonNoInput", "Grund: kein Betrag", "Füllt {reason}, wenn kein Betrag angegeben wurde: Standardeinsatz ist 0, oder eine Einlösung mit eingegebenem Betrag kam ohne einen."),
                K("globalCooldownMessage", "Alle", "Gesendet, während die Abklingzeit für alle läuft."),
                K("userCooldownMessage", "Pro Zuschauer", "Gesendet, während die eigene Abklingzeit dieses Zuschauers läuft."),
                K("redemptionRefundedMessage", "Erstattet", "Gesendet, wenn eine Einlösung erstattet wird."),
                Tx("Strict", "Streng"),
                Tx("House Edge", "Hausvorteil"),
                Tx("Generous", "Großzügig"),
                Tx("Classic", "Klassisch"),
                Tx("Custom", "Eigene"),
                Tx("Viewer", "Zuschauer"),
                Tx("Subscriber", "Abonnent"),
                Tx("Addicted", "Süchtig"),
                Tx("Reward cost", "Preis der Belohnung"),
                Tx("Typed amount", "Eingegebener Betrag"),
                Tx("Fixed", "Fest"),
                Tx("Free", "Frei"),
                Tx("Results", "Ergebnisse"),
                Tx("Free game", "Freispiel"),
                Tx("Free Game Mode, from the Game page or !SetFreeGamble. While it is on, nobody pays or wins anything.", "Freispiel-Modus, von der Seite Spiel oder !SetFreeGamble. Solange er an ist, zahlt und gewinnt niemand etwas."),
                Tx("How viewers play on Twitch, from the Access page. YouTube and Kick always use !gamble.", "Wie Zuschauer auf Twitch spielen, von der Seite Zugriff. YouTube und Kick nutzen immer !gamble."))
            .Samples("user", "alice", "amount", "2,150", "currentPoints", "12,150", "addictedCut", "50", "target", "bob", "reason", "your bet is below the allowed minimum (10 Points).", "seconds", "12", "min", "10", "max", "9,999,999")
            .Answer("odds", "{\"set\":{\"fairness\":\"classic\"},\"lines\":[{\"text\":\"Classic · A bet of 100 comes back as about 188\",\"big\":true},\"Jackpot 1 %, win 30 %, so a 69 % chance to lose; a win pays ×1.5 to ×2.5, a jackpot 43 times that.\"],\"bar\":[{\"label\":\"Jackpot\",\"value\":1,\"text\":\"1 %\",\"colour\":\"#F59E0B\"},{\"label\":\"Win\",\"value\":30,\"text\":\"30 %\",\"colour\":\"#22C55E\"},{\"label\":\"Loss\",\"value\":69,\"text\":\"69 %\",\"colour\":\"#6B7280\"}]}")
            .Answer("tryRoll", "alice has 12,340 Points and bets 1,000 Points.\nRoll 4,812 of 10,000 · @alice, unlucky! You LOST 1,000 Points. New balance: 11,340 Points.")
            .Log("Chat Games/Logs", "CCG-log*.txt", writeLogKey: "logToFile", columns: new[] { "Player|User", "Platform|Platform", "Trigger|Trigger", "Bet|Bet", "Change|Change", "After|After" }, results: new[] { "WIN", "LOSS", "JACKPOT", "REFUND" }, platforms: new[] { "twitch", "youtube", "kick" }, emptyText: "No gambles logged yet. Every gamble lands here once 'Write a log file per day' is on.")
            .Help(
                H("A gamble",
                    Note("A viewer runs !gamble with a bet, and the bet rolls against the odds on the Game page: jackpot, win or loss. Wins and jackpots are paid on top of the bet; a loss takes it."),
                    Cmd("!gamble", "plays for the Default bet. With a Default bet of 0, viewers always have to name an amount."),
                    Cmd("!gamble 500", "plays for 500, within the minimum and maximum. Also 50%, 10k, 2.5m, 1b, all, half, third, quarter and random."),
                    Cmd("!SetFreeGamble", "moderators: turns Free Game Mode on. !EndFreeGamble turns it off again."),
                    Cmd("!gambleaddict add <user>", "moderators: puts a viewer on the addicted list; remove takes them off.")),
                H("How a gamble is decided",
                    Note("The game rolls 1 to 10,000. A roll within the jackpot chance is a jackpot: the bet times a multiplier between Min × and Max ×, times the Jackpot ×. A roll within the win chance on top of that is a win: the bet times the multiplier. Everything else loses the bet. Twitch subscribers and VIPs can get a boost on wins and jackpots; viewers on the Addicted list get a cut.")),
                H("After a gamble",
                    Note("GetLastGambleResult, run with an Execute C# Method sub-action, hands your own actions the outcome, the amounts and the balances as arguments. The custom triggers CCG: Gamble Win, Gamble Loss, Gamble Jackpot, Free Game Start and Free Game End start your actions at the right moment.")),
                H("Where things are kept",
                    Cmd("configs.json", "everything on these pages, the chat messages included."),
                    Cmd("uiframework.layout.json", "your layout of this window: theme, renamed or hidden pages and fields."),
                    Cmd("Logs\\CCG-log-yyyy-MM-dd.txt", "every gamble and refund, one file per day, while 'Write a log file per day' is on."),
                    Note("All of it sits in Streamer.bot's folder under Chat Games. A damaged file falls back to the .bak beside it and the broken one is kept as .broken.")))
            .About(credits: "Classic Chat Gamble by aaskjer / yBO",
                sections: new[]
                {
                    H("Needs a points system",
                        Note("!gamble plays with the points of a currency system; Twitch channel points work without one. These two are found on their own:"),
                        Link("Currency Core by StreamUP", "https://streamup.tips/product/currency-core"),
                        Link("LOYALTY POINTS by tawmae", "https://tawmae.xyz/loyalty-points"))
                }, links: new[] { Link("Classic Chat Gamble on the Streamer.bot Discord", "https://discord.com/channels/834650675224248362/1446874050310836396/1446874050310836396"), Link("aaskjer on Twitch", "https://twitch.tv/aaskjer") })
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
            S("fairness", "classic", page: "game", label: "Preset", help: "One slider for the odds, from Strict, where the house wins and points drain away, to Classic, the default with rare, huge jackpots where points grow fast. A stop fills in the five numbers below; nothing is saved until you save. Custom is where the slider goes when the numbers are your own.", kind: "slider", section: "Fairness", options: new[] { "strict|Strict", "houseEdge|House Edge", "fair|Fair", "generous|Generous", "classic|Classic", "custom|Custom" }, transient: true, live: true),
            S("presetNote", null, page: "game", help: "A stop of the slider sets the jackpot and win chance, the jackpot multiplier and the win multiplier range in one go. The game only ever reads those five numbers, so you can still fine-tune them: the slider then shows Custom, or the stop they match.", kind: "note", section: "Fairness"),
            S("jackpotPercent", 1.0, page: "game", label: "Jackpot chance", help: "Chance in percent, from 0 (never) to 100 (always), that a gamble hits the jackpot. Keep it small so jackpots stay rare: '1' is 1 in 100.", kind: "percent", section: "Fairness", min: 0.0, max: 100.0, aliases: new[] { "JackpotPercent" }),
            S("jackpotMultiplier", 43, page: "game", label: "Jackpot ×", help: "Multiplier stacked on top of the win roll when a jackpot hits. With '43', a 2× roll pays 2 × 43 = 86 times the bet.", section: "Fairness", min: 1.0, aliases: new[] { "JackpotMultiplier" }),
            S("winPercent", 30.0, page: "game", label: "Win chance", help: "Chance in percent that a gamble is a normal win, on top of the jackpot chance. Jackpot '1' and Win '30' leave a 69 % chance to lose.", kind: "percent", section: "Fairness", min: 0.0, max: 100.0, aliases: new[] { "WinPercent" }),
            S("rndMin", 1.5, page: "game", label: "Min ×", help: "The smallest win multiplier. Every win rolls a multiplier between Min and Max, and a jackpot stacks on that roll.", kind: "double", section: "Fairness", min: 0.0, aliases: new[] { "RndMin" }),
            S("rndMax", 2.5, page: "game", label: "Max ×", help: "The largest win multiplier.", kind: "double", section: "Fairness", min: 0.0, aliases: new[] { "RndMax" }),
            S("odds", null, page: "game", label: "What really comes out", help: "The chance of a jackpot, a win and a loss, and what a bet of 100 comes back as on average, from the five numbers as they stand, for a viewer without Subscriber/VIP boost or Addicted cut.", kind: "action", section: "Fairness", live: true, panel: true, auto: true),
            S("defaultBet", 1234, page: "game", label: "Default bet", help: "The bet for a plain !gamble with no amount. 0 means viewers always have to name one. Viewers can also bet a number, a percentage, shorthand like 10k, or all, half, third, quarter and random.", section: "Bets and points", min: 0.0, aliases: new[] { "DefaultBet" }),
            S("minBet", 0, page: "game", label: "Minimum (0 = none)", help: "The smallest bet allowed. 0 turns the limit off. Also applies to channel points in 'Typed amount' and 'Fixed' mode.", section: "Bets and points", min: 0.0, aliases: new[] { "MinBet" }),
            S("maxBet", 9999999, page: "game", label: "Maximum (0 = none)", help: "The largest bet allowed. 0 turns the limit off. Also applies to channel points in 'Typed amount' and 'Fixed' mode.", section: "Bets and points", min: 0.0, aliases: new[] { "MaxBet" }),
            S("freeGame", false, page: "game", label: "Free Game Mode", help: "Nobody pays or wins points, channel point redemptions included, and chat gets the Free game messages. !SetFreeGamble and !EndFreeGamble switch it from chat, the same as this switch; the Default bet stays as it is.", section: "Bets and points", aliases: new[] { "FreeGameActive" }),
            S("previousDefaultBet", 0, page: "game", help: "A Default bet that !SetFreeGamble set to 0 before 25.2.2, brought back by !EndFreeGamble.", section: "Bets and points", min: 0.0, hidden: true, aliases: new[] { "PreviousDefaultBet" }),
            S("pointsVariable", "points", page: "game", label: "Points variable", help: "The variable your points live in. Currency Core by StreamUP and LOYALTY POINTS by tawmae are found on their own; only change this for a points system of your own.", section: "Bets and points", aliases: new[] { "PointsVar" }),
            S("pointsName", "Points", page: "game", label: "Shown in chat as", help: "The name {pointsName} puts in chat, like 'Coins' or 'Gems'. Currency Core and LOYALTY POINTS bring their own name, which is used instead.", section: "Bets and points", aliases: new[] { "PointsName" }),
            S("subscriberBoostEnabled", false, page: "game", label: "Subscriber boost", help: "Gives Twitch subscribers a bigger payout on wins and jackpots. Twitch only: on YouTube and Kick the game doesn't check for subscribers.", section: "Payouts", aliases: new[] { "SubscriberBoostEnabled" }, twitchOnly: true),
            S("vipBoostEnabled", false, page: "game", label: "VIP boost", help: "Gives Twitch VIPs a bigger payout on wins and jackpots. Twitch only: on YouTube and Kick the game doesn't check for VIPs.", section: "Payouts", aliases: new[] { "VipBoostEnabled" }, twitchOnly: true),
            S("subscriberBoostPercent", 10.0, page: "game", label: "Subscriber boost", help: "How much bigger a subscriber's win is: '10' turns 100 into 110. Adds up with the VIP boost for someone who is both.", kind: "double", section: "Payouts", min: 0.0, unit: "%", requires: "subscriberBoostEnabled", aliases: new[] { "SubscriberBoostPercent" }),
            S("vipBoostPercent", 20.0, page: "game", label: "VIP boost", help: "How much bigger a VIP's win is: '20' turns 100 into 120. Adds up with the Subscriber boost for someone who is both.", kind: "double", section: "Payouts", min: 0.0, unit: "%", requires: "vipBoostEnabled", aliases: new[] { "VipBoostPercent" }),
            S("addictedPayoutCut", 50, page: "game", label: "Addicted cut", help: "How much of an addicted viewer's win is cut, from 0 (nothing) to 100 (all of it). Applied last, so it cuts a boosted win too - part of the boost is kept. Who counts as addicted is set on the Access page.", kind: "percent", section: "Payouts", min: 0.0, max: 100.0, aliases: new[] { "AddictedPayoutCutPercent" }),
            S("tryBet", 1000, page: "game", label: "Bet to try", help: "A bet to try the odds and messages with. It isn't saved.", section: "Try a bet", min: 1.0, transient: true, row: "try"),
            S("tryRole", "viewer", page: "game", label: "Play as", help: "Who plays: boosts and the Addicted cut change what a win pays.", kind: "options", section: "Try a bet", options: new[] { "viewer|Viewer", "subscriber|Subscriber", "vip|VIP", "addicted|Addicted" }, transient: true, row: "try"),
            S("tryRoll", null, page: "game", label: "Roll", help: "Plays one gamble with the settings as they stand on this page, saved or not, and shows the roll and the message chat would get. Nothing is sent and nothing is saved.", kind: "action", section: "Try a bet", live: true, panel: true),
            // ---- access ----
            S("platformsNote", null, page: "access", help: "Twitch, YouTube and Kick all play, and every reply goes to the chat the command or redemption came from. To leave a platform out, untick it on the !gamble command in Streamer.bot, for example 'Kick Message'.", kind: "note", section: "Platforms"),
            S("isChannelPointsTrigger", false, page: "access", label: "Channel points start a gamble", help: "On Twitch, a redemption of the reward below plays instead of !gamble, which is then off on Twitch. Redemptions only come from Twitch, so on YouTube and Kick viewers keep playing with !gamble.", section: "Channel points (Twitch)", aliases: new[] { "IsChannelPointsTrigger" }, twitchOnly: true),
            S("rewardId", "", page: "access", label: "Reward ID", help: "The ID of the channel point reward that starts a gamble. Other rewards are ignored; without one, no redemption starts a gamble. https://ayrtonalexis.com/reward_checker/reward_check.html lists your rewards with their IDs.", section: "Channel points (Twitch)", requires: "isChannelPointsTrigger", aliases: new[] { "TargetRewardId" }),
            S("cpBetMode", "cost", page: "access", label: "What is bet", help: "Reward cost: the reward's price is the bet, so viewers don't type anything; a loss doesn't touch their points, a win is paid in points. Typed amount: viewers type a bet into the reward, paid from their own points, checked against their balance; without enough points the redemption is refunded. Fixed: every redemption bets the fixed amount below, the price and the text are ignored, a loss doesn't touch the viewer's points. Free: nothing is won or lost. Minimum and Maximum bet apply to Typed amount and Fixed.", kind: "options", section: "Channel points (Twitch)", options: new[] { "cost|Reward cost", "input|Typed amount", "fixed|Fixed", "free|Free" }, requires: "isChannelPointsTrigger", aliases: new[] { "CPBetMode" }),
            S("fixedBetAmount", 0, page: "access", label: "Fixed bet", help: "What every redemption bets in Fixed mode. Must be more than 0.", section: "Channel points (Twitch)", min: 0.0, showWhen: "cpBetMode=fixed", aliases: new[] { "FixedBetAmount" }),
            S("refundFailedRedemptions", true, page: "access", label: "Refund redemptions that don't end in a gamble", help: "Viewer blocked, cooldown running or a bet that doesn't work: the redemption is cancelled and the channel points go back. Only works while the redemption is still queued - a reward that skips the request queue can't be refunded.", section: "Channel points (Twitch)", requires: "isChannelPointsTrigger", aliases: new[] { "RefundFailedRedemptions" }),
            S("globalCooldown", 0, page: "access", label: "Everyone", help: "How long everyone waits after any gamble, in seconds. 0 turns it off. Saving writes it onto the !gamble command. A channel point redemption during the cooldown is refunded; redemptions keep a clock of their own, so they don't hold up !gamble on YouTube or Kick, nor the other way round.", section: "Cooldowns", min: 0.0, aliases: new[] { "CooldownGlobalSeconds" }),
            S("userCooldown", 0, page: "access", label: "Per viewer", help: "How long one viewer waits before their next gamble, in seconds. 0 turns it off. Saving writes it onto the !gamble command. A channel point redemption during the cooldown is refunded.", section: "Cooldowns", min: 0.0, aliases: new[] { "CooldownUserSeconds" }),
            S("cooldownNote", null, page: "access", help: "What chat is told while a cooldown runs is on the Messages page, under Cooldown.", kind: "note", section: "Cooldowns"),
            S("blockedUsers", "", page: "access", label: "Blocked viewers", help: "Viewers who can't play. A name or a platform user ID - with the ID, a name change doesn't get around it.", section: "Who may not play", aliases: new[] { "BlockedUsers" }),
            S("blockedGroups", "", page: "access", label: "Blocked groups", help: "Streamer.bot user groups whose members can't play. Names must match the groups exactly.", section: "Who may not play", aliases: new[] { "BlockedGroups" }),
            S("addictedUsers", "", page: "access", label: "Addicted viewers", help: "Their wins are cut by the Addicted cut on the Game page, and they get the Addicted messages. !gambleaddict adds and removes them from chat too.", section: "Addicted", aliases: new[] { "AddictedUsers" }),
            S("addictedGroups", "", page: "access", label: "Addicted groups", help: "Members of these Streamer.bot groups count as addicted too.", section: "Addicted", aliases: new[] { "AddictedGroups" }),
            // ---- log ----
            S("logToFile", true, page: "log", label: "Write a log file per day", help: "Writes every gamble and refund - win, loss, jackpot - with the bet and the balance to a dated 'CCG-log-yyyy-MM-dd.txt' in the Logs folder, one file per day.", aliases: new[] { "LogToFile" }),
            // ---- messages ----
            Msg("Results", "winMessage", "@{user}, WINS! 🎉 You got {amount} {pointsName}! New balance: {currentPoints} {pointsName}.", "Win", "Sent on a normal win.", new[] { "user", "amount", "pointsName", "currentPoints" }, alias: "WinMessage"),
            Msg("Results", "lossMessage", "@{user}, unlucky! You LOST {amount} {pointsName}. New balance: {currentPoints} {pointsName}.", "Loss", "Sent on a loss.", new[] { "user", "amount", "pointsName", "currentPoints" }, alias: "LossMessage"),
            Msg("Results", "jackpotMessage", "🎰 J A C K P O T 🎰 @{user} you WON the JACKPOT of: {amount} {pointsName}! New balance: {currentPoints} {pointsName}.", "Jackpot", "Sent on a jackpot.", new[] { "user", "amount", "pointsName", "currentPoints" }, alias: "JackpotMessage"),
            Msg("Free game", "freeGameMessage", "@{user}, gamble runs in 'Free Mode'! Enjoy playing without spending any {pointsName}.", "Notice, once per viewer", "Sent once to each viewer who plays while Free Game Mode is on.", new[] { "user", "pointsName" }, alias: "FreeGameMessage"),
            Msg("Free game", "freeGameWinMessage", "🎉 @{user}, you WON! Lucky you! 🎉", "Win", "Sent on a win while Free Game Mode is on.", new[] { "user" }, alias: "FreeGameWinMessage"),
            Msg("Free game", "freeGameLossMessage", "@{user}, unlucky! Luckily it's Free Mode, so you lost nothing. 🍀", "Loss", "Sent on a loss while Free Game Mode is on. Nothing is taken.", new[] { "user", "pointsName" }, alias: "FreeGameLossMessage"),
            Msg("Free game", "freeGameJackpotMessage", "🎰 J A C K P O T 🎰 @{user}, you hit the JACKPOT! Incredible! 🎰", "Jackpot", "Sent on a jackpot while Free Game Mode is on.", new[] { "user" }, alias: "FreeGameJackpotMessage"),
            Msg("Free game", "freeGameStartMessage", "🎲 Free Gamble Mode is now ACTIVE! Gamble for free — no points needed!", "Started", "Sent once when Free Game Mode is turned on, in the chat the command or redemption came from. Started any other way, say by an Execute C# Method on StartFreeGame in an action of your own, it goes to every platform with an account in Streamer.bot - to YouTube only while a broadcast is monitored.", new string[0], alias: "FreeGameStartMessage"),
            Msg("Free game", "freeGameEndMessage", "⏹️ Free Gamble Mode has ended. Normal betting is back, time to waste points!", "Ended", "Sent once when Free Game Mode ends and the Default bet is back, in the chat the command or redemption came from. Ended any other way, say by an Execute C# Method on EndFreeGame in an action of your own, it goes to every platform with an account in Streamer.bot - to YouTube only while a broadcast is monitored.", new string[0], alias: "FreeGameEndMessage"),
            Msg("Addicted", "addictedWinMessage", "@{user}, WINS! 🎉 You got {amount} {pointsName}! -- Addiction Fee: your win was cut by {addictedCut}% -- New balance: {currentPoints} {pointsName}.", "Win", "Sent instead of the Win message to viewers on the Addicted list.", new[] { "user", "amount", "pointsName", "currentPoints", "addictedCut" }, alias: "AddictedWinMessage"),
            Msg("Addicted", "addictedJackpotMessage", "🎰 J A C K P O T 🎰 @{user} you WON the JACKPOT of: {amount} {pointsName}! -- Addiction Fee: your win was cut by {addictedCut}% -- New balance: {currentPoints} {pointsName}.", "Jackpot", "Sent instead of the Jackpot message to viewers on the Addicted list.", new[] { "user", "amount", "pointsName", "currentPoints", "addictedCut" }, alias: "AddictedJackpotMessage"),
            Msg("Addicted", "addictedAdded", "@{user}, {target} has been added to the addicted list.", "Added", "Sent when !gambleaddict puts someone on the list.", new[] { "user", "target" }, alias: "AddictedAdded"),
            Msg("Addicted", "addictedRemoved", "@{user}, {target} has been removed from the addicted list.", "Removed", "Sent when !gambleaddict remove takes someone off the list.", new[] { "user", "target" }, alias: "AddictedRemoved"),
            Msg("Addicted", "addictedAlreadyOnList", "@{user}, {target} is already on the addicted list.", "Already on the list", "Sent when !gambleaddict names someone who is already on the list.", new[] { "user", "target" }, alias: "AddictedAlreadyOnList"),
            Msg("Addicted", "addictedNotOnList", "@{user}, {target} is not on the addicted list.", "Not on the list", "Sent when !gambleaddict remove names someone who isn't on the list.", new[] { "user", "target" }, alias: "AddictedNotOnList"),
            Msg("Addicted", "addictedUsage", "@{user}, usage: !gambleaddict add <user> or !gambleaddict remove <user>", "Usage", "Sent when !gambleaddict comes without a name.", new[] { "user" }, alias: "AddictedUsage"),
            Msg("Bets", "invalidBetMessage", "❌ @{user}, {reason}", "Bet refused", "The frame around the five reasons below; {reason} is replaced by whichever one applies.", new[] { "user", "reason" }, alias: "InvalidBetMessage"),
            Msg("Bets", "reasonNegativeAmount", "that's not a valid amount: no decimals, nothing negative and nothing too large.", "Reason: not a valid amount", "Fills {reason} when the amount is negative, not a number, has decimals, or is too large.", new string[0], alias: "ReasonNegativeAmount"),
            Msg("Bets", "reasonInsufficientFunds", "you don't have enough {pointsName}.", "Reason: not enough points", "Fills {reason} when the bet is more than the viewer has.", new[] { "pointsName" }, alias: "ReasonInsufficientFunds"),
            Msg("Bets", "reasonBelowMinimum", "your bet is below the allowed minimum ({min} {pointsName}).", "Reason: below the minimum", "Fills {reason} when the bet is below the minimum on the Game page.", new[] { "min", "pointsName" }, alias: "ReasonBelowMinimum"),
            Msg("Bets", "reasonAboveMaximum", "your bet is above the allowed maximum ({max} {pointsName}).", "Reason: above the maximum", "Fills {reason} when the bet is above the maximum on the Game page.", new[] { "max", "pointsName" }, alias: "ReasonAboveMaximum"),
            Msg("Bets", "reasonNoInput", "please name an amount, or ask the streamer to set a Default bet.", "Reason: no amount", "Fills {reason} when no amount was given: Default bet is 0, or a Typed amount redemption came without one.", new string[0], alias: "ReasonNoInput"),
            Msg("Cooldown", "globalCooldownMessage", "Please wait '{seconds}' seconds before trying again ⏳", "Everyone", "Sent while the cooldown for everyone runs.", new[] { "seconds", "user" }, alias: "GlobalMessage"),
            Msg("Cooldown", "userCooldownMessage", "@{user}, please wait '{seconds}' seconds before trying again ⏳", "Per viewer", "Sent while this viewer's own cooldown runs.", new[] { "user", "seconds" }, alias: "UserMessage"),
            Msg("Channel points", "redemptionRefundedMessage", "↩️ @{user}, your channel point redemption was refunded.", "Refunded", "Sent when a redemption is refunded.", new[] { "user" }, alias: "RedemptionRefunded"),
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
