# Changelog

The release workflow puts the section for the tagged version into the GitHub release, so every version needs
its section here before the tag is pushed. Everything before 1.0.0 was published as a pre-release. Since 2026-11-08
only a round version (2.0.0, 3.0.0) is published as a stable release, every other one as a pre-release; a
pre-release can be marked stable afterwards, as 3.5.0 and 4.0.1 were. `lib/v3/latest.json`, which the
settings actions from 1.0.0 on read, names the newest release from 3.0.0 on and the newest stable one;
`lib/v1/latest.json` and `lib/v2/latest.json` name the last 1.x and 2.x for older settings actions.

## [4.2.0] - 2027-01-02

An extension can put its sections into another one, under one heading. The host block has the new `inside` for it; the settings action
is unchanged.

### Added

- **Sections inside another one, declared by the extension.** `.Section("Filter", page: "game", row: "board", inside: "Scoreboard")`
  puts a section below the heading "Scoreboard", as the customise mode does with a section of the user's own (`inside` in
  `window.sections`). The section around needs no setting and no declaration of its own. In the normal window it is a heading
  over the others, gone while none of them shows (unless it is pinned); in the customise mode it is a frame around them that can be moved, taken apart and reset.
  The user's layout has the last word, and one of their own by the same name stays the only one. An older window
  passes over `inside` and shows the sections without the common heading. `uiframework.layout.default.json` names it as `in`.

### Fixed

- **A section of the user's own keeps its lines on another page.** Sections in it that only the extension puts side by side (`row`) stood one
  under the other once the whole was moved to another page.
- **A section moved to another page stands on that page.** Where it had once stood in a section of the user's own there, it went
  back into that one.

## [4.1.1] - 2027-01-02

A condition and the user's *Hide* and *Show* switch the same thing, and sections with the same heading stay apart. The settings action
and the host block are unchanged.

### Changed

- **A condition and the user's *Hide* and *Show* switch the same thing.** A field with a condition (`showWhen`, its own or its section's, or
  the `shows` of a dropdown) is hidden and shown by it just as by hand, and its menu has *Hide* or *Show* like any other, where 4.1.0 had
  *Hide* greyed out. What the user picks counts until the condition says the same itself with the saved settings, so a warning
  hidden by hand is back when it is needed the next time. *Show* brings a field the condition hides, and in the layout file that is `shown`. A reset
  leaves the value of a field hidden by hand alone again, and the tour leaves its stop out.

### Fixed

- **Two sections with the same heading stay two.** Where the user named one section as the next one is called, or a translation had one
  heading for both, they were drawn as one, and the line the second shares with others (`row`) was lost. Sections are told apart by
  the name the extension declares now. An extension is no longer told that a section is split where only such a name made it look so,
  and the note about one that is names it as declared.
- **A button with an answer box stands at the fields of its row.** An action with `panel` on a `row`, or on a line the user put
  together, was at the height of the labels. Its answer goes under the whole line as before.

## [4.1.0] - 2027-01-02

Rows of a table can be removed with a right-click, and a switch stays where it is when its label wraps. The settings action and the
host block are unchanged.

### Added

- **The rows of a list shown as a table have a right-click menu with *Remove row*.** The button of that name, under the table and grey until
  a row was picked, was easy to miss. The menu removes the row it opens on, or all picked ones where that is one of them; in a cell
  being typed in it has *Cut*, *Copy* and *Paste* too, as before. Like the button and Delete, it is an unsaved change that undo takes
  back. Lists with `fixedRows` and read-only tables do not have it. An extension changes nothing for it.

### Changed

- **A field with a condition of its own (`showWhen`, or the `shows` of a dropdown) comes with it, hidden by hand or not.** *Hide* took it
  away for good, a warning that shows only when it is needed, too. In the customise mode *Hide* is greyed out for such a field; one
  hidden before shows again once its condition holds. Messages, a field the extension hides, and one only its section has a
  condition for stay hidden as before.

### Fixed

- **A switch stays where it is when its label wraps.** It stood in the middle of its label, so it went down with every further line, and
  two on one line were not level. It is level with the first line of its label now, the pill *Twitch only* too, and the text alone
  goes on below. So are the boxes of a `multi` field.

## [4.0.3] - 2027-01-02

Fields put together on one line stay there, and the customise mode shows what a condition hides. The settings action and the host
block are unchanged.

### Changed

- **The customise mode shows what a condition hides.** A field that its `showWhen` or its section's hides right now is half-transparent
  there and has the word *hidden* beside it, where it looked like any other field before. The tooltip of the word says that a condition does
  it. In the normal window nothing changes.

### Fixed

- **A field put into an empty place no longer sends another one a line down.** Where one field of the line was a little too wide for an
  equal share of it, a switch with *Twitch only* behind its label for one, the last field went below. On a line the user put together
  labels wrap now, and a wider field takes what it needs from the others; the fields go on more lines only where they do not fit beside
  each other that way. The rows an extension declares are as they were.
- **Fields on the About page keep to their `showWhen` and `requires` in the customise mode.** They stood there whatever the
  condition said.
- **A switch that sets an action of Streamer.bot (`setsAction`) shows in the customise mode whether the action is on.** It
  showed its default there.

## [4.0.2] - 2027-01-02

A section of the user's own has a frame in the normal window only where the user turns it on. The settings action and the host
block are unchanged.

### Changed

- **A section of the user's own has no frame in the normal window.** One with other sections in it had a frame there that nothing
  took away. *Frame in the normal window* in its heading's menu puts one around it, with fields alone in it too; the layout file
  keeps that as `sections.<page>.<name>.frame`.

## [4.0.1] - 2027-01-02

In the customise mode, a section of the user's own holds other sections, and a field goes anywhere on its line without moving
the rest. A read-only table sorts its numbers by their value. The docs start where a newcomer does, and the demo's import
compiles wherever Streamer.bot is installed. The settings action and the host block are unchanged.

### Added

- **Sections of the user's own.** A right-click on a free spot of a page, *New empty section*, adds one that stays without a field. It takes
  single fields and whole sections, which keep their heading in it and can be taken out again, by dragging or by *Move to
  section* in a heading's menu. *Delete this section* takes an empty one away.
- **Free places on a line.** The empty half beside a field of half the width, and the empty third behind two numbers, take a
  dropped field, the one on that line too. *Move left* and *Move right* (Alt+Left, Alt+Right) do it without the mouse, and *Close
  the gap* gives the room back to the fields of the line.
- The layout file has `fields.<key>.column` and `.columns`, and `sections.<page>.<name>.added` and `.in`. An earlier version passes over
  them: a field of half the width stands on the left there, and the sections stand one under the other.

### Changed

- **Moving a field leaves the others where they are.** What leaves a line in the customise mode leaves its place empty, where the
  fields behind it moved up before, and a field dropped between two lines gets one of its own.
- ***New section* in a field's menu** makes a section of the user's own as well: it stays when its field leaves, and takes others.

### Fixed

- **A field of half the width that `showWhen` hides leaves no blank strip.** The empty half beside it kept its height.
- **A click on a header of a read-only table (`table`) sorts numbers by their value.** The cells were compared as text: a rank
  column went 1, 10, 11, 2, and 52.468 stood behind 45.494.356. Numbers with separators for thousands count as numbers, rows that are
  equal in the column keep the order the project sent them in, and the order stays when the table is read again.
