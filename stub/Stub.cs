using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Globalization;
using System.Collections.Generic;
using System.Collections.Concurrent;
using Newtonsoft.Json.Linq;

// UIFramework for streamer.bot: the settings action of a host. The same file for every project.
//
// This is the whole action. It compiles with no reference beyond what Streamer.bot gives every action, loads
// UIFramework.dll at run time and hands it the schema (the settings and the window, asked from the game action
// through uiframework.request = describe) and a Host object the DLL talks back to. Everything the window needs
// from the game (a Try button's answer, a check before saving, work after it, the log) goes back to the game
// action the same way, so this file never changes per project: UiHost.Handle in the game answers.
//
// To use it: paste this file as an action's Execute Code, put the name of the game action into GameActionName
// (and its id into GameActionId where the game ships as an import), and trigger the action however you like. No
// references to add: the dialogs are Win32 message boxes.

public class CPHInline
{
    // ==== The one line to fill in: the action that holds the game and answers the settings window. ====
    private const string GameActionName = "Demo Game";
    // Its id in Streamer.bot, where the game ships as an import: an import keeps an action's id, so the settings
    // open also after someone renamed the action. Empty, or an id no action has: it is found by its name.
    // Several ids, with commas between them, where more than one action of the project answers the window (each
    // carries the host block): the first that is there and switched on is asked, so the settings still open
    // after one of them was deleted or disabled.
    private const string GameActionId = "";

    // Known once the game has described itself: the log prefix the window asked for, the settings file, the
    // window declaration (the generic host reads its log folder and cooldowns from it).
    private static string LogPrefix = "[" + GameActionName + "/Settings]";
    private static string SettingsPath;
    private static JObject Window = new JObject();

