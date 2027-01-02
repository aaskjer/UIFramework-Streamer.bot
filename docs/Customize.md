# Customise mode and the layout file

The pen button at the bottom left turns the customise mode on. There the window can be rearranged without
touching a script. Every change lands at once in `uiframework.layout.json`, in the folder `UIFramework` next to
the extension's settings file, and survives importing the extension again. The names given in the mode are kept
apart, as a language of the user's own in a file beside it ([A language of your own](#a-language-of-your-own)).
What the extension declares stands there too, as a file to read and copy from
([The declared layout](#the-declared-layout)).

An extension can lock its layout (`Lock()` on its window, see [Schema.md](Schema.md)). A locked window has no pen
button, and with it no export and import. It looks the way the extension declares it, whatever the layout file
says about pages, fields, sections and the accent colour. Dark or light theme, the language, the help under the
fields and the window's size and place stay the user's.

<p align="center"><img src="images/customize-dark.png" width="420" alt="Blackjack's Table page in the customise mode"></p>
<p align="center"><sub>The customise mode: every section in a frame, a handle on every field, the bar with accent colour, language, the window's size and the layout buttons.</sub></p>

## At a glance

Click the pen at the bottom left, then:

| To | Do this |
|----|---------|
| move a field or a section | Drag it by its handle `⋮⋮`. Dropped on a page in the list at the left, it moves to that page. |
| put two side by side | Drop one on the left or right edge of the other. |
| move a field left or right on its line | Drop it on an empty place there, a faint frame. Nothing else moves. A field as wide as its line gets such a place with *Half width* in its menu. |
| group sections and fields under a heading of your own | Right-click a free spot of the page, *New empty section*, and drag them into it. |
| swap two | Drop one on the other with Ctrl held. |
| rename a field, a section or a page | Double-click it, or press F2. |
| hide a field or a page, or show it again | Right-click it, *Hide* or *Show*. In the mode, hidden things stay in view, half-transparent. |
| sort the pages | Drag them in the list at the left. |
| give a page another icon | Right-click it, *Change icon*. |
| keep a section at the top or the bottom of its page | Right-click its heading, *Pin to the top* or *Pin to the bottom*. |
| read the help without pointing at a field | Turn on *Help under fields* in the bar at the top. |
| change the colour, the language or the window's size | They are in the same bar. |
| take back the last change | Ctrl+Z, or the arrow in the bar. |
| go back to how it came | *Reset layout* in the bar; for one thing alone, right-click it, *Reset this field*, *section* or *page*. |
| finish | *Done*. |

The rest of this page has every detail: what goes where, and what the files hold.

## In the mode

- **Fields** have a handle `⋮⋮`. The page shows them as the window places them, side by side where they share a
  line. Dropped on the left or right edge of another field, a field goes beside it on the same line (an accent
  edge shows which side); dropped on its top or bottom half, above or below it on a line of its own. Over a
  heading or a gap it lands between the lines there, below the last field at the end. The other fields stay where they
  are: what leaves a line leaves its place there empty (*Empty places* below). Near the top or bottom
  edge the page scrolls slowly along. A field dropped among the fields of another section joins that section, so
  no heading shows twice. Dropped on a page in the rail, it moves there as *Move to page* moves it: behind the last
  field of its own section there, else to the end of the page, on a line of its own if it sat in a row. Dropped above,
  below or beside a field before the first heading, it stands under no heading either. Pages
  the extension draws itself take no fields; *Move to page* leaves them out too.
  Right-click: *Rename* (a double click or F2 does the same), *Hide* / *Show*, *Half width*, *Move to page*,
  *Move to section*, *Move up*, *Move down*, *Move left*, *Move right*, *Close the gap*, *Swap with*, *Style*, *Reset this field*. *Style* writes
  the label *Bold*, *Italic*, *Underlined* or *Struck through*, any of them together; a section's heading has it too.
  *Half width* gives the field half its line with
  nothing beside it; two such fields one after the other share a line. Dropped on the top or bottom half of
  another, a field of half the width gets a line of its own, on the side it was dropped on, so halves can stand one
  under the other. A number
  with no other number beside it is half the width by itself, and its item is ticked; taken off, the number gets
  the whole line. A field with others beside it in a row has the row's width, and the item is greyed for it. *Move to section* lists the other sections of the field's page (on a
  page with tabs, of its tab) and puts the field at the end of the one picked; *New section…* asks for a name and
  starts a section with the field, right under the section it was in: one of your own, which stays when the field leaves it. The name of a section the extension
  declares, as it is shown or as declared, brings that section back, even one whose fields were all moved out of it.
  Values cannot be edited in the mode.
- **Empty places** on a line show as faint frames in the mode: beside a field of half the width, behind the last of a few
  numbers, and where a field was taken away. A field dropped on one goes just there, in the width of that place, and
  nothing else on the page moves; a field of that line can go to the other side so, as with *Move left* and *Move right* in its
  menu, which also change places with a field that stands there. Dropped beside a field on a line with an empty place, a
  field takes that place, and those in between move over; on a full line all get narrower. Right-click an empty place,
  *Close the gap*, and the fields of the line share its whole width; the entry is in the menu of those fields, too. Fields you
  put on one line stay there in a narrow window, too: the label of a switch wraps, and a field that needs more than its share
  takes it from the others; only where they do not fit beside each other at all do they go on more lines, in the mode a little
  sooner, for the handles take room, too. Outside the
  mode an empty place is just room, and a line whose fields are all hidden takes none. A button dropped on an empty place has that place to
  itself, and the fields beside it stay as wide as they were. Dropped beside a field on a line without one, it takes only the
  width it needs, and no empty place stays behind when a field leaves such a line.
- **Sections** stand in a light frame, which shows the fields that belong to them, and have a handle `⋮⋮` at their
  heading, which moves the heading with every field under it. Dropped on
  the left or right edge of another section, a section goes beside it, the two in columns of the same width (an
  accent edge shows which side); dropped on its top or bottom half, above or under it. Where that section stands
  beside others, that is in its column: beside a tall section, two short ones stand one under the other. The last
  section of a column reaches down to the end of the line, so a drop anywhere below it puts the dragged one under
  it. A section on a line of its own takes the dragged one above or below it, on a line of its own too. To take a
  section out of a line onto one of its own, use *Move up*, *Move down* or *On a line of its own*, or drop it on a
  section of another line. Over the fields before the first heading or a gap it lands between the sections there;
  those fields stay on top. Dropped on a page in the rail, it moves to the end
  of that page with all its fields. In a section that stands beside another, two numbers share a line instead of
  three and a switch has a line to itself; beside two others a number has one too. A window too narrow for the
  columns (less than about 180 pixels each) shows the sections under each other until there is room again.
  Right-click the heading: *Rename* (a double click or F2 does the same), *Style*, *Move to page*, *Move to section*,
  *New empty section* (right below this one), *Move up*, *Move down*
  (one line at a time; out of a line it shares first), *Swap with*, *Beside the section above* (in a column of its own at the
  end of that line), *On a line of its own*, *Half width*, *Pin to the top*,
  *Pin to the bottom*, *Keep its fields in it*, *Reset this section*. The messages on the Messages page have no sections to move.
- **A section of your own** starts empty: right-click a free spot of the page (beside or below the sections, or in the frame
  of one), *New empty section*, and give it a name no other section there has. It goes where the click was. Fields and
  whole sections can be dragged into it. A section in it keeps its heading and all that can be done with it, now within that
  frame: sorted, put side by side, swapped, pinned to its line. Dropped on the strip along the frame's edge, a section goes beside,
  above or below the whole instead. *Move to section* in a heading's menu does the same: it lists the sections of your own,
  takes the section out of the one it is in, and has *New section*, which puts a new one around it. A section of your own can
  stand in another one.
  - It moves with everything in it, to another page as well. *Keep its fields in it* keeps its sections, too, and the fields
    of those: within it they can be moved, out of it they cannot.
  - In the normal window it looks like every other section, the sections in it below its heading. *Frame in the normal window* in
    its menu puts a frame around the whole (from 4.0.2). With nothing to show in it, it does not show. Pinned, it stays while it
    is empty or its fields are hidden, but not where they have a condition (`showWhen`).
  - *Delete this section*, in place of *Reset this section*, is greyed until it is empty. *Reset layout* takes it away, and what was in it goes back to where the
    extension declares it.
  - An extension can put its sections into another one, too (`inside`, docs/Schema.md, from 4.2.0). That one is handled the same, but
    has *Reset this section* instead of *Delete this section*, and is gone once nothing is in it, unless it is pinned or you had added one
    of that name. Moved to a page the extension does not declare it for, it is one of your own there.
  - The pages the window draws itself (Messages, Log, Help, About) have none.
- **Swap two fields or two sections** with *Swap with* in the menu, or by dropping one on the other with Ctrl held. Each
  takes the other's place: its section, its line and its width there, and nothing else moves. A section that keeps its fields swaps them only
  among themselves, and a pinned section stays.
- **Messages, Help and Log** take fields and sections too, above what they show themselves. A message text stays on
  Messages, and a `template` field of another page does not go there.
- **About** stays as the extension declares it: nothing on it can be moved, renamed or hidden, nothing goes there, and its
  entry in the rail has no menu. What the layout file says about it is not read; a field an earlier version let onto
  it or off it is back where the extension puts it.
- **A section of half the width** (the half-filled frame in its top right corner, or *Half width* in its menu; on too while
  others stand beside it) leaves the other half
  of its line empty when it is by itself there. A section taken away from another keeps that width, and so does the one
  left behind, so halves can stand one under the other. Another section dropped on the empty half goes there; the section
  itself, dropped there, changes sides. Turned off, it gets a whole line. A pinned section keeps the width it has.
- **A pinned section** keeps its place and has no handle. The pin in the top right corner of its frame pins it where it
  is, *Pin to the top* and *Pin to the bottom* in the heading's menu at an end of the page. The pin is coloured while
  the section is pinned, wherever; a click on it, or on the ticked entry of the menu, lets go of it.
  - At the bottom, the section stands at the window's lower edge while the page is shorter than the window, and at the
    end of the page, reached by scrolling, when it is longer. At the top it stands above everything, the fields without
    a heading included. Several at one end stand in the order the page has them in.
  - Pinned where it is, it stays on its line, the third say, and the other sections go around it.
  - Only the section clicked is pinned. The sections beside it can still be moved, or pinned themselves, and it keeps
    its column and its width when they go: the column they leave stays empty and takes a section dropped there. Outside
    the customise mode an empty column is just room.
  - Other sections can be put beside it and under it. Where the column beside it is taken, the dropped one goes on top of
    that column. Dropped above it, or under the section above its line, a section goes beside it as well, into the column
    nearest to the drop, for the pinned one does not make room. Beside one of the whole width there is no column: a
    section dropped where it cannot go stays where it was, and the pointer says so during the drag.
  - Pinned to an end of the page, it takes the sections beside it along, not pinned; one of them pinned elsewhere stays,
    and it goes there alone.
  - Its fields can still be moved, out of it as well. Without any it stays, its heading alone, and takes a field dropped
    on it. Let go of, it is removed then.
  - Let go of, a section from an end goes back to where it stood before; one pinned where it was stays there.
    *Reset this section* brings back what the extension declares. Undo works as for every change.
  - The pages the window draws itself (Messages, Log, Help, About) have no pins.
- **A section that keeps its fields** has the box beside the pin in the corner of its frame ticked. Its fields can be sorted within it, but none
  leaves it and no other field joins it: not by a drop, a step with Alt+Up or Alt+Down, *Move to page* or *Move to
  section*. The section itself moves as before, with all its fields, to another place or another page. The
  box turns it on and off, and so does *Keep its fields in it* in the heading's menu; the extension can declare it on by itself
  ([Schema.md](Schema.md), *Sections shown on a condition*), and the menu turns that off just the same.
- **Pages with tabs:** each tab has its own sections. Two sections of the same name on two tabs are two sections:
  one can stand beside another section while the other stays on a line of its own. A drop
  moves a section on its own tab only; *Move to page* lists the tabs of such a page and moves a field or a section to
  the one picked, its own page's other tabs included, and the window shows that tab. A tab left empty is gone from the
  page but stays in the menu. A section goes into the one of the same name there, where there is one.
- **Pages** in the rail: dragging sorts the top group. Right-click: *Rename* (or F2, or a double click), *Change icon* (an emoji, or a name
  like `gear`, `dice`, `coins`; a name the window does not know shows a dot), *Hide* / *Show*, *Move up*,
  *Move down*, *Reset this page*. *Help* (*How to play* in the games), *Log* and *About*
  stay at the foot of the page list, under any page the extension puts there.
- **Groups of pages**, where the extension declares them, are headings in the rail. Outside the mode a click (or
  Enter, Space, Left and Right) folds a group's pages away and shows them again; that is kept per group, and the
  group of the page in front stays open. In the mode every group is open. A page moves into another group, or out
  of every group, by *Move to group* in its menu, by a drop on a page of that group (it takes that page's place)
  or on the heading (it becomes the group's first page), and step by step with *Move up* and *Move down*, which
  cross a group's edge. Right-click a heading: *Rename*, *Reset this group's name*. A group left without a page
  keeps its heading in the mode, to drop a page on.
- **Without the mouse:** Tab reaches every field, every section's heading and every page. The Menu key (or
  Shift+F10) opens its menu, F2 renames it;
  Alt+Up and Alt+Down move it one place and leave the keyboard on it, so it can be moved further; Alt+Left and
  Alt+Right move a field along its line, where that has room. *New empty section* is in the menu of every heading. A field next to a
  section heading crosses it in one step, by key or menu alike: the first field of a section moves up into the
  section above, the last one down into the next. In the rail, Up and Down step through the pages and Enter or
  Space opens one, in the mode and outside it.
- **Hidden things** stay in view in the mode, half-transparent, so they can be shown again: a hidden field with
  the note `hidden`, a hidden page in the rail. Fields the extension hides by itself are among them and can be
  shown the same way. A hidden field keeps its value in the settings file, and its place on a line once a field there was
  moved: in the normal window that place is empty.
- **A field with a condition** (`showWhen`, its own or its section's, or the `shows` of a dropdown) is hidden and shown by the
  condition the way *Hide* and *Show* do it, and looks the same then. Both are in its menu, too, and count until the condition
  has switched the field the same way itself, with the saved settings: a warning hidden by hand while it stands there is gone for
  now, and back when it is needed the next time. A message on the Messages page has no condition there.
- **The bar at the top** holds, in one row, the accent colour, the language, five icon buttons named by their
  tooltips, and *Done*. The accent colour tints the blue buttons, switches that are on, the active page in the
  rail, links and the bar itself. It holds for this extension's windows, since it is kept in the extension's
  layout file, and is taken once the picker closes (*Cancel* or Esc there leaves it as it was) or typing pauses: a
  hex code `#RRGGBB` or `#RGB`, or a colour's name such as `red`, `blue`, `yellow`; a code with an alpha is not
  taken. The language is picked by its
  own name (English, Deutsch, Español, Français, Português (Brasil) …); a language of the user's own stands under
  them by the name the user gave it, and a right-click on the language has *New language*, *Rename this language*,
  *Open its file* and *Delete this language*. The buttons: *Undo* (Ctrl+Z) takes back the last change, see
  below. *Reset layout* takes back
  every moved and hidden page and field, every moved or new section, every changed icon, the names the layout file keeps
  and the help under the fields, while the theme, the accent colour, the language and the names in a language of
  the user's own stay; it is greyed while there is nothing to take back. *Export* and
  *Import* handle the settings (see docs/Schema.md), *Open file* opens the layout file. Under the row sit the
  switch *Help under fields*, the window's size and a short hint with the number of changes, the switch counted
  among them; the tooltips of the handles, the headings and the pages say how dragging works. The switch
  shows each field's help as a small line under it instead of in its tooltip, the switches on the Messages and
  Log pages included, for every window of this extension; a locked window has a bulb in its footer for it.
  The size shows the window's width and height as they are, and follows it while it is resized. A size typed in
  the window takes at once (Enter, or leaving the box); the arrow beside it gives it the size the extension
  declares. Either way it is the size the window opens with next time, since the window keeps the size and the
  place it is closed with, in the mode and outside it. Where the extension limits the window's width, a typed one
  stays within that; where it fixes the width, only the height can be typed.
- **Messages:** the templates can be sorted, renamed and hidden on their page; they cannot be dragged to
  another page.

After every change the window's content is rebuilt in place, on the same page and at the same scroll position.
A change that concerns another page (a field moved there, a page renamed or moved in the rail) brings that page up
instead. The window itself stays where it is.

**Undo.** Ctrl+Z, or the arrow at the left of the bar's buttons, takes back the last change: the layout file, and
the file of a language of the user's own, go back to how they were before it, and the window shows the page that
was in front when the change was made. It goes back one change at a time, up to the last 50, a *Reset layout* or a
new, renamed or deleted language of the user's own included. In a text box Ctrl+Z takes back the typing there
instead. The changes to take back last while the mode is on; *Done* ends them. The button is greyed while there
is nothing to take back.

<p align="center"><img src="images/help-lines-dark.png" width="420" alt="The demo's Game page with the help as a line under each field"></p>

## A language of your own

A name given in the mode (a field's label, a section's heading, the title of a page or of a group of pages) is
not written into the layout file. It goes into a language of the user's own, `uiframework.lang.<name>.json` next to
the layout file. With the first name the window asks what that language should be called, makes the file and
switches to it. From then on it is one more entry in the language list, and with another language picked the
window shows the declared names again. An empty name takes a name back, and so do *Reset this field*,
*Reset this page*, *Reset this section* and *Reset this group's name*.

The file has the shape of a conventions language file ([Conventions.md](Conventions.md)) and is laid over the
language the window was in when it was made:

```json
{
  "name": "Mein Deutsch",
  "base": "de",
  "keys": { "hintEnabled": { "label": "Tipps geben" } },
  "pages": { "words": "Wortliste" },
  "sections": { "Hints": "Tipps" },
  "groups": { "more": "Mehr" }
}
```

| Key                         | Meaning                                                                         |
|-----------------------------|---------------------------------------------------------------------------------|
| `name`                      | the name in the language list; missing: the file's own                          |
| `base`                      | the language underneath, by its code; missing, or one the window does not offer: `en` |
| `keys.<key>.label`, `.help` | a field's label; a help text can be written in by hand                          |
| `pages.<id>`                | a page's title                                                                  |
| `sections.<name>`           | a section's heading, by the name the extension declares, on every page with a section of that name |
| `groups.<id>`               | the heading of a group of pages                                                 |

What else a language file holds (`ui`, `texts`, `placeholders`, `framework`) is read too, so the file can reword
the window's own texts as well. The file is named after the language, in lower case with `-` for everything that
is neither letter nor digit, and the layout file names it as `"language": "own:<that name>"`. Renaming the language
in the window renames the file. A file that cannot be read is named among the window's problems and not offered.
A locked window still offers these languages, as it does every other; a new one cannot be made there.

A window whose extension names its language (`InLanguage`) offers no other, a language of the user's own neither.
There a name goes into the layout file (`fields.<key>.label`, `pages.<id>.title`, `groups.<id>.title`,
`sections.<page>.<name>.title`). Names a layout file holds from an earlier version still apply, on top of any
language; what is renamed again loses its old name there.

## The file

`uiframework.layout.json` lies in the folder `UIFramework` next to the extension's settings file, with the
languages of the user's own and the declared layout. What an earlier version left next to the settings file itself
is moved there when the window opens; a file the folder has already is not replaced. With a settings action before
0.4.0, which reads the layout file next to the settings file, all of them stay there
([Loader.md](Loader.md)).

```json
{
  "theme": { "dark": true, "rainbow": false, "accent": "#7C3AED" },
  "language": "de",
  "autoUpdate": true,
  "helpLines": true,
  "window": { "width": 900, "height": 760 },
  "pages": {
    "table": { "title": "Tisch", "icon": "cards", "order": 10 },
    "duel":  { "hidden": true }
  },
  "sections": {
    "table": {
      "Shoe":   { "row": "row-numDecks" },
      "Dealer": { "row": "row-numDecks" }
    }
  },
  "fields": {
    "useBot":         { "page": "table", "order": 0, "label": "Bot sends" },
    "dealerStandsOn": { "hidden": true },
    "numDecks":       { "page": "house", "section": "Shoe" }
  }
}
```

| Key                            | Meaning                                                                      |
|--------------------------------|------------------------------------------------------------------------------|
| `theme.dark`                   | dark (`true`) or light; missing: dark                                        |
| `theme.rainbow`                | rainbow mode, for one open only                                              |
| `theme.accent`                 | the accent colour, `#rrggbb` or a name (`red`); empty: the default blue      |
| `language`                     | `en`, `de`, `es`, `fr`, `pt-BR`, a language from `UIFramework\lang\`, or `own:<name>` for a language of the user's own (above): the window's own texts (buttons, status line, dialogs, menus, the Messages, Log and About pages' own texts), the labels and help of the framework's standard settings, and the declared sections, page titles, pills, option labels and message groups that the framework or the extension translates (docs/Schema.md, *Languages*). The code is matched in any case; a regional code falls back to its language (`de-AT`: `de`) and a language to its only regional file (`pt`: `pt-BR`). Missing, or a code that matches none: `en`. What nothing translates stays as declared; the lines of the help and about pages translate through the extension's `Tx` |
| `autoUpdate`                   | `false`: the loader no longer asks about new versions when this extension's window opens. For every extension at once it goes into `<Streamer.bot>\UIFramework\loader.json` (docs/Loader.md) |
| `updateNotices`                | `false`: this extension is left out of the update notice that comes once per Streamer.bot start (the switch *Tell me about updates* on its About page; docs/Schema.md, *Update notice*); missing: on |
| `helpLines`                    | `true`: each field's help is a line under it instead of its tooltip (*Help under fields* in the bar); missing: tooltips |
| `window.width`, `window.height` | the size the window opens with, in whole pixels. The window writes the size it is closed with, and the boxes in the customise mode's bar set it; missing, or one of the two not above 0: the size the extension declares. Never smaller than the window's least, nor larger than the screen or the width the extension allows |
| `window.left`, `window.top`    | where the window was closed, in whole pixels, negative left of or above the main monitor. The window writes them once it was moved or resized. Where it would reach past the monitors it opens moved back onto them; missing, or where no monitor shows it, in the middle of the screen |
| `window.maximized`             | `true`: the window was closed maximized and opens so again, at `width` × `height` once it is made smaller |
| `tourSeen`                     | `true`: the window's tour has been shown and no longer starts by itself (the **?** at the top right still shows it); `false` or missing: it starts on the next open |
| `skipVersion`                  | where a settings action before 0.3.0 kept a skipped version, for this extension alone; still read. From 0.3.0 on it is kept once for every extension, in `<Streamer.bot>\UIFramework\loader.json`, and lands here only when that file cannot be read or written |
| `frameworkAvailable`           | set when the update dialog is answered "not now" or the download fails: the window shows this version as a pill in the header until it is taken or skipped |
| `pages.<id>.title`, `.icon`    | how the page is shown                                                        |
| `pages.<id>.order`             | the order in the top group; pages with an `order` come first                 |
| `pages.<id>.hidden`            | the page is gone. Nothing under `pages.about` is read                        |
| `pages.<id>.group`             | the group the user put the page into, by the group's id; `""` for out of every group. Left out while the page is where the extension declares it |
| `groups.<id>.title`            | the user's name for a group's heading                                        |
| `groups.<id>.folded`           | `true` while the group's pages are folded away. *Reset layout* keeps it, and it holds in a locked window too, like the theme |
| `fields.<key>.page`            | which page the field belongs to                                              |
| `fields.<key>.tab`             | the tab of that page the field was moved to, by its id. Left out, or one the page does not have: the tab the extension declares |
| `fields.<key>.order`           | the order within the page. On a page with orders, a field that has none (new in an update, or given back by *Reset this field*) goes where the extension declares it: in its section behind the nearest field declared before it there, or on top when it is declared first. A section the page does not have yet goes behind the one declared before it, or to the top. What was sorted keeps its order |
| `fields.<key>.row`             | the line the field sits on, beside the fields with the same name; `""` puts it on a line of its own, out of a row the extension declared |
| `fields.<key>.label`, `.section` | the label, where the layout file keeps it (above), and the section the field was moved into, by the name the extension declares; `""`: none, among the fields before the first heading |
| `sections.<page>.<name>.row`   | the line a section of that page shares: sections with the same `row`, one after the other, stand side by side. The section is named as the extension declares it. Left out: the row the extension declares, or a line of its own where it declares none; `""` puts the section on a line of its own all the same. On a page with tabs the sections of each tab stand under `sections.<page>/<tab>`; what a file from before 3.2.0 holds under `sections.<page>` goes to the section of that name on every tab of the page when the customise mode is next turned on |
| `sections.<page>.<name>.under` | `true`: on such a line the section stands under the one before it, in that one's column, instead of in a column of its own. Taken only on a line of two columns or more, and never for the first section of a line |
| `sections.<page>.<name>.half`  | `true`: the section takes half the width of its line with nothing beside it; `column` 1 puts it on the right |
| `sections.<page>.<name>.title` | the section's heading, where the layout file keeps the names (above)         |
| `sections.<page>.<name>.keepFields` | `true`: the section's fields stay in it in the customise mode and no other field joins it; `false`: they move freely where the extension declares otherwise. Left out: as declared |
| `sections.<page>.<name>.pin`   | `"top"`, `"bottom"` or `"here"`: the section is pinned to that end of the page (of its tab), or to the line in `at`; `"none"`: the user let go of one the extension pins. Left out: as declared |
| `sections.<page>.<name>.at`    | for `"pin": "here"`: the line of sections it stays on, counted from 0, the fields before the first heading being a line too |
| `sections.<page>.<name>.column`, `.columns`, `.depth` | for a pinned section beside others: the column it stands in, counted from 0, how many columns its line keeps, and how many sections may stand above it in its column. Left out: as the line is |
| `sections.<page>.<name>.order` | for a section without fields that a pin keeps, and for one the user added or the extension puts others into, with fields or without: its place among the page's fields |
| `sections.<page>.<name>.added` | `true`: a section the user added. It stays without a field, and other sections can stand in it |
| `sections.<page>.<name>.frame` | `true`: one with `added`, or one the extension puts others into, has a frame around it in the normal window (from 4.0.2). Left out: none |
| `sections.<page>.<name>.in`    | the section it stands in, by its name here: one with `added`, or one the extension puts others into, on the same page (and tab). `""`, or one that is not there: on the page itself. Left out: as declared, but on the page where the file pins the section or has it on a line with one that stands elsewhere |
| `fields.<key>.style`, `sections.<page>.<name>.style` | how the label or the heading is written: `bold`, `italic`, `underline`, `strikethrough`, or several in one text (`"bold italic"`); `""`: as usual, where the extension gives it a style. Left out: as declared |
| `fields.<key>.half`            | `true`: the field takes half the width of its line, with nothing beside it; two such fields one after the other share a line, one with `"row": ""` has its line alone. `false`: a number with no other number beside it, half the width by itself, takes the whole line. Not taken while the field shares a row with others |
| `fields.<key>.column`          | the place on its line the field stands in, counted from 0; with `"half": true`, 1 puts it on the right. Left out: where the fields before it leave it |
| `fields.<key>.columns`         | how many places that line has, empty ones included, from 2 to 12; the fields of one `row` need the same number to share the line. Left out: two for a field of half the width, else as many as the line has fields |
| `fields.<key>.hidden`          | `true`: the field is gone, its value stays in the settings file. With a condition (`showWhen`, a dropdown's `shows`) only until the condition hides it itself with the saved settings: the window then takes the entry out. `false`: a field the extension hides is shown |
| `fields.<key>.shown`           | `true`: the field shows although its condition hides it, until the condition shows it itself with the saved settings: the window then takes the entry out |

A value of the wrong type (`"order": "2"`, `"theme": "dark"`) is read as not set. A file that is not JSON at all
is copied to `uiframework.layout.json.broken`, named in the log, and the window starts from the defaults. A file
another program holds open while the window reads it is tried again a few times; if it still cannot be opened,
the window starts from the defaults this once and does not write over it.

Dropped on the top or bottom half of a field that shares a line with others, a field goes above or below that
whole line, so the row stays together.

The layout file is the fourth and last layer, laid over the framework's conventions, the extension's schema and
its window declaration. Entries for fields or pages the extension no longer has are ignored. The file can be
edited by hand; the window reads it on every open.

## The declared layout

`uiframework.layout.default.json` beside the layout file is the window as the extension declares it, in the layout
file's shape: every page, group, field and section, with where it sits. It is there for writing the layout file by
hand. The window writes it anew when it opens and when the customise mode is left, and never reads it: a change
belongs in `uiframework.layout.json`. Copy the entry over and change it there.

```json
{
  "$comment": "How Blackjack lays out its window, in the shape of uiframework.layout.json. ...",
  "theme": { "dark": true, "accent": "" },
  "language": "en",
  "helpLines": false,
  "updateNotices": true,
  "window": { "width": 620, "height": 720 },
  "pages": {
    "table": { "name": "Table", "icon": "🃏", "order": 0, "hidden": false },
    "house": { "name": "House", "icon": "🏠", "order": 10, "hidden": false }
  },
  "fields": {
    "numDecks":       { "name": "Number of decks", "page": "table", "section": "Shoe", "order": 0, "hidden": false },
    "dealerStandsOn": { "name": "Dealer stands on", "page": "table", "section": "Dealer", "order": 10, "hidden": false }
  },
  "sections": {
    "table": {
      "Shoe":   { "name": "Shoe", "row": "", "keepFields": false },
      "Dealer": { "name": "Dealer", "row": "", "keepFields": false }
    }
  }
}
```

- `name` is what the window calls the page, group, field or section, in the language it is in. The layout file
  does not read it, so an entry copied as it is changes nothing and pins no name. A name of your own goes into a
  language of your own (above).
- `order` counts in tens, the fields within their page and the pages within the top group. To move one field, copy
  every field of its page and number them anew: on a page with orders, a field without one goes where the extension
  declares it in its section.
- `row` is there for a field the extension puts on a line with others. A section's is the row the extension puts it
  on beside others, else empty: a line of its own.
- `in` is there for a section the extension puts into another one.
- On a page with tabs the sections stand under `<page>/<tab>`, each tab's on its own. `keepFields` says whether a
  section keeps its fields.
- A page has a `group` in a window with groups in the rail; `""` is in none, and `groups` lists them.
- The pages at the foot of the rail have no `order`, and About, which stays as it is, is not listed.
- `language` is what a window without a layout file is in; it is left out where the extension names its window's
  language.
- A locked window names the theme, the language, `helpLines` and `updateNotices`: all it reads.
