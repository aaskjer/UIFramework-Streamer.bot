using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>Sections a project puts into another one (<c>inside</c>): one heading over them, as the customise mode makes
    /// one of the user's own, and the user's layout has the last word.</summary>
    public class SectionsInsideTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
            Text.Use(Conventions.Default.Lang);
            foreach (var folder in _folders)
                try { Directory.Delete(folder, true); } catch (Exception) { }
        }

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

        private const string Inside = @"{ ""name"": ""Filter"", ""page"": ""p"", ""row"": ""board"", ""inside"": ""Scoreboard"" },
            { ""name"": ""Monthly reset"", ""page"": ""p"", ""row"": ""board"", ""inside"": ""Scoreboard"" }";

        /// <summary>A page with the sections Mode, Filter, Monthly reset and Notices, one with tabs, and a third.</summary>
        private static string Json(string sections = Inside, string showWhen = null, string more = "") => @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""m1"", ""default"": true, ""page"": ""p"", ""section"": ""Mode"" },
            { ""key"": ""f1"", ""default"": """", ""page"": ""p"", ""section"": ""Filter"" WHEN }, { ""key"": ""f2"", ""default"": """", ""page"": ""p"", ""section"": ""Filter"" WHEN },
            { ""key"": ""r1"", ""default"": """", ""page"": ""p"", ""section"": ""Monthly reset"" WHEN }, { ""key"": ""n1"", ""default"": """", ""page"": ""p"", ""section"": ""Notices"" },
            { ""key"": ""x1"", ""default"": """", ""page"": ""t"", ""tab"": ""x"", ""section"": ""Filter"" }, { ""key"": ""y1"", ""default"": """", ""page"": ""t"", ""tab"": ""y"", ""section"": ""Filter"" },
            { ""key"": ""q1"", ""default"": """", ""page"": ""q"", ""section"": ""Q"" } MORE ],
            ""window"": { ""title"": ""Demo"", ""sections"": [ SECTIONS ], ""pages"": [ { ""id"": ""p"", ""title"": ""P"" }, { ""id"": ""q"", ""title"": ""Q"" },
              { ""id"": ""t"", ""title"": ""T"", ""tabs"": [ { ""id"": ""x"", ""title"": ""X"" }, { ""id"": ""y"", ""title"": ""Y"" } ] } ] } }"
            .Replace("WHEN", showWhen == null ? "" : @", ""showWhen"": """ + showWhen + @"""").Replace("SECTIONS", sections).Replace("MORE", more);

        private const string Declared = "Mode[m1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]} ; Notices[n1]";

        private WindowSpec Window(out Schema schema, string layout = null, bool customizing = true, string json = null)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "inside-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            schema = Schema.Parse(json ?? Json());
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            spec.Customizing = customizing;
            if (layout != null)
            {
                string file = new LayoutFile(Path.Combine(root, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, layout);
            }
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static PageContext Context(WindowSpec spec) => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);

        private static void Again(WindowSpec spec, Schema schema, bool? customizing = null)
        {
            spec.Layout.Save();
            spec.Layout = null;
            spec.Customizing = customizing ?? spec.Customizing;
            Entry.Prepare(spec, schema);
        }

        /// <summary>A page's sections with what is in them: "Mode[m1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}".</summary>
        private static string Shape(WindowSpec spec, string page = "p", string tab = null)
        {
            var runs = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == page && s.TabId == tab && (spec.Customizing || !s.Hidden)).OrderBy(s => s.Order));
            string Of(string holder) => string.Join(" ; ", runs.Where(r => r.In == holder).GroupBy(r => r.Line).Select(l => string.Join(" | ", l.Select(r =>
                (r.Title ?? "-") + "[" + string.Join(" ", r.Fields.Where(f => f.Key[0] != '~').Select(f => f.Key)) + "]" + (r.Added && runs.Any(o => o.In == r.Id) ? "{" + Of(r.Id) + "}" : "")))));
            return Of(null);
        }

        private static FrameworkElement Page(WindowSpec spec, string id = "p") => (FrameworkElement)spec.Pages.First(p => p.Id == id).Build(Context(spec));

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            foreach (object child in LogicalTreeHelper.GetChildren(root))
                if (child is DependencyObject next)
                    foreach (T found in In<T>(next))
                        yield return found;
        }

        private static readonly string[] Headings = { "Mode", "Scoreboard", "Filter", "Monthly reset", "Notices" };

        private static List<string> Shown(FrameworkElement page) => In<TextBlock>(page).Select(t => t.Text).Where(Headings.Contains).ToList();

        private static void Do(WindowSpec spec, Schema schema, Func<PageContext, bool> move, string shape)
        {
            Assert.True(move(Context(spec)));
            Again(spec, schema);
            Assert.Equal(shape, Shape(spec));
        }

        [Fact]
        public void A_declared_section_around_others_shows_as_one_of_the_users_own_does() => Sta(() =>
        {
            foreach (bool customizing in new[] { true, false })
            {
                var spec = Window(out _, null, customizing);
                Assert.Equal(Declared, Shape(spec));
                FrameworkElement page = Page(spec);
                Assert.Equal(Headings, Shown(page));
                // No frame of its own in the normal window, and no place for a field in it in the mode.
                Assert.DoesNotContain(In<Border>(page), b => (b.Tag as string) == SchemaPage.BoxTag || (b.Tag as string) == "~p/Scoreboard");
                Assert.DoesNotContain(In<TextBlock>(page), t => t.Text == Text.T("cust.emptyAdded"));
                Assert.DoesNotContain(spec.Problems, p => p.Contains("Scoreboard") || p.Contains("Filter"));
                // Declared for this page only.
                Assert.Equal("Filter[x1]", Shape(spec, "t", "x"));
                // Nothing is written for it.
                Assert.Equal(0, spec.Layout.ChangeCount);
            }
        });

        [Fact]
        public void Nothing_of_it_shows_while_nothing_in_it_does() => Sta(() =>
        {
            double Height(string sections, bool on)
            {
                var spec = Window(out _, null, false, Json(sections, "m1"));
                PageContext ctx = Entry.ContextFor(spec, new JObject { ["m1"] = on }, new WindowParts(), new QuietLog(), null);
                var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
                foreach (Action wire in ctx.AfterBuild.ToList())
                    wire();
                var content = (FrameworkElement)In<ScrollViewer>(page).First().Content;
                content.Measure(new Size(800, double.PositiveInfinity));
                return content.DesiredSize.Height;
            }
            string beside = Inside.Replace(@", ""inside"": ""Scoreboard""", "");
            Assert.Equal(Height(beside, false), Height(Inside, false), 1);
            Assert.True(Height(Inside, true) > Height(beside, true) + 10);
            // Hidden by the user, all of them.
            var hidden = Window(out _, @"{ ""fields"": { ""f1"": { ""hidden"": true }, ""f2"": { ""hidden"": true }, ""r1"": { ""hidden"": true } } }", false);
            Assert.Equal("Mode[m1] ; Notices[n1]", Shape(hidden));
            Assert.Equal(new[] { "Mode", "Notices" }, Shown(Page(hidden)));
        });

        [Theory]
        [InlineData(@"""Scoreboard"": { ""added"": true, ""order"": 1 }, ""Filter"": { ""in"": ""Scoreboard"", ""row"": ""row-f1"" }, ""Monthly reset"": { ""in"": ""Scoreboard"", ""row"": ""row-f1"" }", Declared)]
        [InlineData(@"""Scoreboard"": { ""added"": true, ""order"": 1 }", Declared)]
        [InlineData(@"""Scoreboard"": { ""added"": true, ""order"": 5000 }, ""Filter"": { ""in"": ""Scoreboard"" }", "Mode[m1] ; Notices[n1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}")]
        // Each where the user has it.
        [InlineData(@"""Filter"": { ""in"": """" }", "Mode[m1] ; Filter[f1 f2] ; Scoreboard[]{Monthly reset[r1]} ; Notices[n1]")]
        [InlineData(@"""Mine"": { ""added"": true, ""order"": 5000 }, ""Filter"": { ""in"": ""Mine"" }, ""Monthly reset"": { ""in"": ""Mine"" }", "Mode[m1] ; Notices[n1] ; Mine[]{Filter[f1 f2] | Monthly reset[r1]}")]
        [InlineData(@"""Mine"": { ""added"": true, ""order"": 1 }, ""Scoreboard"": { ""in"": ""Mine"" }", "Mode[m1] ; Mine[]{Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}} ; Notices[n1]")]
        // On a line with one that stands elsewhere, from before the project put it into another.
        [InlineData(@"""Monthly reset"": { ""row"": ""row-r1"" }, ""Notices"": { ""row"": ""row-r1"" }", "Mode[m1] ; Scoreboard[]{Filter[f1 f2]} ; Monthly reset[r1] | Notices[n1]")]
        // Pinned to an end of the page, from before too.
        [InlineData(@"""Filter"": { ""pin"": ""bottom"" }", "Mode[m1] ; Scoreboard[]{Monthly reset[r1]} ; Notices[n1] ; Filter[f1 f2]")]
        [InlineData(@"""Filter"": { ""row"": ""row-f1"" }, ""Monthly reset"": { ""row"": ""row-f1"", ""pin"": ""bottom"" }", "Mode[m1] ; Notices[n1] ; Filter[f1 f2] | Monthly reset[r1]")]
        [InlineData(@"""Filter"": { ""pin"": ""here"", ""in"": ""Scoreboard"" }", "Mode[m1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]} ; Notices[n1]")]
        public void The_users_layout_wins_and_shows_no_second_one(string sections, string shape) => Sta(() =>
        {
            foreach (bool customizing in new[] { true, false })
            {
                var spec = Window(out _, @"{ ""sections"": { ""p"": { " + sections + " } } }", customizing);
                Assert.Equal(shape, Shape(spec));
                Assert.Equal(shape.Contains("Scoreboard") ? 1 : 0, Shown(Page(spec)).Count(t => t == "Scoreboard"));
            }
        });

        [Fact]
        public void It_is_arranged_like_one_of_the_users_own_and_a_reset_brings_the_declared_one_back() => Sta(() =>
        {
            var spec = Window(out var schema);
            Do(spec, schema, c => Customize.TakeSectionOut(c, "p", "f1"), "Mode[m1] ; Scoreboard[]{Monthly reset[r1]} ; Filter[f1 f2] ; Notices[n1]");
            Assert.Equal("", spec.Layout.SectionOf("p", "Filter").In);
            // Back in, the file has nothing left to say about it.
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "f1", "~p/Scoreboard"), "Mode[m1] ; Scoreboard[]{Monthly reset[r1] ; Filter[f1 f2]} ; Notices[n1]");
            Assert.Null(spec.Layout.SectionOf("p", "Filter").In);
            Do(spec, schema, c => Customize.PutSectionInto(c, "p", "n1", "~p/Scoreboard"), "Mode[m1] ; Scoreboard[]{Monthly reset[r1] ; Filter[f1 f2] ; Notices[n1]}");
            Do(spec, schema, c => Customize.StepSection(c, "p", "~p/Scoreboard", -1), "Scoreboard[]{Monthly reset[r1] ; Filter[f1 f2] ; Notices[n1]} ; Mode[m1]");
            Again(spec, schema, false);
            Assert.Equal("Scoreboard[]{Monthly reset[r1] ; Filter[f1 f2] ; Notices[n1]} ; Mode[m1]", Shape(spec));
            Again(spec, schema, true);
            // Without anything in it, it is gone, as any section a project declares.
            foreach (string head in new[] { "r1", "f1", "n1" })
            {
                Assert.True(Customize.TakeSectionOut(Context(spec), "p", head));
                Again(spec, schema);
            }
            Assert.DoesNotContain("Scoreboard", Shape(spec));
            Assert.DoesNotContain(spec.ResolvedSettings, s => s.Key[0] == '~');
            spec.Layout.ResetLayout();
            Again(spec, schema);
            Assert.Equal(Declared, Shape(spec));
        });

        [Fact]
        public void Its_menu_resets_it_and_deletes_only_one_of_the_users_own() => Sta(() =>
        {
            var spec = Window(out var schema);
            List<MenuItem> Entries(string key) => In<FrameworkElement>(Page(spec)).Where(e => e.ContextMenu != null)
                .SelectMany(e => e.ContextMenu.Items.OfType<MenuItem>()).Where(i => (i.Header as string) == Text.T(key)).ToList();
            Assert.Empty(Entries("cust.deleteSection"));
            Assert.Equal(5, Entries("cust.resetSection").Count);
            Assert.All(Entries("cust.resetSection"), i => Assert.False(i.IsEnabled));
            // The frame is the user's to turn on, as with one of their own.
            MenuItem frame = Assert.Single(Entries("cust.frame"));
            frame.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, frame));
            Again(spec, schema, false);
            Border box = In<Border>(Page(spec)).Single(b => (b.Tag as string) == SchemaPage.BoxTag);
            Assert.Equal(new[] { "Scoreboard", "Filter", "Monthly reset" }, Shown(box));
            Again(spec, schema, true);
            MenuItem reset = Assert.Single(Entries("cust.resetSection"), i => i.IsEnabled);
            reset.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, reset));
            Assert.Null(spec.Layout.SectionOf("p", "Scoreboard"));
            Assert.False(Customize.DeleteSection(Context(spec), "p", "~p/Scoreboard"));
        });

        [Fact]
        public void It_moves_to_another_page_with_all_that_is_in_it_and_back() => Sta(() =>
        {
            foreach (string page in new[] { @"""page"": ""p"", ", "" })
            {
                var spec = Window(out var schema, json: Json(Inside.Replace(@"""page"": ""p"", ", page)));
                Assert.Equal(Declared, Shape(spec));
                Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "~p/Scoreboard", "q"));
                Again(spec, schema);
                Assert.Equal("Mode[m1] ; Notices[n1]", Shape(spec));
                Assert.Equal("Q[q1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}", Shape(spec, "q"));
                Assert.True(Customize.MoveSectionToPage(Context(spec), "q", "~q/Scoreboard", "p"));
                Again(spec, schema);
                Assert.Equal("Mode[m1] ; Notices[n1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}", Shape(spec));
                // Still the project's: nothing says it is the user's.
                Assert.False(spec.Layout.SectionOf("p", "Scoreboard").Added);
                // One of them alone stands on the page it goes to.
                Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "f1", "q"));
                Again(spec, schema);
                Assert.Equal("Q[q1] ; Filter[f1 f2]", Shape(spec, "q"));
                Assert.Equal("Mode[m1] ; Notices[n1] ; Scoreboard[]{Monthly reset[r1]}", Shape(spec));
            }
        });

        [Fact]
        public void One_with_fields_of_its_own_shows_them_above_what_is_in_it() => Sta(() =>
        {
            string json = Json(Inside + @", { ""name"": ""Mode"", ""page"": ""p"", ""inside"": ""Scoreboard"" }", more: @", { ""key"": ""s1"", ""default"": """", ""page"": ""p"", ""section"": ""Scoreboard"" }");
            foreach (bool customizing in new[] { true, false })
                Assert.Equal("Scoreboard[s1]{Mode[m1] ; Filter[f1 f2] | Monthly reset[r1]} ; Notices[n1]", Shape(Window(out _, null, customizing, json)));
            // A field of it on another page begins a section there as the project's, not as one of the user's.
            var spec = Window(out var schema, json: json);
            typeof(Customize).GetMethod("MoveToPage", BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public).Invoke(null, new object[] { Context(spec), ((IEnumerable<Setting>)spec.ResolvedSettings).First(s => s.Key == "s1"), "q", null });
            Again(spec, schema);
            Assert.Equal("Q[q1] ; Scoreboard[s1]", Shape(spec, "q"));
            Assert.Null(spec.Layout.SectionOf("q", "Scoreboard"));
            Assert.Equal("Scoreboard[]{Mode[m1] ; Filter[f1 f2] | Monthly reset[r1]} ; Notices[n1]", Shape(spec));
        });

        [Fact]
        public void A_heading_without_a_field_takes_what_a_section_can_be_given() => Sta(() =>
        {
            const string around = @", { ""name"": ""Scoreboard"", ""page"": ""p"", ""title"": ""Top list"", ""titleWhen"": ""m1"", ""style"": ""italic"", ""pin"": ""top"", ""keepFields"": true }";
            var spec = Window(out _, null, false, Json(Inside + around));
            Assert.Empty(spec.Problems);
            Assert.Equal("Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]} ; Mode[m1] ; Notices[n1]", Shape(spec));
            PageContext ctx = Entry.ContextFor(spec, new JObject { ["m1"] = true }, new WindowParts(), new QuietLog(), null);
            var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
            foreach (Action wire in ctx.AfterBuild.ToList())
                wire();
            TextBlock heading = In<TextBlock>(page).Single(t => t.Text == "Top list");
            Assert.Equal(FontStyles.Italic, heading.FontStyle);
            Assert.DoesNotContain("Scoreboard", Shown(page));
        });

        [Fact]
        public void It_is_told_by_the_tab_and_translated() => Sta(() =>
        {
            string json = Json(Inside + @", { ""name"": ""Filter"", ""page"": ""t"", ""tab"": ""y"", ""inside"": ""Scoreboard"" }")
                .Replace(@"""window"": {", @"""lang"": { ""de"": { ""sections"": { ""Scoreboard"": ""Bestenliste"", ""Filter"": ""Auswahl"" } } }, ""window"": {");
            var spec = Window(out _, @"{ ""language"": ""de"" }", json: json);
            Assert.Equal("Mode[m1] ; Bestenliste[]{Auswahl[f1 f2] | Monthly reset[r1]} ; Notices[n1]".Replace("Monthly reset", Title(spec, "r1")).Replace("Mode[", Title(spec, "m1") + "[").Replace("Notices", Title(spec, "n1")), Shape(spec));
            Assert.Equal("Auswahl[x1]", Shape(spec, "t", "x"));
            Assert.Equal("Bestenliste[]{Auswahl[y1]}", Shape(spec, "t", "y"));
        });

        [Fact]
        public void A_field_that_names_no_section_stays_in_the_one_it_is_declared_behind() => Sta(() =>
        {
            const string json = @"{ ""host"": ""demo"", ""settings"": [ { ""key"": ""h1"", ""default"": """", ""page"": ""p"" }, { ""key"": ""m1"", ""default"": """", ""page"": ""p"", ""section"": ""Mode"" },
                { ""key"": ""f1"", ""default"": """", ""page"": ""p"", ""section"": ""Filter"" }, { ""key"": ""f2"", ""default"": """", ""page"": ""p"" }, { ""key"": ""s1"", ""default"": """", ""page"": ""p"", ""section"": ""Scoreboard"" },
                { ""key"": ""s2"", ""default"": """", ""page"": ""p"" }, { ""key"": ""n1"", ""default"": """", ""page"": ""p"", ""section"": ""Notices"" }, { ""key"": ""n2"", ""default"": """", ""page"": ""p"" } ],
                ""window"": { ""title"": ""Demo"", ""sections"": [ { ""name"": ""Filter"", ""inside"": ""Scoreboard"" } ], ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }";
            foreach (bool customizing in new[] { true, false })
                Assert.Equal("-[h1] ; Mode[m1] ; Scoreboard[s1 s2]{Filter[f1 f2]} ; Notices[n1 n2]", Shape(Window(out _, null, customizing, json)));
            // Moved about, each stays where it is.
            var spec = Window(out var schema, json: json);
            Do(spec, schema, c => Customize.TakeSectionOut(c, "p", "f1"), "-[h1] ; Mode[m1] ; Scoreboard[s1 s2] ; Filter[f1 f2] ; Notices[n1 n2]");
        });

        [Fact]
        public void A_pin_in_it_stays_in_it_and_a_pinned_one_stays_and_takes_sections_when_empty() => Sta(() =>
        {
            var spec = Window(out var schema);
            Do(spec, schema, c => Customize.PinSection(c, "p", "f1", "here"), Declared);
            Assert.Equal("Scoreboard", spec.Layout.SectionOf("p", "Filter").In);
            Do(spec, schema, c => Customize.PinSection(c, "p", "f1", null), Declared);

            spec = Window(out schema, json: Json(Inside + @", { ""name"": ""Scoreboard"", ""page"": ""p"", ""pin"": ""top"" }"));
            Assert.Equal("Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]} ; Mode[m1] ; Notices[n1]", Shape(spec));
            Assert.True(Customize.TakeSectionOut(Context(spec), "p", "f1"));
            Again(spec, schema);
            Assert.True(Customize.TakeSectionOut(Context(spec), "p", "r1"));
            Again(spec, schema);
            Assert.StartsWith("Scoreboard[] ; ", Shape(spec));
            // On no other page.
            Assert.DoesNotContain("Scoreboard", Shape(spec, "q") + Shape(spec, "t", "x"));
            Assert.True(Customize.PutSectionInto(Context(spec), "p", "f1", "~p/Scoreboard"));
            Again(spec, schema);
            Assert.StartsWith("Scoreboard[]{Filter[f1 f2]} ; ", Shape(spec));
        });

        [Fact]
        public void A_page_that_gets_tabs_keeps_what_the_user_gave_it() => Sta(() =>
        {
            // The file is from before the page had tabs; Filter is on the second one now.
            const string layout = @"{ ""sections"": { ""t"": { ""Mine"": { ""added"": true, ""order"": 1 }, ""Scoreboard"": { ""in"": ""Mine"", ""frame"": true, ""title"": ""Best"" } } } }";
            string json = Json(@"{ ""name"": ""Filter"", ""page"": ""t"", ""tab"": ""y"", ""inside"": ""Scoreboard"" }");
            var spec = Window(out var schema, layout, json: json);
            Assert.Equal("Mine[]{Best[]{Filter[y1]}}", Shape(spec, "t", "y"));
            Assert.Equal("Filter[x1]", Shape(spec, "t", "x"));
            Assert.True(spec.Layout.SectionOf("t", "y", "Scoreboard").Frame);
            Assert.Null(spec.Layout.SectionOf("t", "Scoreboard"));
            Again(spec, schema, false);
            Assert.Equal("Mine[]{Best[]{Filter[y1]}}", Shape(spec, "t", "y"));
        });

        [Fact]
        public void Moved_to_where_there_is_one_already_the_two_are_one() => Sta(() =>
        {
            var spec = Window(out var schema, json: Json(@"{ ""name"": ""Filter"", ""inside"": ""Scoreboard"" }, { ""name"": ""Mode"", ""page"": ""p"", ""inside"": ""Scoreboard"" }"));
            Assert.Equal("Scoreboard[]{Filter[x1]}", Shape(spec, "t", "x"));
            Assert.Equal("Scoreboard[]{Mode[m1] ; Filter[f1 f2]} ; Monthly reset[r1] ; Notices[n1]", Shape(spec));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "~p/Scoreboard", "t", "x"));
            Again(spec, schema);
            Assert.Equal("Scoreboard[]{Filter[x1 f1 f2] ; Mode[m1]}", Shape(spec, "t", "x"));
            Assert.Equal("Monthly reset[r1] ; Notices[n1]", Shape(spec));

            // One of the user's own by that name, too, to the page that declares it.
            spec = Window(out schema, @"{ ""sections"": { ""q"": { ""Scoreboard"": { ""added"": true, ""order"": 0 }, ""Q"": { ""in"": ""Scoreboard"" } } } }");
            Assert.Equal("Scoreboard[]{Q[q1]}", Shape(spec, "q"));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "q", "~q/Scoreboard", "p"));
            Again(spec, schema);
            Assert.Equal("Mode[m1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1] ; Q[q1]} ; Notices[n1]", Shape(spec));
        });

        [Fact]
        public void On_another_page_it_has_a_line_of_its_own_whatever_row_is_declared() => Sta(() =>
        {
            var spec = Window(out var schema, json: Json(Inside + @", { ""name"": ""Scoreboard"", ""row"": ""wide"" }, { ""name"": ""Q"", ""row"": ""wide"" }"));
            Assert.True(Customize.MoveSectionToPage(Context(spec), "p", "~p/Scoreboard", "q"));
            Again(spec, schema);
            Assert.Equal("Q[q1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}", Shape(spec, "q"));
        });

        [Fact]
        public void Its_name_or_its_heading_brings_an_emptied_one_back() => Sta(() =>
        {
            string json = Json().Replace(@"""window"": {", @"""lang"": { ""de"": { ""sections"": { ""Scoreboard"": ""Topliste"" } } }, ""window"": {");
            foreach (string name in new[] { "topliste", "Scoreboard" })
            {
                var spec = Window(out var schema, @"{ ""language"": ""de"", ""sections"": { ""p"": { ""Filter"": { ""in"": """" }, ""Monthly reset"": { ""in"": """" } } } }", json: json);
                Assert.DoesNotContain("Topliste", Shape(spec));
                Assert.True(Customize.AddSection(Context(spec), "p", null, name));
                Again(spec, schema);
                Assert.Contains("; Topliste[]", Shape(spec));
                spec.Layout.ResetSection("p", "Filter");
                Again(spec, schema);
                Assert.Contains("Topliste[]{", Shape(spec));
                Assert.Single(Shape(spec).Split(' '), part => part.StartsWith("Topliste"));
                // A field put into one of that name begins the project's, not one of the user's.
                spec = Window(out schema, @"{ ""language"": ""de"", ""sections"": { ""p"": { ""Filter"": { ""in"": """" }, ""Monthly reset"": { ""in"": """" } } } }", json: json);
                Assert.True(Customize.PutInSection(Context(spec), "p", "f2", name));
                Again(spec, schema);
                Assert.Contains("Topliste[f2]", Shape(spec));
                Assert.NotEqual(true, spec.Layout.SectionOf("p", "Scoreboard")?.Added);
            }
        });

        [Fact]
        public void An_emptied_one_comes_back_where_a_field_begins_it() => Sta(() =>
        {
            var spec = Window(out var schema);
            Do(spec, schema, c => Customize.StepSection(c, "p", "~p/Scoreboard", 1), "Mode[m1] ; Notices[n1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]}");
            foreach (string head in new[] { "f1", "r1" })
            {
                Assert.True(Customize.TakeSectionOut(Context(spec), "p", head));
                Again(spec, schema);
            }
            string without = Shape(spec);
            Assert.StartsWith("Mode[m1] ; Notices[n1] ; ", without);
            Assert.DoesNotContain("Scoreboard", without);
            // Moved up, so the place it once had is not where the field is.
            Assert.True(Customize.PlaceSection(Context(spec), "p", "f1", "m1", true, false));
            Again(spec, schema);
            Assert.True(Customize.PutInSection(Context(spec), "p", "f2", "Scoreboard"));
            Again(spec, schema);
            Assert.StartsWith("Filter[f1] ; Scoreboard[f2] ; Mode[m1] ; ", Shape(spec));
            Assert.False(spec.Layout.SectionOf("p", "Scoreboard").Added);
        });

        [Fact]
        public void Pinned_it_goes_where_the_project_hides_all_in_it_and_stays_where_the_user_does() => Sta(() =>
        {
            string json = Json(Inside + @", { ""name"": ""Scoreboard"", ""page"": ""p"", ""pin"": ""top"" }");
            var spec = Window(out _, @"{ ""fields"": { ""f1"": { ""hidden"": true }, ""f2"": { ""hidden"": true }, ""r1"": { ""hidden"": true } } }", false, json);
            Assert.Equal("Scoreboard[] ; Mode[m1] ; Notices[n1]", Shape(spec));
            foreach (string key in new[] { "f1", "f2", "r1" })
                json = json.Replace(@"{ ""key"": """ + key + @""",", @"{ ""key"": """ + key + @""", ""hidden"": true,");
            Assert.Equal("Mode[m1] ; Notices[n1]", Shape(Window(out _, null, false, json)));
        });

        [Fact]
        public void A_row_left_in_the_file_takes_none_out_again() => Sta(() =>
        {
            var spec = Window(out var schema);
            // Filter on the page beside Notices, whose entry keeps that row when its field is gone.
            Assert.True(Customize.PlaceSection(Context(spec), "p", "f1", "n1", true, true));
            Again(spec, schema);
            Assert.Equal("Mode[m1] ; Scoreboard[]{Monthly reset[r1]} ; Filter[f1 f2] | Notices[n1]", Shape(spec));
            string row = spec.Layout.SectionOf("p", "Notices").Row;
            Assert.True(Customize.PlaceSection(Context(spec), "p", "f1", "r1", true, true));
            spec.Layout.SetSection("p", "Filter", "row", row);
            spec.Layout.SetSection("p", "Monthly reset", "row", row);
            spec.Layout.SetSection("p", "Notices", "row", row);
            Again(spec, schema);
            Assert.Equal("Mode[m1] ; Scoreboard[]{Filter[f1 f2] | Monthly reset[r1]} ; Notices[n1]", Shape(spec));
        });

        private static string Title(WindowSpec spec, string key) => spec.ResolvedSettings.First(s => s.Key == key).Section;

        [Theory]
        [InlineData(@"{ ""name"": ""Filter"", ""inside"": ""Filter"" }", "'Filter' stands inside itself")]
        [InlineData(@"{ ""name"": ""Filter"", ""inside"": ""Mode"" }, { ""name"": ""Mode"", ""inside"": ""Filter"" }", "'Mode' stands inside itself")]
        [InlineData(@"{ ""name"": ""Filter"", ""inside"": ""A"" }, { ""name"": ""A"", ""inside"": ""B"" }, { ""name"": ""B"", ""inside"": ""A"" }", "'A' stands inside itself")]
        [InlineData(@"{ ""name"": ""Nowhere"", ""inside"": ""Filter"" }", "'Nowhere' stands inside 'Filter', but no setting is in a section of that name")]
        [InlineData(@"{ ""name"": ""Filter"", ""page"": ""messages"", ""inside"": ""Mode"" }", "on the page 'messages', which the framework draws")]
        public void What_a_declaration_gets_wrong_is_named_and_loses_no_field(string sections, string problem) => Sta(() =>
        {
            foreach (bool customizing in new[] { true, false })
            {
                var spec = Window(out _, null, customizing, Json(sections));
                Assert.Contains(spec.Problems, p => p.Contains(problem));
                string shape = Shape(spec);
                foreach (string key in new[] { "m1", "f1", "f2", "r1", "n1" })
                    Assert.Contains(key, shape);
                Page(spec);
            }
        });

        [Fact]
        public void The_declared_layout_and_the_host_block_name_it()
        {
            JObject sections = (JObject)LayoutDefault.Of(Window(out _, customizing: false), "en")["sections"]["p"];
            Assert.Equal("Scoreboard", (string)sections["Filter"]["in"]);
            Assert.Equal("board", (string)sections["Monthly reset"]["row"]);
            Assert.NotNull(sections["Scoreboard"]);
            Assert.Null(sections["Mode"]["in"]);
            var json = new UiWindow("T").Section("Filter", page: "game", row: "board", inside: "Scoreboard").Section("Mode", page: "game").ToJson();
            Assert.Equal("Scoreboard", (string)json["sections"][0]["inside"]);
            Assert.Null(json["sections"][1]["inside"]);
        }
    }
}