    private void ReadSchema(string schemaJson)
    {
        var schema = JObject.Parse(schemaJson);
        Window = schema["window"] as JObject ?? new JObject();
        string file = (string)schema["settingsFile"];
        if (string.IsNullOrWhiteSpace(file))
            throw new InvalidOperationException("The action '" + GameName + "' names no settings file (UiHost.Handle's settingsFile).");
        SettingsPath = Path.IsPathRooted(file) ? file : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file);
        // One prefix from the first line to the last: the one the window declares, else the game action's name. The
        // DLL takes it from Host.WindowLogPrefix, so its lines read the same.
        LogPrefix = (string)Window["logPrefix"] ?? "[" + GameActionName + "/Settings]";
    }

    // ================================================================================================
    // HOST: what the DLL calls back. Every answer comes from the game action, asked on Streamer.bot's thread.
    // ================================================================================================

    public sealed class Host
    {
        private readonly CPHInline _owner;
        public Host(CPHInline owner) { _owner = owner; }

        public void Log(string level, string message)
        {
            if (level == "error") _owner.CPH.LogError(message);
            else if (level == "warn") _owner.CPH.LogWarn(message);
            else _owner.CPH.LogInfo(message);
        }

        // The cooldowns the window declares are set here; the game then hears of the save.
        public void OnSaved(string settingsJson)
        {
            var settings = JObject.Parse(settingsJson);
            _owner.RunOnBot(() =>
            {
                // Each command on its own: one that fails (a command deleted since, a value out of range) leaves the
                // others set, and the game hears of the save whatever happened here.
                try
                {
                    foreach (var cooldown in Window["cooldowns"] as JArray ?? new JArray())
                    {
                        try
                        {
                            string command = _owner.CommandId((string)cooldown["command"]), global = (string)cooldown["global"], user = (string)cooldown["user"];
                            if (string.IsNullOrEmpty(command)) continue;
                            int? seconds;
                            if (!string.IsNullOrEmpty(global))
                            {
                                if ((seconds = Seconds(settings, global, _owner)) != null) _owner.CPH.CommandSetGlobalCooldownDuration(command, seconds.Value);
                                else _owner.CPH.LogWarn(LogPrefix + " The window names '" + global + "' for a cooldown, but the settings have no such number; that cooldown was left as it is.");
                            }
                            if (!string.IsNullOrEmpty(user))
                            {
                                if ((seconds = Seconds(settings, user, _owner)) != null) _owner.CPH.CommandSetUserCooldownDuration(command, seconds.Value);
                                else _owner.CPH.LogWarn(LogPrefix + " The window names '" + user + "' for a cooldown, but the settings have no such number; that cooldown was left as it is.");
                            }
                        }
                        catch (Exception ex) { _owner.CPH.LogError(LogPrefix + " A cooldown could not be set: " + ex.Message); }
                    }
                }
                finally { _owner.TellSaved(settingsJson); }
            }, false);
        }

        // A cooldown in whole seconds: a number of the settings, at least 0 and at most a day (a longer one is set to a
        // day, and the log says so); null when the key is missing or not a number, so a misnamed key never zeroes a cooldown.
        private static int? Seconds(JObject settings, string key, CPHInline owner)
        {
            var token = settings[key];
            if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float)) return null;
            double value = (double)token;
            if (value > 86400)
                owner.CPH.LogWarn(LogPrefix + " The cooldown '" + key + "' is " + Math.Round(value) + " seconds; it is set to a day (86400), the longest the settings action sets.");
            return (int)Math.Max(0, Math.Min(86400, Math.Round(value)));
        }

        /// <summary>The prefix of this window's log lines, for the DLL's own.</summary>
        public string WindowLogPrefix() => LogPrefix;

        // No answer is not "done", "no problems" or "no rows": the window gets a marker and says so (a Try button and a
        // table in the colour of a failure, a save by asking before it saves unchecked).
        public string Test(string name, string settingsJson) => _owner.AskGame("test", name, settingsJson, NoAnswer);
        public string Validate(string settingsJson) => _owner.AskGame("validate", null, settingsJson, NoAnswer);
        public string ReadTable(string key) => _owner.AskGame("table", key, null, NoAnswer);
        public string EmoteSources() => _owner.AskGame("emotes", null, null);

        // Streamer.bot's user groups, for the window's group fields to suggest: a JSON array of their names, read on
        // Streamer.bot's thread like everything of CPH. Null when they cannot be read; the fields then suggest none.
        public string Groups()
        {
            List<string> groups = null;
            try { _owner.RunOnBot(() => groups = _owner.CPH.GetGroups(), true); }
            catch (Exception ex)
            {
                _owner.CPH.LogWarn(LogPrefix + " Streamer.bot's groups could not be read for the window: " + ex.Message);
                return null;
            }
            return JArray.FromObject(groups ?? new List<string>()).ToString(Newtonsoft.Json.Formatting.None);
        }

        // The options of a dropdown that takes them from the game (optionsFrom), with the window's current values.
        public string Options(string key, string settingsJson) => _owner.AskGame("options", key, settingsJson);

        // A persisted global of Streamer.bot, for a setting the game keeps there instead of in the settings file (a
        // token another action reads): read and written on Streamer.bot's thread like everything of CPH. Its value is
        // a secret and never logged.
        public string GetGlobal(string name)
        {
            string value = null;
            try { _owner.RunOnBot(() => value = _owner.CPH.GetGlobalVar<string>(name, true), true); }
            catch (Exception ex)
            {
                _owner.CPH.LogWarn(LogPrefix + " The global '" + name + "' could not be read for the window: " + ex.Message);
                return null;
            }
            return value;
        }

        public void SetGlobal(string name, string value)
        {
            _owner.RunOnBot(() =>
            {
                try
                {
                    if (string.IsNullOrEmpty(value)) _owner.CPH.UnsetGlobalVar(name, true);
                    else _owner.CPH.SetGlobalVar(name, value, true);
                }
                catch (Exception ex) { _owner.CPH.LogError(LogPrefix + " The global '" + name + "' could not be written: " + ex.Message); }
            }, false);
        }

        // The actions the window watches, by their ids with commas between them: whether Streamer.bot has each and
        // whether it is enabled, and what it is called now. The window asks about once a second while it is open, so
        // nothing is logged here: what fails once is asked again in a moment.
        public string ActionStates(string ids)
        {
            var states = new JObject();
            try
            {
                _owner.RunOnBot(() =>
                {
                    var actions = _owner.CPH.GetActions();
                    foreach (string wanted in (ids ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string key = wanted.Trim();
                        var state = new JObject { ["state"] = "missing" };
                        Guid id;
                        if (Guid.TryParse(key, out id) && actions != null)
                            foreach (var action in actions)
                                if (action != null && action.Id == id)
                                {
                                    state["state"] = action.Enabled ? "on" : "off";
                                    state["name"] = action.Name;
                                    break;
                                }
                        states[key] = state;
                    }
                }, true);
            }
            catch (Exception) { return null; }
            return states.ToString(Newtonsoft.Json.Formatting.None);
        }

        // Enables or disables an action, for a switch of the window that sets one.
        public void SetAction(string id, bool enabled)
        {
            _owner.RunOnBot(() =>
            {
                try
                {
                    if (enabled) _owner.CPH.EnableActionById(id);
                    else _owner.CPH.DisableActionById(id);
                }
                catch (Exception ex) { _owner.CPH.LogError(LogPrefix + " The action " + id + " could not be " + (enabled ? "enabled" : "disabled") + ": " + ex.Message); }
            }, false);
        }

        // The log as the window declares it: every file matching the pattern in the folder, oldest file first.
        public IEnumerable<string> ReadLogLines()
        {
            var log = Window["log"] as JObject;
            string folder = (string)log?["folder"], files = (string)log?["files"];
            if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(files))
                return null;
            if (!Path.IsPathRooted(folder)) folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, folder);
            if (!Directory.Exists(folder))
                return new string[0];
            return Directory.GetFiles(folder, files).OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .SelectMany(ReadLinesSafe).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        }

        // Shared with whoever writes: the game holds today's file open while a round runs, and File.ReadAllLines asks
        // for a file nobody writes to, so today's lines were missing just then.
        private static IEnumerable<string> ReadLinesSafe(string file)
        {
            try
            {
                var lines = new List<string>();
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null) lines.Add(line);
                }
                return lines;
            }
            catch (Exception) { return new string[0]; }
        }
    }

    /// <summary>Tells the game of a save, from the queue, where nobody waits for the answer. A request that found
    /// another one still running (TimeoutException) is sent again, three times in all; what still fails goes to the log
    /// and into a note beside the window: the game goes on with what it set up from the settings before (an overlay, a
    /// timed action) until it hears of a save.</summary>
    private void TellSaved(string settingsJson)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                // UiHost.Handle answers "saved" too: a game action that ran without answering did not hear of it, and
                // another run would not answer either.
                if (AskGameNow("saved", null, settingsJson) == null)
                    throw new InvalidOperationException("the action '" + GameName + "' ran but did not answer.");
                return;
            }
            catch (TimeoutException ex) when (attempt < 3)
            {
                CPH.LogWarn(LogPrefix + " The game has not heard of the save yet (" + ex.Message + "); telling it again.");
            }
            catch (Exception ex)
            {
                CPH.LogError(LogPrefix + " The game did not hear of the save: " + ex.Message);
                _tell("The settings are saved, but the action '" + GameName + "' did not hear of it:\n\n" + ex.Message +
                    "\n\nWhat the game set up from the settings before (an overlay, a timed action) stays so until it hears of a save. Save once more, or restart Streamer.bot.");
                return;
            }
        }
    }

    // A note that does not wait for its OK: the pump goes on serving the window meanwhile.
    private static Action<string> _tell = text =>
    {
        var thread = new Thread(() =>
        {
            try { MessageBoxW(IntPtr.Zero, text, FrameworkName, MbOk | MbIconWarning | 0x10000 /* MB_SETFOREGROUND */ | 0x40000 /* MB_TOPMOST */); }
            catch (Exception) { }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    };

    // ================================================================================================
    // JOBS: the window runs on its own thread; anything that needs CPH is queued here and run by Pump,
    // which the DLL calls every 100 ms on Streamer.bot's thread while the window is open, and once after.
    // ================================================================================================

    private readonly ConcurrentQueue<Action> _jobs = new ConcurrentQueue<Action>();
    private int _botThread;

    private void Enqueue(Action job) => _jobs.Enqueue(job);

    private void Pump()
    {
        while (_jobs.TryDequeue(out var job))
        {
            try { job(); }
            catch (Exception ex) { CPH.LogError(LogPrefix + " A queued step failed: " + ex.Message); }
        }
    }

    /// <summary>Runs a job on Streamer.bot's thread: at once when this is that thread, else through the queue.
    /// With <paramref name="wait"/> the call blocks until the job ran and rethrows what it threw: five seconds for it to
    /// start, thirty more once it has started, and thirty from each time the game says it is still working on the
    /// request (UiHost.StillWorking: an import that takes long on purpose). A job that runs longer keeps running, but the
    /// window stops waiting for it and goes on as with no answer, so a game handler that hangs never freezes the window.</summary>
    private void RunOnBot(Action job, bool wait)
    {
        if (Thread.CurrentThread.ManagedThreadId == _botThread) { job(); return; }
        if (!wait) { Enqueue(job); return; }
        var done = new ManualResetEventSlim(false);
        Exception failure = null;
        int state = 0;   // 0 waiting, 1 running, 2 given up: a request the window stopped waiting for is not run late
        Enqueue(() =>
        {
            if (Interlocked.CompareExchange(ref state, 1, 0) != 0) return;
            try { job(); } catch (Exception ex) { failure = ex; } finally { done.Set(); }
        });
        if (!done.Wait(_toStart))
        {
            if (Interlocked.CompareExchange(ref state, 2, 0) == 0)
                throw new TimeoutException("the action '" + GameName + "' did not answer within five seconds.");
            // It has started: its answer is on the way, unless the game's handler hangs. One that says it still works
            // gets its time again from then.
            var until = DateTime.UtcNow + _toFinish;
            while (!done.Wait(Left(until)))
            {
                var beat = LastBeat();
                if (beat == null || beat.Value + _toFinish <= DateTime.UtcNow)
                    throw new TimeoutException("the action '" + GameName + "' " + (beat == null ? "started but did not finish within 30 seconds" : "said it was still working, then nothing more for 30 seconds") + "; its answer is not used.");
                until = beat.Value + _toFinish;
            }
        }
        if (failure != null) throw failure;
    }

    // How long a request may take to start, and to finish once started (or since the game last said it still works).
    private static TimeSpan _toStart = TimeSpan.FromSeconds(5), _toFinish = TimeSpan.FromSeconds(30);

    private static TimeSpan Left(DateTime until)
    {
        var left = until - DateTime.UtcNow;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    // Where the request being answered now keeps the time the game last said it still works on it: this AppDomain's
    // data under UiHost.WorkingKey of its variable (the host block writes it there; a global would only fill
    // Streamer.bot's variables).
    private static string _beatKey;

    private static DateTime? LastBeat()
    {
        try
        {
            string key = Volatile.Read(ref _beatKey);
            return key != null && AppDomain.CurrentDomain.GetData(key) is long ticks ? new DateTime(ticks, DateTimeKind.Utc) : (DateTime?)null;
        }
        catch (Exception) { return null; }
    }

    // The game answers the window's requests through non-persistent globals. Streamer.bot keeps its globals in
    // LiteDB, which refuses some characters in a name (brackets, a trailing space): the variable takes the
    // action's name with those replaced. The game's UiSchema.Var and UiHost.AnswerVar build the same names.
    // The same cleaning as UiSchema.Clean in the host block, without Regex: letters, digits, space, dot and dash stay.
    private static string Clean(string actionName)
    {
        var chars = (actionName ?? "").Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_' && chars[i] != ' ' && chars[i] != '.' && chars[i] != '-') chars[i] = '_';
        return new string(chars);
    }
    public static string SchemaVar(string actionName) => "uiframework.schema." + Clean(actionName);
    public static string AnswerVar(string actionName) => "uiframework.answer." + Clean(actionName);

    /// <summary>The id of a command the window names: as its id, as its text ("!roll") or as its name in Streamer.bot
    /// (the first enabled or not, case ignored). Null, with a warning, when there is no such command.</summary>
    private string CommandId(string command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        Guid id;
        if (Guid.TryParse(command, out id)) return command;
        foreach (var known in CPH.GetCommands() ?? new List<Streamer.bot.Plugin.Interface.Model.CommandData>())
        {
            if (string.Equals(known.Name, command, StringComparison.OrdinalIgnoreCase)) return known.Id.ToString();
            if (known.Commands != null && known.Commands.Any(text => string.Equals(text, command, StringComparison.OrdinalIgnoreCase))) return known.Id.ToString();
        }
        CPH.LogWarn(LogPrefix + " There is no command '" + command + "' in this Streamer.bot; its cooldowns were not set.");
        return null;
    }

    // One request to the game at a time: its arguments and its answer variable are the game's, and two runs whose
    // pumps overlap (a window closed and opened again quickly) must not mix them. A request that has hung inside the
    // game action for 35 seconds without saying it still works holds nobody up: its arguments were read long ago, so
    // the requests after it go on behind a new gate (a run taking over a window whose game never answered, a window
    // opened again meanwhile).
    private sealed class Gate { public long Since; }
    private static Gate _askGate = new Gate();

    /// <summary>Sends a request to the game action on Streamer.bot's thread and returns its answer, "" for an empty
    /// one, null when the game did not answer.</summary>
    private string AskGameNow(string request, string name, string values)
    {
        var deadline = DateTime.UtcNow.AddSeconds(35);
        while (true)
        {
            var gate = Volatile.Read(ref _askGate);
            if (Monitor.TryEnter(gate, TimeSpan.FromSeconds(1)))
            {
                try
                {
                    if (!ReferenceEquals(gate, Volatile.Read(ref _askGate))) continue;   // replaced meanwhile: the new one
                    Interlocked.Exchange(ref gate.Since, DateTime.UtcNow.Ticks);
                    return AskGameLocked(request, name, values);
                }
                finally
                {
                    Interlocked.Exchange(ref gate.Since, 0);
                    Monitor.Exit(gate);
                }
            }
            long since = Interlocked.Read(ref gate.Since);
            // One the game says it still works on (UiHost.StillWorking: an import) has not hung: it counts from the last
            // time it said so. The beat looked for is the holder's, the request asked last.
            var beat = LastBeat();
            if (since != 0 && beat != null && beat.Value.Ticks > since) since = beat.Value.Ticks;
            if (since != 0 && DateTime.UtcNow.Ticks - since > TimeSpan.FromSeconds(35).Ticks)
                Interlocked.CompareExchange(ref _askGate, new Gate(), gate);
            else if (DateTime.UtcNow >= deadline)
                throw new TimeoutException("another request to the action '" + GameName + "' has not finished.");
        }
    }

    private string AskGameLocked(string request, string name, string values)
    {
        // A variable of its own for every request: a request that hung and answers late writes into its own, not into
        // the one the next request reads.
        string var = (request == "describe" ? SchemaVar(GameActionName) : AnswerVar(GameActionName)) + "." + Guid.NewGuid().ToString("N");
        // Before anything is set: what is set below is unset in the finally, which this check is not inside.
        FindGame();
        // Streamer.bot reads a global set to "" back as null: only a variable still holding Pending was never answered into.
        CPH.SetGlobalVar(var, Pending, false);
        CPH.SetArgument("uiframework.request", request);
        CPH.SetArgument("uiframework.name", name ?? "");
        CPH.SetArgument("uiframework.values", values ?? "");
        CPH.SetArgument("uiframework.var", var);   // where the answer goes; the game uses it over its own name
        // What this action itself was run with (its trigger's arguments): the game's action inherits them all, and by
        // this list tells them from the Set Arguments of its own, whose settings the window shows locked.
        if (request == "describe") CPH.SetArgument("uiframework.callerArgs", CallerArgs());
        string beat = var + ".working";   // UiHost.WorkingKey in the host block
        Volatile.Write(ref _beatKey, beat);
        try
        {
            // By its id where it was found by that: a name may have changed since, and may be another action's by now.
            if (!(_gameId != null ? CPH.RunActionById(_gameId, true) : CPH.RunAction(GameName, true)))
            {
                string was = GameName;
                _gameId = _gameName = null;   // looked for again with the next request: it may be gone, or back
                throw new InvalidOperationException("The action '" + was + "' did not run. Is it enabled?");
            }
            string answer = CPH.GetGlobalVar<string>(var, false);
            return answer == Pending ? null : answer ?? "";
        }
        finally
        {
            // Gone once read, also when the run failed: an answer can carry a secret (the emote sources hold the Twitch
            // token), and a global stays readable by every action and visible in Streamer.bot's variables until it is unset.
            CPH.UnsetGlobalVar(var, false);
            Interlocked.CompareExchange(ref _beatKey, null, beat);
            // Only where the game left one: SetData adds the key, also for null, and nothing takes it out again.
            try { if (AppDomain.CurrentDomain.GetData(beat) != null) AppDomain.CurrentDomain.SetData(beat, null); } catch (Exception) { }
        }
    }

    // The game action as this Streamer.bot has it: its id when GameActionId found it (it is then run by that id,
    // whatever it is called now) and its name, for the messages. Null until it was looked for.
    private string _gameId, _gameName;
    // GameActionId, as a field: a test names another.
    private static string _wantedId = GameActionId;

    /// <summary>The game action's name as Streamer.bot has it now, once it was found; until then the declared one.</summary>
    private string GameName { get { return _gameName ?? GameActionName; } }

    /// <summary>Finds the game action: by GameActionId where an action has that id, else by GameActionName. An id
    /// survives a rename and an import of a newer version; a name is all there is for an action made by hand. Of
    /// several ids the first whose action is there and switched on counts; where none is switched on, the first
    /// that is there (the run then says that it is off).</summary>
    private void FindGame()
    {
        if (_gameName != null) return;
        string wanted = (_wantedId ?? "").Trim();
        var ids = new List<Guid>();
        foreach (string part in wanted.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            Guid id;
            if (Guid.TryParse(part.Trim(), out id)) { if (!ids.Contains(id)) ids.Add(id); }
            else if (part.Trim().Length > 0)
                WarnOnce("GameActionId '" + part.Trim() + "' in the settings action is no action id (Streamer.bot's are GUIDs); the action is looked for by " + (wanted.Trim() == part.Trim() ? "its name, '" + GameActionName + "'." : "the other ids, then by its name."));
        }
        if (ids.Count > 0)
        {
            var actions = CPH.GetActions();
            if (actions != null)
                foreach (bool switchedOn in new[] { true, false })
                    foreach (var id in ids)
                        foreach (var action in actions)
                            if (action != null && action.Id == id && (action.Enabled || !switchedOn))
                            {
                                _gameId = id.ToString();
                                _gameName = string.IsNullOrEmpty(action.Name) ? GameActionName : action.Name;
                                return;
                            }
        }
        string which = ids.Count > 1 ? "one of the ids " + wanted : "the id " + wanted;
        if (CPH.ActionExists(GameActionName))
        {
            // An action made by hand has an id of its own: said once, since a rename would then lose it.
            if (ids.Count > 0)
                WarnOnce("No action has " + which + " (GameActionId in the settings action); the game action was found by its name, '" + GameActionName + "'. It is found so only as long as it keeps that name.");
            _gameName = GameActionName;
            return;
        }
        throw new InvalidOperationException(ids.Count > 0
            ? "There is no action with " + which + " in this Streamer.bot, and none named '" + GameActionName + "'. The settings action finds the game action by GameActionId (the id the import gave it) or by GameActionName (its exact name)."
            : "There is no action named '" + GameActionName + "' in this Streamer.bot. GameActionName in the settings action must be the game action's exact name.");
    }

    /// <summary>The names of the arguments this action runs with, one per line; the framework's own are left out.</summary>
    private string CallerArgs()
    {
        try
        {
            var names = new List<string>();
            if (args != null)
                foreach (var name in new List<string>(args.Keys))
                    if (!name.StartsWith("uiframework.", StringComparison.Ordinal)) names.Add(name);
            return string.Join("\n", names);
        }
        catch (Exception) { return ""; }
    }

    /// <summary>What the window gets when the game did not answer at all (a timeout, a disabled or missing action),
    /// told apart from an answer that is empty. The window's save asks before saving what nobody checked; a Try button
    /// and a table say that the game did not answer.</summary>
    private const string NoAnswer = "\u0001uiframework:no-answer";
    private const string Pending = "\u0001uiframework:pending";

    /// <summary>The same from any thread (the window's): waits for Streamer.bot's thread to run it; a failure is
    /// logged and answered with <paramref name="failed"/> (null by default), so a Try button says "no answer"
    /// instead of the window dying.</summary>
    private string AskGame(string request, string name, string values, string failed = null)
    {
        string answer = null;
        try
        {
            RunOnBot(() => answer = AskGameNow(request, name, values), true);
            if (answer == null)
                throw new InvalidOperationException("the action '" + GameName + "' ran but did not answer.");
        }
        catch (Exception ex)
        {
            CPH.LogError(LogPrefix + " The game did not answer '" + request + "': " + ex.Message);
            return failed == null ? null : failed + ": " + ex.Message;
        }
        return answer.Length == 0 ? null : answer;
    }

    private string AskSchema()
    {
        string schema = AskGameNow("describe", null, null);
        if (string.IsNullOrEmpty(schema))
            throw new InvalidOperationException("The action '" + GameName + "' ran but did not answer with its settings.\n\n" +
                "Look in Streamer.bot's log just above this line. A game action that ran shows there as 'InlineCode :: Running default entry point' (log level debug); " +
                "nothing of the kind means the action has no enabled Execute Code sub-action with the game in it. A compile error or an exception from the game shows there too.\n" +
                "Then check the action's code: Execute() must call UiHost.Handle(args, CPH, ...) before anything else, and the host block " +
                "in it must be the current one (UIFramework's stub/HostSchema.cs; tools/update-host-block.ps1 refreshes it).");
        return schema;
    }

    // ================================================================================================
    // LOADER: finds UIFramework.dll under <Streamer.bot>\UIFramework\lib\<version>\. The first time, it asks
    // whether to download the DLL from GitHub or to show the folder it belongs in. Every later open looks for a
    // newer release and asks whether to fetch it; "No" skips that version until the next one.
    // ================================================================================================

    private const string FrameworkName = "UIFramework for streamer.bot";
    // This stub's own version: a release whose latest.json names a higher minHostStub needs a newer settings action
    // and is not offered to this one, and an installed DLL that asks for a newer one is passed over (0.2.1 and on).
    private const string StubVersion = "1.2.0";
    // Where this stub reads latest.json: lib/v3, which names every release from 3.0.0 on, a later major version too.
    // What it may take of them is said by the release's minHostStub alone (above). Up to 2.x each major line had a
    // file of its own (lib/v1, lib/v2), which the settings actions of those lines go on reading.
    private const string FrameworkLine = "v3";
    // The API answers with the file as it is on main right now; the raw CDN keeps a copy for up to five minutes and
    // ignores a cache-busting query, so it is the fallback only (rate limit on the API, or the API unreachable).
    private const string LatestApiUrl = "https://api.github.com/repos/aaskjer/UIFramework-Streamer.bot/contents/lib/" + FrameworkLine + "/latest.json?ref=main";
    private const string LatestUrl = "https://raw.githubusercontent.com/aaskjer/UIFramework-Streamer.bot/main/lib/" + FrameworkLine + "/latest.json";
    private const string FrameworkReleasesUrl = "https://github.com/aaskjer/UIFramework-Streamer.bot/releases";
    private static readonly string LibRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UIFramework", "lib");

    private static string FindFramework() => FrameworkCandidates().FirstOrDefault();

    /// <summary>Every installed UIFramework.dll this stub fits, newest first: when the newest cannot be loaded (a
    /// damaged file, a build this stub does not fit), the next older one opens the window instead. One that asks
    /// for a newer settings action (another game installed it) is left out, as its download would have been.</summary>
    private static List<string> FrameworkCandidates() => InstalledFrameworks().Where(dll => StubNeededBy(dll) == null).ToList();

    private static List<string> InstalledFrameworks()
    {
        if (!Directory.Exists(LibRoot))
            return new List<string>();
        return Directory.GetDirectories(LibRoot)
            .Select(dir => new { Dir = dir, Version = ParseVersion(Path.GetFileName(dir)) })
            .Where(x => x.Version != null && File.Exists(Path.Combine(x.Dir, "UIFramework.dll")))
            .OrderByDescending(x => x.Version)
            .Select(x => Path.Combine(x.Dir, "UIFramework.dll"))
            .ToList();
    }

    /// <summary>The settings action an installed DLL needs when that is newer than this one, else null. The DLL names
    /// it in its product version ("1.9.0+stub.0.3.0"), which is read without loading the file; a DLL that names none
    /// (every one before 1.8.4) fits.</summary>
    private static Version StubNeededBy(string dllPath)
    {
        try { return StubNeededFor(System.Diagnostics.FileVersionInfo.GetVersionInfo(dllPath).ProductVersion); }
        catch (Exception) { return null; }
    }

    /// <summary>The settings action a product version ("1.9.0+stub.0.3.0") asks for when that is newer than this one,
    /// else null: for an installed DLL (<see cref="StubNeededBy"/>) and for one that is running already
    /// (<see cref="SharedRefusal"/>) alike.</summary>
    private static Version StubNeededFor(string product)
    {
        product = product ?? "";
        int at = product.IndexOf("+stub.", StringComparison.Ordinal);
        if (at < 0) return null;
        var needs = Full(ParseVersion(product.Substring(at + 6).Trim()));
        return needs != null && needs > Full(ParseVersion(StubVersion)) ? needs : null;
    }

    private static Version ParseVersion(string text)
    {
        text = (text ?? "").TrimStart('v', 'V');
        return Version.TryParse(text.Contains(".") ? text : text + ".0", out var v) ? v : null;
    }

    /// <summary>The settings action a release needs (latest.json's minHostStub) when that is newer than this one,
    /// else null. Missing parts count as 0, so "0.2.0.0" asks no more than "0.2.0".</summary>
    private static Version NeedsNewerStub(JObject latest)
    {
        var needs = Full(ParseVersion(VersionText(latest["minHostStub"], "minHostStub in latest.json")));
        return needs != null && needs > Full(ParseVersion(StubVersion)) ? needs : null;
    }

    private static Version Full(Version v) => v == null ? null : new Version(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));

    private static string VersionText(JToken token, string what)
    {
        if (token == null || token is JValue) return (string)token;
        WarnOnce(what + " holds " + (token.Type == JTokenType.Array ? "a list" : "an object") + " where a version belongs; it counts as missing.");
        return null;
    }

    // Set by each open, so that what the static readers find wrong reaches the log, once per open.
    private static Action<string> _warn;
    private static readonly HashSet<string> _warned = new HashSet<string>();

    private static void WarnOnce(string message)
    {
        lock (_warned) { if (!_warned.Add(message)) return; }
        try { _warn?.Invoke(message); } catch (Exception) { }
    }

    /// <summary>The DLL, or null after the user was told what to do.</summary>
    private string EnsureFramework()
    {
        string dll = FindFramework();
        if (dll != null)
            return dll;

        var answer = Ask(
            (InstalledFrameworks().Count > 0
                ? "The settings window is built by UIFramework.dll, and the one installed in this Streamer.bot needs a newer settings action than this game's.\n\n"
                : "The settings window is built by UIFramework.dll, which is not installed in this Streamer.bot yet.\n\n") +
            "Yes: download it now from GitHub into\n" + LibRoot + "\n\n" +
            "No: I already have the file; show me the folder it belongs in.",
            MbYesNoCancel, MbIconQuestion);
        if (answer == IdYes)
        {
            try
            {
                dll = Download(null);
                CPH.LogInfo(LogPrefix + " Downloaded " + dll);
                return dll;
            }
            catch (Exception ex)
            {
                CPH.LogError(LogPrefix + " UIFramework.dll could not be downloaded: " + ex.Message);
                Ask("The download failed:\n\n" + ex.Message + "\n\nGet UIFramework.dll by hand from\n" + FrameworkReleasesUrl +
                    "\nand put it into the folder of its version under\n" + LibRoot + "\nfor example " + ExamplePath() + ", then open the settings again.",
                    MbOk, MbIconWarning);
                OpenFolder(LibRoot);
                return null;
            }
        }
        if (answer == IdNo)
        {
            Ask("Put UIFramework.dll into the folder of its version under\n" + LibRoot + "\nfor example " + ExamplePath() + "\n\n" +
                "The folder opens now. Then open the settings again.\nDownloads: " + FrameworkReleasesUrl,
                MbOk, MbIconInformation);
            OpenFolder(LibRoot);
        }
        return null;
    }

    /// <summary>Where a DLL fetched by hand belongs: the folder of the version latest.json names, or a placeholder.
    /// Joined by hand: Path.Combine on .NET Framework throws on the placeholder's angle brackets. latest.json is not
    /// asked for twice in one run (a failed download has it, a failed check would only wait again), and a release this
    /// settings action is too old for is not the example.</summary>
    private static string ExamplePath()
    {
        string version = "<version>";
        try
        {
            var latest = _latestSeen ?? (_latestFailed ? null : FetchLatest());
            if (latest != null && NeedsNewerStub(latest) == null) version = ReleaseVersion(latest);
        }
        catch (Exception) { }
        return LibRoot + "\\" + version + "\\UIFramework.dll";
    }

    // What this run learned from latest.json, or that it could not be had. Both are forgotten when the next run opens.
    private static JObject _latestSeen;
    private static bool _latestFailed;

    private static void OpenFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch (Exception) { }
    }

    // The dialogs are Win32 message boxes (user32), so the action needs no WPF references. Each runs on a thread
    // of its own: the action runs on Streamer.bot's thread, which is no place for a dialog. That thread is a
    // background one: a dialog nobody answered must not keep Streamer.bot's process alive after it closed.
    private const uint MbOk = 0x0, MbYesNoCancel = 0x3, MbYesNo = 0x4, MbIconQuestion = 0x20, MbIconWarning = 0x30, MbIconInformation = 0x40;
    private const int IdCancel = 2, IdYes = 6, IdNo = 7;

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);

    private static int Ask(string text, uint buttons, uint icon) => _ask(text, buttons, icon);

    // The box itself, in a field like _tell: a test answers in the user's place. Join waits for the answer as long
    // as Streamer.bot runs; once it closes, the box goes with it and no answer is needed (1.0.1 and on).
    private static Func<string, uint, uint, int> _ask = (text, buttons, icon) =>
    {
        int result = 0;
        var thread = new Thread(() =>
        {
            try { result = MessageBoxW(IntPtr.Zero, text, FrameworkName, buttons | icon | 0x10000 /* MB_SETFOREGROUND */ | 0x40000 /* MB_TOPMOST */); }
            catch (Exception) { }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return result;
    };

    // WebClient waits 100 s by default (and 300 s for each read of the body); a release check at window open gets five.
    private sealed class QuickWebClient : System.Net.WebClient
    {
        public int TimeoutMs = 5000;
        protected override System.Net.WebRequest GetWebRequest(Uri address)
        {
            var request = base.GetWebRequest(address);
            if (request != null) request.Timeout = TimeoutMs;
            if (request is System.Net.HttpWebRequest http) http.ReadWriteTimeout = TimeoutMs;
            return request;
        }
    }

    // The system default (0) lets Windows pick TLS 1.2 or 1.3; OR-ing Tls12 into it would pin the whole process to 1.2.
    private static void EnsureTls12()
    {
        var current = System.Net.ServicePointManager.SecurityProtocol;
        if ((int)current != 0 && (current & System.Net.SecurityProtocolType.Tls12) == 0)
            System.Net.ServicePointManager.SecurityProtocol = current | System.Net.SecurityProtocolType.Tls12;
    }

    /// <summary>What lib/<line>/latest.json says (FrameworkLine): version, download url, sha256. The raw CDN is asked when the API refused
    /// (its rate limit) or answered with something that is no latest.json (a network's sign-in page), not when the
    /// network is unreachable or timed out: that would only keep the window waiting another five seconds.</summary>
    private static JObject FetchLatest()
    {
        try
        {
            var latest = _fetchLatest();
            _latestSeen = latest;
            _latestFailed = false;
            return latest;
        }
        catch (Exception) { _latestFailed = true; throw; }
    }

    // GitHub, in two fields: a test answers with a latest.json and a file of its own.
    private static Func<JObject> _fetchLatest = FetchLatestNow;
    private static Action<Uri, string> _fetchFile = FetchFile;

    private static JObject FetchLatestNow()
    {
        EnsureTls12();
        using (var client = new QuickWebClient())
        {
            client.Headers.Add("User-Agent", "UIFramework-Loader/1.0");
            client.Headers.Add("Accept", "application/vnd.github.raw");
            try { return ParseLatest(client.DownloadString(LatestApiUrl)); }
            catch (System.Net.WebException ex) when (Unreachable(ex)) { throw; }
            catch (Exception)
            {
                client.Headers.Remove("Accept");
                return ParseLatest(client.DownloadString(LatestUrl + "?t=" + DateTime.UtcNow.Ticks));
            }
        }
    }

    /// <summary>Whether a failed download is worth another try: GitHub answered with a 5xx or 429, or the connection
    /// failed, broke or timed out on the way. A 404, a host name that does not resolve or a refused certificate stays
    /// what it is.</summary>
    private static bool WorthAnotherTry(System.Net.WebException ex)
    {
        if (ex.Response is System.Net.HttpWebResponse response && (int)response.StatusCode >= 400)
            return (int)response.StatusCode >= 500 || (int)response.StatusCode == 429;
        // A connection reset while the file comes in has no status of its own: WebClient wraps the IOException.
        if (ex.Status == System.Net.WebExceptionStatus.UnknownError)
            return ex.InnerException is IOException || ex.InnerException is System.Net.Sockets.SocketException;
        return ex.Status == System.Net.WebExceptionStatus.Timeout || ex.Status == System.Net.WebExceptionStatus.ReceiveFailure ||
               ex.Status == System.Net.WebExceptionStatus.SendFailure || ex.Status == System.Net.WebExceptionStatus.ConnectFailure ||
               ex.Status == System.Net.WebExceptionStatus.ConnectionClosed || ex.Status == System.Net.WebExceptionStatus.KeepAliveFailure ||
               ex.Status == System.Net.WebExceptionStatus.PipelineFailure;
    }

    // How long a failed download waits before its next try; three tries in all.
    private static int[] _retryPausesMs = { 2000, 4000 };

    /// <summary>The download itself, tried again after a moment when GitHub did not deliver (a fresh release's asset
    /// answered 504 once, and loaded seconds later) or <paramref name="fetch"/> found the file incomplete
    /// (InvalidDataException: a connection closed early leaves a short file and no error). What is left after the
    /// last try says so in plain words.</summary>
    private static void DownloadWithRetry(Uri uri, string target, Action<Uri, string> fetch)
    {
        for (int attempt = 0; ; attempt++)
        {
            Exception failed;
            try { fetch(uri, target); return; }
            catch (System.Net.WebException ex) when (WorthAnotherTry(ex)) { failed = ex; }
            catch (InvalidDataException ex) { failed = ex; }
            try { if (File.Exists(target)) File.Delete(target); } catch (Exception) { }
            if (attempt >= _retryPausesMs.Length)
                throw new InvalidOperationException(failed is InvalidDataException
                    ? failed.Message + ", also after " + (attempt + 1) + " tries."
                    : "GitHub did not deliver the file after " + (attempt + 1) + " tries (" + (failed.InnerException ?? failed).Message + "). Try again in a moment.");
            Thread.Sleep(_retryPausesMs[attempt]);
        }
    }

    private static void FetchFile(Uri uri, string target)
    {
        using (var client = new QuickWebClient { TimeoutMs = 60000 })
        {
            client.Headers.Add("User-Agent", "UIFramework-Loader/1.0");
            client.DownloadFile(uri, target);
        }
    }

    private static JObject ParseLatest(string json)
    {
        JObject latest;
        try { latest = JObject.Parse(json); }
        catch (Newtonsoft.Json.JsonException) { throw new InvalidOperationException("the answer was no latest.json (a sign-in page of the network?)."); }
        if (string.IsNullOrWhiteSpace((string)latest["version"]) || string.IsNullOrWhiteSpace((string)latest["url"]))
            throw new InvalidOperationException("latest.json names no version or url; no release has been published yet.");
        return latest;
    }

    // No way out at all: the CDN would not answer either.
    private static bool Unreachable(System.Net.WebException ex) =>
        ex.Status == System.Net.WebExceptionStatus.ConnectFailure || ex.Status == System.Net.WebExceptionStatus.NameResolutionFailure ||
        ex.Status == System.Net.WebExceptionStatus.ProxyNameResolutionFailure || ex.Status == System.Net.WebExceptionStatus.Timeout;

    /// <summary>The version latest.json names, as the folder it is installed into: two to four numbers with dots (a
    /// leading v dropped). Anything else ("..\\..", "1.0-beta") is refused before it becomes part of a path.</summary>
    private static string ReleaseVersion(JObject latest)
    {
        string named = (string)latest["version"] ?? "", version = named.TrimStart('v', 'V');
        var parts = version.Split('.');
        if (parts.Length < 2 || parts.Length > 4 || parts.Any(p => p.Length == 0 || p.Any(c => c < '0' || c > '9')) || !Version.TryParse(version, out _))
            throw new InvalidOperationException("latest.json names version '" + named + "', which is no version number like 1.2.0; nothing is installed from it.");
        return version;
    }

    /// <summary>Downloads the release latest.json names into lib\<version>\, checks its hash, returns the path.
    /// With <paramref name="latest"/> null it is fetched first. One download at a time across every host.</summary>
    private static string Download(JObject latest)
    {
        using (var mutex = new Mutex(false, @"Global\UIFramework.Loader"))
        {
            bool owned;
            try { owned = mutex.WaitOne(TimeSpan.FromSeconds(60)); }
            catch (AbandonedMutexException) { owned = true; }   // a Streamer.bot that died mid-download left it
            if (!owned)
                throw new TimeoutException("another download of UIFramework.dll is still running; try again in a minute.");
            try
            {
                // A first install with stable releases only takes the stable one where latest.json names one.
                latest = latest ?? Offered(FetchLatest(), StableOnly()) ?? _latestSeen;
                // Nothing unchecked: the version becomes a folder name only when it is a version number, the DLL comes
                // over HTTPS only, and a release without a hash is not installed at all.
                string version = ReleaseVersion(latest);
                // Also on the first install: a release that needs a newer settings action than this game's is not
                // installed, or it would be the only DLL there and every later release check refuse to replace it.
                if (NeedsNewerStub(latest) != null)
                    throw new InvalidOperationException("UIFramework " + version + " needs a newer settings action (stub " + (string)latest["minHostStub"] +
                        ", this game's is " + StubVersion + "); update the game first, or put an older UIFramework.dll into its version's folder.");
                string url = (string)latest["url"];
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                    throw new InvalidOperationException("latest.json names a download that is not HTTPS (" + url + "); it is not fetched.");
                string expected = ((string)latest["sha256"] ?? "").Trim().ToLowerInvariant();
                if (expected.Length == 0)
                    throw new InvalidOperationException("latest.json names no sha256 for " + version + "; an unverified UIFramework.dll is not installed.");
                string target = Path.Combine(LibRoot, version, "UIFramework.dll");
                if (File.Exists(target))
                {
                    if (HashOf(target) == expected)
                        return target;
                    // There, but not the published file (damaged, copied in wrong): set aside and fetched again.
                    SetAside(target);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                string temp = target + ".download";
                EnsureTls12();
                DownloadWithRetry(uri, temp, (from, to) =>
                {
                    _fetchFile(from, to);
                    string actual = HashOf(to);
                    if (actual != expected)
                        throw new InvalidDataException("the downloaded file does not match the published hash (" + actual + " vs " + expected + ")");
                });
                // The hash first: a game loading meanwhile never finds the DLL without it, or with half of it.
                File.WriteAllText(target + ".sha256", expected);
                File.Move(temp, target);
                return target;
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch (Exception) { }
            }
        }
    }

    // The layout file lies in the folder UIFramework next to the settings file from UIFramework 2.9.0 on (and this
    // settings action, 0.4.0); an older UIFramework keeps it next to the settings file itself. It is read and written
    // where the UIFramework this open would use looks for it (Open says which). One still next to the settings file is
    // used there until the window has moved it.
    private static readonly Version LayoutFolderSince = new Version(2, 9, 0);
    private static bool _layoutInFolder = true;

    private static string LayoutPath
    {
        get
        {
            string folder = Path.GetDirectoryName(SettingsPath);
            string beside = Path.Combine(folder, "uiframework.layout.json");
            if (!_layoutInFolder) return beside;
            string inFolder = Path.Combine(folder, "UIFramework", "uiframework.layout.json");
            return !File.Exists(inFolder) && File.Exists(beside) ? beside : inFolder;
        }
    }

    private static JObject ReadLayout() => TryReadLayout() ?? new JObject();

    /// <summary>The layout file, an empty one when there is none, null when it cannot be read (locked, damaged):
    /// then nothing is written over it.</summary>
    private static JObject TryReadLayout()
    {
        try { return File.Exists(LayoutPath) ? JObject.Parse(File.ReadAllText(LayoutPath)) : new JObject(); }
        catch (Exception) { return null; }
    }

    // What holds for the one DLL every game shares is kept once, beside it: <Streamer.bot>\UIFramework\loader.json
    // ("autoUpdate": false, "skipVersion": "1.9.0"). The same keys in a game's layout file, where a settings action
    // before 0.3.0 kept them, are still read: a release skipped or a check switched off there stays so for that game.
    private static readonly string LoaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UIFramework", "loader.json");

    private static JObject ReadLoader() => TryReadLoader() ?? new JObject();

    /// <summary>loader.json, an empty one when there is none, null when it cannot be read (locked, damaged): then it
    /// counts as empty, and nothing is written over it, as with the layout file. The log says so, once per open.</summary>
    private static JObject TryReadLoader()
    {
        try { return File.Exists(LoaderPath) ? JObject.Parse(File.ReadAllText(LoaderPath)) : new JObject(); }
        catch (Exception ex)
        {
            WarnOnce("UIFramework\\loader.json cannot be read (" + ex.Message + "); it counts as empty (its autoUpdate and skipVersion too) until it is mended, and nothing is written over it.");
            return null;
        }
    }

    private static bool SwitchedOff(JToken token) => token != null && token.Type == JTokenType.Boolean && !(bool)token;

    private static bool AutoUpdateEnabled() => !SwitchedOff(ReadLoader()["autoUpdate"]) && !SwitchedOff(ReadLayout()["autoUpdate"]);

    // Only stable releases are offered, for every game, unless loader.json says "stableOnly": false (the switch on every
    // About page from UIFramework 3.4.0 on). 1.1.0 offered every release where the file said nothing.
    private static bool StableOnly() => !SwitchedOff(ReadLoader()["stableOnly"]);

    /// <summary>The release to offer from latest.json: the newest, or with <see cref="StableOnly"/> the newest stable
    /// one latest.json names under "stable" (from UIFramework 3.4.0 on), marked as such; null when it names none.</summary>
    private static JObject Offered(JObject latest, bool stableOnly)
    {
        if (!stableOnly) return latest;
        var stable = latest["stable"] as JObject;
        if (stable == null || string.IsNullOrWhiteSpace((string)stable["version"]) || string.IsNullOrWhiteSpace((string)stable["url"])) return null;
        var offered = (JObject)stable.DeepClone();
        offered["prerelease"] = false;
        return offered;
    }

    /// <summary>Whether a release is a pre-release, as latest.json says (from UIFramework 3.4.0 on); null where it
    /// does not say.</summary>
    private static bool? Prerelease(JObject release)
    {
        var token = release?["prerelease"];
        return token != null && token.Type == JTokenType.Boolean ? (bool)token : (bool?)null;
    }

    // How a dialog names the kind of a release, behind its version: ", a pre-release", ", a stable release", or nothing;
    // with a comma after it where the sentence goes on.
    private static string KindWords(bool? prerelease, bool goesOn = false) =>
        prerelease == null ? "" : (prerelease.Value ? ", a pre-release" : ", a stable release") + (goesOn ? "," : "");

    // "No" in the update dialog: that version is not offered again, to any game.
    private static bool Skipped(Version version)
    {
        var wanted = Full(version);
        return wanted != null && (wanted.Equals(Full(ParseVersion(VersionText(ReadLoader()["skipVersion"], "skipVersion in UIFramework\\loader.json")))) ||
                                  wanted.Equals(Full(ParseVersion(VersionText(ReadLayout()["skipVersion"], "skipVersion in this game's uiframework.layout.json")))));
    }

    /// <summary>Keeps a skipped version in loader.json, for every game; when that cannot be read (it is not written
    /// over then) or written, at least in this game's layout file. Returns where it went, null when nowhere.</summary>
    private static string SkipVersion(string version)
    {
        var loader = TryReadLoader();
        if (loader != null)
        {
            try
            {
                loader["skipVersion"] = version;
                Directory.CreateDirectory(Path.GetDirectoryName(LoaderPath));
                string temp = LoaderPath + ".tmp";
                File.WriteAllText(temp, loader.ToString(Newtonsoft.Json.Formatting.Indented));
                if (File.Exists(LoaderPath)) File.Replace(temp, LoaderPath, null);
                else File.Move(temp, LoaderPath);
                return "UIFramework\\loader.json";
            }
            catch (Exception ex) { WarnOnce("UIFramework\\loader.json could not be written (" + ex.Message + ")."); }
        }
        return WriteLayout(layout => layout["skipVersion"] = version) ? "this game's uiframework.layout.json" : null;
    }

    // The note for the window's header pill: a release put off with Cancel or whose download failed; removed again otherwise.
    private static void NoteLayout(string key, string value) => WriteLayout(layout => { if (value == null) layout.Remove(key); else layout[key] = value; });

    /// <summary>Changes the layout file; false when it could not be read or written.</summary>
    private static bool WriteLayout(Action<JObject> change)
    {
        try
        {
            // A file that cannot be read is the user's customisation in a bad moment: it is not written over. A note
            // that changes nothing is not written either, and a write goes beside the file and is swapped in.
            var layout = TryReadLayout();
            if (layout == null) return false;
            var before = layout.ToString(Newtonsoft.Json.Formatting.None);
            change(layout);
            if (layout.ToString(Newtonsoft.Json.Formatting.None) == before) return true;
            Directory.CreateDirectory(Path.GetDirectoryName(LayoutPath));
            string temp = LayoutPath + ".tmp";
            File.WriteAllText(temp, layout.ToString(Newtonsoft.Json.Formatting.Indented));
            if (File.Exists(LayoutPath)) File.Replace(temp, LayoutPath, null);
            else File.Move(temp, LayoutPath);
            return true;
        }
        catch (Exception) { return false; }
    }

    /// <summary>What the update dialog asks. running: the version this Streamer.bot has loaded already (a game loads
    /// it at the start for its update notice, or a settings window was open), null when none is: only then can the
    /// new one be used at once. prerelease: whether latest.json calls it a pre-release, null where it does not say.</summary>
    private static string UpdateQuestion(string newest, string have, string running, bool? prerelease) =>
        "A newer version of " + FrameworkName + " is available: " + newest + KindWords(prerelease) + " (installed: " + have + ").\n\n" +
        "Yes: download it now" + (running != null
            ? ". It takes effect once Streamer.bot is restarted: version " + running + " is running here already and stays in use until then."
            : " and open the settings with it. Streamer.bot needs no restart.") + "\n" +
        "No: skip version " + newest + "; the next release is offered again.\n" +
        "Cancel: not now, ask again next time." +
        (prerelease == true ? "\n\nTo be offered stable releases only, switch on \"Stable releases only\" on the About page of any settings window." : "");

    /// <summary>What is said after a download that cannot be used yet.</summary>
    private static string RestartHint(string newest, string running) =>
        FrameworkName + " " + newest + " is downloaded.\n\n" +
        "Restart Streamer.bot for it to take effect. Version " + running + " is running here already, and a running version cannot be swapped.\n\n" +
        "There is no hurry: until the restart everything goes on with " + running + ", so it can wait until after your stream.";

    /// <summary>Looks for a newer release than the one installed and offers to fetch it. Returns the DLL to use:
    /// the new one when it could be loaded now, else the one that is there.</summary>
    private string OfferUpdate(string installed)
    {
        var have = ParseVersion(Path.GetFileName(Path.GetDirectoryName(installed)));
        if (!AutoUpdateEnabled())
        {
            CPH.LogInfo(LogPrefix + " UIFramework " + have + " installed; the release check is off (autoUpdate: false in UIFramework\\loader.json or in this game's uiframework.layout.json).");
            return installed;
        }
        JObject latest;
        try { latest = FetchLatest(); }
        catch (Exception ex)
        {
            CPH.LogWarn(LogPrefix + " UIFramework " + have + " installed; the release check failed: " + ex.Message);
            return installed;
        }
        // Stable releases only: the one latest.json names under "stable"; a latest.json before UIFramework 3.4.0 names none.
        bool stableOnly = StableOnly();
        latest = Offered(latest, stableOnly);
        if (latest == null)
        {
            CPH.LogInfo(LogPrefix + " UIFramework " + have + " installed; only stable releases are offered (\"stableOnly\": false in UIFramework\\loader.json changes that), and latest.json names none.");
            return installed;
        }
        Version newest;
        try { newest = ParseVersion(ReleaseVersion(latest)); }
        catch (Exception ex)
        {
            CPH.LogWarn(LogPrefix + " UIFramework " + have + " installed; " + ex.Message);
            return installed;
        }
        if (newest != null && NeedsNewerStub(latest) != null)
        {
            CPH.LogWarn(LogPrefix + " UIFramework " + newest + " needs a newer settings action (stub " + (string)latest["minHostStub"] + ", this one is " + StubVersion + "); update the game to get it. " + have + " stays installed.");
            return installed;
        }
        // Missing parts count as 0: a folder named "1.9" holds what latest.json calls "1.9.0".
        if (newest == null || have == null || Full(newest) <= Full(have))
        {
            CPH.LogInfo(LogPrefix + " UIFramework " + have + " installed; latest.json says " + (string)latest["version"] + ", nothing newer.");
            NoteLayout("frameworkAvailable", null);
            return installed;
        }
        if (Skipped(newest))
        {
            CPH.LogInfo(LogPrefix + " UIFramework " + have + " installed; " + newest + " is available but was skipped (skipVersion in UIFramework\\loader.json or in this game's uiframework.layout.json).");
            NoteLayout("frameworkAvailable", null);
            return installed;
        }
        CPH.LogInfo(LogPrefix + " UIFramework " + have + " installed; " + newest + KindWords(Prerelease(latest), true) + " is available, asking.");

        // The version running in this Streamer.bot already, if any: it stays in use until Streamer.bot restarts.
        bool loaded;
        string running = null;
        lock (BridgeGate)
        {
            var assembly = _show?.DeclaringType?.Assembly ?? LoadedFramework();
            loaded = _show != null || assembly != null;
            if (loaded) running = assembly != null ? VersionOf(assembly) : have.ToString();
        }
        var answer = Ask(UpdateQuestion(newest.ToString(), have.ToString(), running, Prerelease(latest)), MbYesNoCancel, MbIconInformation);
        // Closing the dialog (its X, Esc) is Cancel: "not now". Skipping a version for good takes a choice of its own.
        if (answer == IdNo)
        {
            string kept = SkipVersion(newest.ToString());
            NoteLayout("frameworkAvailable", null);
            if (kept != null)
                CPH.LogInfo(LogPrefix + " UIFramework " + newest + " skipped (kept in " + kept + "); the next release will be offered again.");
            else
                CPH.LogWarn(LogPrefix + " UIFramework " + newest + " could not be skipped: neither UIFramework\\loader.json nor this game's uiframework.layout.json could be written. It is offered again next time.");
            return installed;
        }
        if (answer != IdYes)
        {
            NoteLayout("frameworkAvailable", newest.ToString());   // the window shows a pill until it is taken
            CPH.LogInfo(LogPrefix + " UIFramework " + newest + " not downloaded now; asked again next time.");
            return installed;
        }
        try
        {
            string path = Download(latest);
            NoteLayout("frameworkAvailable", null);
            CPH.LogInfo(LogPrefix + " UIFramework " + newest + " downloaded to " + path + (loaded ? "; it is used from the next start of Streamer.bot." : "."));
            // Said once more where it cannot be missed: without it the window opens as before and nothing shows
            // that the update waits for a restart.
            if (loaded) Ask(RestartHint(newest.ToString(), running), MbOk, MbIconInformation);
            return loaded ? installed : path;
        }
        catch (Exception ex)
        {
            NoteLayout("frameworkAvailable", newest.ToString());
            CPH.LogError(LogPrefix + " UIFramework " + newest + " could not be downloaded: " + ex.Message);
            Ask("The download failed:\n\n" + ex.Message + "\n\nThe installed version " + have + " is used. Releases: " + FrameworkReleasesUrl,
                MbOk, MbIconWarning);
            return installed;
        }
    }

    // ================================================================================================
    // REQUIRES: the oldest UIFramework the window works with (UiWindow's requires, "2.1.0"). An older DLL does
    // not know what the window declares (a secret kept in a global would land in the settings file), so the
    // window is not opened with it: the newer release is offered, and where it cannot be had the window stays
    // closed and a message says why.
    // ================================================================================================

    /// <summary>The version the window asks for; null when it asks for none, or names what is no version (the log
    /// says so, and nothing is checked).</summary>
    private static Version RequiredFramework()
    {
        var token = Window["requires"];
        if (token == null || token.Type == JTokenType.Null) return null;
        string text = token.Type == JTokenType.String ? ((string)token).Trim() : token.ToString(Newtonsoft.Json.Formatting.None);
        if (text.Length == 0) return null;
        var version = token.Type == JTokenType.String ? Full(ParseVersion(text)) : null;
        if (version == null) WarnOnce("The window requires UIFramework '" + text + "', which is no version number like 2.1.0; it is not checked.");
        return version;
    }

    /// <summary>The version of an installed UIFramework.dll: the folder it is in (lib\2.1.0\), as everywhere in the
    /// loader, or the file's own where the folder names none. Null when neither says.</summary>
    private static Version VersionAt(string dllPath)
    {
        try { return Full(ParseVersion(Path.GetFileName(Path.GetDirectoryName(dllPath)))) ?? Full(AssemblyName.GetAssemblyName(dllPath).Version); }
        catch (Exception) { return null; }
    }

    /// <summary>The same for one that is running.</summary>
    private static Version VersionRunning(Assembly assembly)
    {
        if (assembly == null) return null;
        try { return Full(ParseVersion(VersionOf(assembly))) ?? Full(assembly.GetName().Version); }
        catch (Exception) { return null; }
    }

    /// <summary>The version this open would show the window with: the UIFramework running in this Streamer.bot already
    /// (only a restart replaces it), else the given DLL.</summary>
    private static Version WouldUse(string dllPath)
    {
        Assembly runs;
        lock (BridgeGate) runs = _show?.DeclaringType?.Assembly ?? LoadedFramework();
        return runs != null ? VersionRunning(runs) : VersionAt(dllPath);
    }

    // A version nobody can tell is not called too old: the DLL is loaded, and then says its own.
    private static bool Older(Version version, Version required) => required != null && version != null && version < required;

    private static string Shown(Version version) => version == null ? "?" : version.ToString(version.Revision > 0 ? 4 : 3);

    /// <summary>The window needs a newer UIFramework than this open would use: <paramref name="installed"/>, or the one
    /// running in this Streamer.bot already. The release latest.json names is offered whatever autoUpdate and
    /// skipVersion say: they keep a release from being offered at every open, and without this one the window does not
    /// open at all. Returns the DLL to open the window with, or null once the user knows why it stays closed.</summary>
    private string FetchRequired(string installed, Version required)
    {
        var have = VersionAt(installed);
        Assembly runs;
        lock (BridgeGate) runs = _show?.DeclaringType?.Assembly ?? LoadedFramework();
        string running = runs != null ? Shown(VersionRunning(runs)) : null;
        string need = "This extension's settings window needs " + FrameworkName + " " + Shown(required) + " or newer";
        // Installed already, by an earlier download or by another extension: only the running one stands in the way.
        // A restart that did not help ends here again: an extension whose settings action the newer one does not fit
        // loads the older one as Streamer.bot starts.
        if (runs != null && have != null && have >= required)
            return Closed(need + ". Version " + Shown(have) + " is installed, but " + running + " is running in this Streamer.bot already and stays in use until it is restarted.\n\n" +
                "Restart Streamer.bot, then open the settings again. If this comes up again after the restart, another extension loads the older version as Streamer.bot starts: update that one too.");
        need += runs != null ? " (running: " + running + ")" : " (installed: " + Shown(have) + ")";
        JObject latest;
        Version newest;
        try
        {
            // Not asked for twice in one run: a first install just before this has it already. Stable releases only:
            // the stable one where it is new enough and fits this settings action; the window needs it, so the newest
            // is offered otherwise, pre-release or not.
            latest = _latestSeen ?? FetchLatest();
            var stable = StableOnly() ? Offered(latest, true) : null;
            if (stable != null && NeedsNewerStub(stable) == null && Full(ParseVersion(ReleaseVersion(stable))) >= required)
                latest = stable;
            newest = Full(ParseVersion(ReleaseVersion(latest)));
        }
        catch (Exception ex)
        {
            return Closed(need + ", and the newest release could not be looked up:\n\n" + ex.Message +
                "\n\nThe settings window stays closed. Try again in a moment. Releases: " + FrameworkReleasesUrl);
        }
        if (NeedsNewerStub(latest) != null)
            return Closed(need + ". The newest release, " + Shown(newest) + ", needs a newer settings action (stub " + (string)latest["minHostStub"] + ", this extension's is " + StubVersion + ").\n\n" +
                "Update the extension; the settings window stays closed until then.");
        if (newest < required)
            return Closed(need + ", and the newest release is " + Shown(newest) + ".\n\nThe settings window stays closed until a newer one is out.");
        CPH.LogInfo(LogPrefix + " The window needs UIFramework " + Shown(required) + " or newer; " + Shown(newest) + " is available, asking.");
        var answer = Ask(need + ". Version " + Shown(newest) + KindWords(Prerelease(latest), true) + " is available.\n\n" +
            "Yes: download it now" + (runs != null
                ? ". The settings open with it once Streamer.bot is restarted: version " + running + " is running here already and stays in use until then."
                : " and open the settings with it. Streamer.bot needs no restart.") + "\n" +
            "No: not now. The settings window stays closed until it is installed.",
            MbYesNo, MbIconQuestion);
        if (answer != IdYes)
        {
            CPH.LogWarn(LogPrefix + " UIFramework " + Shown(newest) + " not downloaded; the window needs " + Shown(required) + " or newer and stays closed.");
            return null;
        }
        try
        {
            string path = Download(latest);
            NoteLayout("frameworkAvailable", null);
            CPH.LogInfo(LogPrefix + " UIFramework " + Shown(newest) + " downloaded to " + path + (runs != null ? "; it is used from the next start of Streamer.bot." : "."));
            if (runs == null) return path;
            return Closed(FrameworkName + " " + Shown(newest) + " is downloaded.\n\n" +
                "Restart Streamer.bot, then open the settings again: version " + running + " is running here already, and a running version cannot be swapped.");
        }
        catch (Exception ex)
        {
            return Closed("The download failed:\n\n" + ex.Message + "\n\n" + need + ", so it stays closed. Releases: " + FrameworkReleasesUrl);
        }
    }

    /// <summary>Says why the window stays closed, in a box and in the log; null, for the caller to hand on.</summary>
    private string Closed(string message)
    {
        CPH.LogWarn(LogPrefix + " " + message.Replace("\n\n", " ").Replace("\n", " "));
        Ask(message, MbOk, MbIconWarning);
        return null;
    }

    // ================================================================================================
    // BRIDGE: reflection into the DLL. LoadFrom, so every host in this Streamer.bot shares one instance.
    // ================================================================================================

    private static readonly object BridgeGate = new object();
    private static MethodInfo _show, _close;

    private static string HashOf(string path)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>Moves a DLL that does not match its hash out of the way (UIFramework.dll.broken), so the next open
    /// finds its version missing and offers it again instead of failing on it every time.</summary>
    private static void SetAside(string dllPath)
    {
        try
        {
            if (File.Exists(dllPath + ".broken")) File.Delete(dllPath + ".broken");
            File.Move(dllPath, dllPath + ".broken");
            if (File.Exists(dllPath + ".sha256")) File.Delete(dllPath + ".sha256");
        }
        catch (Exception) { }
    }

    /// <summary>The UIFramework another game in this Streamer.bot loaded already, or null. Every game uses that one
    /// until Streamer.bot restarts, so two versions never run side by side.</summary>
    private static Assembly LoadedFramework() =>
        AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a =>
        {
            try { return a.GetName().Name == "UIFramework" && a.GetType("UIFramework.Entry") != null; }
            catch (Exception) { return false; }
        });

    /// <summary>The version a loaded UIFramework came from: the name of its folder under lib (lib\0.9.13\...).</summary>
    private static string VersionOf(Assembly assembly)
    {
        try { return Path.GetFileName(Path.GetDirectoryName(assembly.Location)); }
        catch (Exception) { return "?"; }
    }

    /// <summary>Why this settings action cannot use the UIFramework that is running already, or null when it can. One
    /// that needs a newer settings action (its product version, as for an installed DLL) would refuse it the window,
    /// and the DLL this one fits cannot run beside it until Streamer.bot restarts. A game's host block of 1.9.0 or
    /// before loads the newest DLL installed as Streamer.bot starts, whichever settings action it needs.</summary>
    private static string SharedRefusal(Assembly loaded)
    {
        Version needs;
        try { needs = StubNeededFor(loaded?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion); }
        catch (Exception) { return null; }
        if (needs == null) return null;
        string version = VersionOf(loaded);
        return "UIFramework " + version + " is running in this Streamer.bot already (another game loaded it) and needs a newer settings action (stub " +
               needs.ToString(needs.Revision > 0 ? 4 : 3) + ", this game's is " + StubVersion + "). Only one UIFramework runs at a time, so update this game to open its settings; " +
               "a restart of Streamer.bot helps only when no game loads " + version + " again as it starts.";
    }

    /// <summary><see cref="Bind"/> leaves the running UIFramework alone (<see cref="SharedRefusal"/>): no installed DLL
    /// can stand in for it, so the open ends here.</summary>
    private sealed class SharedFrameworkRefused : InvalidOperationException
    {
        public SharedFrameworkRefused(string message) : base(message) { }
    }

    private static bool Bind(string dllPath)
    {
        lock (BridgeGate)
        {
            if (_show != null) return true;
            var signature = new[] { typeof(string), typeof(string), typeof(string), typeof(object), typeof(Action) };
            // Another game's UIFramework is already running: this one uses it too, and a newer DLL waits for the next start.
            // Not one this settings action is too old for: that one is passed over as an installed one would be.
            var loaded = LoadedFramework();
            string refusal = SharedRefusal(loaded);
            if (refusal != null) throw new SharedFrameworkRefused(refusal);
            // The hash the download checked, kept beside the file: a damaged DLL is not loaded but set aside, and its
            // version is offered again. Also while another UIFramework runs (a game's host block loaded an older one as
            // Streamer.bot started, passing the damaged one over): the file is not the running one, so it can be moved,
            // and left where it is it would be passed over at every start. (A file put in by hand has no hash file and
            // is loaded as it is.)
            string hashFile = dllPath + ".sha256";
            if (!string.Equals(loaded?.Location, dllPath, StringComparison.OrdinalIgnoreCase) && File.Exists(hashFile) &&
                HashOf(dllPath) != File.ReadAllText(hashFile).Trim().ToLowerInvariant())
            {
                SetAside(dllPath);
                throw new InvalidOperationException(dllPath + " does not match the hash it was downloaded with; it was set aside as .broken and is offered again next time.");
            }
            var shared = loaded?.GetType("UIFramework.Entry")?.GetMethod("Show", signature);
            if (shared != null)
            {
                _show = shared;
                _close = loaded.GetType("UIFramework.Entry").GetMethod("Close", new[] { typeof(string) });
                return true;
            }
            // UnsafeLoadFrom: a DLL saved from a browser carries Windows' "downloaded from the internet" mark, which
            // LoadFrom refuses in Streamer.bot (NotSupportedException); this loads it like any other.
            var assembly = Assembly.UnsafeLoadFrom(dllPath);
            var entry = assembly.GetType("UIFramework.Entry");
            _show = entry?.GetMethod("Show", signature);
            _close = entry?.GetMethod("Close", new[] { typeof(string) });
            return _show != null;
        }
    }

    // ================================================================================================
    // ONE WINDOW: Streamer.bot runs this action on every trigger, also while its window is open.
    // ================================================================================================

    // Held by the run that opens the window, until that run is over. Another run meanwhile asks neither the game nor
    // GitHub again and leaves _botThread and the job queue to the run whose pump serves the window.
    private static int _opening;
    // The schema of the window that run shows; null while it is still asking the game or a dialog is up.
    private static string _shownSchema;
    // Which run holds _opening (only that one hands it back), whether it is still waiting for the game's schema, and
    // since when (ticks).
    private static int _openingRun, _askingGame;
    private static long _askingSince;
    // Runs inside the DLL's Show (a window open and pumped by them), and whether the run that holds _opening ended
    // while another still served a window: then that one hands the flags back when it is done.
    private static int _serving, _ownerGone;

    public bool Execute()
    {
        if (Interlocked.CompareExchange(ref _opening, 1, 0) != 0 && !TakeOver())
            return BringToFront();
        int run = Interlocked.Increment(ref _openingRun);
        bool takenOver = false;
        try { return Open(out takenOver); }
        finally
        {
            // A run whose window was taken over by a later one leaves the flags to that one; while another run still
            // serves a window it opened again, that run hands them back when it is done. The flag goes up before
            // _serving is read, so the serving run's end cannot fall between the two.
            if (!takenOver && Volatile.Read(ref _openingRun) == run)
            {
                Interlocked.Exchange(ref _ownerGone, 1);
                if (Volatile.Read(ref _serving) == 0 && Interlocked.CompareExchange(ref _ownerGone, 0, 1) == 1) Release();
            }
        }
    }

    private static void Release()
    {
        Volatile.Write(ref _ownerGone, 0);
        Volatile.Write(ref _shownSchema, null);
        Volatile.Write(ref _opening, 0);
    }

    /// <summary>The DLL's Show, counted in <see cref="_serving"/>: true when it showed a window (and pumped for it until
    /// it closed), false when one was open already and came to the front.</summary>
    private bool Serve(string schema)
    {
        Interlocked.Increment(ref _serving);
        try { return (bool)_show.Invoke(null, new object[] { null, schema, SettingsPath, new Host(this), new Action(Pump) }); }
        finally
        {
            if (Interlocked.Decrement(ref _serving) == 0 && Interlocked.CompareExchange(ref _ownerGone, 0, 1) == 1)
            {
                Pump();
                Release();
            }
        }
    }

    /// <summary>Whether this run opens the window although another holds it: only when that one has waited a minute
    /// for the game's schema (the game action hangs), so one hung answer does not lock the settings until Streamer.bot
    /// restarts. Not while a dialog is up: a user may take their time over that.</summary>
    private bool TakeOver()
    {
        long since = Interlocked.Read(ref _askingSince);
        if (Volatile.Read(ref _askingGame) == 0 || DateTime.UtcNow.Ticks - since < TimeSpan.FromSeconds(60).Ticks)
            return false;
        // One later run takes over, not every one that comes at once.
        if (Interlocked.CompareExchange(ref _askingSince, DateTime.UtcNow.Ticks, since) != since)
            return false;
        CPH.LogWarn(LogPrefix + " The action '" + GameName + "' has not answered for a minute; this run opens the settings window instead.");
        return true;
    }

    /// <summary>A run while another one has the window: the DLL brings that window to the front and returns at once.
    /// When the window has closed but the other run's pump is still stuck in a game action, the DLL opens it again and
    /// this run's pump serves it, so a window whose request hangs can still be closed and opened again.</summary>
    private bool BringToFront()
    {
        string schema = Volatile.Read(ref _shownSchema);
        if (schema == null)
        {
            CPH.LogInfo(LogPrefix + " The settings window is still opening (the game's answer or a dialog is pending); this run leaves it to that one.");
            return true;
        }
        try
        {
            if (Serve(schema)) Pump();
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogError(LogPrefix + " The settings window could not be brought to the front: " + ((ex as TargetInvocationException)?.InnerException?.Message ?? ex.Message));
            return false;
        }
    }

    private bool Open(out bool takenOver)
    {
        takenOver = false;
        _botThread = Thread.CurrentThread.ManagedThreadId;
        _latestSeen = null;
        _latestFailed = false;
        lock (_warned) _warned.Clear();
        _warn = message => CPH.LogWarn(LogPrefix + " " + message);
        // The game first: without its answer there is nothing to show, and the settings file is named in it.
        string schema = null;
        Exception failed = null;
        long since = DateTime.UtcNow.Ticks;
        Volatile.Write(ref _ownerGone, 0);
        Interlocked.Exchange(ref _askingSince, since);
        Volatile.Write(ref _askingGame, 1);
        try { schema = AskSchema(); }
        catch (Exception ex) { failed = ex; }
        // The same exchange as TakeOver's: either this run goes on, or the later run that took over keeps the window.
        if (Interlocked.CompareExchange(ref _askingSince, long.MaxValue, since) != since)
        {
            takenOver = true;
            CPH.LogInfo(LogPrefix + " The request to the action '" + GameName + "' has ended, but a later run took over the settings window meanwhile; this run leaves it to that one.");
            return true;
        }
        Volatile.Write(ref _askingGame, 0);
        try { if (failed == null) ReadSchema(schema); }
        catch (Exception ex) { failed = ex; }
        if (failed != null)
        {
            CPH.LogError(LogPrefix + " The settings window cannot open: " + failed.Message);
            Ask("The settings window cannot open.\n\n" + failed.Message, MbOk, MbIconWarning);
            return false;
        }
        string dll;
        try
        {
            foreach (var passed in InstalledFrameworks())
            {
                var needs = StubNeededBy(passed);
                if (needs != null)
                    CPH.LogWarn(LogPrefix + " " + passed + " needs a newer settings action (stub " + needs + ", this one is " + StubVersion + ") and is passed over; update the game to use it.");
            }
        }
        catch (Exception) { }
        try { dll = EnsureFramework(); }
        catch (Exception ex)
        {
            CPH.LogError(LogPrefix + " UIFramework.dll could not be set up: " + ex.Message);
            return false;
        }
        if (dll == null)
        {
            CPH.LogWarn(LogPrefix + " UIFramework.dll is not installed yet; the settings window stays closed until it is.");
            return false;
        }
        try
        {
            var uses = WouldUse(dll);
            _layoutInFolder = uses == null || uses >= LayoutFolderSince;
            // The oldest UIFramework the window works with (its requires): where this open would use an older one, the
            // newer release is offered in place of the usual release check, and without it the window stays closed.
            var required = RequiredFramework();
            if (Older(WouldUse(dll), required))
            {
                dll = FetchRequired(dll, required);
                if (dll == null) return false;
            }
            else
                dll = OfferUpdate(dll);
            // The UIFramework that ran before this open: only beside that one does the chosen DLL wait for the next start,
            // and only while it is there (Bind sets a damaged one aside). One this open loads because the chosen one
            // failed is no such case.
            var running = LoadedFramework();
            // The chosen DLL first, then every other installed one, newest first: one that cannot be loaded leaves the
            // window to an older one instead of locking every game out.
            bool bound = false;
            string refused = null;
            foreach (var candidate in new[] { dll }.Concat(FrameworkCandidates().Where(c => !string.Equals(c, dll, StringComparison.OrdinalIgnoreCase))))
            {
                // An older one stands in for a newer one that cannot be loaded only where the window works with it.
                // (Beside a running UIFramework Bind takes that one whatever the candidate; the check after it speaks.)
                if (running == null && Older(VersionAt(candidate), required))
                {
                    CPH.LogWarn(LogPrefix + " " + candidate + " is older than the window works with (UIFramework " + Shown(required) + " or newer) and is not used.");
                    continue;
                }
                try
                {
                    if (Bind(candidate)) { bound = true; break; }
                    CPH.LogError(LogPrefix + " " + candidate + " has no UIFramework.Entry.Show; a newer or older build than this action expects.");
                }
                catch (SharedFrameworkRefused ex)
                {
                    // The same for every candidate: said once.
                    refused = ex.Message;
                    CPH.LogWarn(LogPrefix + " " + refused);
                    break;
                }
                catch (Exception ex)
                {
                    CPH.LogError(LogPrefix + " " + candidate + " could not be loaded: " + ((ex as TargetInvocationException)?.InnerException?.Message ?? ex.Message));
                }
            }
            if (!bound)
            {
                Ask(refused ?? "No installed UIFramework.dll could be loaded; the log names each one and why.\n\nReleases: " + FrameworkReleasesUrl, MbOk, MbIconWarning);
                return false;
            }
            // What Bind took is what counts: a UIFramework another extension loaded while a question was up is shared,
            // however old, and only a restart replaces it.
            if (Older(VersionRunning(_show.DeclaringType?.Assembly), required))
            {
                FetchRequired(dll, required);
                return false;
            }
            Volatile.Write(ref _shownSchema, schema);
            // False: a window for this settings file was open already and came to the front; the run that serves it
            // pumps for it, so this one does not drain the queue beside it.
            if (running != null && File.Exists(dll) && !string.Equals(running.Location, dll, StringComparison.OrdinalIgnoreCase) && _show.DeclaringType?.Assembly == running)
                CPH.LogInfo(LogPrefix + " UIFramework " + VersionOf(running) + " is running already in this Streamer.bot; " + Path.GetFileName(Path.GetDirectoryName(dll)) + " is used from the next start of Streamer.bot.");
            if (Serve(schema))
                Pump();
            return true;
        }
        catch (Exception ex)
        {
            string why = (ex as TargetInvocationException)?.InnerException?.Message ?? ex.Message;
            CPH.LogError(LogPrefix + " The settings window failed: " + why);
            Ask("The settings window failed.\n\n" + why, MbOk, MbIconWarning);
            return false;
        }
    }

    // Streamer.bot recompiles or shuts down: close the window without asking.
    public void Dispose()
    {
        try { if (SettingsPath != null) _close?.Invoke(null, new object[] { SettingsPath }); } catch (Exception) { }
    }
}