- **The demo's import compiles wherever Streamer.bot is installed.** Streamer.bot 1.0.7 had written the paths to Windows' DLLs
  relative to its own folder, and they only led somewhere with Streamer.bot directly under `C:\`. `tools/build-import.ps1`
  now writes them in full, for a project's own export too, and `-Check` names an import that still has the short ones.

### Docs

- `docs/For-Streamers.md` is new: the first download, updates, stable and pre-releases, and what to do when the window does not
  open. It is the page to link for the users of a project.
- `docs/Getting-Started.md`: what you need, the four words every page uses, *Before you share it*, the demo's trigger names
  among what to change, and how to get and run the scripts under *Keeping up*. The sample for a project you already have
  compiles as printed.
- `README.md` says where to start for streamers, project authors and contributors. Building, the preview, the folders and
  the releases are in `CONTRIBUTING.md` now.
- `docs/Customize.md` starts with a table of what to do for what. `docs/Loader.md` leaves the history of the settings action
  to this file.

## [4.0.0] - 2027-01-01

The first stable release since 3.5.0; what the pre-releases 3.6.0 to 3.10.0 brought is in it. New: the footer takes back
the last unsaved change on a page and goes from one unsaved change to the next, commands in texts show as code, the colour
picker can be cancelled, and updates are offered as stable releases only unless a user wants pre-releases too. A row a
project writes into its list while the window saves that list stays in it.

No project has to follow: every published settings action runs with it (`MinHostStub` stays 0.1.0). The new settings
action is 1.2.0; a project takes it with its own next update. In the host block only its `StubVersion` changed.

### Added

- **Undo in the footer.** The button that resets the page takes back the last unsaved change on that page, one per click.
  Once none is left it resets the page, with the question it always asked; its tooltip says which of the two it does. One
  change is a text typed, a dropdown or a slider moved, one box of a `multi` field, one name, one cell or row of a list. A
  page reset and everything a button's answer sets on that page go back in one click, and what a field with `ask` had
  set goes back with that field, also where the field itself is never saved (`transient`, a slider of presets). The
  project is not asked about values that go back. The field that changed is brought into view and blinks, of a list the
  row. Other pages and what is saved stay as they are.
- **From "3 unsaved changes" to the changes.** The number in the footer is a link now: a click opens the page and the tab
  of an unsaved change, brings it into view and lets it blink, and the next click goes to the next one. After
  the last it starts over. It begins on the page in front. A box of a `multi` field and a name added to a list are gone to
  one by one, a list shows the first row that changed. For names taken out the field itself blinks, and for a field that a
  condition hides right now the part of the page it belongs to. Tab reaches the link, Enter follows it.
- **Commands in texts as code.** Text in backticks, `` `/streamerfriends link` ``, shows without them in the code font on
  a grey ground: in help texts and tooltips, in notes, on the Help and About pages and in the tour. Up to 24 characters
  stay on one line, longer code breaks at its spaces only. A backtick without a second one on its line stays as written,
  an address in backticks is no link, and labels and headings are left alone. The search and a screen reader get the
  text without the backticks.
- **Cancel in the colour picker.** *Cancel* or Esc puts back what the field held when the picker opened, also an empty
  field or a colour's name. Until now every way out kept the colour last clicked. *Done* and a click beside the picker
  still keep it.

### Changed

- **Stable releases only is on by default.** The update dialog, the window's update pill, the update notice at the start
  and the trigger *Update Available* name stable releases only, of UIFramework and of every extension. Who wants
  pre-releases too switches *Stable releases only* off on any About page, which `UIFramework\loader.json` keeps as
  `"stableOnly": false`. Until now off was kept by saying nothing, so it is on once for everybody. The window writes
  that down when it opens, and the settings action 1.1.0 then follows as well; one before 1.1.0 goes on offering every
  release. A window that needs a newer UIFramework still offers the pre-release it needs.
- **Settings action 1.2.0.** It takes a `loader.json` that says nothing for stable releases only, also for the first
  download of UIFramework.
- **Reset page waits until nothing on the page is unsaved.** With unsaved changes the same button is the undo. A project
  that explains the button in its own tour (`resetPage`) may want to say so.
- **Texts that already have backticks look different.** Two on one line were shown as typed until now and make code from
  this version on. A project that marks its commands this way needs 4.0.0: an older window shows the backticks.
- **One button for a colour instead of two.** The button with the palette beside the swatch is gone: it did what a click
  on the swatch does. The swatch is reached with Tab and opened with Enter or Space, and a screen reader names it. The
  text `colour.pick` has left the language files with it.

### Fixed

- **A second click on the swatch closes the picker.** It closed and opened again at once.
- **A row written during a save was lost.** This concerns a list in a file of its own (`file`) with a `rowKey`, which the
  project writes to as well. A save reads the file, merges the user's changes into it and swaps the result in. What the
  project wrote between the read and the swap, a birthday from a chat command for example, was written over without a
  word. The window now compares the file once more before the swap and merges again when it has changed, up to five
  times. If it changes each time, the project's file stays as it is and the window says that it could not save. What is
  left is the swap itself, less than a millisecond.
- **For the moment of the swap such a file cannot be written into.** A project that writes straight into it tries again
  when that fails, as it does for a read. See *Writing it while the window saves* in [docs/Schema.md](docs/Schema.md).

## [3.10.0] - 2026-12-30

Each box of a `multi` field can say what it stands for, and the footer counts every box and every name that was changed.
The settings action stays 1.1.0. The host block's `S` takes `optionHelp`; a project refreshes it only to use that.

### Added

- **What an option means: `optionHelp`.** On a `multi` field, `optionHelp: new[] { "voice: Someone joins or leaves a voice
  channel." }` (in the schema `"optionHelp": { "voice": "..." }`) is the tooltip of that option's box. Until now every
  box showed the field's own `help`. An option without a text of its own still does, and the field's `help` stands on its
  caption. The texts are translated as option labels are, and the red **i** names one for an option the field does not
  have. See [docs/Schema.md](docs/Schema.md).

### Changed

- **Every box and every name counts.** Three boxes ticked in one `multi` field, or three names added to a `namelist` or
  `grouplist`, were "1 unsaved change". They are three now, in the footer and in the question on closing. A box put back
  as it was saved counts no more. A list's or a table's rows are still one change together.

## [3.9.1] - 2026-12-29

The window no longer freezes when a project writes to a long log, and typing no longer stutters beside an `auto` action's
box. The settings action stays 1.1.0 and the host block is unchanged.

### Fixed

- **A long log froze the window.** After each write to it, the Log page put all entries into its table one by one, also
  while another page was in front: about two seconds with 10,000 entries, seven with 20,000. They go in as a
  whole now, in under 0.2 seconds. A log written to behind another page is read once, when the Log page is shown.
- **Typing stuttered on a page with an `auto` action.** After each pause, and every few seconds with `every`, the window
  stood still until the project had answered, for up to 0.2 seconds. It goes on now, and the box keeps its last answer
  until the new one is there. The same goes for a dropdown with `optionsFrom` after the field it names has changed, and
  for the log.
- **A late answer could overwrite what was typed.** Where a value changed while an `auto` action's answer was on its way,
  the answer, and any `set` in it, is dropped: the project is asked again with the new values anyway.

## [3.9.0] - 2026-12-29

A project can limit or fix the window's width, the window opens where it was closed, switches with a long label stay two to
a line, and fields, buttons and tables are easier to read. A project gets triggers for a save, an update and Twitch's ad
breaks with one line. The settings action stays 1.1.0. The host block's `UiWindow` takes `minWidth`, `maxWidth` and
`fixedWidth` and has `StandardTriggers`; a project refreshes it only to use one of them.

### Added

- **Four triggers UIFramework fires itself.** `.StandardTriggers("Demo", "demo", adBreaks: true)` in the window declares
  *Settings Saved*, *Update Available*, *Ad Break Started* and *Ad Break Ended* for the streamer's own actions; the names
  and codes start with the two texts. A project without `releases` gets no *Update Available*, and the ad break
  triggers are left out unless asked for. See *UIFramework's own triggers* in
  [docs/Schema.md](docs/Schema.md#uiframeworks-own-triggers).
- **`UiAdBreak.Begin(CPH, args)`** opens the ad break's window as `Begin(args)` does and fires the two ad break triggers.
- **`UpdateNotices.OwnUpdateJson`** tells a project's host block of that project's newer release, once per Streamer.bot
  start, whichever project delivers the notice.
- **The window's widths.** `new UiWindow("My Project", minWidth: 600, maxWidth: 900)` limits how narrow and how wide the
  user can make the window, `fixedWidth: 700` leaves only its height to them. In the schema `"minWidth"`, `"maxWidth"`
  and `"fixedWidth"`. A window with a largest or a fixed width has no maximize button. It never gets narrower than its
  header and footer need.
- **The window's place.** It opens where it was closed, a locked window too; until now only its size was kept. Where it
  would reach past the monitors it is moved back onto them, and where no monitor shows it any more it opens in the
  middle of the screen. The layout file keeps it in `window.left` and `window.top`.

### Changed

- **Room between the fields.** Fields stand 8 pixels apart, and a page that starts without a heading has 12 above its first
  field. Until now a label touched the box above it. Pages a host builds in code on `Ui.PageStack` get it for their labelled
  fields too.
- **One corner for all.** Buttons, text boxes, dropdowns and their lists have corners of 4 pixels; it was 6, 2 or none. A text
  box shows the accent colour under the mouse and while it is typed in, not Windows' blue.
- **Pills that can be clicked** (an update, the framework's version) and the colour picker's presets answer the mouse as
  buttons do.

### Fixed

- **Disabled buttons looked like enabled ones.** They are faded now, *Remove row* without a selected row for one.
- **White text on a light accent.** *Save* on a yellow accent could hardly be read. Its text, and the tick in a check box, is
  black or white now, whichever reads better.
- **Table titles were cut off.** One too long for its column ends in an ellipsis and has the whole title in its tooltip.
- **The check boxes in tables** were Windows' own; they look like the window's others now.
- **A long label took the whole line.** A switch whose label did not fit into half the width went on a line of its own
  and left the other half empty. The label now wraps, and the next switch stands beside it. Below 120 pixels for the
  label, or where its longest word needs more, each switch still gets its own line.
- **A label with the Twitch-only pill** wraps too; it was cut at the window's edge.

## [3.8.9] - 2026-12-27

The About page is fixed. The settings action stays 1.1.0 and the host block is unchanged.

### Changed

- **About stays as the project declares it.** In the customise mode nothing on it can be moved, renamed or hidden, a
  project's own switch included, no field or section goes there, and its entry in the rail has no menu. What the layout
  file says about it is not read: a field that had been moved onto it or off it is back where the project puts it. This
  takes back what 3.8.5 allowed; Messages, Help and Log still take fields.
- **`uiframework.layout.default.json`** does not list About any more.

## [3.8.8] - 2026-12-27

Sections can be put around a pinned one again, and half the width is one click. The settings action stays 1.1.0 and the
host block is unchanged.

### Added

- **Half width in the corner.** A button left of the box that keeps a section's fields gives the section half the width
  and takes it back, as the menu's entry does. It is greyed for a pinned section, which keeps its width.

### Changed

- **Around a pinned section.** A section dropped above a pinned one, or under the section above its line, goes beside the
  pinned one, into the column nearest to the drop. On an edge where the next column is taken, it goes on top of that
  column. The pinned one keeps its line, its column and its width.
- **The box that keeps a section's fields** has a shorter tooltip.
- **A `path` field declared for a file (`files`)** has the browse button only. The button that opens the folder stays on
  the other path fields.

### Fixed

- **Thrown below the pinned line.** A section dropped under the one above a pinned line ended up below that whole line.

## [3.8.7] - 2026-12-27

A section dropped above a pinned one no longer slips out of sight. The settings action stays 1.1.0 and the host block is
unchanged.

### Fixed

- **A drop with no room stays where it was.** A section dropped above a pinned one, where nothing can go, was put below
  that whole line, often outside the visible part of the window, as if it were gone. Now nothing moves, and the pointer
  shows during the drag that it cannot go there. The same holds below a section pinned to the bottom.

## [3.8.6] - 2026-12-27

Pinning a section no longer pins the ones beside it, and changes in the customise mode show several times faster. The
settings action stays 1.1.0 and the host block is unchanged.

### Added

- **Sections of half the width.** *Half width* in a section's menu leaves the other half of its line empty. Taken away
  from another, a section keeps the width it had beside it, and so does the one left behind; until now both filled the
  line at once. Two halves can stand one under the other, on either side. The layout file keeps it in
  `sections.<page>.<name>.half`.

### Changed

- **A pin holds one section.** The pin of a section held its whole line, and every pin on that line was coloured. Now only
  the section clicked is pinned; those beside it can be moved, swapped or pinned themselves. The pinned one keeps its
  column and its width when they go: the column they leave stays empty and takes a section dropped there. The layout
  file keeps this in `sections.<page>.<name>.column`, `.columns` and `.depth`.
- **A faster customise mode.** Every change (a pin, *Keep its fields in it*, a move) builds the window anew, and most of that
  time went into the menus of all fields. A menu is now put together as it opens. In a window with some 340 fields
  a change took about 5 seconds and now takes about 0.4.

## [3.8.5] - 2026-12-27

Sections can be pinned, fields can stand under no heading again, and pills, chips, notes and the About page take more
from a project. The settings action stays 1.1.0. The host block's `Section` takes `under` and `pin`, `Section` and
`S` take `style`, `S` takes `files`; a project refreshes it only to declare one of them.

### Added

- **Pinned sections.** In the customise mode the pin in the corner of a section's frame keeps it on the line it is on,
  *Pin to the top* and *Pin to the bottom* in its menu at an end of its page, whatever is moved around it. At the
  bottom it stands at the window's lower edge while the page is short, and at the end of a long one. It keeps its place
  and its width without any field too. A project declares it with `.Section("Help And Links", pin: "bottom")` (`"top"`, `"bottom"`, `"here"`); the user can let go of it.
- **Swap.** *Swap with* in the menu of a field and of a section, or a drop with Ctrl held, has the two change places,
  each with the other's section, line and width.
- **Fields on Messages, Help, Log and About.** *Move to page* and the rail offer these pages too, for fields and sections.
  The project's switches on the About page can be sorted.
- **A box for *Keep its fields in it*** in the corner of a section's frame, beside the pin: the menu's entry with one
  click. It takes the place of the lock behind the heading.
- **Bold, italic, underlined, struck through.** *Style* in the menu of a field and of a section's heading writes the
  label of a field, a switch or a button, or the heading, in any of the four or several together. A project declares it
  with `style` (`S(..., style: "bold")`, `.Section("Setup", style: "bold underline")`).
- **A path that is a file.** `files: "png,jpg,webp"` on a `path` setting always opens the file dialog, also while the field
  is empty or holds a web address, with those kinds first (`"*"`: any file).
- **Red.** `error` is a `tone` for a line in an action's answer and for a header pill, and a colour for the results of the
  Log page (`log.styles`). An older UIFramework shows it grey or leaves the colour out.
- **Placeholder chips under a text field.** `placeholders` works on a field of kind `string` or `text` too, on any page:
  a chip for each under the field, a click writes it at the caret.
- **Move to a tab.** *Move to page* in the customise mode opens the tabs of a page that has them, for a section and for
  a field, the other tabs of its own page included. The layout file keeps the tab in `fields.<key>.tab`.
- **Sections one under the other beside a tall one, declared.** `.Section(..., row: "r", under: true)` puts a section below
  the one before it in the row, in its column, which so far only the customise mode could do.
- **Switches on the About page.** A `bool` setting on the page `about` without a section stands under *Stable releases
  only*, in the same look, instead of above the page.
- **A layout from an answer.** An action's answer can carry `layout`, the JSON of a layout file, for a project whose
  restore brings one back.
- **A note that stands out.** A note on a page whose text begins with 💡 or ⚠️ is a box with a coloured bar and a symbol,
  and the first of several lines is its heading. Every other note stays grey text.
- **The search finds more.** A dropdown by its choices, and a folded note by its label and its text; going to the note
  opens it.
- **A text field's default text is checked** for placeholders its `placeholders` do not list, as a message's is.

### Fixed

- **A field could not be put among those without a heading.** Dropped on or beside a field before the first heading, it
  kept its section and pulled the fields after it in as well. It stands under no heading now, *Move up* included.
- **A third field landed on a line of two.** A field dropped beside one that had left a shared line joined the old
  neighbour too.
- ***Half width* stayed greyed out** for a field whose neighbours on the line had been moved away.

### Docs

- `docs/Customize.md`: pinned sections, swapping, fields on the framework's own pages, *Move to page* with tabs,
  `fields.<key>.tab`, *Style*, and `pin`, `at` and `order` of a section.
- `docs/Schema.md`: the tone `error`, notes that stand out, `placeholders` on a text field, `style`, `files`, and `under` and
  `pin` for a section.

## [3.8.4] - 2026-12-27

The Status Log can always be filtered for errors and warnings. The settings action stays 1.1.0 and the host block is
unchanged.

### Changed

- **The Status Log always offers ERR, WRN, INF and DBG.** Its level filter listed only the levels the day had, so on a
  quiet day there was no way to ask for errors or warnings. A level the day has none of shows an empty list.

## [3.8.3] - 2026-12-27

A masked field with a long value stands beside another field, and the points pill shows only in projects with points.
The settings action stays 1.1.0 and the host block is unchanged.

### Fixed

- **A masked field with a long value took the whole line.** With a bot token in it, two fields of *Half width*, or
  one dropped beside the other, still stood one under the other, each over the whole line: the row counted the token's
  full length as room the field needs. A masked field gives way now like any other text field.
- **The points pill showed in projects without points.** With Currency Core or LOYALTY POINTS installed, every window
  had a pill like `LOYALTY POINTS: points` in its header. It shows only where the project declares `pointsVariable` or
  `pointsName`.

### Docs

- `docs/Schema.md`: when the window shows an installed points system.

## [3.8.2] - 2026-12-26

On a page the user sorted, what a project adds in an update shows where the project declares it. The settings action
stays 1.1.0 and the host block is unchanged.

### Fixed

- **A new field stood at the end of its section on a page the user had sorted.** Whoever had dragged a field on a page
  found a switch an update puts on top of a section below the fields it switches, and a new section at the end of the
  page. A new field now goes behind the nearest one the project declares before it in its section, or on top when it is
  declared first; a new section goes behind the one declared before it, or above the first. What the user sorted keeps
  its order, and nothing new goes between two fields or sections that stand side by side. *Reset this field* gives a
  field back to the same place.
- **On a page with tabs, a new field could go by a section of the same name on another tab.** Each tab is placed on its
  own now.

### Docs

- `docs/Customize.md`: where a field without an order goes.

## [3.8.1] - 2026-12-24

A group taken out of a `grouplist` no longer opens the list of groups over the names left. The settings action stays
1.1.0 and the host block is unchanged.

### Fixed

- **Taking a group out opened the list of groups.** Since 3.8.0 the names stand under the box, so the list lay over
  them and had to be closed before the next one could be taken out. The cursor still goes to the box; the list stays
  closed until the box is typed in or clicked, or Down is pressed.

## [3.8.0] - 2026-12-24

A name list can ask what a name belongs to, a platform for one, and its names stand under its box. The window's
release check gives GitHub ten seconds instead of three. The settings action stays 1.1.0 and the host block is
unchanged.

### Added

- **A dropdown before a name list's box.** A `namelist` or a `grouplist` whose `options` have values of more than one
  character (`"twitch|Twitch"`, `"youtube|YouTube"`, `"kick|Kick"`) shows them in a dropdown before the box, on one
  line with it. A name is stored with the value picked (`kick:alice`) and shown as `Kick: alice`; a group taken for one
  is still suggested for the others. Names stored without one stay as they are. Options of one character name symbols,
  as before.

### Changed

- **The names of a list stand under its box.** They stood before it and pushed the box on, to the side and down a line,
  with every name added. Now the box stays where it is, in every `namelist` and `grouplist`.

### Fixed

- **`Version check failed` in the log after a Streamer.bot start.** A window opened in Streamer.bot's first minute
  could log `Version check failed` with a cancelled task and show no update, though GitHub had answered at once:
  Streamer.bot is busy then, and the answer was handled after the three seconds the check waited. It waits ten now.
  The check runs beside the window, so the window opens as fast as before.

### Docs

- `docs/Schema.md`: the `options` that say what the names of a `namelist` or a `grouplist` belong to.

## [3.7.3] - 2026-12-23

Export and import no longer lose settings or save wrong ones. The settings action stays 1.1.0 and the host block is
unchanged.

### Fixed

- **An export over the settings file destroyed the settings.** Export no longer writes over the settings file, a
  list's own file, a `.bak` of these or the layout file; a dialog asks for another name.
- **An import saved values it should refuse.** A setting no field shows (a `hidden` one) is held to its declaration:
  its kind, `min` and `max`, its options, its columns. A list with a row or a cell it cannot hold is refused as a
  whole, and the dialog names the row and the column.
- **An import refused a `pairs` list from a settings file.** There it is stored as text, and is now taken as that.
- **An import of a file whose `host` is no text failed without a message.** It counts as no host name now.
- **A damaged settings file could replace a good `.bak`.** One that is JSON but no object (`[1,2]`, `null`) no longer
  becomes the `.bak` on the next save.
- **Editing a row in a small list dropped what no column shows, in every row.** The row editor keeps these properties
  now, as the table does.

### Docs

- `docs/Schema.md`: what an export does not write over, what an import checks, and what a list's row keeps.

## [3.7.2] - 2026-12-23

In Streamer.bot's log each line of the update notice stands under the project it is about. The settings action stays
1.1.0. The new prefix needs the refreshed host block; a project takes it with its own next update.

### Fixed

- **Updates in the log under the wrong project.** One project delivers the notice for all of them, and its action's
  name stood in front of every line, so an update of Hangman Game read `[PresencePoints] Update: …`. Now it reads
  `[Hangman Game] Update: …`, by the title of the project's window, and UIFramework's own update
  `[UIFramework] Update: …`. While the project that delivers the notice still has an older host block, its action's
  name stays in front. The notice in chat and the Windows toast are unchanged.

### Docs

- `docs/Schema.md`: what stands in front of the update lines in the log.

## [3.7.1] - 2026-12-20

In the customise mode every section stands in a light frame. The settings action stays 1.1.0 and the host block is
unchanged.

### Changed

- **Sections framed in the customise mode.** A section's heading and its fields stand in a light frame, so it shows
  at a glance which fields belong to which section, also where sections stand side by side. The edge a dragged
  section would go to is still marked in the accent colour, and nothing inside the frame moves for it. Outside the
  customise mode nothing changes.

### Fixed

- **A test of a retried save failed now and then.** Its helper thread raced the save's retry. The test now does the
  project's part between the failed swap and the retry, through `SettingsStore.BeforeRetry`, a hook for tests that
  waits 40 ms as before.

### Docs

- `docs/Customize.md`: the frame around a section.

## [3.7.0] - 2026-12-20

On the About page, what a project needs or how to support it stands over the full width between the credits and
the two columns of links. The settings action stays 1.1.0. The host block's `UiSection` takes `Wide()`; a project
refreshes it only to declare that.

### Added

- **Wide sections on the About page.** A section with more than links (a note, a command), such as *Needs a points
  system*, stands over the full width under the credits, in the order the project declares them; as many as it
  likes. A section of links only, such as *Help*, stays in the left column beside *Project*. `H(...).Wide()` puts a
  section over the full width whatever its lines, `.Wide(false)` in the column (in the schema `"wide"` on the
  section). An older UIFramework leaves every section in the column.

### Fixed

- **Tabs declared for the About page** put a page of fields in its place, without the framework's watermark. They
  are left out now, with a problem that says so.

### Docs

- `docs/Schema.md`: wide sections, and that nothing a project declares removes or covers the watermark.

## [3.6.0] - 2026-12-20

The window opens at the size it was closed with, and the customise mode shows and sets that size. Its hint is
shorter. The About page says what the project does, has its credits as a table with links, and its sections beside
the project's links. The settings action stays 1.1.0. The host block's `About` takes `description` and credits as
`Credit` lines; a project refreshes it only to use them, and then sets `requires: "3.6.0"`.

### Added

- **The window keeps its size.** Closed, it writes its size into the layout file (`window.width`, `window.height`,
  and `window.maximized` where it was maximized) and opens with it next time, a locked window too. Closed at the
  size the extension declares, the file keeps none. A kept size is never smaller than the window's least, nor
  larger than the screen. Before, every window opened at the declared size.
- **The window's size in the customise mode.** Beside *Help under fields* the bar shows the window's width and
  height, following it while it is resized. A size typed there the window takes at once (Enter, or leaving the
  box); the arrow beside it goes back to the declared size. `uiframework.layout.default.json` names the declared
  size under `window`.
- **What the project does, on its About page.** `About(description: "…")` (in the schema `about.description`) is a
  line under the version.
- **Credits as a table.** `About(credits: new[] { Credit("Responsible", "aaskjer"), Credit("Built for", "…") })` (in
  the schema `about.creditRows: [ { label, text } ]`) puts them in a box headed *Credits*, the labels grey in a
  column of their own, like an action's answer. Credits as one text under the name stay as they were.
- **Links in the description and the credits.** `[Streamer.bot](https://streamer.bot)` in them is a link with its
  address as its tooltip.

### Changed

- **The About page's links in two columns.** The project's sections stand on the left; on the right, under
  *Project* (before: *Links*), *GitHub · Releases*, the project's own links, *Report something that looks wrong* and
  *UIFramework · Streamer.bot*, links that belong together on one line. A window too narrow for both has them under
  each other, and a project with only one of them has it over the full width. In `conventions/keys.json` an entry
  of `about.links` can be a list of links that share a line.
- **A shorter hint in the customise mode.** It says that fields, headings and pages are dragged and have a menu
  (right-click or the Menu key); how a drop lands, the shortcuts and what the menus hold were said in the tooltips
  and the menus already. Four lines in a narrow window became two.

### Docs

- `docs/Customize.md`: the window's size in the bar, `window.width`, `window.height` and `window.maximized` in the
  layout file and in the declared layout. `docs/Schema.md`: the declared `width` and `height` are where the window
  starts, and the About page as it is now. `docs/Conventions.md`: links that share a line. The example game shows
  the description and the credits table.

## [3.5.0] - 2026-12-20

Fields of half the width stand one under the other, and a number with no other number beside it is a real half.
The settings action stays 1.1.0 and the host block is unchanged.

### Changed

- **Halves one under the other.** A field of half the width dropped on the top or bottom half of another gets a
  line of its own, half the width, as a drop there does for any other field. Before, it slid up beside the half
  before it, so two halves could only share a line. Two halves one after the other that were never dragged still
  share one.
- **A number by itself is half the width.** A number with no other number before or after it was drawn as one of
  three cells, two of them empty (a third of the line), or as one of two in a section beside another: half the
  width in look only. It is a field of half the width now, in every section where numbers share a line: it lines
  up with the other halves, shares a line with a half beside it, and *Half width* is ticked in its menu. Taken
  off, the number gets the whole line, kept in the layout file as `"half": false`. Numbers that follow each other
  still share a line, three to it.

### Docs

- `docs/Customize.md`: halves one under the other, a number by itself, and `"half": false` in the layout file.
  `docs/Schema.md`: a number by itself takes half the line.

## [3.4.0] - 2026-12-18

Updates say whether they are a pre-release or a stable release, and a switch offers stable releases only. The
settings action is 1.1.0 now; `MinHostStub` stays 0.1.0, so a project on an older one goes on as it is (every
release offered, its kind not named) and takes the new one with its next update. The host block carries the new
number only, so refreshing it is optional.

### Added

- **Stable releases only.** A switch on every About page, kept for every extension in `UIFramework\loader.json`
  (`"stableOnly": true`): the window's update pill, the update notice at the start and the settings action's update
  dialog (1.1.0) name only stable releases, of UIFramework and of each extension. A window that needs a newer
  UIFramework than the newest stable one still offers the pre-release it needs, and says it is one.
- **`latest.json` names the kind** (`prerelease`) and the newest stable release of its line (`stable`, with its
  `version`, `url`, `sha256` and `minHostStub`). The release workflow writes both; where the file names no stable
  release yet, it takes the newest one from GitHub's releases (3.0.1 for `lib/v3`).

### Changed

- **Updates name their kind.** The window's title and pill (*Update v3.7.0 (pre-release)*), the UIFramework pill,
  each update in the notice at the start (*Hangman Game v13.2.0 (pre-release), UIFramework v3.4.0 (stable)*) and
  the settings action's update dialog (*3.4.0, a pre-release*). A pre-release's dialog says where to switch to
  stable releases only.
- The notice's lines in the log put their own words after a dash (*- this Streamer.bot runs v13.1.1: \<link\>*), as
  the re-import line does, instead of a second pair of brackets.
- What `updates.json` kept from before 3.4.0 does not know the kinds: it is asked for again once.

### Docs

- `docs/Loader.md`: `stableOnly` in `loader.json`, `prerelease` and `stable` in `latest.json`. `docs/Schema.md` and
  `docs/Getting-Started.md`: the kind in the update notice and the switch.

## [3.3.0] - 2026-12-18

A project can put sections side by side. The settings action stays 1.0.1. The host block's `Section` takes `tab` and
`row`; a project refreshes it only to declare those.

### Added

- **Sections side by side, as the project declares them.** `.Section("Twitch", page: "friends", tab: "platform",
  row: "platforms1")` (in the schema `{ "name", "page", "tab", "row" }` in `window.sections`): sections naming the
  same row, one after the other, share a line, as the customise mode puts them. `tab` keeps `row` and `keepFields`
  to one tab of the page, where two tabs have a section of one name. The user's layout has the last word, `""` puts
  a section on a line of its own, and *Reset this section* and *Reset layout* bring the declared row back.
  `uiframework.layout.default.json` carries the row. A window before 3.3.0 shows the sections one under the other.

### Docs

- `docs/Schema.md`: `row` and `tab` on a section. `docs/Customize.md`: a section's `row` in the layout file and in
  `uiframework.layout.default.json` against the declared one.

## [3.2.0] - 2026-12-18

The customise mode takes back its last change, puts a field into another section or a new one, gives a field half
its line, stands sections one under the other beside a taller one, and a section can keep its fields while it moves
as a whole. Two sections of one name on two tabs no longer share their entry in the layout file. The settings
action stays 1.0.1. The host block's `Section` takes `keepFields`; a project refreshes it only to declare that.

### Added

- **Undo in the customise mode.** Ctrl+Z, or the new arrow in the mode's bar, takes back the last change: the
  layout file and a language of the user's own go back to how they were before it, and the window shows the page the
  change was made on. It goes back up to 50 changes, one at a time, a *Reset layout* too; *Done* ends them. In a text
  box Ctrl+Z still takes back the typing. *Reset layout* has the arrow of the footer's *Reset all* now.
- **Move to section.** A field's menu in the customise mode lists the other sections of its page (on a page with
  tabs, of its tab) and puts the field at the end of the one picked. *New section…* asks for a name and starts a
  section with the field, right under the one it was in. The name of a section the extension declares, as shown or
  as declared, brings that section back. A section whose fields had all been moved out of it could only be had again
  by resetting the whole layout or by editing the layout file.
- **Sections that keep their fields.** *Keep its fields in it* in a heading's menu binds the fields to their section:
  they can be sorted within it, but none leaves it (by a drop, Alt+Up or Alt+Down, *Move to page*, *Move to
  section*), and no other field joins it. The section still moves with all its fields, and a lock behind its heading
  shows the bond. A project declares it with `.Section("SteamGrid DB", keepFields: true)` (in the schema
  `window.sections: [ { "name", "keepFields": true } ]`); the user turns it off or on per section, kept in the layout
  file as `keepFields`.
- **Sections one under the other beside a taller one.** On a line of sections side by side, a section dropped on
  the top or bottom half of another goes above or under it in its column, instead of onto a line of its own above or
  below the whole line. Beside a tall section, two short ones can stand one under the other. The layout file keeps it
  as `under` with the section; *Move up*, *Move down* and *On a line of its own* still take a section out of the line.
- **Half width.** *Half width* in a field's menu gives the field half its line in the customise mode, with no
  other field beside it; two such fields one after the other share a line. Kept in the layout file as `half`.

### Fixed

- **A section of the same name on two tabs.** The layout file kept a page's sections by their name alone. With a
  "Discord" section on two tabs of one page, a section put beside one of them was undone in the same save by the
  other, which stood alone, so nothing could stand beside Discord. Each tab's sections are kept apart now, under
  `sections.<page>/<tab>`. What a layout file holds from before goes to the section of that name on each tab when
  the customise mode is next turned on, so nothing set so far is lost; outside the mode it reads as before.
- **The edge of a tab in the customise mode.** A step with Alt+Up or Alt+Down, or a drop below a tab's last field,
  could take a field into a section of another tab, and Move up or Move down took a section past the next tab's
  sections, where nothing visible changed. Fields and sections now stay within their tab.

### Docs

- `docs/Customize.md`: undo, *Move to section*, *New section…*, *Half width*, sections one under the other in a
  column, sections that keep their fields, the sections of a page with tabs, and `half`, `under` and `keepFields` in
  the layout file. `docs/Schema.md`: `keepFields` on a section.

## [3.1.0] - 2026-12-18

The window no longer waits for a large log or for the values of the version before it, links are checked the same
way everywhere, and errors that went unseen are logged. The settings action stays 1.0.1, and the host block needs
no refresh.

### Changed

- **Read beside the window.** The Log page, Streamer.bot's log page and the old values (`window.adopt`) were read on
  the window's thread: a large log, or a Streamer.bot folder with many backups, held the window at every open, here
  up to 1.5 seconds. They are read on another thread now. What is there in a moment shows at once, as before. A
  slower log says "Reading the log…" until it is in; old values that come later go into the fields the user has not
  changed in the meantime. What a file held is remembered while the file stays as it was, so the next open before the
  first save does not read it again.
- **Links are checked.** A link the project declares (About, Help, its logo, a help text's) goes through the check a
  project's answer goes through (`Opener`): a web address, a file or a folder opens; a program or another kind of
  address does not, and the log says so. The list of what Windows would run, mount or install is longer (`.ps1xml`,
  `.msu`, `.iso`, `.rdp`, `.py` and more). A path on another computer (`\\server\share`, `//server/share`, a `file:`
  address with a host) is refused before anything looks for it: looking alone signs the user in to that computer.
- **Screen readers in the customise mode.** A field's frame and a section heading, which the keyboard reaches there,
  are groups named by the field's label and the heading's title. A screen reader said nothing on them before.
- **Emote pictures** are decoded at the size they are shown. A lookup or a picture whose answer stops halfway gives up
  after 5 seconds; the picture is tried again the next time it is shown.
- **Inside the DLL, nothing to notice.** Its code follows Microsoft's C# conventions (`src/UIFramework/.editorconfig`,
  checked by the build), every public member has a doc comment, and an error is caught by its kind where the code
  knows what can fail; where it calls into a project or runs on a thread of its own, it still catches everything and
  says why. CI builds with warnings as errors.

### Fixed

- **A list saved while the project wrote it.** When the swap of a save failed because the project was writing the
  list file, the next try wrote what the window had merged before, and the project's new rows were lost. Each try
  merges with the file as it is then.
- **The shared update state** (`updates.json`) was written over with an empty one when another program held it, and
  releases the user had put off or skipped were offered again. A held file is left alone and read again a few
  seconds later; only one that does not parse starts afresh.
- **A damaged settings file whose copy could not be made.** The dialog said the file was kept as `.broken` even when
  the copy failed (a full disk, a read-only `.broken`). It says so now, and the log has a line, for a damaged list
  file as well.
- **Errors that went unseen.** A search result that failed, and the building of the search's entries, swallowed
  their error; it reaches the window's handler now, which logs it and shows it under the red "i". The log folder's
  watcher no longer lets an error escape its thread. A window whose build failed is no longer kept in the list of
  windows whose tooltips the framework wraps, and the processes the framework starts for a link or a folder are
  disposed.

### Docs

- `docs/Schema.md`: a project that reads a list file while the window saves it waits and looks again, as
  `UiSettings.Load` does, and never writes a default file in its place.

## [3.0.4] - 2026-12-18

A dialog of the settings action no longer keeps Streamer.bot running after it closed. The settings action is
1.0.1 now; `MinHostStub` stays 0.1.0, so a project on an older one goes on as it is and takes the new one with its
next update. The host block carries the new number only, so refreshing it is optional.

### Fixed

- **A dialog of the settings action left open at exit.** The dialogs it waits on (fetch UIFramework, take a newer
  release, a download that failed, a window that cannot open) ran on a thread that kept Streamer.bot's process alive
  while the box was unanswered: closing Streamer.bot then left the process running without its window until someone
  answered the box. Such a dialog now runs on a background thread, like the note that does not wait (a save the
  project did not hear of) already did, and closes with Streamer.bot. While Streamer.bot runs, the settings action
  still waits for the answer as before.

## [3.0.3] - 2026-12-18

Three colours in a row fit on one line again, and a placeholder in a help text stands apart from the words around
it. The settings action stays 1.0.0, and the host block needs no refresh.

### Changed

- **Placeholders in help texts.** "The currency's name in chat ({pointsName})." was hard to read: the round brackets
  and the placeholder's braces ran into each other. A placeholder a help text names, `{name}`, `{/name}` or `%name%`,
  now shows in a code font and the accent colour: in the tooltip, in the line under the field, in a note, above a
  list and beside a message on the Messages page. Nothing to change in a project and no new syntax; `{{` and `}}`
  stay as they are. The saved and translated texts, the search and what a screen reader says are unchanged.

### Fixed

- **Three colours in a row** went onto two lines in a window of the default width once its page scrolled: the
  scroll bar left too little room, and the third colour stood alone under the other two. A colour's box is 8 pixels
  narrower now (84). It still shows every `#RRGGBB` whole, and a colour with an alpha such as `#80FF0000` as well.

## [3.0.2] - 2026-12-17

Two faults in how the settings window looks. The settings action stays 1.0.0, and the host block needs no refresh.

### Fixed

- **Empty tooltips.** A field without help showed an empty box when the mouse rested on it: a switch, a text or
  template field, a button, a table, any kind. Such a field has no tooltip now, and the window opens none whose text
  is empty.
- **A table without rows** said "Nothing here yet.", "Asking the extension…" or that the extension did not answer
  over its column headers, which hid their names. It says it under them now, inside the table's frame. A table with
  rows looks as before.

### Changed

- **Inside the DLL, nothing to notice.** The JSON reader that leaves a date as text is one (`JsonText`), what both
  forms of a list say and offer under their rows is one (`ListFooter`), and `ListFilter` no longer has a copy of
  `ListMerge.IsColumn`. A known key without options of its own gets a copy of the conventions' options instead of
  their list itself, which the window translated in place.

## [3.0.1] - 2026-12-14

A project on an older settings action opens its settings again beside a project on the new one, and a later major
version gets no `latest.json` of its own. The settings action stays 1.0.0 (a comment in it changed), and the host
block needs no refresh.

### Fixed

- **Older settings actions beside a project on v3.** 3.0.0 asked for the settings action 1.0.0. Only one UIFramework
  runs in a Streamer.bot, so wherever one project had loaded 3.0.0, the settings of every project on an older
  settings action stayed shut until its developer updated it. 3.0.1 serves every published settings action again:
  `MinHostStub` is back at 0.1.0, and a project on an older one uses 3.x once another project has installed it,
  until its developer ships the new one. Back in the DLL for that: the layout file, the declared layout and the
  user's own languages next to the settings file for a settings action before 0.4.0, the lock on a field with
  `global` for one without globals (before 0.3.3) with its text `field.global.locked`, and the pass for one that
  names no version. `UpdateNotices.Due` is back too, which the host block of 1.3.0 asks for its update notice. The
  two readers of older files that 3.0.0 dropped stay out.

### Changed

- **One `latest.json` from 3.0.0 on.** A later major version gets no line of its own: the release workflow writes a
  4.x to `lib/v3/latest.json` too, where the settings action 1.0.0 and the DLL's own update check read. Which
  settings action may take a release is said by its `minHostStub` alone. `lib/v1/` and `lib/v2/` stay as the
  settings actions before 1.0.0 read them, so those are offered no 3.x themselves.

## [3.0.0] - 2026-12-13

The v3 line. It brings the settings action 1.0.0 and needs it: `MinHostStub` goes from 0.1.0 to 1.0.0, so an
older settings action passes 3.0.0 over and gets no window from it. With that, what the DLL and the settings action
kept for older partners is gone, and so are two readers of older files and what nothing used any more. A handful of
small faults are fixed.

To move a project to v3, take the new settings action (`stub/Stub.cs`) and refresh its host block
(`tools/update-host-block.ps1`). A project that has not moved keeps the v2 line. Only one UIFramework runs in a
Streamer.bot: where one project has loaded 3.x, the settings of a project on an older settings action do not open,
and its dialog says to update it; where the older project loaded its 2.x first, a project on the new settings
action uses that one until the next start. So move the projects a streamer runs together at the same time.

### Removed

- **What the DLL kept for older settings actions.** The layout file, the declared layout and the user's own
  languages next to the settings file for a settings action before 0.4.0 (`ProjectFolder.Beside`,
  `WindowSpec.FilesBeside`, the `beside` parameters of `LayoutFile` and `OwnLanguage`); what a version before
  2.9.0 left there is still moved into the folder `UIFramework`. The lock on a field with `global` for a host
  without globals (`IHostHooks.HasGlobals`, `WindowSpec.HostHasGlobals`, the text `field.global.locked`). A
  settings action that names no version (one before 0.2.1) is refused like any other older one.
- **The theme from a project's settings file** (`LayoutFile.AdoptFromHost`). At the first open the window took
  `darkMode` or `DarkMode` from a settings file written before the project used the framework, and removed it
  there with `Egg`, `egg` and `rainbow`. These keys now stay where they are, and the window starts dark until the
  user picks a theme.
- **Log lines in columns** (`LogEntry.ParseColumns`). The Log page read the lines projects wrote before the
  format in brackets (`2026-10-25 11:26:50 START   user   [R1] Word: …`). Such a line is now shown as it is,
  without a time, a result or a user of its own.
- **Settings action: the answer under the old name.** A request's answer is read from the variable the request
  names (`uiframework.var`), which every host block since 1.0.0 answers into. The second variable, under the
  action's name alone, was for a host block from before that; it is no longer set or read.
- **Settings action: the check for a UIFramework before 1.9.0.** "The project did not answer" now reaches the window
  as that for a Try button, a table and the check before a save, whatever DLL runs. One before 1.9.0 (0.9.13 for the
  check) shows the marker as text.
- **The update notice for the host block of 1.3.0** (`UpdateNotices.Due`). Every host block from 1.4.0 on, nine
  minutes younger, asks through `DueJson`.
- **A window passed by the settings action is not looked at.** No settings action has passed one since 0.9.3. The
  line behind the red **i** about it is gone, and with it the case where a first argument that was no JSON object
  kept the window from opening.
- **What had no effect, or was there twice.** The `framework` section of the language files and of
  `conventions/keys.json` with `Lang.Framework`: labels for the theme, the language and the accent that no part of
  the window showed (it takes them from `ui`). `LayoutGroup.Folded` (`LayoutFile.GroupFolded` says it),
  `LayoutFile.ParseVersion` (`Web.ParseVersion` reads all it read, and more) and `FieldBinding.ResetToDefaults`
  (`FieldBinding.Apply(page, defaults, false)`). What a host in code can use stays, also where the window itself
  does not: `LogSpec.ResultStyle` and `Outcome`, `PageContext.RefreshPage`, `Ui.Banner`, `Icons.Pin`,
  `PageTabs.IndexOf` and `SelectionChanged`, `Conventions.KnownPlaceholders`.

### Changed

- **A table asks for its rows when its page is shown**, as a field with `auto` does, and no longer when the window
  opens (see *Fixed*). A project's `table` handler is not run for a page nobody looks at.
- **Tools: a project's scripts without the framework's comments.** The comments in `stub/` explain the framework,
  not the project that carries the code. `tools/update-host-block.ps1 -NoComments` writes the host block without
  them (the two markers stay, and so does every comment in the project's Window and Table; a block without
  comments is refreshed and checked that way from then on), and `tools/strip-comments.ps1` writes the settings
  action without them. The copies in `hosts/` carry the block that way; `stub/` and the example keep the comments.

### Fixed

- **A table asked the project too often.** Every table of a window asked for its rows at every open, whatever page
  it was on, and the one on the page shown first asked twice.
- **A null under an old key.** An old key (`aliases`) that held `null` in the settings file went over the default
  as null, so the field showed 0, an empty box or a switch that was off, where the project reads the default. It
  counts as no value now, like a null under the key itself.
- **Country names in a language Windows has none for.** A `country` field in such a language listed the countries
  in the language of Windows instead of in English.
- **Add row in a table without row numbers** (`rowNumbers: false`) started in the second column. In a short list it
  put the caret into a first cell that is read-only.
- **A minus in a number cell of a short list.** The row editor took digits only, where the table form of the same
  list takes a minus. Both do now.
- **Streamer.bot's log with a large day.** The page put a day's lines in one by one before it cut them down to the
  5,000 it keeps, which held the window on a page without `match`. It takes only the lines that stay.
- **The log pages after a change of the Windows theme.** Windows unloads a window's contents and loads them again
  then, and both log pages stopped following their folder for good. They go on, and read once for what was written
  meanwhile.
- **The row cap under Streamer.bot's log** was written with the thousands mark of Windows, not of the window's
  language.
- **"The project's handler failed"** behind the red **i**, where it said "game".

## [2.13.2] - 2026-12-12

A save takes the unsaved dots off a page's tabs. It comes with the DLL alone: the settings action stays as it is
(0.4.0), `MinHostStub` stays 0.1.0, and the host block needs no refresh.

### Fixed

- **The dots on a page's tabs after Save.** A tab that held unsaved changes kept its dot after a save while the
  footer said *Saved*, until a field changed again. A save now draws the dots anew, so no tab keeps one for what was
  just written; a change that reached the fields while the project checked the save is still unsaved and keeps its
  dot. The header pills are drawn anew with the saved values as well.

## [2.13.1] - 2026-12-12

Fields that share a line wrap in a narrow window, the window keeps the width its header needs, long page names in
the rail end in an ellipsis, and the update notice's lines in the log carry their links. It comes with the DLL alone: the settings action stays as it is (0.4.0),
`MinHostStub` stays 0.1.0, and the host block needs no refresh.

### Fixed

- **Fields side by side in a narrow window.** The fields of one line (a `row`, three numbers, two switches) ran into
  each other or out of the window when it was too narrow for them: four colour fields covered each other's picker
  buttons, and the last one went under the scrollbar. Now they go on as many lines as they need, each at least as
  wide as its control (a colour box with its swatch and button, a dropdown's longest choice), two and two rather
  than three and one; with room again they come back onto one line. A label longer than its field still ends in an
  ellipsis, and a button beside fields keeps its width. The text a field holds does not count: a long value in a
  text box scrolls and a paragraph wraps, so typing never moves the fields to other lines.
- **The window's least width.** The window is never narrower than its header and footer need: every pill whole
  beside the buttons with some of the page title, the footer's buttons on one line. With few pills that is the 560
  pixels it was; more pills make it wider, also one that comes later (an update). A page title too long for the
  room that is left ends in an ellipsis instead of being cut off.
- **Long page names in the rail.** A name breaks only between words. A word too long for the rail even in the
  smaller font ends in an ellipsis instead of being split ("Announcement / s"); the whole name is in the tooltip and
  is what a screen reader says.
- **The update notice in Streamer.bot's log.** Each line starts as the notice that names the update does: with the
  words before the list, in the project's language and its own `chatText` (*🔔 Updates are out:* unless the project
  says otherwise), then the update as the notice names it. A search for the chat line's words finds the lines
  beside Streamer.bot's copy of the message. What a line adds (the version that runs, what to do) stays in English,
  as the rest of the log. UIFramework's line has the link to its release now, and a project's *import it again*
  line the link to the project's newest release. "Open the settings of any game" became "any extension".

## [2.13.0] - 2026-12-12

A note can fold. It comes with the DLL alone: the settings action stays as it is (0.4.0), `MinHostStub` stays 0.1.0,
and the host block needs no refresh, since `label` on a setting is declared already.

### Added

- **A note that folds.** A `note` with a `label` of its own shows the label as a heading with an arrow and keeps its
  text hidden until the heading is clicked, or Enter or Space is pressed on it; a second click folds it again. For
  an explanation only some users need, such as how to make a webhook, which would otherwise push the fields apart.
  The text keeps its links, a fold starts closed each time the page is built, and a screen reader meets a button
  that expands and collapses. A note without a label stands open as before; the label the conventions make up
  from a key does not count. A UIFramework before 2.13.0 shows the text open and leaves the label out: set
  `requires: "2.13.0"` on the window where the heading matters.

## [2.12.0] - 2026-12-09

A page can hold tabs, and a page or a tab a preview button. Both come with the DLL and the host block: the settings
action stays as it is (0.4.0), and `MinHostStub` stays 0.1.0. A project that declares tabs refreshes its host block
(`tools/update-host-block.ps1`); one that does not need not.

### Added

- **Tabs inside a page.** `P("broadcaster", …).Tabs(T("platform", "Platform", "twitchChannel", "announce*"),
  T("online", "Online"), T("offline", "Offline"))`, and `tab: "online"` on a setting. The tabs sit in a strip under
  the page's title, the first open; a tab that claims a setting wins over the tab it names, and a setting that names
  none is on the first. Each tab has its own sections. Left and Right (Home, End) move along the strip, Ctrl+Tab and
  Ctrl+PageDown (with Shift, Ctrl+PageUp) go through the tabs from anywhere; a screen reader meets a tab list and its
  tabs, the open one selected. A tab with unsaved changes has a dot. Every tab is built with the page, so conditions,
  the count of unsaved changes and the values the window asks with reach across tabs. The search finds a setting on
  any tab, says *Page › Tab › Section* and opens its tab, and it finds a tab by its title. The tab the user picked
  stays open through a rebuild (the customise mode, a theme). In the schema `"tabs"` on a page and `"tab"` on a
  setting; what a declaration gets wrong (a tab without an id or nothing on it, a setting naming a tab its page does
  not have, tabs on a page the framework draws) is named behind the red **i**. A UIFramework before 2.12.0 shows
  the page without tabs: set `requires: "2.12.0"` on the window where they matter.
- **A preview button.** `.Preview(name, title, help)` on a page or a tab puts a button on the right of the strip
  (an eye, the title, the sign for "opens outside"). A click asks the project with the values as they stand in the
  window, saved or not; `preview: (name, s) => …` in `UiHost.Handle` writes the page and answers its path or a web
  address, which the window opens in the browser. A page's preview shows on each of its tabs that has none of its
  own; a page with a preview and no tabs gets the strip with the button alone. The request is a `test` named
  `uiframework.preview:<name>`, so no settings action has to change for it.
- **`open` in an action's answer** opens a web address, a file or a folder the same way. The window opens `http` and
  `https` addresses, files and folders (a path that is not rooted from the Streamer.bot folder), never a program or
  a script, and no other kind of address.
- **The preview app renders tabs.** `-shots` and `-windowshots` take each tab of a page, the first under the page's
  name and the others with the tab's id behind it (`broadcaster-online.png`). `examples/Tabs/schema.json` is a
  window with tabs and preview buttons, written by the host block (a test keeps it so).

## [2.11.0] - 2026-12-08

The window works with a screen reader (Narrator, NVDA): the rail, the update pills, the status line, the search and
a slider over stops say what they are and what changes. It comes with the DLL: the host block and the settings
action stay as they are (0.4.0), and `MinHostStub` stays 0.1.0.

### Added

- **The rail for a screen reader.** A page's item is read as a list item, *selected* while its page is shown; a
  group's heading as a button that expands and collapses. Before, neither was there for a screen reader at all:
  Tab and the arrows reached them, but it heard only the window's title.
- **What changes is read out.** The status line says a new text when it appears (*Saved*, a failure, a count of
  changes); the one the window opens with it does not. While the cursor stays in the search box, the result Up and
  Down select is read with where it is, and so is *Nothing found*; a letter more that leaves the same result first
  is not read again.
- **A slider over stops says the stop.** Its value is the stop's caption (*Gentle*), not its index.

### Changed

- **The update pills in the header are buttons.** Tab reaches them, Enter and Space open the releases page.
- **A page found by the search takes the keyboard to its item in the rail.** Before, the keyboard was nowhere.
- The project's logo on About and the emote pictures beside their codes are passed over by a screen reader. Icon
  buttons are named by their tooltip, without their glyph read on its own. The colour picker's presets are buttons.

## [2.10.0] - 2026-12-06

A name list takes a symbol by its name. It comes with the DLL: the host block and the settings action stay as they
are (0.4.0), and `MinHostStub` stays 0.1.0.

### Added

- **A symbol goes into a name list by its name.** A `namelist` whose `options` name symbols, one character and a
  name each (`",|Comma"`, `"'|Apostrophe"`; several characters may share a name), takes a symbol typed on its own as
  that name, in the window's language: a comma and Enter make the chip *Komma* in a German window. A comma, a
  semicolon or an @ typed into the empty box is the symbol, not a separator; behind a name a comma still adds the
  name. A name that means a symbol the list has already (the character, its name in the declared language or the
  window's, another character of the same name) is not added again. The list is stored as before, its names
  comma-separated, and a name list without such options works as it did. An older DLL takes the character as typed
  and a lone comma not at all.

## [2.9.0] - 2026-12-04

The window keeps its files in a folder of their own, `UIFramework` next to the project's settings file, and writes
the layout the project declares beside the layout file, to read and copy from. The folder comes with the settings
action 0.4.0. `MinHostStub` stays 0.1.0: a project on an older settings action keeps its files where they were.

### Added

- **The declared layout as a file.** `uiframework.layout.default.json` beside the layout file holds the window as
  the project declares it, in the layout file's shape: every page, group, field and section with where it sits, an
  entry on each line. Whoever writes `uiframework.layout.json` by hand copies an entry over and changes it there.
  The window writes the file anew when it opens and when the customise mode is left, and never reads it. Each
  entry has a `name`, what the window calls the thing in its language; the layout file does not read it, so an
  entry copied as it is changes nothing and pins no name. A locked window names only what it reads.

### Changed

- **The window's files lie in the folder `UIFramework`** next to the settings file: `uiframework.layout.json`, the
  languages of the user's own (`uiframework.lang.<name>.json`) and the declared layout. What an earlier version
  left next to the settings file moves there when the window opens; a file the folder has already is not replaced.
  This needs the settings action 0.4.0, which looks for the layout file there. With an older one everything stays
  next to the settings file, where that settings action keeps its note for the header pill, a skipped version and
  `autoUpdate`.
- **Settings action 0.4.0.** It reads and writes the layout file where the UIFramework that shows the window looks
  for it: in the folder from 2.9.0 on, next to the settings file before. Nothing else changed, and no project has
  to follow.

## [2.8.0] - 2026-12-03

The customise mode moves a whole section and sets sections side by side, and the names given in it are kept as a
language of the user's own. All of it comes with the DLL: the host block and the settings action stay as they are
(0.3.5), and `MinHostStub` stays 0.1.0.

### Added

- **A section moves as a whole.** In the customise mode every heading has a handle: dragged, it takes the section
  along with all its fields. Dropped on the top or bottom half of another section it lands above or below it, on a
  page in the rail it moves to the end of that page. The heading's menu has *Rename*, *Move to page*, *Move up*,
  *Move down* and *Reset this section*, and Alt+Up and Alt+Down move the section from the keyboard. The fields
  before a page's first heading stay on top.
- **Sections side by side.** A section dropped on the left or right edge of another stands beside it, the two in
  columns of the same width; *Beside the section above* and *On a line of its own* in the heading's menu do it
  without the mouse. Beside another section two numbers share a line instead of three and a switch has a line to
  itself. A window too narrow for the columns shows the sections under each other until there is room. The layout
  file keeps it as `sections.<page>.<name>.row`; a locked window draws its sections as declared.
- **A language of the user's own.** A name given in the customise mode (a field's label, a section's heading, the
  title of a page or of a group of pages) goes into `uiframework.lang.<name>.json` next to the layout file. With
  the first name the window asks what the language should be called and switches to it. The language picker lists
  it under the others, and a right-click on the picker has *New language*, *Rename this language*, *Open its file*
  and *Delete this language*. The file has the shape of a conventions language file and is laid over the language
  the window was in; the layout file names it as `own:<name>`. With another language picked the declared names show
  again.
- **Rename by a double click or F2**, on a field, a section's heading and a page in the rail.
- **`sections` and `groups` in a language file**: a section's heading by the name the project declares, ahead of
  `texts`, and the heading of a group of pages by its id.

### Changed

- **A name given in the customise mode no longer goes into the layout file**, except in a window whose project
  names its language (`InLanguage`), which offers no other. Names a layout file holds from before still apply, on
  top of any language; what is renamed again loses its old name there. *Reset layout* leaves the names in a
  language of the user's own alone, and takes back the lines the sections share with the rest.

## [2.7.0] - 2026-11-28

A window can watch actions of Streamer.bot and follow, while it is open, whether each is there and enabled. It
needs the host block and the settings action of this release, which is 0.3.5 now; `MinHostStub` stays 0.1.0, and
with an older settings action every watched action counts as enabled.

### Added

- **`Actions(Act(name, id, title), …)` on the window, `actions` in the schema.** The window asks the settings action
  about these actions when it opens and about once a second after that. What the user enables, disables or deletes
  in Streamer.bot shows in the window within a moment; it does not have to be opened again.
- **A condition on an action: `action:name`.** In `requires`, `showWhen`, a section's `showWhen` and a pill's
  `when`: `"action:poster"` holds while the action is there and enabled, `"!action:poster"` while it is not,
  `"action:poster=off"` and `"action:poster=missing"` tell the two apart. With `requires` the fields of a page stay
  where they are and are greyed out.
- **`followsAction` on a switch.** While the action is disabled or gone, the switch shows off, cannot be changed and
  says why under it. Its own value is kept: nothing counts as changed, and a save writes what the user set.
- **`setsAction` on a switch.** The switch shows whether the action is enabled, and a click enables or disables it
  in Streamer.bot at once. It holds no value and is never saved.

## [2.6.0] - 2026-11-28

A window that takes over the values of the version before can leave out what that version shipped in place of a
value, and the settings action can ask the first of several actions. Declaring `AdoptExcept` needs the host block
of this release; several ids need its settings action, which is 0.3.4 now. `MinHostStub` stays 0.1.0: a project on
an older settings action goes on as it is.

### Added

- **Several actions can answer the settings window: `GameActionId` takes their ids, with commas between them.** The
  settings action asks the first that is there and switched on, and looks again when that one stops running. A
  project whose actions stand side by side gives each the host block and names them all; the settings then still
  open after one of them was deleted or disabled. Before, the settings action knew one action, and such a project
  needed an action of its own that did nothing but answer the window.
- **`AdoptExcept("<< YOUR_* >>")` on the window, `adoptExcept` in the schema.** A Set Argument or a Send Message text
  of the old action that still reads like one of the named texts is not taken over, and the field keeps its
  default. `*` stands for any text; neither capitals nor the spaces around the value count. Before, a webhook the
  user never set came into its field as `<< YOUR_WEBHOOK >>`. A DLL before 2.6.0 takes such a value over, as it did.

### Fixed

- **A field the project locks no longer puts a line behind the red i of a window that takes over old values.** With
  `locked:` in `UiHost.Handle` (or a Set Argument that sets the field) and an `Adopt` mapping to the same field, the
  window said that the mapping leads to a field it never saves. The field takes no old value while it is locked, as
  before; the declaration is not at fault.

## [2.5.0] - 2026-11-26

A table says how it meets its width: kept within it, or free to run past it under a horizontal scrollbar. Declaring
`fitWidth` needs the host block of this release; the settings action stays 0.3.3.

### Added

- **`fitWidth` for a table: on a `list`, a `table`, `Log(…)` and `StreamerBotLog(…)`.** `true` keeps the columns
  within the table's width: no horizontal scrollbar, and a text too long for its column ends in an ellipsis.
  `false` lets them run past it, each column as wide as its contents, under a horizontal scrollbar. Left out, every
  table does what it did: a list and Streamer.bot's log are kept within, the Log page and a `table` run past.

### Changed

- **A column the user drags wider no longer pushes the others out of a table that is kept within its width.** The
  columns to its right share what is left, and the table keeps what the user set when the window's width changes.
  Before, they slid past the table's edge, with no scrollbar to reach them. The column that counts the rows is not
  dragged at all.
- **A line of Streamer.bot's log too long for the table ends in an ellipsis.** It was cut off at the table's edge.
  The box under the list shows the whole entry, as before.

## [2.4.0] - 2026-11-25

A table can do without the column that counts its rows, and rows a project hands over late no longer replace what
the footer says. Declaring `rowNumbers` needs the host block of this release; the settings action stays 0.3.3.

### Added

- **A table without row numbers: `rowNumbers: false` on a `list`.** A list shown as a table counts its rows in a
  first column. Rows that carry a number of their own in a column (a note's number, a rank) showed two columns of
  numbers side by side; `rowNumbers: false` leaves the counting one out. Nothing else changes, and a list that
  does not say so keeps its numbers. An older UIFramework shows the column.

### Fixed

- **Rows a project hands over late no longer replace what the footer says.** A list the project keeps itself
  (`rowsFrom`) gets its rows when the project answers, which can be after the window is built. The footer then said
  "3 unsaved changes" where it had just said that three values were taken over from the version before. Rows that
  are handed over are no change of the user's: the footer is written anew only where the count of unsaved changes
  moved, or where it still said that the rows could not be read.

## [2.3.0] - 2026-11-25

Streamer.bot's own log as a page of the window, a list whose rows the project keeps itself, and a list that is
stored as one line of text. All three come with the DLL; declaring them needs the host block of this release. The
settings action stays 0.3.3.

### Added

- **Streamer.bot's log as a page: `.StreamerBotLog("[My Project", …)`.** For a project that logs with
  `CPH.LogInfo` and writes no log file of its own. The page shows the lines of one day that hold one of the texts
  it is given, newest first, with a search, a filter by level and by source, and the day to pick. A stack trace
  goes with the entry it follows, and the box under the list shows the whole entry. The page follows the file
  while Streamer.bot writes it. It comes by itself, at the foot of the rail; without a text, it shows every line.
- **A list the project keeps itself: `rowsFrom` on a `list`, with `rows:` and `saveRows:` in `UiHost.Handle`.**
  For rows the window must not write behind the project's back: notes in a file per category that chat commands
  write under a lock of their own. The window asks the project for the rows, again when the field named in
  `rowsFrom` changes (a dropdown that picks the category), shows them to edit and counts an edit as an unsaved
  change. Save hands the project the rows as they are with the rows the window was given, so the project can tell
  what the user changed from what changed on its own side meanwhile, and the project answers the rows as it keeps
  them. Nothing of such a list is in the settings file, an export or a reset. While it has unsaved changes, the
  field it depends on does not move on.
- **A list stored as pairs of text: `format: "pairs"` on a `list` of two columns.** The file holds `a:b,c:d` where a
  list is otherwise an array of rows, for a project that has always read its pairs so. The window shows rows to
  edit as for any list. It reads commas, semicolons or lines between the entries and `:` or `=` between a key and
  its value, and writes `key:value` between commas. The cells do not take what would part the pairs anew. The
  project gets the text in every request, and `UiSettings.Pairs(key)` reads it (`Pairs(key, fallback)` in the
  host reader).

## [2.2.2] - 2026-11-20

### Changed

- **The colour picker takes typing.** The hex code under the colours is a box now: a code typed or pasted there
  (`#F5A623`, `f5a623`, with an alpha in front `#80F5A623`) moves the picker and goes into the field, and it can be
  copied from there. The numbers beside the red, green and blue sliders are boxes too: 0 to 255, a higher number
  is taken as 255, and the Up and Down keys step by one. Text that is no colour yet changes nothing, and a box
  says the picker's colour again once the cursor leaves it.

## [2.2.1] - 2026-11-19

### Fixed

- **A closed dropdown no longer changes when the mouse wheel turns over it.** A dropdown that had just been used
  stepped through its entries while the page was scrolled with the pointer over it, so a setting changed unseen: a
  country, among 250 of them, most easily. The wheel now scrolls the page there, and the list while the dropdown is
  open. This holds for every dropdown of the window, the message picker included; the arrow keys still step through
  a closed one.

## [2.2.0] - 2026-11-19

For a window that should look the way a project's own window did: a dropdown of the countries, a header that says
how things stand, a hint inside an empty field, a heading that follows a switch. And a masked field no longer
shrinks when it is revealed. The fix and the new look of check boxes come with the DLL; what a project declares
anew needs the host block of this release. The settings action stays 0.3.3.

### Added

- **The kind `country`: a dropdown of the countries.** It stores the two-letter code of ISO 3166 (`DE`), or `""`
  for no country; Kosovo is in as `XK`. An entry reads "Germany (DE)", the list is sorted by name, and a typed
  letter jumps to the first country that starts with it. The names are in the window's language: the English ones
  are built in, another language's come from Windows (10 from 1703 on), and where it has none the English ones
  stand. `options` narrow the list to the codes they name, and an option with an empty value names the entry for
  no country (`"|Everywhere"`). A code the file holds in lower case is read, and written back in upper case; one
  that is no country stays as an entry of its own. A DLL before 2.2.0 shows a text field.
- **A header pill that says one of several things: `.Pill(State(when, text, tone, tooltip), …)`.** The first state
  whose condition holds is shown ("Free: bot", "Free: webhook", "Free: not set up"), none where none holds. A
  condition is written as `showWhen` writes one, the tone is `ok`, `warn`, `accent` or `muted`. The pill follows
  the window as it is typed in, and a field a Set Argument sets counts as filled in.
- **A hint inside an empty text field: `hint:` on `S()`.** Grey text in a one-line text field while it is empty
  (`not set`, `optional`), in a masked field too.
- **A section's heading that reads otherwise on a condition: `.Section(name, title:, titleWhen:, page:)`.** One set
  of fields that stands for two actions while a switch joins them says so in its heading. `page` keeps it to the
  section of that name on one page.
- **An answer copies one field into another: `copy`.** `"copy": { "salesKey": "freeKey" }` in the answer of a
  button puts the value the window holds for `freeKey` into `salesKey`, as if typed. The project never sees the
  value, so a secret can be taken over this way.
- **A link that reads as words: `[words](https://…)`** in a note, a help line and the reason of a locked field. A
  bare address is still a link as it stands.
- **The preview keeps globals of its own** (`-globals name=value,…` fills some), so a setting kept in a global is
  a field there as it is behind Streamer.bot, not a locked line.

### Changed

- **The check boxes of a `multi` field stand in columns**, each as wide as the widest, where they wrapped ragged
  before. A `multi` field named like the heading it stands under shows no caption of its own.

### Fixed

- **A masked field keeps its width when the eye button reveals it.** The revealed box was only as wide as its
  text.

## [2.1.0] - 2026-11-18

For projects that are no chat game: settings that were Set Arguments or live in several actions, secrets kept in
Streamer.bot's globals, a status that follows what the project reports, lists and dropdowns the project fills, and
pages in groups. The settings action finds the project's action by its id. What concerns the settings action and
the host block reaches a project once it ships stub 0.3.3 and its host block; the rest comes with the DLL. 2.1.0
stays in the v2 line (`lib/v2/latest.json`). What 2.0.0 still read for older host blocks is gone; no published
project used any of it.

### Added

In the host block and the DLL, for a project that ships the host block of stub 0.3.3:

- **A Set Argument wins over the settings file: `UiSettings.Load(file).With(args)`.** A Set Argument sub-action
  named like a key of the table, or like one of its old keys, sets that setting for the run while it holds
  something; an empty one does not. The value is read as the setting holds it: `yes`, `on`, `1` and `ja` switch
  on, `2,5` is 2.5, and an argument that does not fit stays out. A project that was set up with Set Arguments so
  keeps working after its values moved into the settings file, and a value can differ per action. See *Set
  Arguments* in [docs/Schema.md](docs/Schema.md#the-games-side).
- **The window shows such a setting as what it is: `arguments: true` in `UiHost.Handle`.** The setting has a *Set
  Argument* pill and a line naming the argument, and no field: what the file holds does not count while the
  argument is there. It is not saved, reset or imported. Only the action's own Set Arguments count. The arguments
  the settings action itself was run with reach the project's action too; settings action 0.3.3 names them
  (`uiframework.callerArgs`), and they are left out. With an older settings action every argument that fits a
  setting counts.
- **A project locks fields itself: `locked: s => "key|why"` in `UiHost.Handle`.** One field per line, asked when
  the window opens. A locked field shows its value (a `masked` one as dots), a *Locked* pill and the reason. A
  locked message shows its text on the Messages page with the reason where its chips would be.
- **The values of the version before come along once: `.Adopt(Old(actionId, …))` on the window.** An import
  replaces an action with its sub-actions, so a project that moves its Set Arguments into the settings file would
  lose what the user had set. While nothing has been saved yet, the window reads the old action's active Set
  Arguments from `<Streamer.bot>\data\actions.json`, or from the ten newest backups where the import has already
  replaced it, and shows them as unsaved changes; the status line says how many and from where. `"old>new"` leads
  an argument of another name to its setting, `"#subActionId>key"` takes a Send Message sub-action's text. A value
  that does not fit its setting is left out, and none reaches the log. See *Values from the version before* in
  [docs/Schema.md](docs/Schema.md#values-from-the-version-before). For the zips the DLL references
  `System.IO.Compression`, which is part of .NET Framework: nothing more ships.
- **A secret lives in a global of Streamer.bot, not in the settings file: `global:` on a setting (stub 0.3.3).**
  `S("botToken", "", masked: true, global: "MyProject_botToken")`: the settings action reads the persisted global
  when the window opens and writes it after a save, only when the field changed; an emptied field unsets it. The
  value is never in the file, an export or the log, an import does not take it, a reset leaves it, and the
  project's `test`, `validate` and `saved` get `""` or `"*"` in its place. With an older settings action the field
  is locked and shows nothing. See *A secret in a global* in [docs/Schema.md](docs/Schema.md#the-games-side).
- **A window names the oldest UIFramework it works with: `requires:` on `UiWindow` (stub 0.3.3).** A UIFramework
  that knows no `global` would write a secret into the file. With `requires: "…"` the settings action looks at the
  UIFramework it would open the window with; where that one is older it asks whether to download the newer one,
  opens the window with it, and otherwise keeps the window closed and says why: the download failed, the newest
  release is still too old, or an older UIFramework is running and only a restart of Streamer.bot replaces it.
  It asks also where `autoUpdate` is off or that version was skipped, since the window cannot open without it.
  The DLL names a `requires` above its own version behind the red **i**.
- **A status that follows what the project reports: `every:` on an `auto` action, and rows with a label, a pill
  and a copy button.** With `every: 10` the project is asked again every ten seconds while the box is on the page
  in front; five seconds is the least. A line of an answer can be `{ "label", "pill", "tone", "text", "copy" }`:
  the labels of a box share a column, `tone` is `ok`, `warn` or `muted`, and `copy: true` adds a button that puts
  the text on the clipboard. See *Answers of an action* in [docs/Schema.md](docs/Schema.md#answers-of-an-action).
- **A button that saves first: `saveFirst: true`.** The window's unsaved changes are saved as *Save* would, the
  check before saving included, and the project is asked only when that save happened: "Check now" runs with what
  is on the screen.
- **A dropdown whose options the project names: `optionsFrom:` and `options:` in `UiHost.Handle` (stub 0.3.3).**
  `S("region", "", kind: "options", optionsFrom: "countryCode")` asks the project for the options when the pages
  are built and again shortly after `countryCode` changes, with the values as they stand in the window.
  `optionsFrom: "groups"` offers Streamer.bot's groups, for a setting that holds one group. The stored value and
  the default stay entries of their own where no option has them, and the window stays usable while it asks.
- **Groups of pages in the rail: `.Group(id, title, pages…)` on the window.** A window with many pages puts them
  under headings. A click folds a group's pages away, kept per user, and going to a page (the search, Ctrl and a
  number, the tour) opens its group. In the customise mode a page moves into another group by its menu, by a drop
  or with *Move up* and *Move down*, and a heading can be renamed. A window that declares no group looks as it
  did. See [docs/Schema.md](docs/Schema.md#the-window) and [docs/Customize.md](docs/Customize.md).
- **A list the project writes to as well: `rowKey`, `fixedRows`, `filter`.** With `rowKey: "Date,Name"` a save
  merges the user's changes into the list as the file holds it at that moment, cell by cell, so a row the project
  added while the window was open is no longer written over. `fixedRows` leaves adding and removing to the
  project. `filter: "region= || Global=true || Counties~{region}"` shows the rows that fit what the window holds
  and saves the others back as they were. A JSON array in a read-only column shows as `DE-BY, DE-BW`. See *A list
  the project fills* in [docs/Schema.md](docs/Schema.md#the-games-side).
- **The kind `multi`: several of a fixed set of choices.** Check boxes over `options`, stored comma-separated in
  the options' order and spelling. A stored value none of the options has stays as a chip until the user removes
  it. `requires` and `showWhen` read it (`key=steam`, `!key`), and `UiSettings.Values(key)` hands the project a
  `string[]`, for a `namelist` and a `grouplist` too.
- **The kind `time`: a time of day as `HH:mm`.** The field takes `9`, `9:5`, `0905` or `21h` and writes `09:05`;
  what is no time stops the save and is named, as a number that is none.
- **Messages with `%name%` placeholders: `placeholderStyle: "percent"`.** On `UiWindow` for every message, or on
  one `Msg()`. The chips insert `%user%`, the chat preview fills it, and the red **i** looks for `%name%` in a
  default text that its `placeholders` do not list. A message that says `braces` keeps `{user}` in a window of
  the percent style.
- **The host reader, [`stub/HostReader.cs`](stub/HostReader.cs), for a project with several actions.** One action
  carries the host block and answers the window; the others carry the reader and read the same file, the `.bak`
  and a save under way included. It knows no table, so `s.Int("postsPerHour", 6)` names what holds while the file
  has no value, and `With(args, "dryRun")` lets a Set Argument of a named key win.
  `tools\update-host-block.ps1 -File … -Reader` refreshes it, and `tools\check-stub.ps1` compiles it the way
  Streamer.bot does. See *A project with several actions* in
  [docs/Getting-Started.md](docs/Getting-Started.md#a-project-with-several-actions).

In the settings action, for a project that ships stub 0.3.3:

- **The settings action finds the project's action by its id: `GameActionId`.** Until now it knew the action by
  its name alone, and a streamer who renamed the action got "There is no action named …" instead of the settings.
  With the action's id beside `GameActionName` the settings action looks the action up by that id and runs it by
  that id, whatever it is called, and its messages name it as Streamer.bot has it now. An import keeps an
  action's id, so a project that ships as an import fills it in once. Without an id, and where no action has it
  (an action made by hand), the name is used as before; the log says once when an id found nothing.

### Changed

- **The host block and the host reader need no reference to System.Core.** The block used LINQ in four places and
  a `HashSet` in three, so an action that leaves that reference out could not carry it. They are loops and
  dictionaries now, and a test reads both files for what would need it again. `tools\check-stub.ps1` cannot show
  this: its compiler always has System.Core at hand.

### Removed

None of the eight games used any of these. Where a project still declares one of the first four, the window opens
and the red **i** names it; the last two did nothing before and are gone without a word. So this stays in the v2
line, and `MinHostStub` stays 0.1.0.

- **`UiWindow.Override` and `overrides` in the schema.** What they said about a setting (page, label, help,
  section, `hidden`) goes where the setting is declared, `S(…)`. A window that still carries `overrides` shows its
  settings as the table declares them.
- **A window the settings action passes itself (a spec).** The generic settings action has passed none since
  0.9.3; one made by hand that still does gets the window the project declares. `Entry.Show` keeps its five
  parameters, so every settings action from stub 0.1.0 on still finds it. The preview's `-spec` is gone with it.
- **`Custom` on a page of the host block.** The generic settings action never built such a page. A schema that
  still says `"custom": true` is told so, as before.
- **`requires: "hide:…"`.** `showWhen` does the same. A field that still says it always shows.
- **`About(authorLink:)`** has done nothing since 0.9.13, and the key **`advanced`** was read and never used.

## [2.0.0] - 2026-11-15

The window comes in French and Brazilian Portuguese, a path field opens Windows' file dialog, and a group field
suggests Streamer.bot's groups. 2.0.0 starts the v2 line: its `latest.json` is `lib/v2/latest.json`, which settings
action 0.3.2 reads. A project gets 2.0.0 offered once it ships stub 0.3.2 and its host block; one on an older stub
reads `lib/v1/latest.json`, stays on 1.9.0 and uses 2.0.0 only when another project has installed it. Nothing was
removed: the window still works with every settings action from stub 0.1.0 on (`MinHostStub` stays 0.1.0).

### Added

- **French and Brazilian Portuguese.** `fr.json` and `pt-BR.json` carry every page, key, placeholder, text and
  window text, translated from the revised English and read a second time; no native speaker has read them yet. The
  language picker takes the width of its longest name now, at least the 110 px it had and at most 220, so "Português
  (Brasil)" is no longer cut off. A test holds every language file the DLL carries to English's entries and
  placeholders.
- **"Fix a translation", an issue form for the window's texts in any language.** It asks for the language, what the
  window says now and what it should say. It links the new section *Proofreading a language* in
  [docs/Conventions.md](docs/Conventions.md#proofreading-a-language), which shows how to try a wording first in a
  `UIFramework\lang\<code>.json` beside Streamer.bot.
- **A `path` field has a button for Windows' file or folder dialog.** [docs/Schema.md](docs/Schema.md) promised "a
  folder/file dialog", but the field was a text box with a button that only opened the folder in Explorer. The new
  button opens a file dialog when the value or the default names a file (it has an extension, or a file of that name
  exists), otherwise a folder dialog. The dialog starts where the value points, or where the default points while
  the value is empty; a relative value counts from the Streamer.bot folder. A file the action has not written yet
  can be chosen. A choice is written as a full path, also under the Streamer.bot folder: a project may read a
  relative value from a folder of its own.
- **A `grouplist` field suggests Streamer.bot's groups (stub 0.3.2).** docs/Schema.md promised "chips with
  Streamer.bot's groups suggested"; the field had the hint "Add a Streamer.bot group" and took what was typed. The
  first time a group field gets the cursor, the window asks the settings action for the groups, once. The action
  reads them with `CPH.GetGroups()` on Streamer.bot's thread, and the window stays usable meanwhile. A list under
  the box then shows the groups not added yet, narrowed by what is typed: Up and Down pick one, Enter or a click
  adds it, Esc closes the list. Enter without a picked group adds what was typed, as before. The list comes with the
  DLL, the groups with stub 0.3.2; with an older settings action, and in the preview, the field works as it did.
- **A request that takes long on purpose says it is still at work: `UiHost.StillWorking()` (host block, stub
  0.3.2).** The project calls it while such a request runs (a Try button that imports a word list), and the settings
  action waits 30 seconds from then for the answer. It gave every request 30 seconds from its start and then dropped
  the answer while the work went on; Hangman stopped its import at 28 seconds for that. Without the call, a request
  still gets 30 seconds. A request from a window opened again meanwhile waits for one that says it still works
  instead of starting beside it after 35 seconds, and a request that hung before it no longer takes its
  `StillWorking()` away when it ends. See *The game's side* in [docs/Schema.md](docs/Schema.md).

### Changed

- **The update dialog says when Streamer.bot needs a restart (stub 0.3.1).** A newer UIFramework can be used at once
  only while none runs in this Streamer.bot; a project that loads it at the start (the update notice, `UiLive`) or a
  window opened before keeps the running one in use. The dialog now says which case it is: "Streamer.bot needs no
  restart", or "takes effect once Streamer.bot is restarted" with the version that runs until then. After a download
  that has to wait, a second note says it once more (restart Streamer.bot; no hurry, it can wait until after the
  stream). Before, the window opened as usual and only the log told. Nothing changes in the DLL; a project gets it
  when it ships stub 0.3.1 or later.
- **A language code means its language in any case, and across a region.** The layout file's `language`, a project's
  fixed language (`InLanguage`), the codes of its `Lang` and the names of the files in `UIFramework\lang` were
  matched letter for letter. `"language": "DE"` or `"de-AT"` opened the window in English, and a project's
  `Lang("pt-br", …)` beside the DLL's `pt-BR`, or a `pt-br.json` beside Streamer.bot, added a second Portuguese to
  the picker whose words never reached the framework's. Now a code matches a language in any case. A regional code
  falls back to its language (`de-AT` is German), a language to its only regional file (`pt` is `pt-BR`), and
  anything else to English. The picker, the layout file and the update notice keep the language file's spelling.
- **An `en.json` in `UIFramework\lang` corrects English.** A file there was laid over every language the DLL carries
  except English, which always came from the DLL, so a proofreader's corrections to English never showed. It is now
  read when the window opens, as `de.json` there is. Without such a file, English is the DLL's own, loaded once.
- **The window's texts in English, German and Spanish are read again.** Stiff wording is plainer now, and a text
  that meant whatever the window belongs to, rather than a game, says "extension". Three said what the window does
  not do and are corrected: the accent colour holds for this extension's window only, *Reset layout* also takes the
  help under the fields back into the tooltips, and a newer version shows as a red label at the top of the window,
  not on the About page.
- **The Help page comes by itself** when the window declares help sections, custom triggers or methods and does not
  name `help` among its pages, as Messages and About already did. The triggers with their Fire buttons and the
  method list had no page.
- **The red "i" names a log declared without its page, and a range slider whose whole default meets a fraction.** A
  window with `Log(folder, files)` that does not name `log` had no Log page and no switch for the log, without a
  word. A range slider's default decides what it holds ([docs/Schema.md](docs/Schema.md)), so `S("x", 1, kind:
  "slider", min: 0, max: 2, step: 0.5)` is a slider of whole numbers on a 0.5 grid: it saves 0.5 as 0 and 1.5 as 2,
  the same as the place next to each, and nothing said so. The rule stays; the check names a slider whose default is
  a whole number while its step, minimum or maximum has a fraction, and says to write the default as `1.0` for a
  slider of decimals.
- **An action's `status` reaches the footer also when the action has a `panel`.** With a panel, and so with every
  `auto` action, the status went nowhere, or into the panel only while the panel was empty, and the documented
  answer with `lines`, `bar`, `set` and `status` could not be shown whole. The footer now shows the status beside
  the panel.
- **An `emote` field with `platform: youtube` shows its picture,** as a list's emote column does: YouTube's own
  emojis (`:name:`) from the table inside the DLL. The single field had no picture at all.
- **The docs are read again,** README and docs/ alike, as the code now is and for any project: plainer wording,
  "project" or "extension" where any user of the framework is meant, "game" only where a game is. Corrected where
  text and code disagreed: field help as a tooltip, units in the label, `step` only for sliders, a percent compared
  as stored, `path` and `grouplist` as they now work, the accent colour per extension, `Lock()`, the Log page's
  order, what keeps a 2.x DLL from a 1.x settings action, the troubleshooting rows. README's tree and tool list
  follow the repository. The demo's README counts the settings it declares as they are and names the tick on
  *Precompile on Application Start* that the update notice needs.
- **The demo and the mirrors in `hosts/` carry the host block of stub 0.3.2,** and the demo's import is built again.
- **CI runs once per commit and checks what is made from the sources.** It ran on every push to every branch, and a
  branch with a pull request had each check run twice; it now runs on pushes to `main` and on pull requests. Beside
  the build, the tests and `docs/Conventions.md`, it checks that the demo and the eight games' copies in `hosts/`
  carry the template's host block and that the demo's import carries the demo and the stub.
- **The release workflow runs CI's checks as well.** It does not wait for CI, and 1.6.0 was published while CI
  failed on its `docs/Conventions.md`. A tag is released only when the conventions doc, the demo's host block and
  the demo's import pass there too.
- **Leftovers are gone.** The seven facades in `hosts/` (six games' `SettingsFacade.cs` and Blackjack's
  `StatsFacade.cs`) were copies of the games' settings classes from the port to the generic stub; nothing read them,
  and they had drifted from the games. Three empty `.gitkeep` files are gone with them, and
  `tools/spec-to-window.ps1` leaves too: no project has had a `spec.json` of its own since 1.9.0.

### Fixed

In the DLL, for every project with the next UIFramework release:

- **A save keeps what changed while the project checked it.** A save waits for the project's `validate`. An answer
  that came in meanwhile (a preset button's or an `ask` field's `set`) or a timer put its values into the fields
  after the save had taken its copy, and the window said "Saved" with no unsaved change while the file held the old
  values: closing asked nothing, and the values were gone. They now count as unsaved, the status line says how many,
  *Save & Exit* asks before it closes, and the next save writes them.
- **The questions after the project's check belong to the window.** When the project took its time and the user went
  to another window meanwhile, *Not checked* and *Check your settings* (and the notes after a save or an import that
  failed) had no owner. The settings window took clicks again with the save still open, its X closed it while the
  question stayed up, and the settings could not be opened again until that question was answered. The questions are
  now modal to the settings window.
- **Reset all keeps the unsaved rows of a list in a file of its own.** Such a list is not reset, as the question
  says, but rows typed into it and not yet saved were replaced by the file's without a word, and the status said "No
  unsaved changes". They stay in the list now, still unsaved, as *Reset page* leaves them.
- **The red "i" speaks of an unreadable list file in the window's language.** The line was English in every window.
  It now names the list and its file, followed by the list's own tooltip (`list.unreadable`).
- **A settings file gone beside its `.bak` is shown from the `.bak`, as the project reads it.** When the settings
  file was missing and its `.bak` lay beside it (a swap that was cut off, or a file deleted by hand), the project's
  `UiSettings.Load` ran on the `.bak`, but the window showed the defaults, and its first save, an import or *Reset
  all* wrote them over what the project was using. The window now reads the `.bak` too and says so in the log and in
  a line under the red "i"; its next save writes the settings file from the values it shows. A file that was never
  saved still gives the defaults on both sides.
- **A `null` in the settings file stands for the setting's default, in the window as in the project.** The host
  block's `UiSettings` reads past a `null` to an old key, then to the default. The window took the `null` as the
  value and showed 0, an empty box or a switch that is off, none of which the project went by, and dropped an old
  key's value beside it. It now reads the default (or the old key's value) as the host block does, and the next save
  writes that in place of the `null`. An import that names a setting with `null` brings nothing for it.
- **An old key's factor leaves no float noise in the settings file.** An old fraction moved to a percent with its
  factor of 100, such as 0.29, was written as `28.999999999999996` while the box showed 29 (Hangman's overlay
  opacity, whose default is a decimal). The moved value is now rounded to ten decimals, as a number box saves it.
  The host block rounds it the same way (below).
- **An import takes a slider's value through the slider.** It wrote whatever the file named for a slider: a number
  beyond its range, text where its number belongs, a stop it does not have. The window then showed the slider at its
  end and called the value corrected, while the project read the file's value until the next save. A number is now
  pulled into the range (to a whole number on a whole-number slider); text or a stop the slider lacks is not taken,
  and the dialog says why, as for a dropdown. If the import names the value the slider already holds, one none of
  its stops offers, that value stays.
- **An import trims a token, a path, a colour and an emote as a save does.** A token with a line break after it in
  the imported file was written with it and stayed so until the field was changed. A plain text field still keeps
  the spaces at either end, as typed.
- **A click on the stop a slider sits on chooses it.** A slider over stops that holds a value none of them offers
  names that value beside its label and sits on its first stop. A click on that stop's caption or on the thumb chose
  the stop without the window noticing: the count of unsaved changes stayed the same, a condition on the slider did
  not follow, and a field with `ask` did not ask the project. It now counts as one change.
- **A slider over decimal stops finds the stop of its number.** A default or a `set` of 2.0 arrives as 2, and with
  the stops `"0.5"`, `"2.0"` and `"5.0"` it was taken for the index of the third stop: the slider showed *Fast* and
  the next save wrote `"5.0"`. A number now finds the stop of the same value however either is written (`"0.50"` is
  the stop `"0.5"`); an index finds a stop only among stops that are no numbers.
- **A slider over a range starts on its default when the file holds no number.** With `""` or `"abc"` stored, it sat
  on its minimum, and the next save wrote that minimum. It now does what a number box does: it shows the default,
  and the save writes it.
- **A field with `ask` asks with the values the window shows.** It sent the saved ones. A preset slider that moved
  from `live` to `ask` (the name 1.9.0 gave it) was answered for the stop it was saved on, and `set` put that stop's
  numbers back. On such a field `ask` now means what `live` meant, as docs/Schema.md says. A window of 1.9.0 does it
  with `live` beside `ask`, which the host block of stub 0.3.2 writes by itself (below).
- **An `ask` field's answers land in the order it asked.** An answer that waited behind another request of the
  settings action and came after a later one put its values over the later one's: the slider stood on one stop and
  the fields held another stop's numbers. The field numbers its questions as a button does, and a late answer to an
  earlier one is dropped.
- **An action's box no longer says it failed after an answer came.** When a Try button's ask failed (the project did
  not answer in time) and the next answer only set fields or brought a `status`, the box went on showing the
  failure. That answer takes the failure's place now: its status shows, or the box hides when there is none. The
  lines of an earlier answer still stay under one that only sets fields.
- **An answer under a row hides with its action also with the help under the fields.** With help lines on, a button
  in a named row whose condition hid it left its answer box showing under the row.
- **The Help page's Fire button no longer freezes the window, and it says why the action did not answer.** It asked
  the project's action on the window's own thread: with another request still running, the window froze for five
  seconds, and the settings action's reason for no answer was replaced by the hint that the action may run an older
  version. It now asks the way a Try button has since 1.9.0. The button stays greyed until the answer comes, and no
  answer shows the settings action's reason. An answer that is none at all (a host block that does not know the
  request) keeps the older-version hint.
- **The project's emote sources are asked without holding the window still.** The window asked for them (the
  broadcaster's Twitch id and token, the project's own YouTube pictures) on its own thread. As the first emote field
  was built, that froze the window for up to five seconds while the action was busy; a Try box with YouTube emotes
  (`:name:`), asking before any emote field had, waited up to 35 seconds when the project's handler hung. They are
  now asked once per window on another thread, and each picture shows once the answer has come. A shortcode holds
  its picture's place until then and is drawn as text when it has none. A Unicode emoji still shows at once.
- **The tooltip of a 7TV, BTTV or FFZ emote picture is in the window's language.** It was built in English in code;
  it is now the window text `field.emote.extension`, in every language the DLL carries.
- **A sender switch the Messages page does not draw is a field on its page.** The window kept `useBot`,
  `sendAction`, `numberSeparator` and the two cooldown switches for the Messages page, which draws them only while
  it has messages, and the cooldown pair only while a message is in the cooldown group. A project without messages,
  or one whose cooldown messages have no group (Blackjack's), had settings its action reads and no field for them.
  Such a switch is now a field on its own page (`general`, `cooldowns`, or the page it declares), and a page that
  names one shows it. A standard page with nothing of its own (Messages without messages, Help without help) now
  shows the fields declared for it; before, it was left out together with them.
- **`hidden` hides the sender switches, the number format and the log switch.** The Messages and Log pages drew them
  hidden or not; only `Senders(useBot: null)` left one out. A setting the project hides (`hidden`, `Override(key,
  hidden: true)`) has no field there now, and its value stays in the file.
- **A page's own title stays in a language that does not title its id.** In a language with only the project's own
  texts (`Lang("nl", …)`) or a language file without page titles, the conventions' English title replaced the
  declared one: "How to play" read "Help", "Scoreboard" read "Leaderboard". As with a key's label, the conventions'
  title for the id is taken only where it is a translation.
- **The red "i" looks for split sections on the page a field ends up on.** It read the page each setting declared,
  before the window's pages claimed their fields. So it called a section split that a page's claim had put back
  together, and missed one that a page collecting the fields of two pages split.
- **The timer's random switch sits on the row of its two intervals, and the longest wait greys out with the timer's
  switch too,** as docs/Schema.md says. The random switch stood on a line of its own, and with it on, the longest
  wait stayed open while the timer was off.
- **The About page translates the credits and the project's own links.** The `Tx` translations of the credits under
  the name and of the texts in `About(links:)` were not used, although the page's sections and the links inside them
  were translated and docs/Schema.md said `Tx` translates the credits. They now go through the same lookup as every
  other declared text.
- **Customise mode: *Move up* and *Move down* move a field on the page it is shown on.** The sender switches, the
  number format and the log switch, which the Messages and Log pages draw wherever they are declared, counted among
  a page's fields. On High-Low's Cooldowns page and Blackjack's Messages page a press went past one of them and
  nothing moved, the first field shown could still be moved up, and a field moved next to one took a section the
  page does not show. They are left out now.
- **Customise mode: *Move up* and *Move down* cross a heading one place at a time.** The first field under a
  heading, moved up, landed between the last two fields of the section above; the last field of a section, moved
  down, went past the first field of the next. The places next to a heading could only be reached with the mouse. A
  step over a heading now takes the field into that section and leaves it where it stands.
- **Customise mode: a field moved to another page no longer splits a section there.** *Move to page* and a drop on a
  page in the rail left the field at its declared place among all settings, which on a page the user had sorted fell
  anywhere, often between two fields of one section, whose heading then showed twice. The field now goes to the end
  of its own section when that page has it, else to the end of the page, on a line of its own. The menu takes it out
  of its row too, as the drop did.
- **Customise mode: on a page the user sorted, a field the user never placed goes where the project declares it.**
  Sorting a page gives each of its fields an order in the layout file. A field without one, which the project added
  in an update or *Reset this field* gave back, kept its place among all the project's settings; on a sorted page
  that place could be anywhere, often inside another section, whose heading then showed twice. It now goes behind
  the field the project declares before it on that page when the two share a section, else to the end of its own
  section there, else to the end of the page.
- **An order typed into the layout file with too many digits no longer keeps the window from opening.** A whole
  number longer than 19 digits made every open fail. It now reads as the largest order, as a value of the wrong kind
  reads as not set.
- **The folder button of a `path` field opens the folder a file is in.** For a value that names a file
  (`overlay\state.json`), the button made a folder with the file's name, after which the action could not write its
  file there; for a file that already existed it failed, and only the log said so. It now opens the file's folder,
  and creates that folder when it is missing, as it does for a folder.
- **Log page: the folder button opens the log folder beside Streamer.bot.** It opened the declared folder (`Chat
  Games/Logs`) relative to the process's current directory, which a file dialog moves (the window's own Export and
  Import, any dialog of Streamer.bot). After an export to the Desktop it created and opened an empty `Desktop\Chat
  Games\Logs`. It now opens the folder the page follows and the settings action reads, under the Streamer.bot
  folder.
- **Log page: lines written in the same second show newest first.** The page sorts by time, which has whole seconds,
  and kept lines of equal time in the order it got them. The settings action hands them over as they were written,
  so lines written together, several in one second, showed oldest first inside a list that is newest first. The last
  line written is now the first row, on open and on every reload.
- **Log page: a line without a readable time leaves the Time column empty.** It showed `0001-01-01 00:00:00`. A
  click on the column header still sorts by time.
- **The update notice leaves out a UIFramework release the settings would not offer.** A release skipped with *No*
  in the update dialog, or any release while the release check is off (`skipVersion`, `"autoUpdate": false` in
  `UIFramework\loader.json`), was named in chat at every Streamer.bot start, and the log line sent the streamer to
  settings that did not offer it. The notice now follows the settings action's rules. A project whose own
  `uiframework.layout.json` skips the release or switches the check off counts as not offering it, and UIFramework
  is named while at least one project of the run would offer it. An unreadable `loader.json` counts as empty, as in
  the settings action. The projects' own releases are named as before.
- **A language file with broken braces no longer costs the update notice.** A file in `UIFramework\lang` beside
  Streamer.bot whose *import it again* text had lost a brace made the notice throw while it was put together, and
  that Streamer.bot run had no notice. The text is now filled the way the window fills its own, and a text with
  broken braces is used as it stands.
- **The update notice uses the language a project fixes for its window.** It followed the language in the layout
  file, which a window with `InLanguage("de")` never writes, so that project's notice came in English or in a
  language picked before. The window now tells the notice its fixed language when it opens, and the notice keeps it
  for the Streamer.bot starts that follow.
- **The chat preview groups amounts as the window's language does,** for a project without a thousands-separator
  setting. It wrote 1,500 in English and 1.500 in every other language. Now it takes the separator Windows gives the
  language: 1.500 in German, Spanish and Brazilian Portuguese, 1 500 in French. French officially uses a narrow
  no-break space; the preview writes a plain space, which chat and the text box both show. A language Windows does
  not know keeps the point.

In the settings action, for a project that ships stub 0.3.2:

- **A running UIFramework that needs a newer settings action is not taken (stub 0.3.2).** A host block of 1.9.0 or
  before, in another project, still loads the newest DLL as Streamer.bot starts. The stub passed such a DLL over
  when it was installed but used it when it was running, and the DLL then refused the window with the advice to
  remove its folder. The stub now leaves it alone in both cases; its dialog names the running version and the stub
  it needs, and says that updating the project opens the window.
- **A damaged DLL is set aside also while an older UIFramework runs (stub 0.3.2).** As Streamer.bot starts, the host
  block passes over a newest `UIFramework.dll` that fails its hash and loads the next older one. The settings action
  then used the running one without checking the newest, so the damaged file stayed where it was: its version was
  never offered again, and at every start the log said it would be used from the next one. The settings action now
  checks the hash of the DLL it chose also beside a running UIFramework and sets a damaged file aside as `.broken`;
  the next open offers that version again.
- **The release check's log line calls the installed version installed (stub 0.3.2).** With a project that loads
  UIFramework as Streamer.bot starts, the line called the newest installed version "in use" while an older one ran,
  and when the chosen DLL had failed and been set aside, the log still said it would be used from the next start.
  The line now says "installed". The next-start line comes only when the chosen DLL is still there beside a
  UIFramework that ran before the window opened.
- **The project hears of every save (stub 0.3.2).** The "saved" request runs from the settings action's queue. When
  it found another request still running, the log said "A queued step failed" and the project never heard of the
  save, so its overlay and timed action went on with the old settings. It is now sent again, three tries in all, and
  what still fails is said in the log and in a note beside the window. A run of the project's action that ended
  without answering counts as not heard too.
- **A download that breaks off is tried again (stub 0.3.2).** A connection reset while the file came in was not
  counted as a broken connection, and a connection closed early left a short file that failed the hash check with a
  message that read like tampering. Both get the three tries now, as does a connection that cannot be made; only
  after the last one does the dialog say that the file does not match.
- **A project's action that runs without answering is "no answer" (stub 0.3.2).** One whose `Execute()` never
  reached `UiHost.Handle` counted as an empty answer: a Try button said "done", and a save went on as checked.
  Streamer.bot reads a global set to empty text back as null, so the stub now marks the answer's variable before the
  run and sees whether the project wrote it.
- **A DLL in a folder named `1.9` gets the no-answer marker (stub 0.3.2).** It was compared as older than 1.9.0 and
  got null instead.
- **A list or an object where a version belongs no longer breaks every open (stub 0.3.2).** `skipVersion` in
  `loader.json` or the layout file, or `minHostStub` in `latest.json`, made the window fail. Such a value counts as
  missing now, and the log says so.
- **An unreadable `loader.json` is not written over (stub 0.3.2).** A damaged or locked `UIFramework\loader.json`
  counted as empty, and *No* in the update dialog replaced it with a file holding only `skipVersion`. It now counts
  as empty without being written over, as the layout file already did; *No* keeps the skip in the project's layout
  file then, and the log says where it went (or that it could not be kept) and that `loader.json` cannot be read.
- **A run that a later one took over ends there (stub 0.3.2).** When a project's action that had hung for a minute
  answered after all, its first run went on to the update dialog and the window, beside the run that had opened it.
- **Two runs that end together leave the window free (stub 0.3.2).** If the run that opened the window ended just as
  another run's window closed, neither handed the window back, and the next open reused the old schema without
  asking the project or GitHub.

In the host block, for a project that ships the host block of stub 0.3.2:

- **A DLL that needs a newer settings action no longer locks a project's window (host block).** The update notice
  and `UiLive` loaded the newest `UIFramework.dll` under `lib\`, also one another project had installed for a newer
  stub. Only one UIFramework runs in a Streamer.bot, so the project's settings window then failed on every start,
  although the stub passes such a DLL over. The host block now loads the newest DLL that fits the settings action
  released with it (`StubVersion` in the host block, 0.3.2, kept equal to the stub's); a DLL that names no stub
  fits. The block reads the DLL's version without `System.dll`, so it still compiles in an action that lists only
  mscorlib, System.Core, Newtonsoft.Json and Streamer.bot's interface.
- **The update notice takes the next older DLL when the newest cannot be used (host block).** When the newest
  `UIFramework.dll` under `lib\` failed its hash or threw once while loading, the block gave up on every DLL for the
  rest of the run: no update notice, and `UiLive` said Unknown for Twitch and Kick until Streamer.bot restarted. It
  now tries the installed ones newest first and passes over one that is damaged, will not load, or needs a newer
  settings action (the entry above); a file downloaded again is tried again. Once a UIFramework is loaded, the block
  takes that one: .NET answers every later load of a `UIFramework.dll`, whichever version, with the one already
  loaded.
- **`UiSettings.Load` during a save reads the saved settings (host block).** The window swaps the new settings file
  in, the old one becoming the `.bak`, and for that moment there is no file. `UiSettings.Load` took the missing file
  for one never saved and gave the defaults without a word. It now waits a moment for a file that is being swapped
  in, and reads the `.bak` (saying so in `Problem`) when only that is left. A file missing beside its `.bak` with no
  save under way is read from the `.bak` at once, without the wait; a project whose settings were never saved still
  gets the defaults at once.
- **A save that switches the timer off keeps it off (host block).** `UiTimer.Rearm` looked at the timed action, then
  switched it off and on; a save whose `UiTimer.Sync` switched it off in between found it on again. The two now take
  turns.
- **`UiSettings` reads an old key that is a setting of its own for that setting only (host block).** A setting whose
  `aliases` named another setting's key read that setting's value while its own key was not in the file yet. The
  window leaves such an old key alone (the red "i" names it) and showed the default, so the project ran on another
  setting's value until the first save. It now gets the default, as the window shows.
- **An old value moved with `aliasFactor` is read as the window stores it (host block).** `UiSettings` multiplied it
  as it was, so an old fraction of 0.07 became 7.000000000000001 percent in the project, also in a message that
  prints it. It is now rounded to ten decimals, as the window's store does.
- **A field with `ask` is asked with what the window shows, also in a window of 1.9.0 (host block).** The released
  DLL hands a request the window's current values only for a setting marked `live`, so a field declared with `ask`
  alone (a preset slider) was answered from the values saved last, not from where the slider stood. The host block
  now writes `live` beside `ask` for every field that is no button.

In this repository's tools and workflows:

- **The release workflow refuses an empty changelog section also when the next heading follows at once.** PowerShell
  counts a range down as well: with no line between the version's heading and the next one, both headings were taken
  as the notes, and an empty section was released.
- **`tools/check-stub.ps1` compiles into a folder of its own per checkout.** Two checkouts (worktrees) checked at
  once compiled into the same `Stub.dll` and `Demo.dll`, so one failed on a file the other had open, or read the
  other's demo for its `schema.json`.
- **`tools/update-host-block.ps1` knows the earlier templates of every branch.** It read the lines of earlier host
  blocks from the checked-out history only. A project can carry the block of a branch not merged yet, and a plain
  `git log` also leaves out a merged branch whose merge kept the other side's file; such lines counted as the
  project's own.
- **`tools/docs-shots.ps1` takes Newtonsoft.Json from the preview's build.** It loaded it from a Streamer.bot folder
  that was its default on one machine only, and elsewhere the run stopped after seven of its eight windows.
  `-StreamerBotPath` is gone; no Streamer.bot folder is needed.

## [1.9.0] - 2026-11-12

The Log page's colours can be declared, and what the audit of 2026-11-08 had left open is done. The window's
part works with every game as it is. The settings action's part (stub 0.3.0) and the builder's new parts come to
a game with its next release; nothing a game has stops working.

### Added

- **A game declares the colours of its results on the Log page:** `.Log(..., styles: new[] { "GAME-OVER|muted",
  "WIN-*|success" }, outcome: new[] { "DUEL WIN|WIN" })`, in the schema `log.styles` and `log.outcome`. The colours
  were guessed from words in the result, so Hangman's `GAME-OVER` and `MISS-LTTR` showed in the accent colour. A
  style is `success`, `warning`, `muted`, `accent` or `none`; `*` stands for any run of characters; the first that
  fits wins, and a result none names is coloured by its words as before. `outcome` names what a result is filtered
  by. See *The colours of the results* in [docs/Schema.md](docs/Schema.md).
- **`ask`:** a field that asks the game whenever it changes (a preset slider whose answer fills other fields) has a
  name of its own. `live` on a field that is no button meant the same and is still read.
- **Builder:** `UiSchema.P(...).AtBottom()` (a page at the foot of the rail) and `UiWindow.InLanguage("de")` (the
  window's language); both could only be said in the schema. `UiHost.Handle` takes `null` for the action's name and
  uses the one Streamer.bot gives the run.
- **Without the mouse:** the rail takes the keyboard (Tab, Up and Down, Enter or Space). In the customise mode the
  Menu key (or Shift+F10) opens a field's or a page's menu, which has *Move up* and *Move down* now, also on
  Alt+Up and Alt+Down; the moved one keeps the keyboard.
- **A locked window can show the help under the fields:** a bulb in its footer, beside the language. The switch for
  it sits in the customise bar, which a locked window does not have.
- **Tests for the settings action.** `stub/Stub.cs` is compiled into the tests against a stand-in for Streamer.bot
  and tested there: versions, the download's tries, the files it keeps, how it asks the game.

### Fixed

- **The window does not stand still while the game is asked.** A Try button, a table and the check before a save
  waited for the game on the window's own thread, up to 35 seconds when the game's handler hung, and Windows called
  the window "not responding"; [docs/Loader.md](docs/Loader.md) said it never froze. The game is asked from another
  thread now. A Try button's answer and a table's rows arrive when they arrive (the button is greyed, the table says
  that it is asking); the check before a save waits with the window alive, without input. With every settings
  action, also the ones games carry today.
- **No answer is not "done".** A Try button whose game did not answer (a timeout, a disabled action) showed
  "done" in green; it says that the game did not answer, in the colour of a failure, and a table says so instead
  of showing as empty (stub 0.3.0).
- **An import is checked like a save.** It wrote values without their fields' limits, without a look at their
  type and without the game's `validate`, and it wrote `readOnly` settings. Every value goes through its field now
  (a number beyond its limits is pulled into them; text for a number or an option the dropdown lacks is not taken),
  a `readOnly` setting is left alone, the dialog names what is not taken and why, and the game checks as before a
  save. The dialog no longer says "replace": what the file does not name stays.
- **A value the window shows other than the file has it is said:** a number beyond its limits or text where a
  number belongs showed corrected and was written with some later save, without a word, while the game went on
  reading the file's value. The status line names how many, its tooltip which.
- **A `readOnly` setting follows its conditions and has its help:** `showWhen`, `requires`, its section's condition
  and its help (tooltip or line) were skipped for it.
- **The help under the fields reaches the framework's own fields:** the Messages page's sender switches and number
  format and the Log page's switch kept their help in the tooltip.
- **Long labels and the status line in a narrow window.** A switch's label wraps instead of being cut at the
  window's edge without "…" (German and Spanish labels at the smallest width); the status line takes a line of its
  own above the footer's buttons when they leave it no room (it read "Ke…").
- **Customise mode:** a click on *Done* or *Export* right after typing an accent colour is no longer lost (taking
  the colour rebuilt the window under the pointer); the hint counts the help switch as a change, *Reset layout*
  takes it back too and is greyed while there is nothing to take back; an empty accent box opens the picker on the
  accent in use, not on yellow.
- **Icons:** *Reset page* no longer looks like the mirror image of *Reset all* and no longer shares its arrow with
  "read again" on the Log page and the tables; the Log page's folder button has the folder a path field has.
- **`twitchOnly` works on every field with a label.** It was read for switches alone and did nothing elsewhere
  (three reward ids in Trivia): such a field says "(Twitch only)" in its label.
- **`auto` brings `live` and `panel`.** An action without a button followed the typed values only with `live` and
  wanted `panel` although it has a box of its own.
- **Settings action (stub 0.3.0):**
  - *Closing the update dialog no longer skips the version for good.* **No** skips it, **Cancel**, the X and Esc
    mean "not now". Before, No meant "later" and Cancel "skip", so the X skipped.
  - *A download GitHub does not deliver is tried three times* (a 5xx, a 429, a broken or timed-out connection),
    and what is left reads "GitHub did not deliver the file ... Try again in a moment" instead of the raw error.
  - *Every request to the game has a variable of its own,* so a request that hung and answers late cannot be read
    by the next one; it is unset also when the game's run failed.
  - *What holds for the one DLL is kept once:* a skipped version and `"autoUpdate": false` live in
    `<Streamer.bot>\UIFramework\loader.json` and hold for every game. They were kept per game, so each game asked
    again about a version another had skipped. A game's layout file is still read.
  - *Today's log lines show while a round runs:* the log was opened as a file nobody writes to, which the game's
    open file is not.
  - *One prefix in the log,* `[<game action>/Settings]` or the one the window declares, from the first line to the
    DLL's lines; it changed to the window's title half-way.
  - The release check counts `1.9` as `1.9.0`; the hint for a DLL fetched by hand no longer asks GitHub a second
    time (offline it stood still again) and does not name a release this settings action is too old for; the
    dialog no longer says the host block stands "at the end" of the action.

### Changed

- **The red i says more:** `panel`, `auto` or `confirm` on a field that is no button; `placeholders` on one that
  is no message; a `platform` that is none; a `{placeholder}` in a message's default text that its list lacks; a
  page named by its id alone that no setting is on (`"mesages"`); a `custom` page behind the generic settings
  action, which was left out with its fields in silence; a `Cmd`, `Link` or `Note` in the tour and a `Tip` in a
  help section (one type in the host block, so the wrong one compiled and was dropped); an unknown style of the
  Log page's colours. An unknown kind is told the kinds there are, and "The spec overrides" is said in the
  builder's words.
- **A schema written by hand may use the builder's short forms,** which the docs showed as if they were JSON: an
  option `"a|Label"`, a list column `"key|kind|label"`, `shows` as `"option: key, key"`, one `aliasFactor`. A bar
  segment's colour is read as `color` too.
- **Texts:** English dialog titles in one spelling; the tour names Ctrl+0; the icon hint lists `gift` and says
  that an unknown name shows a dot; a page's tooltip in the customise mode names *Change icon*.
- **Docs:** `requires` greys a field out, `showWhen` hides it (`hide:` in front of a `requires` is still read and
  no longer recommended); what the game's `UiSettings` does not know of the conventions; a table of the names a
  game carries ([docs/Getting-Started.md](docs/Getting-Started.md)); how a new major line is released
  ([docs/Loader.md](docs/Loader.md)).

### Removed

- Code nothing used: `Sidecars.Strip`, `Requirement.Holds(key, op, wanted)`, `Conventions.Aliases()` and
  `FrameworkKeys`, `LayoutFile.OverriddenPages` and `OverriddenFields`, `Schema.Defaults()` and `Aliases()`,
  `Text.Or`. The tests that went through them go the way the window goes.
- `hosts/rhymetime/spec.json` and `host-section.cs`, left from before the game declared its window.

### For 2.0.0

- The settings action reads its major line from one word, `FrameworkLine` in `stub/Stub.cs`, and a test fails
  while that word and the DLL's major version disagree. Nothing else is prepared in code: what a major version is
  to take away is planned outside this repository.

## [1.8.4] - 2026-11-12

The two points the review had left open. The DLL's part works with every game as it is; the settings action's
part (stub 0.2.1) comes to a game with its next release.

### Fixed

- **A DLL is not used by a settings action older than it asks for.** `minHostStub` in `latest.json` only kept such
  a release from being downloaded; a DLL another game had installed or loaded already was used all the same. The
  DLL now names the stub it needs (`MinHostStub` in `UIFramework.csproj`, in the file's product version as
  `1.8.4+stub.0.1.0`) and opens no window for an older one: the game's dialog says which stub it needs. The
  release workflow writes the same value into `latest.json`, so the two cannot disagree.
- **Settings action (stub 0.2.1): an installed DLL that needs a newer stub is passed over** for an older one that
  fits, before it is loaded, with a line in the log. When no installed DLL fits, the dialog says so and offers the
  download.
- **Log page: lines coming in leave the row being read where it is.** The grid kept its offset, which counts rows,
  and the newest line is the first row: every line a round in chat added pushed the rows down by one. The entry
  at the top of the grid is found again and put back there. At the very top nothing is held, so new lines show
  as they come.

### Checked

- **A table list's search and the row being edited** (the row editor's mistake of 1.8.2): the table does not have
  it. The row stays while a cell is typed in and on the way to the next cell, and the search takes it when the
  row is left. One difference stays: saving while the cell is still open ends the row's edit, so a row that no
  longer matches the search is taken then.

## [1.8.3] - 2026-11-12

Games need no update.

### Changed

- **The accent colour takes a colour's name:** `red`, `blue`, `yellow`, any of the colour names WPF knows, in any
  case (`grey` spelt either way). The swatch showed such a name already, but the window kept its old accent.
- **The accent colour takes no alpha.** `#80FF0000` was applied as plain red since 1.8.2; it is not taken any more,
  and the swatch beside the box stays on the accent in use instead of showing a colour the window does not get.
  A game's own colour settings keep their alpha.
- **The colour picker opens on a name.** With `red` in the box it started on its default yellow.
- **`latest.json` lives under its major line.** The release workflow wrote every version to `lib/v1/latest.json`,
  so a 2.0.0 would have been offered to every v1 game. It now writes `lib/v<major>/latest.json`: 2.0.0 goes to
  `lib/v2/`, which only a stub made for that line reads. The DLL's update check reads the file of its own line.

## [1.8.2] - 2026-11-11

The second part of the review: the smaller mistakes, the scripts, and the docs and pictures that had fallen
behind. Games need no update.

### Fixed

- **Customise mode: *Show* shows a field the game hides.** It only took the user's own "hidden" away, and a field
  hidden in the game's declaration has none; it now writes the "shown" the layout needs.
- **Customise mode: a page dragged down lands after the page it is dropped on.** It always went in front, so a
  page dragged one place down stayed where it was and none could become the last.
- **Customise mode: a field dropped above or below a line the page put together itself** (three numbers, two
  switches) lands above or below the whole line, as [docs/Customize.md](docs/Customize.md) says, not inside it.
- **Search: a row under a pointer at rest no longer takes the selection** from the best match, so Enter goes where
  the list says.
- **Search finds what the standard pages draw:** the sender switches and the number format of the Messages page
  and the Log page's switch. A tour stop on one of them is no longer dropped.
- **Search: Tab stays in the box while the bar is up, and Esc gives the keyboard back** to the field it came from.
- **A list's search leaves the row being typed in where it is.** Under the search "app", deleting a "p" from
  "apple" hid the row under the cursor.
- **Whole numbers show their unit** ("Every (min)"), as decimals and durations did; the timer's intervals rely on
  it. A label that names the unit already stays as it is.
- **A header pill follows the saved value when its switch is not on the window** (its page or field hidden in the
  customise mode); it said "off" for whatever it could not see.
- **The currency note and pill are in the window's language** (`currency.note`, `currency.pill`; they were English
  in German and Spanish windows).
- **A condition on a list follows the list**: `requires: "words"` lifts as the first row is added, not after save
  and reopen.
- **An old name the game lists itself is read the game's way.** The conventions' factor on `AddictedPayoutCut` was
  applied by the window even where the game listed that name without one, so window and game disagreed (Trivia).
- **Dates in an answer stay text.** A table answer or a `set` value like `2026-11-10T20:15:00` was shown as
  `11/10/2026 20:15:00`.
- **A language text with broken braces is shown as it is** instead of keeping the window from opening.
- **Colours:** `#AARRGGBB`, documented all along, is understood by the picker, which opens on the stored colour and
  keeps its alpha; `#abc` and `F1C40F` are read the same by the swatch, the picker and the accent. The accent stays
  opaque.
- **No rounding noise in saved numbers:** a decimal slider at 0.3 and a percent of 35 with a factor are saved as
  `0.3` and `0.35`, not `0.30000000000000004`.
- **Log page: a reload keeps the selected line and its detail**, and the result filter follows what the log holds
  now (a log that was empty when the window opened offered "All results" only).
- **Emote pictures:** an FFZ emote with a 1x image only has its picture, and a picture that arrives late no longer
  sits beside another code.
- **Host block: `UiSettings.Double` reads a whole number beyond `long`** instead of throwing in the game's run.

### Changed

- **Tools:** `conventions-doc.ps1 -Check` and `check-stub.ps1` notice a change in letter case alone; `check-stub.ps1`
  runs twice in one console; `update-host-block.ps1`, `copy-host-block.ps1`, `build-import.ps1` and
  `spec-to-window.ps1` take relative paths from where PowerShell stands. New: `tools/docs-shots.ps1` renders the
  screenshots of the docs again.
- **Release workflow:** one run per tag (a third tag pushed in a hurry cancelled the second), and build and tests
  are two steps, so a failed build cannot hide behind passing tests.
- **Docs:** every screenshot with the window around it is new (the search is in the header); README names the
  search, the automation helpers, triggers and methods, and no longer links a deleted file; Schema.md has the
  timer keys on the Automation page, the real shape of the `emotes` answer, and says that the game action's Execute
  Code sub-action needs a name for *Execute C# Method* (so do Getting-Started and the Help page's note).
- `hosts/chatgamble`, `hosts/slotmachine` and `hosts/rhymetime` are what the released games carry and answer.
- The tests build without analyzer warnings.

## [1.8.1] - 2026-11-11

The first part of a review of the whole framework: the mistakes a streamer can run into. Games need no update for
the window's fixes; the two in the host block reach a game with its next release.

### Fixed

- **AltGr no longer counts as Ctrl.** AltGr is Ctrl+Alt to Windows, so on a German keyboard `{` (AltGr+7) jumped to
  the seventh page of a window instead of being typed, `[`, `]` and `}` likewise in windows with eight to ten pages;
  on a Spanish one `@` and `#` went to page two and three. The window's shortcuts (Ctrl+S, Ctrl+F, Ctrl+1 to 0) now
  take Ctrl without Alt.
- **Typing is left alone by an action that follows the fields.** A window with an `auto` + `live` action (Trivia's
  difficulty line) looked at the fields 350 ms after every change, and that look ended the edit of a table cell and
  turned a half-typed name into a chip (`alice,bob` became alice, bo, b). It now reads what is there and touches
  nothing.
- **`turnTimeout` has no minimum of its own.** The conventions' `min: 5` went to every game that declared none, so
  Blackjack's "0 = no limit" was shown as 0 and saved as 5. A game that wants a floor declares it (Battleship does).
- **One game's failed release check no longer silences the update notice.** A repository without a published
  release, a renamed one or GitHub's rate limit kept the notice waiting for good, for every game and for UIFramework
  itself. Such a game is now left out of that run's notice; only UIFramework's own check (no network) still holds it.
- **A list whose file could not be read cannot be edited.** It was not written, as the red **i** said, but rows
  could be typed into it and Save answered "Saved". It is greyed out now, with the reason as its tooltip
  (`list.unreadable`, in English, German and Spanish).
- **`Tip("search")` is no mistake.** The stop was shown, but the declaration check did not know the part and put a
  problem behind the red **i**.
- **The Log page lets go of its folder when the window closes.** Its watcher was stopped only when the page was
  rebuilt; every window closed left one behind, holding the whole closed window, until Streamer.bot ended.
- **A game's own page title comes first.** `Pg("board", "Rangliste")` lost to the conventions' translation of the
  wording "Board" (the grid, "Spielfeld"), so Hangman's scoreboard page was titled "Spielfeld" in German.
- **The tour leaves Alt+F4 and Alt+Space to the window.**
- **Host block: `UiTimer.Rearm` leaves a timer off that was switched off** between its tick and the game's run;
  before, that run switched the automatic start back on.
- **Host block: the DLL is loaded the way the settings action loads it.** For the update notice and `UiLive` the
  block used `LoadFrom`, which refuses a DLL saved from a browser, did not know a folder named `v1.8.0`, and did not
  look at the `.sha256` beside the DLL. It now uses `UnsafeLoadFrom`, takes the `v`, and leaves a DLL alone that no
  longer matches its hash.
- **Demo game:** the Execute Code sub-actions of `DemoGame.sb` carry their actions' names, so an *Execute C#
  Method* sub-action elsewhere can pick them.

### Changed

- [docs/Loader.md](docs/Loader.md) and [docs/Getting-Started.md](docs/Getting-Started.md) no longer say that a game
  action never loads the DLL: it does, for the update notice and the live check, which is also why a framework
  update is usually used from the next start of Streamer.bot.

## [1.8.0] - 2026-11-10

### Added

- **Search with Ctrl+F.** Ctrl+F, or the new magnifier at the top right, opens a search bar in every window. It
  finds settings (by label, help, section, page and key), messages and pages; every word typed has to occur, in any
  order, whatever the case and the accents. Up and Down move, Enter goes there: the page comes to the front and the
  field is scrolled into view, ringed for a moment and given the cursor. Games declare nothing for it and need no
  update; `Tip("search")` adds the magnifier to a window's tour. See *The search* in
  [docs/Schema.md](docs/Schema.md).
- **`UIFramework.Preview -windowshots <folder> -search <text>`** photographs the search bar with that typed in, and
  where its first result leads.

## [1.7.0] - 2026-11-10

### Added

- **`UiAdBreak`: Twitch's ad break as a window of time for a game.** Chat stays usable while ads run, so that is
  when a round fits. `Begin` opens the window from Streamer.bot's *Ad Run* trigger for the ads' length (there is no
  trigger for their end), `Active` and `SecondsLeft` say whether ads run, `Announce` answers the *Upcoming Ad*
  trigger once per break, `RoundsThatFit` and `WithBonus` do the sums. See *Twitch's ad breaks* in
  [docs/Schema.md](docs/Schema.md).
- **An Automation page in the conventions,** with five keys for the ad break (`adBreakStart`, `adBreakAnnounce`,
  `adBreakAnnounceMinutes`, `adBreakBonusPercent`, `adBreakOnly`) in English, German and Spanish.

### Changed

- **The timer's keys (`autoStart…`) are on the Automation page** instead of Game. A game that names their page
  itself is not affected.
- Trivia and Hangman start rounds with ad breaks and have the Automation page.

## [1.6.0] - 2026-11-10

### Added

- **Custom triggers and methods are declared once.** `UiWindow.Trigger`, `Triggers` (several that share their
  arguments) and `Method` say what a game offers the streamer's own actions. `UiTriggers.Register` in `Init()`
  registers the triggers from that list, and the Help page ends with *Custom triggers* and *Methods for your own
  actions*, each with its arguments, in English, German and Spanish.
- **Fire with sample values.** A button under each trigger on the Help page has the game fire it once with its
  sample values, so an action that listens to it can be tried without playing a round.
- **`UiLive`: whether you are live.** Twitch through its API with Streamer.bot's token, YouTube by the monitored
  broadcasts, Kick through its channel page; `Live`, `Offline` or `Unknown`, never an exception. Twitch and Kick
  are asked by the DLL, since the host block must compile in an action without `System.dll`. Trivia's own check
  moved here, and Hangman's automatic rounds use it.
- **`tools\copy-host-block.ps1`**, and `-Into` / `-HostName` on `update-host-block.ps1`: the block a game carries
  goes into its other action and into `hosts\<host>\HostBlock.cs` in one step, with `-Check` to compare.

### Changed

- **A conventions key hands on its `requires`,** so the timer's intervals are greyed out with their switch in a
  game that declares them with key and default alone (already in 1.5.0, not listed there).
- Trivia, Hangman, Blackjack and Battleship declare their triggers and methods this way.

## [1.5.0] - 2026-11-10

### Added

- **A timed action on a random time and after chat lines.** Streamer.bot's timer dialog offers a fixed interval, a
  random one and "only after so many chat lines", but code can set only the interval. `UiTimer` in the host block
  keeps the other two: `Sync` brings the timed action in line with the settings (a running timer keeps its
  countdown unless the schedule was just saved), `Rearm` draws a random timer's next wait each time it fires, and
  `NoteLine` / `TakeLines` count chat lines per platform and hold a start back until there are enough. See *A timed
  action* in [docs/Schema.md](docs/Schema.md).
- **Five convention keys for it:** `autoStartEnabled`, `autoStartIntervalMinutes`, `autoStartRandom`,
  `autoStartIntervalMaxMinutes` and `autoStartMinChatLines`, with page, row, labels and help in English, German and
  Spanish. A game declares them with key and default alone.

### Changed

- **Trivia and Hangman run their automatic rounds on it** (Trivia v9.3.0, Hangman v13.3.0). The host copies of
  Trivia, Hangman, Blackjack and Battleship are the games' current ones.

## [1.4.3] - 2026-11-08

### Fixed

- **A table's columns end at its edge.** A list shown as a table (Trivia's own questions) left an empty column after
  its last one: the columns were sized as if the vertical scrollbar always showed, and the whole pixels lost a few
  more. They now share the width the rows really have, with the scrollbar only while it shows, and follow it as rows
  are added or removed; what is left over goes to the widest column.

## [1.4.2] - 2026-11-08

### Fixed

- **A field moved in the customise mode no longer splits a section.** Dropped among the fields of another section,
  it joins that section (kept in the layout file by the name the game declared, so it holds in every language);
  before, it kept its own and both headings showed twice.
- **The red i no longer blames the game for the user's layout.** "The section ... is split by another section"
  looks at the order the game declared; where the user moved fields is not the game author's to fix.

## [1.4.1] - 2026-11-08

### Changed

- **Only round versions are stable releases** (2.0.0, 3.0.0); every other version is published as a pre-release, this
  one included. The release workflow decides it from the tag.
- **Update checks count pre-releases.** The update notice and the window's new-version check take a game's newest
  published release, pre-release or not (drafts never), since nearly every version between two round ones is a
  pre-release now. The log's link goes to that release.

## [1.4.0] - 2026-11-08

### Changed

- **The update notice comes as Streamer.bot starts, in every chat, or as a Windows notification.** A game calls
  `UiUpdateNotice.Startup(...)` from its `Init()` with *Precompile on Application Start* ticked, so the notice no
  longer waits for the first use of a game. About 20 seconds after the first game starts it goes to every chat whose
  broadcaster account is connected (Twitch, YouTube, Kick); while none is, it is a Windows notification. Still once
  per Streamer.bot start, one notice for all games.
- **Games choose how they tell it:** `UiWindow.Updates(chat, chatText, toast, toastAlways, toastTitle, toastText)`,
  with `{updates}` and `{count}` in the texts; in the schema `window.updates`. Games with the same texts share one
  line. The About page's switch reads *Tell me about updates*.
- The host block of 1.3.0, which asked on ordinary runs of the game, is still answered.

## [1.3.0] - 2026-11-08

### Added

- **An update notice in chat, once per Streamer.bot start.** A few minutes after the first game of a Streamer.bot
  run is used, one line in that chat names what is new: the games used so far whose newest release is newer than
  the version they run, UIFramework when a newer release is out, and a game whose settings action is too old for
  it. Then nothing more until Streamer.bot starts again; the links are in Streamer.bot's log. The DLL asks GitHub
  in the background at most twice a day and keeps the answers in `UIFramework\updates.json`; the game action never
  waits for it. *Tell chat about updates* on the About page leaves a game out (`"updateNotices": false`). Games get
  it with the host block of this version.

## [1.2.0] - 2026-11-08

Fixes from an audit of the whole framework, and the logo on the About page.

### Added

- **The UIFramework logo on the About page.** Faint in the bottom right corner, like a watermark, so the window shows
  it is the original framework: brighter under the mouse, its tooltip names the framework's version, a click opens
  its page. It sits under the content, never over a link, in the dark or the light version for the theme.

### Fixed

- **Help under fields in named rows.** A button or switch beside other fields lines up with them again, a button's
  help line goes under the row instead of stretching its column, and every help line keeps a gap to the next field.
- **List files are never written over by mistake.** A list kept in a file of its own that the game holds open stops
  the save with the reason, instead of counting as damaged and being written from the window. A list that could not
  be read when the window opened shows its defaults, says so behind the red **i**, and is not written from that
  window.
- **Reset page** leaves lists in files of their own, transient and read-only settings alone, as *Reset all* does.
  Both dialogs say what they do: *Reset all* saves at once and keeps the file as it was as `.bak`.
- A game setting called `darkMode`, `DarkMode`, `egg`, `Egg` or `rainbow` is no longer taken for the window's theme
  and removed from the game's file.
- A condition such as `!mode=free` always held. The red **i** now names it, with the way to write it (`mode!=free`).
- A cooldown that reads a key no setting has is named behind the red **i**; before, only a line in the log said so
  on every save.
- The version check no longer fails ("Value cannot be null") for a game whose version is no number.
- *Add row* in a list with a search typed clears the search, so the new row shows.
- Host block: `UiHost.Handle` clears the window's arguments before it calls the game's handler, so an action the
  handler runs is not taken for a window request. Games get this with their next host-block update.
- The demo game no longer names the framework's repository as its `releases`, which showed an update pill in every
  demo window after each framework release.
- Docs: Getting-Started's snippet for an existing game declares its three constants and reads its settings; the
  table snippet has the `userCooldown` its cooldown reads; the DLL goes into `lib\<version>\`; what `ActionName` is
  for. Customize: *How to play*, *Log* and *About* sit at the foot of the page list; help and about lines translate.

## [1.1.0] - 2026-11-08

### Added

- **Help under fields.** A switch in the customise bar puts each field's help as a small line under it instead of
  in its tooltip; links in it can be clicked. It is kept in `uiframework.layout.json` as `"helpLines": true` and
  is off by default. Notes and lists show their help as text as before.

### Changed

- **Column headers in German and Spanish.** The read-only tables (leaderboards, statistics) translate their column
  headers like the lists and the Log page do. The words the games use for them (*Player*, *Bet*, *Change*, *After*,
  *Platform*, *Trigger*, *Guess*, *Lives*, *Answer*, *Source* and more) are in the framework's German and Spanish
  texts, so every game's Log page and lists read in the window's language without a new game release.
- `hosts/`: Hangman v13.1.1.

## [1.0.0] - 2026-11-07

The first stable release: the settings window every chat game of aaskjer's runs on (Blackjack, Battleship, Classic
Chat Gamble, Hangman, High-Low, RhymeTime, Slot Machine, Trivia), with a tour of itself, its problems behind one
red button, and a Log page that reads old and new log lines alike. From here on, the host block and the settings
action change only in ways the CHANGELOG says, and a release that breaks a game needs a new major version.

- **Problems behind a red "i".** What the game declares that does not fit, and what fails while the window is
  open (a page that cannot be built, a handler that throws, a failed save, an unreadable layout file), no longer
  show as a banner and a list on the Log or About page. A red **i** appears in the header instead; a click opens a
  panel that lists them in two groups, the failures with their time, and *Copy* puts the whole list on the
  clipboard for a bug report. Esc, the close button or a click beside it closes it. Every line still goes to
  Streamer.bot's log. The status line's "Something went wrong" points at the **i**. Preview:
  `-windowshots <folder> -problems` photographs the window with the **i**, then with its panel open.
- **A tour stop to try out.** `Tip(target, title, text, act: true)` lets the user use the ringed part while the stop
  is up: clicks go through the ring to it, keys reach it, the rest of the window stays out of reach, and the ring
  follows the part as it grows (a Try button's answer). The note says *Try it yourself*. The demo game's *Roll*
  stop is one.
- **How to play, Log and About at the foot of the rail.** The three sit together at the bottom of the page list,
  in this order, whatever order a game declares them in; a game's own bottom page goes above them.
- **The Log page reads more.** Older lines in columns (`yyyy-MM-dd HH:mm:ss RESULT  user  [R1|id] Key: value | ...`)
  show their time, result, player, round and fields instead of an empty row. A column may name several keys
  (`"Word|Word,Word was"`): the first the line has is shown. A value in one pair of single quotes loses them.
  Results read with a capital per part (*Game-Over*, *Hit-Lettr*), and column headers and the empty text translate
  through the game's `Tx` like every declared text.
- **Every chat game has a tour** and the current host block; High-Low and RhymeTime have a Log page now, and
  Hangman's log fills every column ([hosts/](hosts)).

## [0.10.0] - 2026-11-07

A tour of the window on its first open.

- **The window explains itself.** A game declares a tour in its window, `.Tour(Tip(target, title, text), ...)`:
  on the window's first open the window dims and one part after the other is ringed in the accent colour, with a
  note beside it (*Back*, *Next*, *End tour*; Esc ends it, the arrow keys and Enter step through it). A stop
  points at a setting (its page comes to the front), a page (`page:messages`; the page stays bright beside its
  rail entry), a part of the window (`rail`, `save`, `saveExit`, `cancel`, `status`, `reset`, `resetPage`,
  `theme`, `customise`, `tour`) or nothing (`start`, `end`, a note of the game's own). Parts and the standard
  pages bring their own texts in English, German and Spanish, a setting its label and help; the game's own texts
  translate through `Tx`. `"tourSeen": true` in `uiframework.layout.json` keeps it from starting again; the **?**
  at the top right shows it whenever the user wants. A stop the window cannot show (a page the user hid,
  `customise` in a locked window) is left out; a target that is neither a setting, a page nor a part is listed
  like any other mistake in the declaration. See [docs/Schema.md](docs/Schema.md#the-tour).
- **The demo game has a tour**: the pages, a setting, the *Roll* button, the Messages page, the unsaved-changes
  line, saving, resetting, the theme, the customise mode and the **?** itself.
- **Host block:** `UiSchema.Tip` and `UiWindow.Tour`. A game without a tour needs nothing new; an older DLL
  ignores a tour it does not know.
- **Preview:** `-windowshots <folder> -tour` photographs every stop of the tour (`tour-01.png`, ...).

## [0.9.13] - 2026-11-07

Spanish and every language offered, neutral credits, saving that keeps what the game wrote, a sturdier loader
(stub 0.2.0), and the review's findings fixed.

- **Spanish.** `conventions/lang/es.json` translates every known key, page, placeholder and window text, and the
  short wordings German translates.
- **Every language is offered.** The language picker lists every language there are texts for, by its own name
  (English, Deutsch, Español): the DLL's files, a file in `UIFramework\lang\` beside Streamer.bot (a new language
  or corrections, without a release), and the languages a game brings texts for. A game without texts of its own
  gets what the conventions translate. A game that names its window's language has no picker.
- **A game can translate the window itself** for a language the framework lacks: `Ui(key, text)` and
  `Ph(placeholder, help)` in `Lang`.
- **A relabelled known key keeps the game's wording** where the conventions do not translate it; before, a language
  without a conventions file showed the conventions' English label over the game's own.
- **Neutral credits.** The framework names no author: a game without credits shows none, and every About page ends
  with the links `conventions/keys.json` lists (`about.links`): the UIFramework page on aaskjer.github.io,
  Streamer.bot and *Report something that looks wrong* (the game's issues when it names its repository, else the
  framework's). `About(defaultLinks: false)` leaves them out; `authorLink` does nothing any more.
- **More said to a game's author:** a known key declared as another kind of value (it would still take the
  conventions' limits, old keys and translations), a section split by another on its page (its heading would show
  twice), an icon name the framework does not know (it shows a dot instead of the word).
- **Fixes to the fixes:** a request hung in the game action no longer blocks the next ones (taking over a window and
  reopening one work again); a list moving into its own file survives the open-time theme move and Reset all, and
  Reset all leaves lists in their own files; whole numbers stay exact past 2^53; the next save also writes a
  switch, dropdown or slider shown other than stored; a hidden number box without a number keeps its value; a list
  file unreadable at save keeps the window's copy of its untouched lists; `UiSettings.Load` survives a bad path; an
  older DLL gets "no answer" as before instead of the stub's marker; the sample thousands separator follows the
  window's language.

- **The host block needs no usings.** `stub/HostSchema.cs` names every type in full (`Newtonsoft.Json.Linq.JObject`,
  `System.IO.File`, ...), so it compiles in any game action whatever its `using` lines say, right below them, at the
  end or inside `CPHInline`, and a game's own usings can no longer clash with it (a `Path` or `Formatting` of
  another namespace). Before, the game's action had to bring seven usings, and the file pasted alone into a new
  Execute Code failed with some 150 errors ("The type or namespace name 'JObject' could not be found").
  `tools/check-stub.ps1` compiles the block alone now. A game's present block keeps working;
  `tools/update-host-block.ps1` brings the new one, and takes only what stands between the template's markers.
- **Getting-Started is copy and paste.** Five steps to the running demo game, each with the ready file to paste
  (`examples/DemoGame/DemoGame.cs`, `stub/Stub.cs`) and nothing to change, what to do when a step fails, then how
  to make it your own game and how to add the block to a game you already have. The demo game carries its host
  block below the usings like every game, and names its command by its text (`C("!roll", ...)`), so a `!roll`
  made by hand gets the cooldowns too.
- **Twitch emotes show without a Twitch login.** A fresh Streamer.bot has no Twitch token, so the window could not
  ask the Twitch API and Kappa, LUL and the other global emotes stayed without a picture. Their ids now ship in
  `conventions/emotes/twitch.json`; with a login the window still asks Twitch itself, for the channel's emotes too.
  `tools/update-twitch-emotes.ps1` refreshes the list.

- **The coins icon shows.** A page with the conventions' `coins` icon (Points & Bets) showed an empty box: 🪙 is
  missing from the emoji font WPF draws with, so it is 💰 now.
- **Docs with pictures, and the conventions published.** Getting-Started, Customize, Schema and the README show
  the window; [docs/Conventions.md](docs/Conventions.md) lists the standard pages, known keys, placeholders and
  language files, and explains how to add a language. `tools/conventions-doc.ps1` keeps its tables current, and CI
  checks them.
- **German windows show the cooldown senders again.** The Messages page's "send as bot" and "send as action"
  switches for the cooldown messages were missing in German: the message groups are translated ("Abklingzeit"),
  the cooldown group was looked for in English. It is found in the window's language now.
- **A game handler that hangs no longer freezes the window** (stub 0.2.0). A request that has started gets 30
  seconds, then the window carries on without its answer; before, it waited for good and could not be closed. A
  game that has not sent its schema for a minute no longer locks its settings until Streamer.bot restarts: the
  next run opens the window.
- **A declined save leaves nothing behind.** The window's values go into a draft; only a save that is written
  takes them over. Before, a save declined at a warning kept them in the window's copy, and after a theme or
  language switch they looked saved while the file still held the old ones.
- **A number pulled into its limits is written.** A value outside a field's min/max (or no number at all) that the
  window shows as its limit or default is written with the next save, also when the user did not touch that field;
  so is what the game's clamp changed. Before, the box said 25 and the game kept reading 50.
- **A save that cannot read the settings file stops** and says why, instead of writing every list file from the
  copy the window opened with. A list moving out of the settings file into its own lands there with the first
  save.
- **Import reads like the settings file:** old keys with their factors on any Windows language (an old 0.18 is 18 %
  on a German system too), old keys inside an object, the current key winning. It lays the import over the file as
  it is now and writes only the lists it brings.
- **Reset all** keeps read-only settings and those on pages the user hid, and the game hears of the lists in their
  own files as they are, not as defaults.
- **First install checks `minHostStub` too** (stub 0.2.0): a release that needs a newer settings action is not
  installed by an older game; "0.2.0.0" no longer counts as newer than "0.2.0".
- **Loader details** (stub 0.2.0): a DLL that no longer matches its hash is set aside as `.broken` and its version
  offered again, and an installed file that is not the published one is fetched anew; the hash file is written
  before the DLL. Every game uses the UIFramework another game already loaded, so two versions never run side by
  side, and the log says which runs. One request to the game at a time, so two runs never read each other's answer;
  the run serving a reopened window hands the one-window flag back. A `latest.json` version that is no plain number
  is refused in the release check too. A cooldown above a day is set to a day with a line in the log.
- **Host block:** `UiSettings.Long` reads a whole number exactly (no detour through a double), and `Load` never
  throws, also on a path with invalid characters.
- **Conditions compare what is stored, shown or not.** A `percent` compares as its fraction
  (`reshuffleThreshold>=0.5` for 50 %), a `duration` in seconds, an "unlimited" 0 as the number it is saved as; a
  field hidden by the user no longer compares differently. `!list` holds for an empty list.
- **The check names a comparison that never holds:** `<`, `<=`, `>`, `>=` against text, or on a field that holds
  no number. A slider on a scale (`min`, `max`, `step`) is no longer reported as "without options".
- **A huge number in the settings file breaks nothing:** a whole number with more digits than a long reads as the
  largest value instead of failing the page.
- **Saving is not stopped by fields it never writes:** a Try field left empty, or a number hidden by a `showWhen`
  or its section's condition. Fields on another page are still checked.
- **A page pattern leaves the sender switches and the log switch where they are**, so no key gets two fields that
  overwrite each other on save. A page naming one by key is listed as a problem.
- **The placeholder chips' tooltips follow a language switch**; a host's own help is kept.
- **Percent fields keep their decimals.** Leaving the box rewrites only a number outside its range, to that limit;
  12.345 stays 12.345. A value in the file that is no number shows the default instead of an empty box that blocks
  saving.
- **Customise keeps rows together.** A field dropped at the top or bottom of a field that shares a line goes above
  or below the whole line, not between its members. The log page's "log file per day" switch is greyed in the
  customise mode, which has no Save.
- **A slider's kept value goes on Reset page and `set`** also when the slider already sits on the stop it is put
  on; its label follows.
- **German windows have no English left** in the customise tag "hidden", the empty-page note, the path and colour
  tooltips, an action's "done"/"failed" and the table's "Nothing here yet"/"Read again".
- **A layout file another program holds is not lost.** It is read again a few times; if it is still held, the
  window starts from the defaults for once and does not write over it. Only a file that is no JSON goes to `.broken`.
- **Numbers the same on every Windows:** decimal boxes take a minus where the setting allows negatives and refuse a
  paste that is no number; a list cell refuses "1,000" like the table (also when saved while it has the focus) and
  shows "2.5", not "2,5"; a value an action sets finds its option on a German system.
- **Smaller fixes:** emote pictures load over HTTPS only; `update-host-block` sees a change in letter case; the
  release workflow refuses a pre-release tag before publishing and keeps the published DLL on a re-run; the demo's
  dice are thread-safe.

- **Settings action (stub 0.2.0):** a game's answer is unset from Streamer.bot's globals as soon as it is read, so
  the Twitch token in the emote sources no longer stays visible in the variables. A DLL saved from a browser loads
  (it was refused as "downloaded from the internet"). When the newest installed DLL cannot be loaded, the next
  older one opens the window. The hash a download was checked with is kept beside the DLL and checked on every
  load. A release that names a higher `minHostStub` is not offered. A game takes this with its next release, by
  pasting the new `stub/Stub.cs` as its settings action.
- **Nothing unchecked from `latest.json`.** The settings action installs no release without a `sha256`, fetches the
  DLL over `https://` only and refuses a `version` that is not a version number before it becomes a folder name.
- **The release check no longer holds the window up to 10 s.** Offline (unreachable, timed out) it does not try the
  CDN after the API; a network sign-in page instead of `latest.json` falls back to the CDN.
- **A second click brings the window to the front.** While a game's window is open (or still opening), another run
  of its settings action neither asks the game nor checks for a release again, and leaves the first run's queue alone.
- **The hint for a hand-fetched DLL shows offline too.** Its example path no longer fails on `<version>` when
  `latest.json` cannot be read.

- **A save keeps what it did not change.** The window writes the settings file as it is at that moment with the
  fields the user changed laid over it, instead of the copy it read when it opened: a viewer added from chat, a
  question suggested from chat or a status the game wrote while the window was open survive a save that did not
  touch them. A list kept in a file of its own is written only when its list changed.
- **A damaged list file is kept.** One that cannot be read is copied to `.broken` before the window writes over it,
  and a list file (a JSON array) now gets its `.bak` on every save like the settings file.
- **Numbers keep their decimals.** A number field shows up to ten decimals instead of two, so 0.005 no longer
  shows, and saves back, as 0.01, nor 0.001 as 0.
- **The language switch asks first.** In a locked window, picking another language with unsaved changes asks to
  save them, as the theme button does, instead of dropping them.
- **Numbers the same on every Windows.** Option values, dropdowns, sliders, text fields and the host block's
  `UiSettings.String`/`Double`/`Long` read and write numbers with a point, so a German system no longer turns 0.5
  into "0,5"; `Long` no longer overflows on a huge stored value.
- **A bad stored value no longer breaks a page.** A number field whose value is no number shows its default, a
  number stored as text ("0,5" too) is read, and a fraction in a whole-number field is shown instead of cut.
- **`min`/`max` hold for `int`, `long` and `duration`.** A value outside is saved as the nearest limit, and the
  field shows what was saved; a `min` below 0 lets the field take a minus.
- **A big default makes a `long` field.** A whole-number default beyond an int (also where the conventions say
  `int`) is no longer cut to 2147483647 on save.
- **Dropdowns and stop sliders keep an unknown value.** A stored value none of the options has stays as an extra
  entry, selected, and is saved back unchanged instead of the first option.
- **Number columns take numbers.** A table cell of an `int`, `long` or `double` column takes digits (and a minus,
  a decimal mark) only, and a cell that is no number goes back to what it held instead of saving 0.
- **`readOnly` in both spellings; more for the host block.** `readOnly` and `readonly` are read on a setting and a
  column. `S()` takes `readOnly`, `step` and `group`. A column flag right after the kind (`"wins|int|readonly"`,
  `"face|emote|twitch"`) is a flag, not the label.
- **`null` hides any sender switch.** An explicit `null` in `senders` hides `useBot`, `sendAction`,
  `cooldownUseBot`, `cooldownSendAction` and `cooldownGroup`, as documented; before only `numberSeparator` obeyed.
- **Conditions.** `!key` holds while a switch is off or a field is empty. A gate the window does not show is read
  from its saved value instead of counting as met. A field the user's layout moves to another section takes that
  section's condition. An answer box that moves under its row hides with its button.
- **Typed decimals are not guessed.** "1,000" or "1.000,5" in a decimal field is refused as ambiguous instead of
  read as 1.
- **A damaged layout file is kept.** `uiframework.layout.json` that is not JSON is copied to `.broken` and logged;
  a value of the wrong type in it (`"order": "2"`) reads as not set instead of breaking the window.
- **A check that got no answer asks.** When the game did not answer `validate` (a timeout, a disabled action),
  the window asks whether to save unchecked instead of taking it for "no problems" (stub 0.2.0).
- **A hung game action no longer locks the window.** The window can be opened again while a request still hangs;
  a request the window gave up on is skipped instead of run late (stub 0.2.0). An error in a click handler is
  logged and shown in the status line instead of closing the window.
- **Emote sources are asked once per window**, not once per emote cell.
- **Rebuilds no longer leak.** A section heading follows its fields through a binding; every rebuild (language,
  theme, customise mode) kept the old page alive before.
- **Two windows at once** keep their own theme, accent, rainbow and language.
- **Cooldowns are set safely** (stub 0.2.0): a misnamed key leaves the cooldown as it is instead of setting 0, one
  command that fails leaves the others set, and the game always hears of the save.
- **The stub writes the layout file carefully** (stub 0.2.0): only on a change, atomically, never over a file it
  could not read. TLS 1.2 is added without pinning the process; the download mutex is honoured; the dialogs name
  the current version's folder.
- **Customise-mode drops** check that the field or page came from this window; a message template can no longer be
  dropped on another page through the rail, a field dropped on its own page stays where it is, and a field moved
  to another page leaves its old row.
- **Release workflow** builds the tag's own commit, carries `minHostStub` over and never takes `latest.json` back.
- **Docs:** the usings the host block needs; the nested `RunAction` pitfall. `tools/update-host-block.ps1` keeps a
  `.bak` and refuses to drop lines of the game's own unless `-Force`.
- Smaller: Ctrl+S does nothing in the customise mode; a name typed into a name list but not entered counts as a
  change when closing; an answer with only `set`/`status` keeps the result panel's previous lines.
- **Text keeps its spaces.** A `string` field saves what was typed, spaces at either end included (`" | "`,
  `"🎲 "`); names, paths, colours and tokens are still trimmed.
- **Durations in minutes and hours.** A `duration` with `unit` `min` or `h` is typed and shown in that unit and
  stored in seconds (1.5 min is 90); `min`/`max` stay seconds.
- **A greyed-out field looks it** on every kind: a `requires` that does not hold also dims the field.
- **German follows the game's own wording.** A conventions key the game gave a label (or help) of its own is
  translated by the game's `Tx` for that wording; without one the conventions' German for the key is shown, as
  before. `K(key, label)` without a help keeps the conventions' help.
- **`stats` and `channelPoints` pages** have an icon and a place in the order (icon name `gift` is new).
- **Reset all keeps what the window does not show:** hidden settings and keys it has no field for.
- **A page pattern leaves a moved field alone.** A field the user moved to another page is not claimed back by
  `overlay*`; a claimed field's page is the claiming one, and a template a page claims by key leaves the Messages
  picker.
- **More checks:** a section condition for a section no setting is in, an old key that is another setting's key.
- **Aliases:** an old key that is a setting of its own keeps its value instead of being moved and reset; a dotted
  alias feeds shared keys too and its old value goes also when the canonical key is in the file.
- **Host block:** `UiSettings.Load` falls back to the `.bak` of the last save on a damaged file and says so
  (`Problem`, `FromBackup`, an optional log); a relative path starts in the Streamer.bot folder.
- **Docs:** the game action's code is its last sub-action.

## [0.9.12] - 2026-11-07

About links once, no empty logo square, a table hint that fits the table.

- The About page lists every address once: a game whose own links repeat its repository or releases, which the
  framework already shows, no longer gets them twice. Without a declared logo there is no empty square beside
  the name.
- The hint under a list table mentions the checkboxes only when the table has a switch column (a word list has
  none).

## [0.9.11] - 2026-11-07

German only where a game offers it; Lock() keeps a window as declared.

- German is optional for a game: the window offers English and only the languages the game declares with `Lang`.
  A game without `Lang("de")` is never shown half in German, whatever an old layout file asks for; the language
  picker lists only what is offered and is gone when that is English alone. `Lang("de")` with no texts offers
  German from the conventions.
- `Lock()` on the window (`"locked": true` in the schema) locks the layout for everyone: no customise mode, and a
  user's renames, moves, hidden fields and accent colour are not applied. Theme and language stay the user's; the
  language picker moves into the footer. The host block gains `Lock()`; a game takes it with its next release.

- The preview's `-windowshots <folder>` photographs the whole window per page, rail, header and footer included,
  with the page at its full height, for a game's setup guide (`-pages game,emotes`, `-names access=access--cp`).

## [0.9.10] - 2026-11-06

The customise mode in the window's real layout, fields dropped beside each other; the OBS fields on one line.

- The customise mode shows a page as the window lays it out, side by side where fields share a line, instead of
  one field per line. Dropping a field at the left or right edge of another puts it beside that one; at its top
  or bottom, on a line of its own. The layout file keeps it as `fields.<key>.row`.
- The OBS connection, scene and source sit on one line, in every game that declares `obsConnectionId`,
  `obsSceneName` and `obsSourceName` (now keys of the conventions, with a `row`). A number field on its own takes
  a third of the width, as beside two others, instead of the whole line.

## [0.9.9] - 2026-11-06

List tables edited in place; fields, switches and whole sections bound to a dropdown's options.

- The list table is edited in place, as the games' own windows did before UIFramework: a click into a cell edits
  it, a switch column is a checkbox in every row that toggles with one click, several rows can be picked and
  removed at once (Remove row or Delete). Alternating rows and column lines make the cells easy to tell apart.
  The edit panel under the table is gone.
- Fields bound to a dropdown's options, any kind of field. `showWhen` on a setting shows it only while its
  condition holds (`questionSource=igdb`); `=` and `!=` take several values (`questionSource=opentdb|wikidata`, one
  of them; `!=custom|igdb`, none of them), and `&&` joins conditions that must all hold. `shows` on a dropdown
  names per option the fields it shows. `.Section(name, showWhen:)` on the window shows a whole section, heading and
  fields, on a condition. Every condition is checked when the window opens: an unknown key or a value the dropdown
  has no option for is listed on the Log page. `requires` keeps greying out, and its `hide:` form still works. The
  host block gains `showWhen:` and `shows:` on `S(...)` and `Section(...)` on the window; a game takes them with its
  next release.

## [0.9.8] - 2026-11-06

Wide lists as tables in the style of the Log page; rows with buttons; headings that hide with their fields.

- A list with a `text` column or more than three columns is a table now, in the style of the Log page: one line
  per row, a search box above, and the picked row in full underneath to edit, every column a field of its size;
  Add row, Remove row and Restore defaults below. A row keeps the properties no column shows (a timestamp the game
  writes). Lists of up to three short columns (an emote and its weight) keep the row editor.
- The picked row of a grid (the Log page, a list table) is drawn in the accent colour instead of white on white.
- In a named `row` a button takes only the width it needs, and an action's answer box goes under the whole row; the
  box stays hidden until there is an answer. A section heading whose fields are all hidden by `hide:` hides too.
- A column label in the host block may contain a bar (`"Wrong answers (a | b | c)"`); trailing `readonly` and an
  emote platform are told apart from it. German texts for the common column names (Question, Category, Word,
  Hint, Weight, …) in the conventions.
- The preview's `-pick n` picks the n-th row of every grid before a shot, so a list table shows its edit panel.

## [0.9.7] - 2026-11-06

Lists filled by an action, searched and with read-only columns; masked fields; requirements that hide; German deeper.

- What the last hosts asked for: an action's `set` fills a `list` (its rows as an array or as JSON text), a list
  of eight rows or more gets a search box (hidden rows are still saved), a column may be `readonly` (the game
  fills it, the user reads it), a text field may be `masked: true` (dots with an eye button, saved like any
  other), and `requires` with `hide:` in front hides a field instead of greying it out. In another language the
  window now translates list column headers, the name-list placeholders, the log page's switch and the help and
  about pages line by line, through the conventions' `texts` and a game's `Tx`. The preview's `-shots` wires
  requirements and live fields like the window does, so a greyed-out or hidden field shows as such. The host
  block gains `masked:` on `S(...)` and `|readonly` on a column; a host takes it with its next release.
- Hangman (v13.0.0) and Trivia (v9.0.0) are the seventh and eighth hosts on the generic stub; `hosts/hangman` and
  `hosts/trivia` carry their blocks and schemas. Gaps seen there, for later releases: an action's `set` cannot
  fill a `list`; lists have no search, filter or read-only column; no masked field kind for secrets; `requires`
  greys out but cannot hide; list column headers and the namelist placeholder stay English in German.

## [0.9.6] - 2026-11-05

Schema problems on the Log page; Free mode from chat in every host.

- Schema problems are listed on the Log page, highlighted on top of the entries, where the host's author looks
  for what went wrong; the banner points there. A window without a log page keeps them on the About page.
- Host blocks: every host but Classic Chat Gamble gained a Free mode chat switch with a Started and an Ended
  message (Slot Machine v16.2.0, Blackjack v17.2.0, Battleship v2.2.0, RhymeTime v2.2.0, High-Low v2.1.0), High-Low
  and RhymeTime their first custom triggers. Nothing of the framework changed for it.

## [0.9.5] - 2026-11-05

Room for long emote names in a list.

- A number column of a list (`int`, `double`) is half as wide as a text one: a weight is short, the emote beside
  it is what needs the room (Slot Machine's emote lists).

## [0.9.4] - 2026-11-05

Pictures for YouTube's own emojis and for Kick emotes typed short.

- Emote cells and the emotes of a result know YouTube's own emojis: typed as `:name:` (`:face-purple-rain-drops:`),
  their picture comes from a table embedded from `conventions/emotes/youtube.json` (100 of them, gathered from
  live chats; YouTube publishes no list), which the `youtube` object of a game's `emotes` answer may extend. A
  Unicode emoji still shows itself. A Kick emote may be typed short as `ID:name`, without the `[emote:` and `]`
  chat renders it with; the picture and the name beneath a result's emote come from either spelling
  (`EmotePictures.KickCode`, `EmotePictures.NameOf`). The preview's `-settle <ms>` gives emote pictures that long
  to arrive before a `-shots` shot.

## [0.9.3] - 2026-11-05

Every host on the generic stub; the spec-carrying stub retires.

- Battleship Game is the sixth and last host on the generic stub (v2.1.0, in German, 162 of its keys translated in
  the block): the summaries, the presets, the broadcaster lookup, the leaderboard reset, the OBS setup and the
  Heat markers are answered by the game, a save hands the Click to Fire settings to a live overlay through
  `saved:`; custom triggers for every finished battle on top. `hosts/battleship` lost its `spec.json` and
  `host-section.cs`, and with the last spec-carrying host gone `stub/Stub.spec.cs` and `tools/embed-spec.ps1` are removed; `tools/check-stub.ps1` compiles the one stub
  and the demo. Gaps seen there, for a later release: the column headers of the log page and its "Write a log
  file per day" switch stay English.
- Blackjack Game is the fifth host on the generic stub (v17.1.0, in German, 215 of its keys translated in the
  block): the leaderboard reset and the OBS setup run in the game and answer with what happened, the window
  declares the cooldowns of three commands. `hosts/blackjack` lost its `spec.json`, `host-section.cs` and the
  embedded `Stub.cs`; Battleship is the last host on the spec-carrying stub.
- Slot Machine Game is the fourth host on the generic stub (v16.1.0, in German): its test spin is answered by the
  game with the engine that spins in chat, the emote pictures' sources come through `emotes:` of `UiHost.Handle`,
  and `hosts/slotmachine` lost its `spec.json` and `host-section.cs`. Gaps seen there, for a later release: the
  column headers of a list and the placeholders of a tag box ("Add a Streamer.bot group") stay English.
- RhymeTime is the third host on the generic stub (v2.1.0, in German). An action's answer may carry
  `clipboard`: text the window puts on the clipboard, since the game's thread has none (the overlay URL).
- Classic Chat Gamble is the second host on the generic stub (v25.1.0, in German too); `hosts/chatgamble` lost its
  `spec.json` and `host-section.cs`, the schema carries the window. `tools/spec-to-window.ps1` writes an answer
  that is an object as its JSON and takes the log's file pattern from the old host section.
- The host block and the stubs no longer use Regex to clean an action's name (`UiSchema.Clean`): a game action
  that ships without a reference to System.dll compiles again. A game's own code must not use a `JArray`
  collection initializer for the same reason (`new JArray(a, b)` does).
- Conventions: the two boost percentages lost the "(%)" in their labels, which the percent field adds itself.

## [0.9.2] - 2026-11-05

The window in German all the way, a game's own translations, a one-row customise bar.

- German all the way: in another language than English the window now translates what the game declared, not
  only what it left out. The conventions' key texts replace the declared label and help of those keys, pages are
  titled by id, and a new `texts` section of `conventions/lang/de.json` translates declared sections, pill
  texts, page titles, option labels and message groups by their English wording; what nothing knows stays as
  declared, the user's layout still has the last word. A game ships its own translations with
  `Window.Lang("de", K(…), Pg(…), Tx(…))`, which the schema carries under `lang` and the window lays over the
  conventions' texts. The conventions gained the keys the games share (`logToFile`, the OBS trio and
  `setupObsOverlay`, `refundFailedRedemptions`, `duelEnabled`, `resetLeaderboard`, the subscriber and VIP
  boosts, `tryBet`, `tryRole`, `rewardId`), the pages `stats` and `channelPoints`, and German for the sections
  and pills of the six games.

- The customise bar is one row: colour and language with their labels beside them, the layout and file actions
  as icon buttons with tooltips (like the footer's), *Done*, and the hint as the line underneath over the full
  width, so the bar no longer takes a third of a narrow window.

## [0.9.1] - 2026-11-04

The demo as an import, the stubs without WPF references, a points system the window knows about, and the first
host on the generic stub.

- High-Low is the first host moved to the generic stub: its window is declared in its host block (written from
  the old spec by the new `tools/spec-to-window.ps1`, which turns a host's `spec.json` and the cooldowns of its
  host section into the `UiWindow` declaration), its game action answers through `UiHost.Handle`, its settings
  action is `stub/Stub.cs`. `hosts/highlow` keeps the block and the schema; its spec files are gone.
- German: the language in the customise bar now translates the window itself (buttons, status line, dialogs,
  menus, the Messages, Log and About pages' chrome, the customise mode), not only the conventions' labels. The
  texts sit in `conventions/lang/<code>.json` under `ui`; the code reads them through `Text.T(key)`, English
  where a language lacks one. What a game declares (labels, help, the help and about pages) is shown as declared.
- Points systems: `UiCurrency.Detect(CPH, settings)` in the host block finds StreamUP's Currency Core or Tawmae's
  LOYALTY POINTS by their settings global and gives the user variable and the name of the points, the two
  settings `pointsVariable` and `pointsName` as the fallback; the describe answer carries a detected system
  (`currency`), the window shows it as a header pill and says on the two settings that they are not in use. The
  demo pays a win into the viewer's points through it. Before, every game carried the same detection of its own.
- `examples/DemoGame/DemoGame.sb`: the demo as one import (both actions, the `!roll` command with its cooldowns),
  also as an import string to paste in the demo's README. `tools/build-import.ps1` keeps an export's Execute Code
  sub-actions on the files named for them, its meta version on the game's `CurrentVersion` and the README's
  string on the export; `check-stub.ps1` fails when either is behind.
- A command in `Cooldowns(C(…))` is named by its id, as the hosts do; the generic stub also takes its text
  (`!roll`) or its name for a command made by hand, looked up in Streamer.bot, and warns when there is none. The
  demo game declares its two cooldowns; before, its `globalCooldown` was saved but never reached the command.
- The settings action tells the game which global to answer into (`uiframework.var`), so the game's
  `ActionName` constant and the action's name in Streamer.bot cannot drift apart; the host block logs a line when
  it has described its settings, the stub says when no action of that name exists, and its dialog for a game that
  did not answer says where to look.
- The stubs (`stub/Stub.cs`, `stub/Stub.spec.cs`) compile without `PresentationFramework`, `PresentationCore`
  and `WindowsBase` in the action's references: the first-run and update dialogs are Win32 message boxes
  (`user32.dll`) instead of WPF ones. A fresh action with the generic stub pasted in compiled with
  `MessageBoxButton does not exist in the namespace System.Windows` before.

## [0.9.0] - 2026-11-04

The framework as a kit: a project binds it with two files and no tooling. Hosts that still carry a spec in
their settings action run unchanged.

- The game declares its window beside its settings: `UiSchema.Window`, built with `UiWindow` and the
  shorthands `P`, `H`, `Cmd`, `Note`, `Link`, `C` in the host block, goes into the describe answer as `window`.
  A stub that brings no spec takes the window from there; a spec it brings still wins. New there: `log.files`
  (the log files' pattern) and `cooldowns` (commands whose cooldowns follow settings).
- `stub/Stub.cs` is generic: one file for every project, `GameActionName` its only line to fill in. The settings
  file, the log and the cooldowns come from the schema; a Try button, the check before a save, the work after it,
  a table's rows and the emote sources go back to the game action as `uiframework.request` (`test`, `validate`,
  `saved`, `table`, `emotes`), which `UiHost.Handle` in the host block answers. The spec-carrying template
  moved to `stub/Stub.spec.cs`; `tools/embed-spec.ps1` reads it from there.
- What the schema gets wrong (an unknown kind, a requirement on a key that is not a setting, a page naming a
  pattern no setting matches, a minimum above a maximum, a pill or override on a missing key) is shown as a
  banner over the window and listed on the About page; a settings action that cannot open its window says why in
  a dialog instead of a log line.
- The Log page follows its folder: a round played in chat shows up without the reload button (which stays). The
  folder is watched for the files the window declares; a folder that is not there yet is looked for.
- A page's `icon` given as a conventions name (`dice`, `cards`) is turned into its glyph; it was shown as the
  word.
- `tools/update-host-block.ps1` refreshes the host block in a game's file and keeps its Window and Table;
  `tools/check-stub.ps1` compiles the generic stub, the spec stub and `examples/DemoGame`, and writes the demo's
  schema for the preview (`-schema` alone now opens a window declared in the schema).
- Docs in English: `docs/Schema.md` (settings, kinds, answers, the window, the game's side; `docs/Spec.md` went
  into it), `docs/Loader.md`, `docs/Customize.md`, and `docs/Getting-Started.md` with `examples/DemoGame`.
- 49 tests; the host block compiles inside the test project against a stand-in for Streamer.bot's CPH.

## [0.8.1] - 2026-11-03

- The captions of a `slider` sit under its stops; they were spread evenly and missed the thumb.
- A field that a `set` answer changes glows in the accent colour for a moment, so the eye finds what a preset
  stop moved.
- Export and import moved from the footer into the customise mode's bar, next to *Open file*. Import there
  replaces the saved settings at once (the file as it was is kept as `.bak`) and rebuilds the window on them.

## [0.8.0] - 2026-11-03

- Export and import in the footer: export writes every setting as it stands in the window to a file of the
  user's choosing (`{ "uiframework": "settings", "host", "version", "exported", "settings" }`); import reads such a
  file, or a settings file itself, into the window as if typed, old keys through the aliases, and Save is what
  keeps it. A file from another host asks first; what the window does not know is skipped.
- Tooltips have a fixed width and wrap instead of running across the screen.
- `row` on a setting: settings naming the same row, one after the other, share one line of the page whatever
  their kind. Classic Chat Gamble's bet and role to try sit side by side; Slot Machine's platform, bet and role too.
- `slider` kind: a slider over `options` (the stored value is the stop's value, the stops captioned under the
  track) or over `min` to `max` in `step`.
- `live` on a field that is not an action: the host is asked whenever the field changes, and `set` in its answer
  fills in other fields. Classic Chat Gamble's fairness slider is back on it: a stop fills in the five numbers,
  and the odds move the slider to the preset the numbers match, or to Custom.
- A line `{ "emotes": [...], "platform": "twitch" }` in an action's answer shows the emotes as pictures with their
  names beneath. Slot Machine's test spin shows the slots that way.

## [0.7.0] - 2026-11-03

- An old key two settings share (one switch that became two, Battleship's `OverlayShowRoster`) gives both its
  value on the move; before, only the first took it.
- http(s) addresses in a `note` are links.
- `twitchOnly` on a `bool`: the switch carries the "Twitch only" pill that the sender switches have.
- `answers` in the spec: what an action would answer, for the preview and its screenshots, so an `auto` panel
  shows the real thing instead of a placeholder.
- Ctrl+0 opens the tenth page.

## [0.6.0] - 2026-11-03

- `note` kind: a paragraph of text on a page, with no value. Battleship's pages carry their explanations with it.
- An action's answer may carry `set`, values for other fields of the window, put in as if typed and saved only
  with Save, and `status`, a line for the footer. Battleship's fleet presets fill in the board and the ships
  that way.
- Battleship Game v2.0.0 runs on the framework (`hosts/battleship`).

## [0.5.0] - 2026-11-03

- `requires` takes a condition on any field, not only a switch: `numberOfSlots>=5`, `cpBetMode=fixed`,
  `mode!=free`. The field is greyed out while it does not hold and follows the gate live.
- A host can check the settings before a save: `Validate(settingsJson)` returns the problems, one per line, and
  the window asks whether to save anyway. Slot Machine names a minimum above the maximum, Free mode off without a
  points variable, the jackpot pool on with a bet of 0 to win it, and a smallest weight above the largest.
- An action's panel draws an answer given as JSON: `lines` (a line can be a big headline figure) and `bar`
  (segments with label, value, text and colour, drawn proportionally with a legend). Slot Machine's odds are a
  bar of jackpot, win and loss again, with the return of a bet of 100 as the headline.
- The `emote` field kind is rendered: a text box with the emote's picture beside it, `platform` saying where
  the picture comes from, like an `emote` column.

## [0.4.1] - 2026-11-03

- `emote` columns in a `list`: the picture of the emote beside its box. Kick from the `[emote:ID:name]` code, Twitch
  by name from the channel's and the global Twitch, 7TV, BTTV and FFZ emotes (the host hands over the broadcaster's
  id, client id and token in `EmoteSources()`; without it only the global extension sets are asked), YouTube emoji
  show themselves. Slot Machine's emote lists use them, as the old window did.

## [0.4.0] - 2026-11-03

- `action` settings can be `live` (the host gets the values as they stand in the window, unsaved ones included),
  `panel` (the answer is shown in a panel under the button instead of the footer) and `auto` (no button: the host
  is asked when the page is shown and a moment after every change in the window). Slot Machine's odds and its test
  spin are built on them.
- `transient` settings: shown in the window, never saved, never counted as a change; a live snapshot carries them.
  The bet, role and platform of a test spin are such fields.
- An alias with a dot (`PlatformEmotes.twitch`) reaches into an object of the old settings file and moves the value
  out; the object is dropped once it is empty. `UiSettings` in the host block reads such aliases too.
- Slot Machine Game v16.0.0 runs on the framework (`hosts/slotmachine`).

## [0.3.4] - 2026-11-02

- Customise mode: a field let go over another field takes that field's place, after it when it came from above
  and before it when it came from below, wherever on the field the mouse is. Before, only the lower half of the
  field below counted, and that half often sat in the auto-scroll zone at the bottom edge, where the page slid
  away under the mouse; a section of two fields could hardly be turned around. The auto-scroll zone is smaller
  and slower.

## [0.3.3] - 2026-11-01

- Customise mode: a dragged field can be let go anywhere on the page. Over the upper half of a field it lands
  before that field, over the lower half after it, over a heading or below the last field at that spot; the page
  scrolls while the drag is near its top or bottom edge.
- Customise mode: the accent colour was only written on leaving its text box, which never had the focus after the
  picker, so it fell back to empty on the next change. It is now taken once the picker closes, when typing pauses,
  on Enter and on leaving the box. Its help names where the colour shows (primary buttons, switches that are on,
  the active page in the rail, links, the customise bar).

## [0.3.2] - 2026-11-01

- Customise mode: the window no longer closes and reopens after a change. Its content is rebuilt in place on the
  same page and scroll position; the same goes for the theme switch and the reset to defaults.
- Customise mode: the Messages page takes part. Templates are listed with grip and menu and can be reordered,
  renamed, hidden and reset; they stay on their page.
- Header pill: only a framework release the user answered "No" to in the loader's dialog shows as
  `UIFramework x.y.z available` (click opens the releases). The "installed" and "ready" pills are gone, and the
  stub writes `frameworkAvailable` on "No" alone.

## [0.3.1] - 2026-11-01

- Header pill for the framework's own version next to the host's pills.
- Loader: `latest.json` is read through the GitHub contents API, with the raw URL as fallback, because the raw
  CDN caches for five minutes and ignores query strings. Every release check is logged with its outcome.

## [0.3.0] - 2026-11-01

- `list` kind: a row editor for a list of rows with typed columns (`columns`), with Add row, Restore defaults and
  a row count.
- Sidecar files: a setting with `file` (and optionally `field`) is read from and written to that file next to
  the settings file and never lands in the settings file itself, so a host's word bank or question list stays in
  the file its game already reads.
- RhymeTime v2.0.0 runs on the framework.

## [0.2.0] - 2026-11-01

- Loader in the stub: downloads the DLL on first use, offers newer releases (Yes / No / Cancel skips the version),
  `autoUpdate` and `skipVersion` in the layout file.
- Customise mode: rename, move and hide pages and fields; `uiframework.layout.json`; accent colour and language.
- Blackjack v17.0.0 runs on the framework.
