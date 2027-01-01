<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/logo/uiframework-logo-dark.png">
    <img src="assets/logo/uiframework-logo-light.png" alt="UIFramework - your interface" width="520">
  </picture>
</p>

<h1 align="center">UIFramework for streamer.bot</h1>

<p align="center">
  <b>One settings window for every Streamer.bot extension.</b><br>
  Declare your settings once, get pages, validation, five languages and a customise mode for free.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/tool-streamer.bot-0b73ff" alt="Streamer.bot">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/UI-WPF-5C2D91" alt="WPF">
  <img src="https://img.shields.io/badge/languages-English%20%7C%20Deutsch%20%7C%20Espa%C3%B1ol%20%7C%20Fran%C3%A7ais%20%7C%20Portugu%C3%AAs%20%28Brasil%29-2ea44f" alt="English, German, Spanish, French and Brazilian Portuguese">
  <br>
  <a href="https://github.com/aaskjer/UIFramework-Streamer.bot/releases"><img src="https://img.shields.io/github/v/release/aaskjer/UIFramework-Streamer.bot" alt="Release"></a>
  <img src="https://img.shields.io/github/v/release/aaskjer/UIFramework-Streamer.bot?include_prereleases&label=pre-release" alt="Latest pre-release">
  <a href="https://github.com/aaskjer/UIFramework-Streamer.bot/releases"><img src="https://img.shields.io/github/downloads/aaskjer/UIFramework-Streamer.bot/total?label=downloads" alt="Total downloads"></a>
  <a href="https://github.com/aaskjer/UIFramework-Streamer.bot/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/aaskjer/UIFramework-Streamer.bot/ci.yml?branch=main&label=build" alt="Build"></a>
  <img src="https://img.shields.io/github/license/aaskjer/UIFramework-Streamer.bot" alt="License">
  <img src="https://img.shields.io/badge/in--house%20extensions-12-orange" alt="Twelve in-house extensions built on it">
  <a href="https://github.com/search?q=aaskjer%2FUIFramework-Streamer.bot+in%3Areadme+-user%3Aaaskjer&type=repositories"><img src="https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2Faaskjer%2FUIFramework-Streamer.bot%2Fmain%2F.github%2Fbadges%2Fcommunity.json" alt="Community extensions built on it"></a>
</p>

<p align="center">
  <a href="https://github.com/aaskjer/UIFramework-Streamer.bot/releases"><b>Releases</b></a> &nbsp;·&nbsp;
  <a href="docs/For-Streamers.md"><b>For Streamers</b></a> &nbsp;·&nbsp;
  <a href="docs/Getting-Started.md"><b>Getting Started</b></a> &nbsp;·&nbsp;
  <a href="docs/Customize.md"><b>Customize</b></a> &nbsp;·&nbsp;
  <a href="docs/Schema.md"><b>Schema</b></a> &nbsp;·&nbsp;
  <a href="docs/Conventions.md"><b>Conventions</b></a> &nbsp;·&nbsp;
  <a href="examples/DemoGame"><b>Demo Game</b></a> &nbsp;·&nbsp;
  <a href="CHANGELOG.md"><b>Changelog</b></a>
</p>

<p align="center">
  <img src="docs/images/blackjack-table-dark.png" width="32%" alt="Blackjack's Table page, dark">
  <img src="docs/images/blackjack-messages-dark.png" width="32%" alt="The Messages page with a chat preview">
  <img src="docs/images/blackjack-log-light.png" width="32%" alt="The Log page in the light theme">
</p>

---

## 📖 Overview

UIFramework is a settings-window framework for Streamer.bot extensions: one DLL that fetches and updates itself,
one look for every project that uses it, and pages built from data the project declares. Your action declares
its settings in a table, one line each; the framework draws the window, checks what is typed, saves the file and
asks your action whenever a button needs an answer. Nothing to install: the settings action downloads the DLL on
first use, checked against its published SHA-256, and offers new releases when the window opens.

| You want to | Start here |
|---|---|
| use an extension that opens its settings in this window | [For streamers](docs/For-Streamers.md): the download it asks for, updates, what you can turn off |
| give your own extension such a window | [Getting started](docs/Getting-Started.md): a demo to paste in, then your own project |
| correct a text, report a bug or change UIFramework | [CONTRIBUTING.md](CONTRIBUTING.md) |

