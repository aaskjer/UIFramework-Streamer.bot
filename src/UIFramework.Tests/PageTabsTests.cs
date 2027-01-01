using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>Tabs inside a page and the preview button (2.12.0): what the host block writes, where the resolve puts
    /// each field and what it says of a declaration that goes wrong, the strip in the window (keys, screen reader,
    /// search, unsaved dots, conditions across tabs, a rebuild), the preview button and what the window opens.</summary>
    public class PageTabsTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
            Text.Use(Conventions.Default.Lang);
            foreach (var folder in _folders)
                try { Directory.Delete(folder, true); } catch (Exception) { }
        }

        private string Folder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "tabs-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            _folders.Add(folder);
            return folder;
        }

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "UIFramework.slnx")))
                dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
        }

        /// <summary>General without tabs; Broadcaster with three tabs (Platform claims its fields by key and pattern,
        /// Online and Offline are named by the settings) and a preview for the page; a custom page to reach the context.
        /// "Embed" is a section on two tabs, which is no split section.</summary>
        private const string Tabbed = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
            { ""key"": ""g1"", ""default"": 1, ""page"": ""general"", ""label"": ""General one"" },
            { ""key"": ""twitchChannel"", ""default"": """", ""label"": ""Twitch channel"", ""section"": ""Channels"" },
            { ""key"": ""announceChannel"", ""default"": """", ""label"": ""Announce channel"", ""section"": ""Discord"", ""tab"": ""online"" },
            { ""key"": ""showThumbnail"", ""default"": true, ""page"": ""broadcaster"", ""tab"": ""online"", ""label"": ""Show thumbnail"", ""section"": ""Embed"" },
            { ""key"": ""onlineTitle"", ""default"": ""{user} is live"", ""page"": ""broadcaster"", ""tab"": ""online"", ""label"": ""Zebra title"", ""section"": ""Embed"" },
            { ""key"": ""offlineThumbnail"", ""default"": true, ""page"": ""broadcaster"", ""tab"": ""offline"", ""label"": ""Keep thumbnail"", ""requires"": ""showThumbnail"", ""section"": ""Embed"" },
            { ""key"": ""offlineText"", ""default"": ""Offline"", ""page"": ""broadcaster"", ""tab"": ""offline"", ""label"": ""Offline words"", ""showWhen"": ""showThumbnail"", ""section"": ""Embed"" } ],
          ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""general"", ""title"": ""General"" },
            { ""id"": ""broadcaster"", ""title"": ""Broadcaster"", ""tabs"": [
                { ""id"": ""platform"", ""title"": ""Platform"", ""fields"": [ ""twitchChannel"", ""announce*"" ] },
                { ""id"": ""online"", ""title"": ""Online"" }, { ""id"": ""offline"", ""title"": ""Offline"" } ],
              ""preview"": { ""name"": ""card"", ""title"": ""Preview in Browser"", ""help"": ""Opens the card."" } },
            { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }";

        private static WindowSpec Resolved(string schemaJson, string folder, bool customizing = false)
        {
            var schema = Schema.Parse(schemaJson);
            var spec = Entry.SpecFor(schema, Path.Combine(folder, "settings.json"));
            spec.Customizing = customizing;
            Entry.Prepare(spec, schema);
            return spec;
        }

        // ---- The host block ----------------------------------------------------------------------------------

        [Fact]
        public void TheHostBlockWritesTabsPreviewsAndTheTabOfASetting()
        {
            var page = UiSchema.P("broadcaster", "Broadcaster", "📣")
                .Tabs(UiSchema.T("platform", "Platform", "twitchChannel", "announce*"), UiSchema.T("online", "Online"),
                      UiSchema.T("card", null).Preview("friend", "Preview card", "Opens a friend's card."))
                .Preview("broadcaster", "Preview in Browser");
            var json = page.ToJson();
            Assert.Equal("broadcaster", (string)json["id"]);
            var tabs = (JArray)json["tabs"];
            Assert.Equal(3, tabs.Count);
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""id"": ""platform"", ""title"": ""Platform"", ""fields"": [ ""twitchChannel"", ""announce*"" ] }"), tabs[0]));
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""id"": ""online"", ""title"": ""Online"" }"), tabs[1]));
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""id"": ""card"", ""preview"": { ""name"": ""friend"", ""title"": ""Preview card"", ""help"": ""Opens a friend's card."" } }"), tabs[2]));
            Assert.True(JToken.DeepEquals(JObject.Parse(@"{ ""name"": ""broadcaster"", ""title"": ""Preview in Browser"" }"), json["preview"]));

            Assert.Equal("online", (string)UiSchema.ToJson(UiSchema.S("onlineTitle", "", page: "broadcaster", tab: "online"))["tab"]);
            Assert.Null(UiSchema.ToJson(UiSchema.S("onlineTitle", "", page: "broadcaster"))["tab"]);
            // A page without tabs or a preview writes neither.
            var plain = UiSchema.P("general", "General").ToJson();
            Assert.Null(plain["tabs"]);
            Assert.Null(plain["preview"]);
        }

        [Fact]
        public void TheBlockHandsAPreviewRequestToItsHandler()
        {
            var cph = new FakeCph();
            string asked = null; string seen = null;
            bool Handle(Dictionary<string, object> args, Func<string, UiSettings, string> preview) =>
                UiHost.Handle(args, cph, "Demo Game", "demo", "v1.0.0", "Demo/settings.json", test: (name, s) => "test:" + name, preview: preview);
            Dictionary<string, object> Request(string name) => new Dictionary<string, object>
                { ["uiframework.request"] = "test", ["uiframework.name"] = name, ["uiframework.values"] = "{\"title\": \"unsaved\"}" };
            string Answer() => (string)cph.Globals[UiHost.AnswerVar("Demo Game")];

            Assert.True(Handle(Request("uiframework.preview:card"), (name, s) => { asked = name; seen = s.String("title"); return " C:\\Temp\\card.html "; }));
            Assert.Equal("card", asked);
            Assert.Equal("unsaved", seen);
            Assert.Equal("C:\\Temp\\card.html", (string)JObject.Parse(Answer())["open"]);

            Assert.True(Handle(Request("uiframework.preview:card"), (name, s) => null));
            Assert.Equal("", Answer());

            Assert.True(Handle(Request("uiframework.preview:card"), null));
            Assert.Contains("no handler for the preview 'card'", Answer());

            Assert.True(Handle(Request("uiframework.preview:card"), (name, s) => throw new InvalidOperationException("no stream")));
            Assert.Contains("no stream", Answer());

            // Other requests still go to the test handler.
            Assert.True(Handle(Request("tryIt"), (name, s) => "never"));
            Assert.Equal("test:tryIt", Answer());
        }

        /// <summary>The example of a window with tabs, built with the host block as a project builds it.</summary>
        private static JObject ExampleSchema()
        {
            var settings = new[]
            {
                UiSchema.S("botName", "Announcer", page: "general", section: "Bot", label: "Bot name", help: "The name the announcements are signed with."),
                UiSchema.S("mentionEveryone", false, page: "general", section: "Bot", label: "Mention everyone", help: "Pings @everyone with each announcement."),
                UiSchema.S("twitchChannel", "mychannel", section: "Channels", label: "Twitch channel"),
                UiSchema.S("youtubeChannel", "", section: "Channels", label: "YouTube channel", hint: "@handle"),
                UiSchema.S("announceChannel", "", section: "Discord", label: "Announcement channel", help: "The id of the Discord channel the card goes to."),
                UiSchema.S("announceRole", "", section: "Discord", label: "Role to ping"),
                UiSchema.S("onlineTitle", "{user} is live: {title}", page: "broadcaster", tab: "online", section: "Card", label: "Title", kind: "template"),
                UiSchema.S("onlineColour", "#9146FF", page: "broadcaster", tab: "online", section: "Card", label: "Colour", kind: "colour"),
                UiSchema.S("showThumbnail", true, page: "broadcaster", tab: "online", section: "Card", label: "Show the stream's thumbnail"),
                UiSchema.S("showGame", true, page: "broadcaster", tab: "online", section: "Card", label: "Show the game"),
                UiSchema.S("offlineAction", "edit", page: "broadcaster", tab: "offline", section: "When the stream ends", label: "The card", kind: "options",
                    options: new[] { "edit|Is edited to say so", "delete|Is deleted", "keep|Stays as it is" }),
                UiSchema.S("offlineText", "{user} was live. Thanks for watching!", page: "broadcaster", tab: "offline", section: "When the stream ends",
                    label: "Text", kind: "template", showWhen: "offlineAction=edit"),
                UiSchema.S("offlineThumbnail", true, page: "broadcaster", tab: "offline", section: "When the stream ends",
                    label: "Keep the thumbnail", requires: "showThumbnail", showWhen: "offlineAction=edit"),
                UiSchema.S("friends", "", page: "friends", tab: "list", section: "Who", label: "Friends to announce", kind: "namelist"),
                UiSchema.S("friendCooldown", 60, page: "friends", tab: "list", section: "Who", label: "Once per", unit: "min", min: 0, max: 1440),
                UiSchema.S("friendTitle", "{friend} is live!", page: "friends", tab: "card", section: "Card", label: "Title", kind: "template"),
                UiSchema.S("friendColour", "#3BA55C", page: "friends", tab: "card", section: "Card", label: "Colour", kind: "colour"),
                UiSchema.S("overlayPort", 8088, page: "overlay", section: "Overlay", label: "Port", min: 1024, max: 65535),
                UiSchema.S("overlayStyle", "card", page: "overlay", section: "Overlay", label: "Style", kind: "options", options: new[] { "card|Card", "banner|Banner" }),
            };
            var window = new UiWindow("Stream Announcer", requires: "2.12.0")
                .Pages(UiSchema.P("general", "General", "gear"),
                    UiSchema.P("broadcaster", "Broadcaster", "📣")
                        .Tabs(UiSchema.T("platform", "Platform", "twitchChannel", "youtubeChannel", "announce*"),
                              UiSchema.T("online", "Online"), UiSchema.T("offline", "Offline"))
                        .Preview("broadcaster", "Preview in Browser", "Builds the card from what the window shows, saved or not, and opens it in the browser."),
                    UiSchema.P("friends", "Streamer Friends", "👥")
                        .Tabs(UiSchema.T("list", "Friends"), UiSchema.T("card", "Card").Preview("friend", "Preview friend card")),
                    UiSchema.P("overlay", "Overlay", "monitor").Preview("overlay", "Open overlay"),
                    "about");
            return new JObject
            {
                ["host"] = "announcer",
                ["version"] = "v1.0.0",
                ["settingsFile"] = "Stream Announcer/settings.json",
                ["settings"] = new JArray(settings.Select(UiSchema.ToJson)),
                ["window"] = window.ToJson()
            };
        }

        /// <summary>examples/Tabs/schema.json is what the host block writes for the example: the preview renders it.
        /// With UIFRAMEWORK_WRITE_EXAMPLES=1 the test writes it instead.</summary>
        [Fact]
        public void TheExampleWithTabsIsWhatTheHostBlockWrites()
        {
            string file = Path.Combine(RepoRoot(), "examples", "Tabs", "schema.json");
            var built = ExampleSchema();
            if (Environment.GetEnvironmentVariable("UIFRAMEWORK_WRITE_EXAMPLES") == "1")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, built.ToString().Replace("\r\n", "\n") + "\n", new System.Text.UTF8Encoding(false));
            }
            Assert.True(JToken.DeepEquals(built, JObject.Parse(File.ReadAllText(file))), "examples/Tabs/schema.json is not what the host block writes; run the test with UIFRAMEWORK_WRITE_EXAMPLES=1.");
            // ... and it resolves without a word, in every language.
            try
            {
                foreach (var code in Conventions.Available())
                {
                    var schema = Schema.Parse(built.ToString());
                    var spec = Entry.SpecFor(schema, Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "tabs-example.json"));
                    spec.Language = code;
                    Entry.Prepare(spec, schema);
                    Assert.True(spec.Problems.Count == 0, code + ": " + string.Join("\n", spec.Problems));
                }
            }
            finally { Text.Use(Conventions.Default.Lang); }
        }

        // ---- The resolve -------------------------------------------------------------------------------------

        [Fact]
        public void EachFieldGoesOnTheTabThatClaimsItOrThatItNamesOrTheFirst()
        {
            var spec = Resolved(Tabbed, Folder());
            Assert.Empty(spec.Problems);
            var page = spec.Pages.First(p => p.Id == "broadcaster");
            Assert.Equal(new[] { "platform", "online", "offline" }, page.Tabs.Select(t => t.Id).ToArray());
            Assert.Equal(new[] { "Platform", "Online", "Offline" }, page.Tabs.Select(t => t.Title).ToArray());
            string TabOf(string key) => spec.ResolvedSettings.First(s => s.Key == key).TabId;
            Assert.Equal("platform", TabOf("twitchChannel"));
            // Claimed by the tab's pattern, ahead of the tab it names itself.
            Assert.Equal("platform", TabOf("announceChannel"));
            Assert.Equal("broadcaster", spec.ResolvedSettings.First(s => s.Key == "announceChannel").Page);
            Assert.Equal("online", TabOf("showThumbnail"));
            Assert.Equal("offline", TabOf("offlineText"));
            Assert.Null(TabOf("g1"));
            // The page's preview goes with every tab that has none of its own.
            Assert.Equal("card", page.Preview.Name);
            Assert.True(page.Tabs.All(t => t.Preview?.Name == "card"));
            var general = spec.Pages.First(p => p.Id == "general");
            Assert.Empty(general.Tabs);
            Assert.Null(general.Preview);
        }

        [Fact]
        public void TheResolveSaysWhatATabDeclarationGetsWrong()
        {
            string schema = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
                { ""key"": ""a1"", ""default"": 1, ""page"": ""a"", ""tab"": ""one"" },
                { ""key"": ""a2"", ""default"": 1, ""page"": ""a"", ""tab"": ""nine"" },
                { ""key"": ""b1"", ""default"": 1, ""page"": ""b"", ""tab"": ""one"" } ],
              ""window"": { ""title"": ""Demo"", ""pages"": [
                { ""id"": ""a"", ""title"": ""A"", ""tabs"": [ { ""id"": ""one"", ""title"": ""One"" }, { ""title"": ""Nameless"" }, { ""id"": ""one"", ""title"": ""Again"" },
                    { ""id"": ""empty"", ""title"": ""Empty"" }, { ""id"": ""shows"", ""title"": ""Shows"", ""preview"": { ""name"": ""p"", ""title"": ""Look"" } },
                    { ""id"": ""untitled"", ""fields"": [ ""nothing*"" ] } ] },
                { ""id"": ""b"", ""title"": ""B"" },
                { ""id"": ""c"", ""title"": ""C"", ""custom"": true, ""tabs"": [ { ""id"": ""x"", ""title"": ""X"" } ], ""preview"": { ""title"": ""No name"" } } ] } }";
            var spec = Resolved(schema, Folder());
            string all = string.Join("\n", spec.Problems);
            Assert.Contains("has no id; it is left out", all);
            Assert.Contains("two tabs with the id 'one'", all);
            Assert.Contains("The tab 'empty' of the page 'a' has no setting on it; it is left out.", all);
            Assert.Contains("The tab 'untitled' of the page 'a' names 'nothing*', which no setting matches.", all);
            Assert.Contains("The tab 'untitled' of the page 'a' has no title", all);
            Assert.Contains("'a2' names the tab 'nine', which the page 'a' does not have; it shows on the tab 'one'.", all);
            Assert.Contains("'b1' names the tab 'one', but its page 'b' has no tabs; the tab is not read.", all);
            Assert.Contains("The page 'c' declares tabs, but the host builds it; its tabs are left out.", all);
            Assert.Contains("The preview of the page 'c' has no name", all);
            // The tab with only a preview stays; the empty one does not.
            Assert.Equal(new[] { "one", "shows" }, spec.Pages.First(p => p.Id == "a").Tabs.Select(t => t.Id).ToArray());
            Assert.Equal("p", spec.Pages.First(p => p.Id == "a").Tabs[1].Preview.Name);
            Assert.Null(spec.Pages.First(p => p.Id == "a").Tabs[0].Preview);
        }

        [Fact]
        public void ASectionSplitOnOneTabIsSaidButNotOneOnTwoTabs()
        {
            string schema = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
                { ""key"": ""a1"", ""default"": 1, ""page"": ""a"", ""tab"": ""one"", ""section"": ""S"" },
                { ""key"": ""a2"", ""default"": 1, ""page"": ""a"", ""tab"": ""two"", ""section"": ""S"" },
                { ""key"": ""a3"", ""default"": 1, ""page"": ""a"", ""tab"": ""one"", ""section"": ""T"" },
                { ""key"": ""a4"", ""default"": 1, ""page"": ""a"", ""tab"": ""one"", ""section"": ""S"" } ],
              ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""a"", ""title"": ""A"", ""tabs"": [ { ""id"": ""one"", ""title"": ""One"" }, { ""id"": ""two"", ""title"": ""Two"" } ] } ] } }";
            var problems = Resolved(schema, Folder()).Problems;
            Assert.Equal(new[] { "The section 'S' on the tab 'one' of the page 'a' is split by another section, so its heading shows twice; declare its settings one after the other." }, problems.ToArray());
        }

        // ---- The window --------------------------------------------------------------------------------------

        [Fact]
        public void APageWithoutTabsIsBuiltAsBefore()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                w.On(() =>
                {
                    Assert.Single(w.AllTabs());
                    var general = w.Context.Parts.Elements["g1"];
                    Assert.Null(w.AllTabs().FirstOrDefault(t => Inside(general, t)));
                });
            }
        }

        [Fact]
        public void TheFirstTabIsShownAndTheArrowKeysMoveAlongTheStrip()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                w.On(() =>
                {
                    w.Press(w.Item("Broadcaster"));
                    var tabs = w.Tabs("broadcaster");
                    Assert.Equal(0, tabs.Selected);
                    Assert.True(w.Shown(w.Context.Parts.Elements["twitchChannel"]));
                    Assert.False(w.Shown(w.Context.Parts.Elements["onlineTitle"]));
                    Assert.True(KeyboardNavigation.GetIsTabStop(tabs.Stops[0]));
                    Assert.False(KeyboardNavigation.GetIsTabStop(tabs.Stops[1]));

                    w.Key(tabs.Stops[0], Key.Right);
                    Assert.Equal(1, tabs.Selected);
                    Assert.True(w.Shown(w.Context.Parts.Elements["onlineTitle"]));
                    Assert.False(w.Shown(w.Context.Parts.Elements["twitchChannel"]));
                    Assert.True(KeyboardNavigation.GetIsTabStop(tabs.Stops[1]));
                    Assert.False(KeyboardNavigation.GetIsTabStop(tabs.Stops[0]));
                    w.Key(tabs.Stops[1], Key.End);
                    Assert.Equal(2, tabs.Selected);
                    w.Key(tabs.Stops[2], Key.Right);   // round the end
                    Assert.Equal(0, tabs.Selected);
                    w.Key(tabs.Stops[0], Key.Left);
                    Assert.Equal(2, tabs.Selected);
                    w.Key(tabs.Stops[2], Key.Home);
                    Assert.Equal(0, tabs.Selected);
                    w.Press(tabs.Stops[2]);
                    Assert.Equal(2, tabs.Selected);
                    Assert.True(tabs.Step(1));
                    Assert.Equal(0, tabs.Selected);
                    Assert.True(tabs.Step(-1));
                    Assert.Equal(2, tabs.Selected);
                });
            }
        }

        [Fact]
        public void AScreenReaderMeetsATabListWithItsTabs()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                w.On(() =>
                {
                    w.Press(w.Item("Broadcaster"));
                    var tabs = w.Tabs("broadcaster");
                    var strip = PeerOf((UIElement)tabs.Children[0]);
                    Assert.Equal(AutomationControlType.Tab, strip.GetAutomationControlType());
                    Assert.Equal(Text.T("tabs.name", "Broadcaster"), strip.GetName());
                    var children = strip.GetChildren();
                    Assert.Equal(new[] { "Platform", "Online", "Offline", "Preview in Browser" }, children.Select(c => c.GetName()).ToArray());
                    Assert.Equal(AutomationControlType.Button, children[3].GetAutomationControlType());

                    var online = PeerOf(tabs.Stops[1]);
                    Assert.Equal(AutomationControlType.TabItem, online.GetAutomationControlType());
                    Assert.True(online.IsKeyboardFocusable());
                    var item = (ISelectionItemProvider)online.GetPattern(PatternInterface.SelectionItem);
                    Assert.False(item.IsSelected);
                    var selection = (ISelectionProvider)strip.GetPattern(PatternInterface.Selection);
                    Assert.False(selection.CanSelectMultiple);
                    Assert.True(selection.IsSelectionRequired);
                    Assert.Single(selection.GetSelection());

                    item.Select();
                    Assert.Equal(1, tabs.Selected);
                    Assert.True(item.IsSelected);
                    Assert.False(((ISelectionItemProvider)PeerOf(tabs.Stops[0]).GetPattern(PatternInterface.SelectionItem)).IsSelected);
                });
            }
        }

        [Fact]
        public void TheSearchFindsAFieldOnAnotherTabAndShowsThatTab()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                var box = w.On(() => w.OpenSearch());
                w.On(() => box.Text = "zebra");
                var hit = w.On(() => w.Results().First(r => AutomationProperties.GetName(r) == "Zebra title"));
                // Where it is: the page, the tab, the section.
                Assert.Contains("Broadcaster › Online › Embed", w.On(() => AutomationProperties.GetName(((StackPanel)hit.Child).Children[0])));
                w.On(() => w.Press(hit));
                w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Equal(1, w.On(() => w.Tabs("broadcaster").Selected));
                Assert.True(w.On(() => w.OnPage("onlineTitle")));

                // A tab is found by its title too, and going there shows it.
                box = w.On(() => w.OpenSearch());
                w.On(() => box.Text = "offline");
                var tab = w.On(() => w.Results().First(r => AutomationProperties.GetName(r) == "Offline"));
                Assert.Contains(Text.T("search.kind.tab"), w.On(() => AutomationProperties.GetName(((StackPanel)tab.Child).Children[0])));
                w.On(() => w.Press(tab));
                w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Equal(2, w.On(() => w.Tabs("broadcaster").Selected));
            }
        }

        [Fact]
        public void ATabWithUnsavedChangesHasADotAndConditionsReachAcrossTabs()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                w.On(() =>
                {
                    w.Press(w.Item("Broadcaster"));
                    var tabs = w.Tabs("broadcaster");
                    Assert.False(tabs.ShowsUnsaved(0));
                    w.Context.Parts.Boxes["twitchChannel"].Text = "someone";
                    Assert.True(tabs.ShowsUnsaved(0));
                    Assert.False(tabs.ShowsUnsaved(1));
                    Assert.Equal(Text.T("tab.unsaved"), AutomationProperties.GetItemStatus(tabs.Stops[0]));
                    w.Context.Parts.Boxes["twitchChannel"].Text = "";
                    Assert.False(tabs.ShowsUnsaved(0));

                    // A switch on the Online tab greys a field and hides another on the Offline tab.
                    var keep = w.Context.Parts.Elements["offlineThumbnail"];
                    var words = w.Context.Parts.Elements["offlineText"];
                    Assert.True(keep.IsEnabled);
                    Assert.Equal(Visibility.Visible, words.Visibility);
                    w.Context.Parts.Switches["showThumbnail"].IsChecked = false;
                    Assert.False(keep.IsEnabled);
                    Assert.Equal(Visibility.Collapsed, words.Visibility);
                    Assert.True(tabs.ShowsUnsaved(1));
                    Assert.False(tabs.ShowsUnsaved(2));
                });
            }
        }

        [Fact]
        public void ASaveTakesTheDotsOffTheTabs()
        {
            // 2.13.2: after Save the status said "Saved" while the tabs kept their dots until a field changed again.
            using (var w = new Opened(Tabbed, Folder()))
            {
                w.On(() =>
                {
                    w.Press(w.Item("Broadcaster"));
                    var tabs = w.Tabs("broadcaster");
                    w.Context.Parts.Boxes["twitchChannel"].Text = "someone";
                    w.Context.Parts.Switches["showThumbnail"].IsChecked = false;
                    Assert.True(tabs.ShowsUnsaved(0));
                    Assert.True(tabs.ShowsUnsaved(1));
                    w.Click(Text.T("btn.save"));
                    Assert.Equal(Text.T("status.saved"), w.Status().Text);
                    for (int i = 0; i < tabs.Stops.Count; i++)
                        Assert.False(tabs.ShowsUnsaved(i), "tab " + i + " still has its dot after Save");
                    Assert.Equal("", AutomationProperties.GetItemStatus(tabs.Stops[0]));

                    // A change after the save has its dot again, on its own tab only.
                    w.Context.Parts.Boxes["onlineTitle"].Text = "{user} is on";
                    Assert.False(tabs.ShowsUnsaved(0));
                    Assert.True(tabs.ShowsUnsaved(1));
                });
                Assert.Equal("someone", (string)JObject.Parse(File.ReadAllText(w.SettingsPath))["twitchChannel"]);
            }
        }

        [Fact]
        public void ATabIsFoundByItsIdAndAnotherTabShownIsTold()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                var told = new List<int>();
                w.On(() =>
                {
                    w.Press(w.Item("Broadcaster"));
                    var tabs = w.Tabs("broadcaster");
                    Assert.Equal(2, tabs.IndexOf("offline"));
                    Assert.Equal(-1, tabs.IndexOf("nothing"));
                    tabs.SelectionChanged += told.Add;
                    tabs.Select(tabs.IndexOf("offline"), false);
                    tabs.Select(2, false);   // the same tab again: nothing to tell
                });
                Assert.Equal(new[] { 2 }, told.ToArray());
            }
        }

        [Fact]
        public void TheTabShownStaysAcrossARebuild()
        {
            using (var w = new Opened(Tabbed, Folder()))
            {
                w.On(() =>
                {
                    w.Press(w.Item("Broadcaster"));
                    w.Tabs("broadcaster").Select(2, false);
                    w.Context.Reopen(null);
                });
                w.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Equal(2, w.On(() => w.Tabs("broadcaster").Selected));
            }
        }

        [Fact]
        public void TheCustomiseModeShowsTheTabsWithTheirFields()
        {
            using (var w = new Opened(Tabbed, Folder(), customizing: true))
            {
                w.On(() =>
                {
                    var tabs = w.Tabs("broadcaster");
                    Assert.Equal(3, tabs.Stops.Count);
                    Assert.True(Inside(w.Context.Parts.Elements["onlineTitle"], tabs.Panels[1]));
                    Assert.True(Inside(w.Context.Parts.Elements["twitchChannel"], tabs.Panels[0]));
                });
            }
        }

        [Fact]
        public void ThePreviewButtonAsksWithTheValuesInTheWindowAndOpensTheAnswer()
        {
            var opened = new List<string>();
            var start = Opener.Start;
            Opener.Start = target => { lock (opened) opened.Add(target); };
            string page = Path.Combine(Folder(), "card.html");
            File.WriteAllText(page, "<p>card</p>");
            try
            {
                using (var w = new Opened(Tabbed, Folder()) { Answer = (name, values) => name == PageTabs.PreviewRequest + "card" ? "{\"open\": \"" + page.Replace("\\", "\\\\") + "\"}" : null })
                {
                    w.On(() =>
                    {
                        w.Press(w.Item("Broadcaster"));
                        w.Context.Parts.Boxes["twitchChannel"].Text = "unsaved";
                        var button = w.Tabs("broadcaster").ShownPreview;
                        Assert.NotNull(button);
                        Assert.Equal("Preview in Browser", AutomationProperties.GetName(button));
                        Assert.Equal("Opens the card.", button.ToolTip as string);
                        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                    });
                    Assert.True(Wait(() => { lock (opened) return opened.Count > 0; }), "nothing was opened");
                    Assert.Equal(PageTabs.PreviewRequest + "card", w.Asked);
                    Assert.Equal("unsaved", (string)w.AskedWith["twitchChannel"]);
                    lock (opened) Assert.Equal(Path.GetFullPath(page), opened.Single());
                }
            }
            finally { Opener.Start = start; }
        }

        [Fact]
        public void TheWindowOpensWebAddressesFilesAndFoldersAndNothingElse()
        {
            string folder = Folder();
            var baseFolder = Opener.BaseFolder;
            Opener.BaseFolder = () => folder;
            try
            {
                File.WriteAllText(Path.Combine(folder, "page.html"), "x");
                File.WriteAllText(Path.Combine(folder, "run.exe"), "x");
                File.WriteAllText(Path.Combine(folder, "run.cmd"), "x");
                Assert.Equal("https://example.test/a?b=1", Opener.Check("https://example.test/a?b=1", out _));
                Assert.Equal("http://example.test/", Opener.Check(" http://example.test ", out _));
                Assert.Equal(Path.Combine(folder, "page.html"), Opener.Check("page.html", out _));                     // from the Streamer.bot folder
                Assert.Equal(Path.Combine(folder, "page.html"), Opener.Check("\"" + Path.Combine(folder, "page.html") + "\"", out _));
                Assert.Equal(Path.Combine(folder, "page.html"), Opener.Check(new Uri(Path.Combine(folder, "page.html")).AbsoluteUri, out _));
                Assert.Equal(folder, Opener.Check(folder, out _).TrimEnd('\\'));
                string why;
                Assert.Null(Opener.Check("run.exe", out why));
                Assert.Equal(Text.T("open.program", Path.Combine(folder, "run.exe")), why);
                Assert.Null(Opener.Check(Path.Combine(folder, "RUN.CMD"), out why));
                Assert.Null(Opener.Check("missing.html", out why));
                Assert.Equal(Text.T("open.missing", Path.Combine(folder, "missing.html")), why);
                Assert.Null(Opener.Check("javascript:alert(1)", out why));
                Assert.Equal(Text.T("open.scheme", "javascript:alert(1)"), why);
                Assert.Null(Opener.Check("ms-settings:privacy", out _));
                Assert.Null(Opener.Check("mailto:someone@example.test", out _));
                Assert.Null(Opener.Check("", out why));
                Assert.Equal(Text.T("open.nothing"), why);

                Assert.True(Opener.LooksOpenable("https://example.test"));
                Assert.True(Opener.LooksOpenable(Path.Combine(folder, "page.html")));
                Assert.False(Opener.LooksOpenable("No stream is live, so there is no card to show."));
                Assert.False(Opener.LooksOpenable("page.html"));   // a word, not a path: said, not opened
            }
            finally { Opener.BaseFolder = baseFolder; }
        }

        [Fact]
        public void AnActionsAnswerCanOpenAPageToo()
        {
            var opened = new List<string>();
            var start = Opener.Start;
            Opener.Start = target => { lock (opened) opened.Add(target); };
            string schema = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
                { ""key"": ""show"", ""default"": null, ""kind"": ""action"", ""page"": ""general"", ""label"": ""Show it"" } ],
              ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""general"", ""title"": ""General"" }, { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }";
            try
            {
                using (var w = new Opened(schema, Folder()) { Answer = (name, values) => name == "show" ? "{\"open\": \"https://example.test/card\", \"status\": \"Shown.\"}" : null })
                {
                    w.On(() =>
                    {
                        var button = (Button)w.Context.Parts.Elements["show"];
                        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                    });
                    Assert.True(Wait(() => { lock (opened) return opened.Count > 0; }), "nothing was opened");
                    lock (opened) Assert.Equal("https://example.test/card", opened.Single());
                }
            }
            finally { Opener.Start = start; }
        }

        // ---- Helpers -----------------------------------------------------------------------------------------

        [Fact]
        public void AScreenReaderHearsTheCodeInATooltipWithoutItsBackticks()
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "tipcode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                using (var w = new Opened(Tabbed.Replace(@"""label"": ""General one""", @"""label"": ""General one"", ""help"": ""Type `/friends link` in chat."""), folder))
                {
                    TextBox box = w.On(() => w.Context.Parts.Boxes["g1"]);
                    Assert.Equal("Type /friends link in chat.", w.On(() => PeerOf(box).GetHelpText()));
                    // Also in what the search found.
                    w.On(() => w.OpenSearch().Text = "general one");
                    Assert.True(Wait(() => w.On(() => w.Results().Count) > 0));
                    Assert.Equal("Type /friends link in chat.", w.On(() => AutomationProperties.GetHelpText(w.Results()[0])));
                }
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }
        }

        [Fact]
        public void AScreenReaderHearsThePillsTooltipAsItIsNow()
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "pillcode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string schema = Tabbed.Replace(@"""window"": {", @"""window"": { ""headerPills"": [ { ""states"": [
                    { ""when"": ""twitchChannel"", ""text"": ""On"", ""tone"": ""ok"", ""tooltip"": ""Chat may use `!join`."" }, { ""when"": ""announceChannel"", ""text"": ""Plain"", ""tooltip"": ""No code."" }, { ""text"": ""Off"", ""tooltip"": ""Turn it on with `!open`."" } ] } ],");
                Assert.NotEqual(Tabbed, schema);
                using (var w = new Opened(schema, folder))
                {
                    string Heard(string text) => w.On(() => AutomationProperties.GetHelpText(w.Pill(text)));
                    Assert.Equal("Turn it on with !open.", Heard("Off"));
                    w.On(() => w.Context.Parts.Boxes["twitchChannel"].Text = "someone");
                    Assert.Equal("Chat may use !join.", Heard("On"));
                    w.On(() => { w.Context.Parts.Boxes["twitchChannel"].Text = ""; w.Context.Parts.Boxes["announceChannel"].Text = "news"; });
                    Assert.Equal("", Heard("Plain"));                       // its tooltip says it
                }
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }
        }

        [Theory]
        [InlineData(null, true)]                                       // no file yet
        [InlineData("{ \"skipVersion\": \"1.3.0\" }", true)]
        [InlineData("{ \"stableOnly\": false }", false)]                // who wants pre-releases keeps them
        public void TheWindowWritesDownThatOnlyStableReleasesAreOffered(string loader, bool stable)
        {
            // The settings action 1.1.0 reads the file too, and takes one that says nothing for off.
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "stable-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string keep = UpdateNotices.Folder;
            UpdateNotices.Folder = folder;
            try
            {
                if (loader != null) File.WriteAllText(LoaderSettings.FilePath, loader);
                using (new Opened(Tabbed, folder))
                    Assert.True(Wait(() => File.Exists(LoaderSettings.FilePath) && (bool?)JObject.Parse(File.ReadAllText(LoaderSettings.FilePath))["stableOnly"] == stable));
                Assert.Equal(stable, LoaderSettings.StableOnly);
                if (loader != null && loader.Contains("skip")) Assert.Equal("1.3.0", (string)JObject.Parse(File.ReadAllText(LoaderSettings.FilePath))["skipVersion"]);
            }
            finally
            {
                UpdateNotices.Folder = keep;
                try { Directory.Delete(folder, true); } catch (Exception) { }
            }
        }

        private static bool Wait(Func<bool> done)
        {
            var watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 10000)
            {
                if (done()) return true;
                Thread.Sleep(20);
            }
            return done();
        }

        private static AutomationPeer PeerOf(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element);

        private static bool Inside(DependencyObject element, DependencyObject page)
        {
            for (var node = element; node != null; node = LogicalTreeHelper.GetParent(node) ?? (node is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(node) : null))
                if (ReferenceEquals(node, page)) return true;
            return false;
        }

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        private sealed class Opened : NoHooks, IDisposable
        {
            public readonly string SettingsPath;
            private readonly Thread _runner;
            private readonly ManualResetEventSlim _built = new ManualResetEventSlim();
            private volatile PageContext _context;
            private volatile FrameworkElement _probe;

            /// <summary>What the project answers a test request with; null: nothing.</summary>
            public Func<string, JObject, string> Answer;
            public volatile string Asked;
            public volatile JObject AskedWith;

            public Opened(string schemaJson, string folder, bool customizing = false)
            {
                SettingsPath = Path.Combine(folder, "settings.json");
                var schema = UIFramework.Schema.Parse(schemaJson);
                var spec = Entry.SpecFor(schema, SettingsPath);
                spec.Customizing = customizing;
                _runner = new Thread(() => { try { Entry.Show(spec, schema, new QuietLog(), this); } catch (Exception) { } }) { IsBackground = true };
                _runner.SetApartmentState(ApartmentState.STA);
                _runner.Start();
                if (!_built.Wait(15000))
                    throw new TimeoutException("The window was not built.");
                Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            }

            public override string Test(string name, JObject settings)
            {
                AskedWith = settings;
                Asked = name;
                return Answer?.Invoke(name, settings);
            }

            public PageContext Context => _context;
            public Dispatcher Dispatcher => _probe.Dispatcher;
            public Window Window
            {
                get
                {
                    DependencyObject node = _probe;
                    while (node != null && !(node is Window))
                        node = LogicalTreeHelper.GetParent(node) ?? (node is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(node) : null);
                    return (Window)node;
                }
            }

            public override FrameworkElement BuildPage(string pageId, PageContext context)
            {
                _context = context;
                _probe = new TextBlock { Text = "probe" };
                _built.Set();
                return _probe;
            }

            public T On<T>(Func<T> body) => Dispatcher.Invoke(body);
            public void On(Action body) => Dispatcher.Invoke(body);

            private static IEnumerable<object> All(object node)
            {
                yield return node;
                if (node is DependencyObject d)
                    foreach (var child in LogicalTreeHelper.GetChildren(d))
                        foreach (var below in All(child))
                            yield return below;
            }

            public List<PageTabs> AllTabs() => All(Window).OfType<PageTabs>().ToList();
            public PageTabs Tabs(string pageId) => AllTabs().First(t => t.PageId == pageId);

            /// <summary>A page's entry in the rail, by the page's title.</summary>
            public Border Item(string title) => All(Window).OfType<Border>().First(b => b.Name.StartsWith("Rail", StringComparison.Ordinal) && AutomationProperties.GetName(b) == title);

            /// <summary>The header pill that says this.</summary>
            public Border Pill(string text) => All(Window).OfType<Border>().First(b => b.Child is TextBlock said && said.Text == text && b.CornerRadius.TopLeft == 10);

            public bool Shown(FrameworkElement element) => IsFront(element);

            // Whether the page and the tab the element is on are the ones in front: everything it sits in is visible.
            private bool IsFront(FrameworkElement element)
            {
                for (DependencyObject node = element; node != null && !(node is Window); node = LogicalTreeHelper.GetParent(node) ?? (node is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(node) : null))
                    if (node is UIElement ui && ui.Visibility != Visibility.Visible) return false;
                return true;
            }

            public bool OnPage(string key) => Shown(_context.Parts.Elements[key]);

            public void Press(UIElement element) =>
                element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent });

            public void Key(UIElement element, Key key) =>
                element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(Window), 0, key) { RoutedEvent = Keyboard.KeyDownEvent });

            public TextBox OpenSearch()
            {
                var button = All(Window).OfType<Button>().First(b => b.Name == "SearchButton");
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
                return All(Window).OfType<TextBox>().First(b => b.Name == SearchBar.BoxName);
            }

            public List<Border> Results() => All(Window).OfType<Border>().Where(b => b.Tag as string == SearchBar.RowTag).ToList();

            /// <summary>Clicks the footer button with this text.</summary>
            public void Click(string text)
            {
                var button = All(Window).OfType<Button>().First(b => b.Content as string == text);
                button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
            }

            /// <summary>The status line: the footer's text with a tooltip of its own.</summary>
            public TextBlock Status() => All(Window).OfType<TextBlock>().First(t => t.TextTrimming == TextTrimming.CharacterEllipsis && t.TextAlignment == TextAlignment.Right);

            public void Dispose()
            {
                try
                {
                    Shell.Close(SettingsPath);
                    var watch = Stopwatch.StartNew();
                    while (_runner.IsAlive && watch.ElapsedMilliseconds < 15000)
                        Thread.Sleep(50);
                }
                finally
                {
                    Text.Use(Conventions.Default.Lang);
                }
            }
        }
    }
}
