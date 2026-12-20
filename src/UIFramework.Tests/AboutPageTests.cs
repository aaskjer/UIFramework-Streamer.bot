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