## ✨ Highlights

- 🧱 **Pages from a table.** Numbers, percents, durations, dropdowns and sliders, switches, name and group chips,
  colours, paths, emotes with their pictures, chat messages with a live preview, and lists edited in place like a
  spreadsheet. Fields can follow a dropdown, grey out or hide on a condition.
- 🔘 **Buttons your action answers.** A test round, a preset, an OBS setup or a source check runs in your own code
  and answers with lines, a panel, emote pictures or values for other fields.
- 🌍 **English, German, Spanish, French and Brazilian Portuguese.** Common settings, pages and the window's own
  texts come translated in every language the framework has a file for; your action adds its own words with
  `Lang`. A new language is one JSON file, in the DLL or in `UIFramework\lang\` beside Streamer.bot.
  Anyone can correct a translation with the
  [Fix a translation](https://github.com/aaskjer/UIFramework-Streamer.bot/issues/new?template=translation.yml)
  form, and French and Brazilian Portuguese need it most: both are new, and no native speaker has read them yet.
- 🎨 **A customise mode.** Users drag fields into a new order or onto another page, move whole sections and set
  them side by side, sort the pages, and rename or hide fields and pages with a right-click. They also pick the
  theme, the accent colour and the size the window opens at (it keeps the last one anyway), and can have each
  field's help as a line under it instead of a tooltip. All of it
  lives in the project's `uiframework.layout.json`, the names they give in a language file of their own beside
  it, and both survive every import of the project; `Lock()` turns the mode off for a project that wants its window exactly
  as declared.
- 🔎 **Search with Ctrl+F.** One bar finds every setting, message and page of a window by label, help or key
  and takes you to the field. A project can add a tour that shows new users around on the first open.
- ⏱️ **Rounds that start by themselves.** A timed action on a fixed or random interval, only after enough chat
  lines, only while the stream is live, or inside Twitch's ad breaks. The helpers are in the host block
  (`UiTimer`, `UiLive`, `UiAdBreak`); the settings and their Automation page come from the conventions.
- 🧩 **Triggers and methods for a streamer's own actions.** A project declares its custom triggers and its
  methods for *Execute C# Method* once; the Help page lists them with their arguments, and a button fires a
  trigger with sample values. UIFramework brings four of its own: settings saved, update available, ad break
  started and ended.
- 📜 **Log, help and about pages.** A filterable log reader for the project's log files, a help page from your
  notes and commands, an about page with what the project does, its credits as a table, sections of your own (a
  points system, how to support you) and your links. Mistakes in the schema sit behind a red **i** in the header.
- 🔔 **Tells you about updates.** Once per Streamer.bot start, one notice names new releases of the extensions
  built on it and of UIFramework, in every connected chat or, while no broadcaster account is connected, as a
  Windows notification. Each project picks the texts and where they go; the switch on its About page leaves
  that project out.
- 🔄 **Updates itself.** The stub fetches the DLL, verifies it and asks before using a newer release.
  `"autoUpdate": false` in `UIFramework\loader.json` turns the check off, and the update notice then leaves
  UIFramework out.

<p align="center">
  <img src="docs/images/customize-dark.png" width="30%" alt="The customise mode, every section in a frame">
  <img src="docs/images/about-dark.png" width="34%" alt="An About page with a description and credits as a table">
  <img src="docs/images/emotes-youtube-dark.png" width="34%" alt="A list of emotes with their pictures">
</p>

## 🎮 Built on it

| Game | |
|---|---|
| [Blackjack Game](https://github.com/aaskjer/Blackjack-Game) | Solo, duels and House Mode with a real shoe and an OBS table |
| [Battleship Game](https://github.com/aaskjer/Battleship-Game) | Solo battles, chat battles and duels with a Click to Fire overlay |
| [Slot Machine Game](https://github.com/aaskjer/Slot-Machine-Game) | Emote reels on Twitch, YouTube and Kick, with a jackpot pool |
| [Classic Chat Gamble](https://github.com/aaskjer/Classic-Chat-Gamble) | The classic gamble with tunable odds and a free game mode |
| [Trivia Game](https://github.com/aaskjer/Trivia-Game) | Questions from opentdb, Wikidata, OdeNet, PokeAPI, IGDB or your own list |
| [Hangman Game](https://github.com/aaskjer/Hangman-Game) | Hangman for the whole chat, with word imports and an overlay |
| [RhymeTime](https://github.com/aaskjer/RhymeTime) | Find the rhyme, alone or as a chat battle |
| [High-Low Game](https://github.com/aaskjer/High-Low-Game) | Higher or lower, with a scoreboard |

| Extension | |
|---|---|
| [GameCheck](https://github.com/aaskjer/GameCheck) | Free and discounted games, demos and DLCs for any platform, posted to Discord |
| [Better Stream Announcements](https://github.com/aaskjer/Better-Stream-Announcements) | Your streams and your friends' announced on Discord, Stoat and GameVox |
| [Suggestions To](https://github.com/aaskjer/SuTo) | Your chat's ideas written down on Discord, Stoat or GameVox |
| [OBS Notes](https://github.com/aaskjer/OBSNotes) | Your chat leaves notes in OBS for you |

Built something on it yourself? Link to this repository in your project's README, or give your repository the topic
`uiframework-streamerbot`. The *community extensions* badge counts public repositories on GitHub once a week; forks
do not count.

## 🚀 Use it in your own project

1. **Try the demo.** [Getting started](docs/Getting-Started.md) puts a small dice game with a settings window into your
   Streamer.bot. It is two files to paste, with nothing to change in them; [examples/DemoGame](examples/DemoGame) has
   it as an import too.
2. **Make it your own.** Your settings go into a table, one line each, with your window declared above it. The window
   then opens with pages, validation, a customise mode, export/import and self-updates.
   [Make it your own](docs/Getting-Started.md#make-it-your-own) goes through what to change.
3. **Share it.** [Before you share it](docs/Getting-Started.md#before-you-share-it) lists what an export needs to work
   on other PCs.

For a project you already have, the host block from `stub/HostSchema.cs` goes into its action, right below the usings,
and `UiHost.Handle(args, CPH, ...)` becomes the first call in `Execute()`. `stub/Stub.cs` is the second action, which
opens the window: put the first one's name into `GameActionName`.
[The steps](docs/Getting-Started.md#a-project-you-already-have) are in Getting started as well.

[docs/Schema.md](docs/Schema.md) lists every kind of setting and every part of the window declaration,
[docs/Loader.md](docs/Loader.md) how the settings action fetches and updates the DLL,
[docs/Customize.md](docs/Customize.md) what users can change, [docs/Conventions.md](docs/Conventions.md) the keys and
texts every window knows.

## 🧩 How it fits together

1. **Conventions** (`conventions/keys.json`, `conventions/lang/*.json`, `conventions/emotes/`, inside the DLL):
   known keys, standard pages, the links every About page ends with, translations, YouTube's emojis and Twitch's
   global emotes. [docs/Conventions.md](docs/Conventions.md) lists them and explains how to add a language.
2. **The project's schema:** its settings and its window, answered on request through its host block.
3. **The settings action:** the generic stub, the same file in every project.
4. **`uiframework.layout.json`** in the folder `UIFramework` next to the settings file: the user's changes.
   Survives every import.

## 🛠️ Development

[CONTRIBUTING.md](CONTRIBUTING.md) says where fixes, translations and ideas go, how to build and preview the window,
what lives in which folder, what a pull request has to pass and how a release is made. A security problem goes through
[SECURITY.md](SECURITY.md).

---

## Credits

- **Author:** [aaskjer on Twitch](https://twitch.tv/aaskjer) · [aaskjer.github.io](https://aaskjer.github.io/)
- **Built for:** [Streamer.bot](https://streamer.bot) by [nate1280](https://www.patreon.com/c/nate1280/home)
- **Uses:** [Newtonsoft.Json](https://www.newtonsoft.com/json) (MIT)
- **Licence:** MIT, see [LICENSE](LICENSE)
- **Thanks:** YOU ♡
