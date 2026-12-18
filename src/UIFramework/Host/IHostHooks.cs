using System.Collections.Generic;
using System.Windows;
using Newtonsoft.Json.Linq;

namespace UIFramework
{
    /// <summary>
    /// What the host does that the framework cannot know about: applying saved settings to Streamer.bot
    /// (cooldowns, timers, OBS), answering a Test button, building a page of its own, reading its log.
    /// Every method has a default so a host implements only what it needs.
    /// </summary>
    public interface IHostHooks
    {
        /// <summary>Called on the window's thread after a successful save with the settings as written.
        /// Anything that has to run on Streamer.bot's thread is queued here and applied by the stub once the
        /// window closes; see <see cref="Shell.Run"/>.</summary>
        void OnSaved(JObject settings);

        /// <summary>A Test button or an action field. Returns a short status line for the footer, or null.</summary>
        string Test(string name, JObject settings);

        /// <summary>A page the spec marks as custom. Returns null to leave the page out.</summary>
        FrameworkElement BuildPage(string pageId, PageContext context);

        /// <summary>The host's own log entries for the Log page, in the order they were written (oldest first): the page
        /// puts the newest first, and of the lines of one second the last written. Null hides the page.</summary>
        IEnumerable<LogEntry> ReadLog();

        /// <summary>Rows for a setting of kind "table", as a JSON array of objects keyed by the schema's columns.
        /// Null or empty shows the table's empty text.</summary>
        string ReadTable(string key);

        /// <summary>What the emote pictures of Twitch emote cells are looked up with, as JSON: <c>twitchUserId</c>
        /// (the broadcaster, for the channel's 7TV, BTTV, FFZ and Twitch emotes), <c>clientId</c> and <c>token</c>
        /// (for the Twitch API). Null asks only the global 7TV, BTTV and FFZ sets.</summary>
        string EmoteSources();

        /// <summary>Looks at the settings about to be saved and names what would not do what it looks like, one
        /// problem per line; the window shows them and asks whether to save anyway. Null or empty: nothing to say.</summary>
        string Validate(JObject settings);

        /// <summary>The names of Streamer.bot's user groups as a JSON array, for the chips of a grouplist field to
        /// suggest. Asked once per window, off the window's thread. Null: nothing to suggest.</summary>
        string Groups();

        /// <summary>The options of a dropdown that takes them from the project (<c>optionsFrom</c>), by its key, with
        /// the values as they stand in the window: a JSON array of "value", "value|Label" or
        /// <c>{ "value", "label" }</c>. Null: the project names none.</summary>
        string Options(string key, JObject settings);

        /// <summary>Whether the host reads and writes Streamer.bot's persisted globals for the window (a setting with
        /// <c>global</c>): a settings action from stub 0.3.3 on does. Without it such a field is shown locked.</summary>
        bool HasGlobals { get; }

        /// <summary>The text of a persisted global, or null when there is none.</summary>
        string GetGlobal(string name);

        /// <summary>Writes a persisted global; an empty text clears it. False when it could not be handed over.</summary>
        bool SetGlobal(string name, string value);

        /// <summary>The actions the window watches (<c>window.actions</c>), by their ids with commas between them: for
        /// each whether Streamer.bot has it and whether it is enabled, as a JSON object of id to
        /// <c>{ "state": "on" | "off" | "missing", "name": "what Streamer.bot calls it now" }</c>. Asked about once a
        /// second while the window is open, off the window's thread. Null: the host cannot tell (a settings action
        /// before stub 0.3.5, a preview), and every watched action counts as enabled.</summary>
        string ActionStates(string ids);

        /// <summary>Enables or disables an action of Streamer.bot, for a switch that sets one (<c>setsAction</c>).
        /// False when it could not be handed over.</summary>
        bool SetAction(string id, bool enabled);
    }

    /// <summary>A hooks implementation that does nothing, for previews and hosts without extras.</summary>
    public class NoHooks : IHostHooks
    {
        /// <summary>Does nothing.</summary>
        public virtual void OnSaved(JObject settings) { }
        /// <summary>Null: no status line.</summary>
        public virtual string Test(string name, JObject settings) => null;
        /// <summary>Null: no page of its own.</summary>
        public virtual FrameworkElement BuildPage(string pageId, PageContext context) => null;
        /// <summary>Null: no Log page.</summary>
        public virtual IEnumerable<LogEntry> ReadLog() => null;
        /// <summary>Null: the table shows its empty text.</summary>
        public virtual string ReadTable(string key) => null;
        /// <summary>Null: only the global 7TV, BTTV and FFZ sets.</summary>
        public virtual string EmoteSources() => null;
        /// <summary>Null: nothing to say before a save.</summary>
        public virtual string Validate(JObject settings) => null;
        /// <summary>Null: nothing to suggest.</summary>
        public virtual string Groups() => null;
        /// <summary>Null: the project names no options.</summary>
        public virtual string Options(string key, JObject settings) => null;
        /// <summary>False: a setting kept in a global is shown locked.</summary>
        public virtual bool HasGlobals => false;
        /// <summary>Null: no global.</summary>
        public virtual string GetGlobal(string name) => null;
        /// <summary>False: nothing is written.</summary>
        public virtual bool SetGlobal(string name, string value) => false;
        /// <summary>Null: every watched action counts as enabled.</summary>
        public virtual string ActionStates(string ids) => null;
        /// <summary>False: nothing is switched.</summary>
        public virtual bool SetAction(string id, bool enabled) => false;
    }
}
