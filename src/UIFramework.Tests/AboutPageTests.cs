using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.6.0: the About page says what the project does, has its credits as a table with links in a box, and
    /// its sections beside the project's links in two columns.</summary>
    public class AboutPageTests
    {
        private static void Sta(Action body)
        {
            Exception failure = null;
            var thread = new Thread(() => { try { body(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        private static IEnumerable<T> Find<T>(object node) where T : class
        {
            if (node is T hit) yield return hit;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Find<T>(child))
                        yield return found;
        }

        private const string Bsa = @"{ ""host"": ""bsa"", ""version"": ""v3.1.1"", ""settings"": [ { ""key"": ""a"", ""default"": 1 } ],
            ""window"": { ""title"": ""Better Stream Announcements"", ""releases"": ""aaskjer/Better-Stream-Announcements"",
                ""about"": {
                    ""description"": ""Announces your streams on Discord, GameVox and Stoat."",
                    ""creditRows"": [
                        { ""label"": ""Responsible"", ""text"": ""aaskjer"" },
                        { ""label"": ""Built for"", ""text"": ""[Streamer.bot](https://streamer.bot) by [nate1280](https://www.patreon.com/c/nate1280/home)"" },
                        { ""text"": ""YOU ♡"" } ],
                    ""sections"": [ { ""heading"": ""Help"", ""lines"": [ { ""link"": ""FAQ"", ""url"": ""https://example.com/faq"" } ] } ] } } }";

        private static PageContext Context(string schemaJson)
        {
            var schema = Schema.Parse(schemaJson);
            var spec = Entry.SpecFor(schema, null);
            Entry.Prepare(spec, schema);
            return Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), new QuietLog(), null);
        }

        private static string Words(TextBlock block) => string.Concat(Find<Run>(block).Select(r => r.Text));

        [Fact]
        public void The_schema_carries_a_description_and_credits_as_rows()
        {
            var spec = SpecJson.Parse(@"{ ""title"": ""Demo"", ""about"": { ""description"": ""Rolls dice."", ""credits"": ""By someone"",
                ""creditRows"": [ { ""label"": ""Thanks"", ""text"": ""[You](https://example.com)"" }, { ""text"": ""Alone"" }, { ""label"": ""Nothing"" }, ""text"" ] } }",
                System.IO.Path.GetTempFileName());
            Assert.Equal("Rolls dice.", spec.About.Description);
            Assert.Equal("By someone", spec.About.Credits);
            Assert.Equal(new[] { "Thanks|[You](https://example.com)", "|Alone" }, spec.About.CreditRows.Select(c => $"{c.Label}|{c.Text}").ToArray());
            Assert.Equal(2, spec.ReadProblems.Count(p => p.Contains("credit of the About page")));
        }

        [Fact]
        public void The_credits_are_a_table_whose_links_open_and_show_their_address() => Sta(() =>
        {
            var opened = new List<string>();
            PageContext ctx = Context(Bsa);
            var page = StandardPages.BuildAbout(ctx);
            var blocks = Find<TextBlock>(page).ToList();
            Assert.Contains(blocks, b => Words(b) == "Announces your streams on Discord, GameVox and Stoat.");
            Assert.Contains(blocks, b => b.Text == Text.T("about.credits"));

            TextBlock builtFor = Assert.Single(blocks, b => AutomationProperties.GetName(b) == "Built for: Streamer.bot by nate1280");
            Assert.Equal("Streamer.bot by nate1280", Words(builtFor));
            var links = Find<Hyperlink>(builtFor).ToList();
            Assert.Equal(new[] { "https://streamer.bot", "https://www.patreon.com/c/nate1280/home" }, links.Select(l => l.ToolTip as string).ToArray());
            // The label stands in the column the rows share, the text beside it; a row without one spans both.
            Assert.Equal(1, Grid.GetColumn(builtFor));
            TextBlock you = Assert.Single(blocks, b => Words(b) == "YOU ♡");
            Assert.Equal(2, Grid.GetColumnSpan(you));
        });

        [Fact]
        public void A_switch_of_the_projects_stands_under_the_pages_own() => Sta(() =>
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "UIFramework.Tests", "about-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                Schema schema = Schema.Parse(@"{ ""host"": ""demo"", ""version"": ""v1.0.0"", ""settings"": [
                    { ""key"": ""debug"", ""default"": false, ""page"": ""about"", ""label"": ""Show debug"" },
                    { ""key"": ""name"", ""default"": """", ""page"": ""about"" },
                    { ""key"": ""bet"", ""default"": 5, ""page"": ""game"" } ],
                    ""window"": { ""title"": ""Demo"", ""releases"": ""someone/demo"", ""pages"": [ ""game"", ""about"" ] } }");
                WindowSpec spec = Entry.SpecFor(schema, System.IO.Path.Combine(folder, "settings.json"));
                Entry.Prepare(spec, schema);
                PageContext ctx = Entry.ContextFor(spec, new Newtonsoft.Json.Linq.JObject(), new WindowParts(), new QuietLog(), null);
                UIElement page = spec.Pages.Single(p => p.Id == "about").Build(ctx);
                var boxes = Find<CheckBox>(page).ToList();
                Assert.Equal(Text.T("about.stableOnly"), boxes[boxes.Count - 2].Content);
                Assert.Equal("Show debug", AutomationProperties.GetName(boxes[boxes.Count - 1]));
                Assert.True(ctx.Parts.Boxes.ContainsKey("name"));
            }
            finally { System.IO.Directory.Delete(folder, true); }
        });

        [Fact]
        public void About_stays_as_the_project_declares_it() => Sta(() =>
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "UIFramework.Tests", "about-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                Schema schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                    { ""key"": ""debug"", ""default"": false, ""page"": ""about"", ""label"": ""Show debug"" },
                    { ""key"": ""trace"", ""default"": false, ""page"": ""game"", ""label"": ""Trace"" },
                    { ""key"": ""name"", ""default"": """", ""page"": ""about"", ""section"": ""You"", ""label"": ""Name"" },
                    { ""key"": ""bet"", ""default"": 5, ""page"": ""game"", ""section"": ""Table"" }, { ""key"": ""win"", ""default"": 5, ""page"": ""game"", ""section"": ""Table"" } ],
                    ""window"": { ""title"": ""Demo"", ""pages"": [ ""game"", { ""id"": ""about"", ""title"": ""About"", ""fields"": [ ""trace"" ] } ] } }");
                // As an earlier version could leave the file: moved out of About, into it, renamed, hidden.
                void Write() => System.IO.File.WriteAllText(new LayoutFile(System.IO.Path.Combine(folder, "settings.json")).Path, @"{
                    ""pages"": { ""about"": { ""title"": ""Other"", ""icon"": ""dice"", ""hidden"": true } },
                    ""fields"": { ""debug"": { ""page"": ""game"", ""label"": ""Changed"" }, ""trace"": { ""page"": ""game"", ""hidden"": true }, ""name"": { ""hidden"": true, ""section"": """" },
                        ""bet"": { ""page"": ""about"", ""section"": ""You"", ""order"": 90, ""label"": ""My bet"" } },
                    ""sections"": { ""about"": { ""You"": { ""title"": ""Me"", ""half"": true } } } }");
                foreach (bool customizing in new[] { false, true })
                {
                    WindowSpec spec = Entry.SpecFor(schema, System.IO.Path.Combine(folder, "settings.json"));
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(spec.Layout?.Path ?? new LayoutFile(spec.SettingsPath).Path));
                    Write();
                    spec.Layout = null;
                    spec.Customizing = customizing;
                    Entry.Prepare(spec, schema);
                    Setting Of(string key) => spec.ResolvedSettings.First(s => s.Key == key);
                    PageSpec about = spec.Pages.Single(p => p.Id == "about");
                    Assert.Equal(("About", false), (about.Title, about.Hidden));
                    Assert.Equal(new[] { "about", "about", "about", "game" }, new[] { "debug", "trace", "name", "bet" }.Select(k => Of(k).Page));
                    Assert.Equal(("Show debug", false, false), (Of("debug").Label, Of("trace").Hidden, Of("name").Hidden));
                    Assert.Equal("You", Of("name").Section);
                    // The one that had gone there is home again, with the name the user gave it.
                    Assert.Equal(("Table", "My bet"), (Of("bet").Section, Of("bet").Label));

                    PageContext ctx = Entry.ContextFor(spec, new Newtonsoft.Json.Linq.JObject(), new WindowParts(), new QuietLog(), null);
                    UIElement page = about.Build(ctx);
                    CheckBox debug = Find<CheckBox>(page).Single(b => AutomationProperties.GetName(b) == "Show debug");
                    Assert.Equal(!customizing, debug.IsEnabled);
                    Assert.DoesNotContain(Find<Border>(page), b => b.ContextMenu != null || b.AllowDrop);
                    Assert.DoesNotContain(Find<StackPanel>(page), p => p.AllowDrop);
                    if (!customizing)
                        continue;
                    // No menu, no drop on its entry in the rail; the other pages have theirs.
                    var item = new Border();
                    Customize.AttachRail(ctx, about, item, () => []);
                    Assert.True(item.ContextMenu == null && !item.AllowDrop);
                    Customize.AttachRail(ctx, spec.Pages.Single(p => p.Id == "game"), item, () => []);
                    Assert.True(item.ContextMenu != null && item.AllowDrop);
                    // What had put the field there is out of the file, so it can be sorted at home.
                    Assert.Equal(new[] { "label" }, ((Newtonsoft.Json.Linq.JObject)spec.Layout.Root["fields"]["bet"]).Properties().Select(p => p.Name));
                    Assert.Null(LayoutDefault.Of(spec, null)["pages"]["about"]);
                    Assert.Null(LayoutDefault.Of(spec, null)["fields"]["debug"]);
                }
            }
            finally { System.IO.Directory.Delete(folder, true); }
        });

        [Fact]
        public void The_projects_links_share_lines_beside_its_sections() => Sta(() =>
        {
            PageContext ctx = Context(Bsa);
            var page = StandardPages.BuildAbout(ctx);
            var lines = Find<TextBlock>(page).Where(b => Find<Hyperlink>(b).Any() && Grid.GetColumn(b) == 0 && AutomationProperties.GetName(b).Length > 0).ToList();
            // A line's links each name their address; a line of one link names it on the line too.
            string Line(string url) => AutomationProperties.GetName(lines.Single(b => b.ToolTip as string == url || Find<Hyperlink>(b).Any(l => l.ToolTip as string == url)));
            Assert.Equal("Better Stream Announcements on GitHub · Releases", Line("https://github.com/aaskjer/Better-Stream-Announcements"));
            Assert.Equal(Text.T("about.report"), Line("https://github.com/aaskjer/Better-Stream-Announcements/issues"));
            Assert.Equal($"{Text.T("about.framework")} · Streamer.bot", Line("https://streamer.bot"));
            Assert.Equal("FAQ", Line("https://example.com/faq"));

            // Two columns: Help on the left, Project on the right; under each other in a narrow window.
            Grid columns = Find<Grid>(page).Single(g => g.Children.OfType<StackPanel>().Count() == 2);
            var window = new Window { Content = page, Width = 900, Height = 700, ShowInTaskbar = false, ShowActivated = false, Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual };
            try
            {
                window.Show();
                window.UpdateLayout();
                Assert.Equal(3, columns.ColumnDefinitions.Count);
                StackPanel project = columns.Children.OfType<StackPanel>().Last();
                Assert.Equal(Text.T("about.project"), ((TextBlock)project.Children[0]).Text);
                window.Width = 420;
                window.UpdateLayout();
                Assert.Equal(2, columns.RowDefinitions.Count);
                Assert.Equal(1, Grid.GetRow(project));
            }
            finally
            {
                window.Close();
            }
        });

        /// <summary>3.7.0: a section with more than links stands over the full width under the credits, one of links
        /// only in the left column; <c>wide</c> says either way.</summary>
        [Fact]
        public void Sections_with_more_than_links_stand_over_the_full_width_under_the_credits() => Sta(() =>
        {
            PageContext ctx = Context(@"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""a"", ""default"": 1 } ],
                ""window"": { ""title"": ""Demo"", ""releases"": ""someone/demo"",
                    ""about"": { ""creditRows"": [ { ""label"": ""Responsible"", ""text"": ""someone"" } ], ""sections"": [
                        { ""heading"": ""Help"", ""lines"": [ { ""link"": ""FAQ"", ""url"": ""https://example.com/faq"" } ] },
                        { ""heading"": ""Needs a points system"", ""lines"": [ ""Points come from a currency system."", { ""link"": ""Currency Core"", ""url"": ""https://example.com/cc"" } ] },
                        { ""heading"": ""Support"", ""wide"": true, ""lines"": [ { ""link"": ""Ko-fi"", ""url"": ""https://example.com/kofi"" } ] },
                        { ""heading"": ""Commands"", ""wide"": false, ""lines"": [ ""Type !play."" ] } ] } } }");
            var page = (StackPanel)Find<StackPanel>(StandardPages.BuildAbout(ctx)).First();
            var headings = page.Children.OfType<TextBlock>().Where(t => t.FontWeight == FontWeights.SemiBold).Select(t => t.Text).ToList();
            // Over the full width, in the order declared, after the credits' heading.
            Assert.Equal(new[] { Text.T("about.credits"), "Needs a points system", "Support" }, headings);
            Grid columns = page.Children.OfType<Grid>().Last();
            StackPanel left = columns.Children.OfType<StackPanel>().First();
            Assert.Equal(new[] { "Help", "Commands" }, left.Children.OfType<TextBlock>().Where(t => t.FontWeight == FontWeights.SemiBold).Select(t => t.Text).ToArray());
        });

        /// <summary>3.7.0: the About page is the framework's own, its watermark with it; tabs a project declares for it
        /// are left out instead of putting a page of fields in its place.</summary>
        [Fact]
        public void Tabs_on_the_About_page_leave_it_and_its_watermark_as_they_are() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""a"", ""default"": 1, ""page"": ""about"", ""tab"": ""more"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""about"", ""tabs"": [ { ""id"": ""more"", ""title"": ""More"" } ] } ] } }");
            var spec = Entry.SpecFor(schema, null);
            Entry.Prepare(spec, schema);
            Assert.Contains(spec.Problems, p => p.Contains("'about' declares tabs"));
            PageSpec about = spec.Pages.Single(p => p.Id == "about");
            Assert.Empty(about.Tabs);
            PageContext ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), new QuietLog(), null);
            Assert.Contains(Find<System.Windows.Controls.Image>(about.Build(ctx)), i => AutomationProperties.GetName(i) == StandardPages.WatermarkName);
        });

        [Fact]
        public void Without_sections_the_projects_links_stand_alone_and_each_address_once() => Sta(() =>
        {
            PageContext ctx = Context(@"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""a"", ""default"": 1 } ],
                ""window"": { ""title"": ""Demo"", ""releases"": ""someone/demo"",
                    ""about"": { ""streamerBotLink"": false, ""links"": [ { ""text"": ""Repository"", ""url"": ""https://github.com/someone/demo/"" }, { ""text"": ""Shop"", ""url"": ""https://example.com/shop"" } ] } } }");
            var page = StandardPages.BuildAbout(ctx);
            Assert.DoesNotContain(Find<Grid>(page), g => g.Children.OfType<StackPanel>().Count() == 2);
            var urls = Find<Hyperlink>(page).Select(l => l.ToolTip as string).ToList();
            Assert.Single(urls, u => u.TrimEnd('/') == "https://github.com/someone/demo");
            Assert.Contains("https://example.com/shop", urls);
            Assert.DoesNotContain("https://streamer.bot", urls);
            Assert.Contains("https://aaskjer.github.io/projects/uiframework/", urls);
        });
    }
}
