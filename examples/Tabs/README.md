# Tabs

A window with tabs inside its pages and preview buttons (UIFramework 2.12.0), as the host block writes it:
`schema.json` is what `UiSchema.ToJson` answers for the declaration below. A test
(`PageTabsTests.TheExampleWithTabsIsWhatTheHostBlockWrites`) builds it with the host block and fails when the file
differs; run it with `UIFRAMEWORK_WRITE_EXAMPLES=1` to write the file anew.

```csharp
public static readonly UiWindow Window = new UiWindow("Stream Announcer", requires: "2.12.0")
    .Pages(P("general", "General", "gear"),
        P("broadcaster", "Broadcaster", "📣")
            .Tabs(T("platform", "Platform", "twitchChannel", "youtubeChannel", "announce*"),
                  T("online", "Online"), T("offline", "Offline"))
            .Preview("broadcaster", "Preview in Browser", "Builds the card from what the window shows, saved or not, and opens it in the browser."),
        P("friends", "Streamer Friends", "👥")
            .Tabs(T("list", "Friends"), T("card", "Card").Preview("friend", "Preview friend card")),
        P("overlay", "Overlay", "monitor").Preview("overlay", "Open overlay"),
        "about");

// The Platform tab claims its settings by key and pattern; the others name their tab:
//     S("onlineTitle", "{user} is live: {title}", page: "broadcaster", tab: "online", section: "Card", kind: "template")
```

The preview app shows it without Streamer.bot; a click on a preview button writes a page of the values the window
holds and opens it in the browser:

```
src/UIFramework.Preview/bin/Release/net48/UIFramework.Preview.exe -schema examples/Tabs/schema.json
src/UIFramework.Preview/bin/Release/net48/UIFramework.Preview.exe -schema examples/Tabs/schema.json -windowshots shots -theme dark
```

[docs/Schema.md](../../docs/Schema.md#tabs-inside-a-page) explains tabs and the preview button, and what the
project's `preview:` handler in `UiHost.Handle` answers.
