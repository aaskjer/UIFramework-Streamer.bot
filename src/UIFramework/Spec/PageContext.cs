using System;
using System.Collections.Generic;
using System.Windows.Media;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>
/// Everything a page builder gets: the settings as loaded, the defaults, the field factory bound to this
/// window, the parts registry for cross-page reads, and a line to the footer.
/// </summary>
public sealed class PageContext
{
    /// <summary>The window the page is built for.</summary>
    public WindowSpec Spec { get; internal set; }

    /// <summary>A declared text in the window's language: as the conventions or the project's own translations
    /// (Tx) have it, else as declared.</summary>
    public string Worded(string declared)
    {
        Lang lang = Spec?.Conventions?.Lang;
        return lang != null && lang.Translates ? lang.Text(declared) : declared;
    }
    /// <summary>The settings as loaded, without what the window holds unsaved (<see cref="LiveSettings"/>).</summary>
    public JObject Settings { get; internal set; }
    /// <summary>Every setting's default (<see cref="WindowSpec.Defaults"/>).</summary>
    public JObject Defaults { get; internal set; }
    /// <summary>The window's controls by setting key, for reading what another page shows.</summary>
    public WindowParts Parts { get; internal set; }
    /// <summary>The field factory bound to this window's settings and parts.</summary>
    public Fields Fields { get; internal set; }
    /// <summary>Where the framework's log lines go: Streamer.bot's log, or the preview's console.</summary>
    public IHostLog Log { get; internal set; }
    /// <summary>What the host does for the window: answers, saved settings applied, its own pages, its log.</summary>
    public IHostHooks Hooks { get; internal set; }

    /// <summary>Writes a line into the footer. Colour from the theme, an optional tooltip for the why.</summary>
    public Action<string, Color, string> SetStatus { get; internal set; } = (text, colour, why) => { };

    /// <summary>Redraws the refreshers registered for a page (<see cref="WindowParts.OnShow"/>), by page id: for a
    /// page a host in code builds, when what it shows changed.</summary>
    public Action<string> RefreshPage { get; internal set; } = id => { };

    /// <summary>Runs once every page is built, for wiring that reaches across pages (a field that follows a
    /// switch elsewhere).</summary>
    public List<Action> AfterBuild { get; } = [];

    /// <summary>The customise mode is on: fields are wrapped, values are not editable.</summary>
    public bool Customizing => Spec?.Customizing == true;

    /// <summary>The user's layout file, to write to in the customise mode.</summary>
    public LayoutFile Layout => Spec?.Layout;

    /// <summary>Rebuilds the window's content in place on the given page (null: the current one), after a layout change.</summary>
    public Action<string> Reopen { get; internal set; }

    /// <summary>Whether the customise mode's menus are filled only as they open (the window).</summary>
    internal bool MenusOnDemand;

    /// <summary>The page in front, by its id: where the customise mode's undo takes the window back to.</summary>
    internal Func<string> PageInFront;

    /// <summary>The settings as the window shows them right now, unsaved and transient values included; the
    /// loaded settings until the window is wired.</summary>
    public Func<JObject> LiveSettings { get; internal set; }

    /// <summary>Takes a list as it is now for saved: rows the project handed over (<see cref="ProjectRows"/>) are no
    /// change of the user's. Null until the window is wired.</summary>
    public Action<ListEditor, Newtonsoft.Json.Linq.JArray, bool> Rebase { get; internal set; }

    /// <summary>Runs what puts the project's answer to a setting into the fields, so that the footer's undo takes it
    /// back in one: a button's answer by itself, what a field or a panel asked for with the change it asked about.</summary>
    internal Action<Setting, Action> Placing = (setting, set) => set();

    /// <summary>Whether the footer's undo is putting values back right now: a field that asks the project does not ask
    /// about them.</summary>
    internal Func<bool> PuttingBack = () => false;

    /// <summary>Tells the footer's undo that a field went straight back: a list whose rows it names has unsaved
    /// changes.</summary>
    internal Action HeldBack = () => { };

    /// <summary>Rows the project handed over for a list the user has typed in meanwhile: the list keeps what it shows, and
    /// the rows are what its changes count against.</summary>
    internal Action<ListEditor, Newtonsoft.Json.Linq.JArray> LateRows = (editor, rows) => { };

    /// <summary>Runs the action after every change to any field of the window (debounce it yourself).</summary>
    public Action<Action> OnAnyChange { get; internal set; } = listener => { };

    /// <summary>Saves what the window shows unsaved, as its Save button does, the check before saving and its
    /// question included. True when it is saved or there was nothing to save; false when that save did not happen
    /// (a number that is none, a warning the user declined). A button with <c>saveFirst</c> asks only after a true.</summary>
    public Func<bool> SaveChanges { get; internal set; } = () => true;

    /// <summary>The customise bar's Export and Import behind their file dialogs, by the file's path: what the
    /// tests drive, since a file dialog cannot be.</summary>
    internal Action<string> ExportTo { get; set; }
    internal Action<string> ImportFrom { get; set; }

    /// <summary>Opens a link or file with what Windows has for it; a failure is a warning in the log, behind the
    /// window's prefix.</summary>
    public void OpenUrl(string url) => Web.OpenUrl(url, Log, Spec?.LogPrefix);
}
