# Contributing

Using UIFramework in your own project, or changing it for yourself, needs no permission: it is MIT, see
[LICENSE](LICENSE). This page is for what should come back into this repository. One-Person-Project, answer
might take a few days.

## Where things go

- **A text of the window that is wrong, awkward or missing in your language:** the
  [Fix a translation](https://github.com/aaskjer/UIFramework-Streamer.bot/issues/new?template=translation.yml)
  form. No pull request needed.
- **A new language:** one file, `conventions/lang/<code>.json`.
  [Adding a language](docs/Conventions.md#adding-a-language) has the steps.
- **A bug in the window, the loader, the settings action or the host block:** an
  [issue](https://github.com/aaskjer/UIFramework-Streamer.bot/issues). Say which UIFramework version runs
  (Streamer.bot's log names it), what you did and what happened instead, and add the lines the settings wrote into
  the log.
- **A problem with a project built on UIFramework** (its own settings, its chat messages, what it does): that
  project's repository.
- **A security problem:** [SECURITY.md](SECURITY.md)
- **A larger change** (a new kind of setting, anything in the schema, the stub or the host block): open an issue
  before you write it. The stub and the host block are pasted into other people's projects and stay there, so a
  change has to keep the ones already out there working.

## Building

Windows and the .NET SDK 10.0.x, which is what CI uses.

```
dotnet build UIFramework.slnx
dotnet test
```

## The preview

`src/UIFramework.Preview/bin/Debug/net48/UIFramework.Preview.exe` opens a sample window without Streamer.bot, or with
`-schema hosts/<name>/schema.json` the window a project declares. `-theme dark` or `light` sets the theme, and
`-customize` opens the window in the customise mode. `-shots <folder>` renders every page to PNG,
`-windowshots <folder>` the whole window per page at the page's full height (`-pages`, `-names`), each tab of a page
with tabs under its own name (`broadcaster-online.png`); `-settle 3000`
waits that long for emote pictures, and `-pick 1` picks the first row of every grid. With `-windowshots`, `-tour`
photographs every stop of the tour, `-problems` the panel behind the red **i** and `-search <text>` the search bar.

## What is where

```
src/UIFramework           the DLL (.NET Framework 4.8, WPF)
src/UIFramework.Tests     xUnit; HostBlock/ stands in for Streamer.bot, so stub/HostSchema.cs and stub/Stub.cs
                          compile into the tests
src/UIFramework.Preview   opens the window without Streamer.bot
stub/                     Stub.cs, the generic settings action (loader + bridge); HostSchema.cs, the host block a
                          project pastes in; HostReader.cs, what the other actions of a project with several carry
                          instead, to read the settings
examples/DemoGame/        the smallest game with a window: DemoGame.cs, DemoGame.sb (the import), schema.json,
                          a README
examples/Tabs/            a window with tabs and preview buttons, as its host block writes it (schema.json)
hosts/<name>/             for each of the eight games: schema.json, what it answers, with the window (read by the
                          tests and the screenshots), and HostBlock.cs, the game's table and window in the current host
                          block, without the block's comments (a game takes it over with its next release);
                          hosts/gamecheck, hosts/obsnotes and hosts/suto have the schema.json alone
conventions/              keys.json, lang/<code>.json and emotes/, embedded into the DLL
assets/logo/              the logo, the wordmark and the mark in several sizes (its README says which file is for
                          what); the two logo PNGs are embedded into the DLL for the About page
tools/                    update-host-block.ps1     refresh the block in a project's action, keeping its table
                                                    (-Reader: the host reader of an action that only reads;
                                                    -NoComments: without the template's comments)
                          strip-comments.ps1        C# without its comments: the settings action for a project
                          copy-host-block.ps1       a game's block into its other action and into hosts/<name>/
                          check-stub.ps1            compile the stub and the demo the Streamer.bot way; needs a
                                                    Streamer.bot install (-StreamerBotPath) and the RoslynHost a
                                                    game project builds (-RoslynHostTools)
                          build-import.ps1          keep an export's code on the files
                          conventions-doc.ps1       the tables in docs/Conventions.md
                          update-twitch-emotes.ps1  Twitch's global emotes for conventions/emotes
                          docs-shots.ps1            the screenshots in docs/images, rendered again
                          count-community.ps1       the number on the README's community extensions badge
lib/v3/latest.json        what the loader reads: version, download url, sha256 and minHostStub, the oldest
                          settings action the release works with (lib/v1, lib/v2: the lines before 3.0.0)
docs/                     For-Streamers, Getting-Started, Customize, Schema, Conventions, Loader; images/ the
                          screenshots
.github/workflows/        ci.yml (build, tests, docs/Conventions.md, the host blocks and the demo's import checked on
                          every push to main and every pull request),
                          release.yml (a tag vX.Y.Z publishes the release and writes latest.json),
                          community.yml (counts the community extensions for the badge once a week)
.github/ISSUE_TEMPLATE/   translation.yml, the "Fix a translation" form
```

## Code style

The DLL follows Microsoft's
[C# coding conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions).
`src/UIFramework/.editorconfig` holds them, and the build warns where code breaks one; most of it
`dotnet format src/UIFramework/UIFramework.csproj` fixes by itself. Every public member has a doc comment. CI builds
with warnings as errors.

The stub, the host blocks and the demo are compiled by Streamer.bot, which knows C# 7.3 at most: file-scoped
namespaces, `new()`, collection expressions and the like stay out of them.

## What a pull request has to pass

Pull requests go against `main`. CI builds, runs the tests and checks that three things made from the sources
still match them. Run the script that belongs to what you changed, and commit what it writes:

| You changed | Run |
|---|---|
| a file in `conventions/` | `tools/conventions-doc.ps1` (the tables in `docs/Conventions.md`) |
| `stub/HostSchema.cs` | `tools/update-host-block.ps1 -File <file>` for `examples/DemoGame/DemoGame.cs` and for each `hosts/<name>/HostBlock.cs` |
| `examples/DemoGame/DemoGame.cs` or `stub/Stub.cs` | `tools/build-import.ps1` (the demo's import) |

Each script takes `-Check` and then only reports, the way CI calls it.

`tools/check-stub.ps1` compiles the stub and the demo the way Streamer.bot does. It needs a Streamer.bot install
and a RoslynHost, so CI leaves it out; run it if you have both and touched `stub/`.

A fix comes with a test in `src/UIFramework.Tests` wherever a test can show it.

## Texts

- A new text of the window goes into every file in `conventions/lang/`. The tests want each entry of `en.json` in
  all of them, with the same `{placeholders}`.
- Docs and window texts speak of a project or an extension. UIFramework is for any Streamer.bot extension; "game"
  stays where a game is meant (the demo game, the list of games built on it).
- What the docs say and what the code does should agree. If your change makes one of them wrong, change the other
  in the same pull request.

## Versions and releases

Versions, the sections in [CHANGELOG.md](CHANGELOG.md) and the tags are the maintainer's. A pull request leaves
`<Version>` in `UIFramework.csproj`, the changelog and `lib/v*/latest.json` alone; the release workflow writes the
last one. Say in the pull request what a user of the window or of the host block will notice, so that it can go
into the changelog.

A tag `vX.Y.Z` with its section in [CHANGELOG.md](CHANGELOG.md) publishes the DLL and updates the `latest.json`
the settings actions read: `lib/v1/` for 1.x.y, `lib/v2/` for 2.x.y, `lib/v3/` for everything from 3.0.0 on, where
a release's `minHostStub` says which settings action may take it. Only a round version (`3.0.0`) is published as a
stable release, every other one as a pre-release; the maintainer can mark one stable afterwards, as 3.5.0 was.

## Licence

What you contribute is under the MIT licence, like the rest.
