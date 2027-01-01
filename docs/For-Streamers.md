# For streamers

An extension you imported into Streamer.bot opens its settings in a UIFramework window. This page says what that puts
on your PC, what it asks you, and what you can turn off. For building such a window yourself there is
[Getting started](Getting-Started.md).

`<Streamer.bot>` stands for the folder your Streamer.bot is in.

## The first open

The window is drawn by one file, `UIFramework.dll`, which all extensions built on UIFramework share. As long as it is
not there, opening the settings asks whether to download it:

- **Yes** downloads it from this repository's [releases](https://github.com/aaskjer/UIFramework-Streamer.bot/releases)
  into `<Streamer.bot>\UIFramework\lib\<version>\`, checks it against its published SHA-256 and opens the window.
- **No** opens the `lib` folder, for a DLL you have already. It goes into a folder named after its version, for example
  `lib\4.0.0\UIFramework.dll`.
- **Cancel** leaves everything as it is. The next time you open the settings, the question is back.

The extension itself works without the window too: it reads its settings file, which can also be edited by hand.

## Updates

When a newer UIFramework is out, opening the settings asks before anything is downloaded:

- **Yes** downloads it. The dialog says whether it takes effect at once or after the next start of Streamer.bot. There
  is no hurry with that: until then everything goes on with the version you have.
- **No** skips this version, for every extension. The next one is offered again.
- **Cancel**, or closing the dialog, means "not now". The window then shows the version at the top until you take it or
  skip it.

Once per Streamer.bot start, a line in your chat names new releases of UIFramework and of the extensions built on it.
While no broadcaster account is connected, it is a Windows notification instead. The switch *Tell me about updates* on
an extension's About page leaves that extension out.

## Stable releases and pre-releases

The update question and the notice name stable releases only. For pre-releases too, switch *Stable releases only* off on
the About page of any extension. It holds for every extension, and each release is then named with its kind. A window
that needs a newer UIFramework than the stable one offers the pre-release it needs either way.

An extension that came out before UIFramework 4.0.0 may still offer a pre-release, above all for the first download.
[Loader.md](Loader.md) says which settings action does what.

## Turning the update check off

Put this into the file `<Streamer.bot>\UIFramework\loader.json`. It holds for every extension at once:

```json
{ "autoUpdate": false }
```

If the file is there already, the entry goes beside the others: `{ "stableOnly": true, "autoUpdate": false }`. The
window then opens with the version it has and asks nothing, and the notice in chat leaves UIFramework out.

For one extension alone, `"autoUpdate": false` goes into its `uiframework.layout.json`, in the folder `UIFramework`
next to its settings file.

## Your settings and your window

- **Settings** are saved in a file of the extension's own in the Streamer.bot folder. Importing a new version of the
  extension does not touch it. If the file gets damaged, the extension takes the backup of your last save, and the log
  says so.
- **The pen** at the bottom left lets you rename, move and hide fields and pages, and change the colour, the language
  and the size of the window. [Customize.md](Customize.md) shows how. These changes survive an import as well.
- **To another PC:** with the pen on, *Export* in the bar at the top writes the settings to a file, and *Import* reads
  it in again.

An extension can lock its window; then there is no pen, and no export and import.

## When the window does not open

| You see | What to do |
|---------|------------|
| *The settings window cannot open*, and *did not run. Is it enabled?* | The extension's action is switched off. Enable it in Streamer.bot's *Actions*. |
| The same, and *There is no action named …* | The action was renamed or deleted. Give it back the name in the dialog, or import the extension again. |
| The same, and *ran but did not answer with its settings* | The extension's code did not compile, or its sub-action is off. Import it again; if that does not help, report it to the extension's maker, with the lines from Streamer.bot's *Log* tab. |
| *The download failed* | The dialog says why. Try again in a moment, or put the DLL into the folder that opens. |
| UIFramework *needs a newer settings action* | The extension is older than the UIFramework on your PC. Update the extension. |
| Nothing at all | The settings action did not run. Look at its trigger and at Streamer.bot's *logs* folder. |

Trouble with what an extension does goes to its maker; the About page has the link. Trouble with the window itself goes
into an [issue](https://github.com/aaskjer/UIFramework-Streamer.bot/issues) here, with the UIFramework version the log
names.
