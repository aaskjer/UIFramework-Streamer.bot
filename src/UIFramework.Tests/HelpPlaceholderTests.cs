using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.0.3: a placeholder a help text names ({pointsName}) stands apart from the words around it, in the
    /// code font and the accent colour, in a tooltip, a help line, a note, a list's help and a message's help. Only the
    /// look changes: the text is the same, for the search and a screen reader.</summary>
    public class HelpPlaceholderTests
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

        private static string Folder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "helpph-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }

        private static IEnumerable<object> Walk(object node)
        {
            yield return node;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Walk(child))
                        yield return found;
        }

        private static IEnumerable<Run> Runs(IEnumerable<Inline> inlines)
        {
            foreach (var inline in inlines)
                if (inline is Run run) yield return run;
                else if (inline is Span span)
                    foreach (var inner in Runs(span.Inlines)) yield return inner;
        }

        /// <summary>The placeholders a block sets apart, in order.</summary>
        private static string[] Marked(TextBlock block) =>
            Runs(block.Inlines).Where(r => r.Tag as string == Ui.PlaceholderTag).Select(r => r.Text).ToArray();

        /// <summary>What a screen reader hears of a block: its text as written, whatever runs it is made of.</summary>
        private static string Said(TextBlock block) => UIElementAutomationPeer.CreatePeerForElement(block).GetName();

        private static TextBlock TipBlock(string text) => Assert.IsType<TextBlock>(Ui.Tip(text).Content);

        [Fact]
        public void A_placeholder_in_a_tooltip_is_a_run_of_its_own() => Sta(() =>
        {
            const string help = "So heißt die Währung im Chat ({pointsName}).";
            var block = TipBlock(help);
            var runs = Runs(block.Inlines).ToArray();
            Assert.Equal(new[] { "So heißt die Währung im Chat (", "{pointsName}", ")." }, runs.Select(r => r.Text).ToArray());
            var placeholder = runs[1];
            Assert.Equal(Ui.PlaceholderTag, placeholder.Tag);
            Assert.Equal("Consolas", placeholder.FontFamily.Source);
            Assert.Equal(Theme.AccentText, ((SolidColorBrush)placeholder.Foreground).Color);
            Assert.Null(runs[0].Tag);
            Assert.Equal(Theme.TextColor, ((SolidColorBrush)runs[0].Foreground).Color);   // the rest stays as it was
            // A screen reader hears the text as written.
            Assert.Equal(help, Said(block));
        });

        [Fact]
        public void Only_placeholders_are_set_apart() => Sta(() =>
        {
            var block = TipBlock("{user} wins {jackpot}the pool{/jackpot}, %user% at 50% off and 100% sure; " +
                                 "{{escaped}}, {not one}, {}, {a-b}, %two words% and {round_2}.");
            Assert.Equal(new[] { "{user}", "{jackpot}", "{/jackpot}", "%user%", "{round_2}" }, Marked(block));
            // A text without one is a single run, as before.
            Assert.Equal(new[] { "Per hand and player." }, Runs(TipBlock("Per hand and player.").Inlines).Select(r => r.Text).ToArray());
        });

        [Fact]
        public void A_help_line_under_a_field_sets_its_placeholders_apart() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""pointsName"", ""default"": ""Coins"", ""label"": ""Currency"", ""help"": ""What {pointsName} says in chat."" } ],
                ""window"": { ""title"": ""Demo"" } }");
            var spec = Entry.SpecFor(schema, Path.Combine(Folder(), "settings.json"));
            Entry.Prepare(spec, schema);
            Text.Use(Conventions.Default.Lang);
            spec.Layout.HelpLines = true;
            var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), new QuietLog(), new NoHooks());
            var element = SchemaPage.Render(ctx, schema.Settings.Single(s => s.Key == "pointsName"));
            var line = Walk(element).OfType<TextBlock>().Single(b => b.Tag as string == SchemaPage.HelpLineTag);
            Assert.Equal(new[] { "{pointsName}" }, Marked(line));
            Assert.Equal("What {pointsName} says in chat.", Said(line));
        });

        [Fact]
        public void A_note_and_a_lists_help_set_their_placeholders_apart_and_keep_their_links() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""explain"", ""kind"": ""note"", ""help"": ""Write {user} for the viewer; see https://example.com/{id} or [the docs](https://example.com/docs)."" },
                { ""key"": ""words"", ""kind"": ""list"", ""default"": [], ""columns"": [ { ""key"": ""word"", ""label"": ""Word"" } ], ""help"": ""One {word} per row."" } ],
                ""window"": { ""title"": ""Demo"" } }");
            var spec = Entry.SpecFor(schema, Path.Combine(Folder(), "settings.json"));
            Entry.Prepare(spec, schema);
            Text.Use(Conventions.Default.Lang);
            var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), new QuietLog(), new NoHooks());

            var note = Walk(SchemaPage.Render(ctx, schema.Settings.Single(s => s.Key == "explain"))).OfType<TextBlock>().Single(b => b.Inlines.OfType<Hyperlink>().Any());
            Assert.Equal(new[] { "{user}" }, Marked(note));
            // A placeholder in an address is part of the link, which still goes where it says.
            var links = note.Inlines.OfType<Hyperlink>().ToArray();
            Assert.Equal(new[] { "https://example.com/{id}", "the docs" }, links.Select(l => string.Concat(Runs(l.Inlines).Select(r => r.Text))).ToArray());
            Assert.Equal("Write {user} for the viewer; see https://example.com/{id} or the docs.", Said(note));

            var list = Walk(SchemaPage.Render(ctx, schema.Settings.Single(s => s.Key == "words"))).OfType<TextBlock>().First(b => Said(b) == "One {word} per row.");
            Assert.Equal(new[] { "{word}" }, Marked(list));
        });

        [Fact]
        public void A_messages_help_on_the_Messages_page_sets_its_placeholders_apart() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""msgWin"", ""default"": ""{user} wins {amount}"", ""kind"": ""template"", ""group"": ""Game"", ""label"": ""Win"",
                  ""placeholders"": [ ""user"", ""amount"" ], ""help"": ""{user} is the winner, {amount} what they won."" },
                { ""key"": ""msgSpin"", ""default"": ""Go"", ""kind"": ""template"", ""group"": ""Game"", ""label"": ""Spin"", ""help"": ""After `!spin`."" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ ""messages"" ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(Folder(), "settings.json"));
            Entry.Prepare(spec, schema);
            Text.Use(Conventions.Default.Lang);
            var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), new QuietLog(), new NoHooks());
            var page = StandardPages.BuildMessages(ctx);
            var help = Walk(page).OfType<TextBlock>().Single(b => Said(b).EndsWith("what they won."));
            Assert.Equal("Game  ·  {user} is the winner, {amount} what they won.", Said(help));
            Assert.Equal(new[] { "{user}", "{amount}" }, Marked(help));
            // Another message in the same line, and back: each is heard as it reads.
            var picker = Walk(page).OfType<ComboBox>().Single(c => c.Name == "MessagePicker");
            void Pick(string key) => picker.SelectedItem = picker.Items.OfType<ComboBoxItem>().Single(i => i.Tag as string == key);
            Pick("msgSpin");
            Assert.Equal(new[] { "!spin" }, Code(help));
            Assert.Equal("Game  ·  After !spin.", Said(help));
            Pick("msgWin");
            Assert.Equal("Game  ·  {user} is the winner, {amount} what they won.", Said(help));
            // The message itself, in its box, is the text as saved.
            Assert.Equal("{user} wins {amount}", ctx.Parts.Boxes["msgWin"].Text);
        });

        // ---- Code in backticks -------------------------------------------------------------------------------

        /// <summary>The code a block sets apart, as it is written: without what holds it together.</summary>
        private static string[] Code(TextBlock block) =>
            Runs(block.Inlines).Where(r => r.Tag as string == Ui.CodeTag).Select(r => r.Text.Replace("\u2060", "").Replace('\u00A0', ' ').Trim()).ToArray();

        /// <summary>The lines a block is broken into at a width.</summary>
        private static List<string> Lines(TextBlock block, double width)
        {
            block.Measure(new Size(width, double.PositiveInfinity));
            block.Arrange(new Rect(block.DesiredSize));
            var lines = new List<string>();
            for (TextPointer at = block.ContentStart; at != null;)
            {
                TextPointer next = at.GetLineStartPosition(1);
                lines.Add(new TextRange(at, next ?? block.ContentEnd).Text.Replace("\u2060", "").Replace('\u00A0', ' ').Replace('\u2005', ' '));
                at = next;
            }
            return lines;
        }

        private static string Plain(TextBlock block) => string.Concat(Runs(block.Inlines).Where(r => r.Tag as string != Ui.CodeTag).Select(r => r.Text));

        [Fact]
        public void Text_in_backticks_is_code_without_them() => Sta(() =>
        {
            var block = TipBlock("Members add themselves with `/streamerfriends link`, {user} with `!add {user}`.");
            Assert.Equal(new[] { "/streamerfriends link", "!add {user}" }, Code(block));
            Assert.Equal(new[] { "{user}" }, Marked(block));                                          // in code it is code
            Assert.Equal("Members add themselves with , {user} with .", Plain(block));
            Assert.Equal("Members add themselves with /streamerfriends link, {user} with !add {user}.", Said(block));
            var code = Runs(block.Inlines).First(r => r.Tag as string == Ui.CodeTag);
            Assert.Equal("Consolas", code.FontFamily.Source);
            Assert.NotNull(code.Background);
            Assert.DoesNotContain(" ", code.Text);                                                     // stays on one line
        });

        [Fact]
        public void Long_code_may_break_at_its_spaces_only() => Sta(() =>
        {
            var code = Runs(TipBlock("`/streamerfriends unlink <platform> <account>`").Inlines).Single();
            Assert.Equal(3, code.Text.Count(c => c == ' '));
            Assert.Contains("/\u2060streamerfriends", code.Text);
        });

        [Fact]
        public void No_width_cuts_code_within_a_word() => Sta(() =>
        {
            foreach (string text in new[]
            {
                "Members add themselves with `/streamerfriends link` in chat.",
                "Commands: `!add`, `!remove`, `!list`, `!clear`, `!stats`, `!help me`, `!points`, `!top ten`.",
                "Viewers type `!join` `!leave` `!stats` `!points` `!top` `!help`.",
                "Mitgliederverwaltung: `/streamerfriends link`, danach `!liste` (oder `!l`)."
            })
                for (int width = 170; width <= 360; width += 19)
                {
                    List<string> lines = Lines(TipBlock(text), width);
                    Assert.True(lines.Count > 1 || width > 340, text);
                    // Each code stands whole on one line, and what follows it does not begin the next.
                    foreach (string code in Code(TipBlock(text)))
                        Assert.True(lines.Any(line => line.Contains(code)), width + ": " + string.Join("|", lines));
                    Assert.DoesNotContain(lines, line => ".,;)".IndexOf(line.TrimStart()[0]) >= 0);
                }
            // Longer code breaks, at a space.
            List<string> narrow = Lines(TipBlock("They leave with `/streamerfriends unlink <platform> <account>`."), 190);
            Assert.Contains(narrow, line => line.TrimEnd().EndsWith("unlink") || line.TrimEnd().EndsWith("<platform>"));
            Assert.All(new[] { "/streamerfriends", "unlink", "<platform>", "<account>" }, word => Assert.Contains(narrow, line => line.Contains(word)));
        });

        [Fact]
        public void A_backtick_without_a_second_one_stays() => Sta(() =>
        {
            foreach (string text in new[] { "From List`1[A] to List`1[B].", "One ` alone.", "Two `` side by side.", "Nothing but ` ` a blank.", "One `here\nand one` there." })
            {
                var block = TipBlock(text);
                Assert.Empty(Code(block));
                Assert.Equal(text, string.Concat(Runs(block.Inlines).Select(r => r.Text)));
                Assert.Equal(text, Said(block));
            }
        });

        [Fact]
        public void Code_and_links_in_a_note_do_not_cut_each_other() => Sta(() =>
        {
            var note = Ui.NoteWithLinks("`curl https://example.com/a` or https://example.com/b or [the `/help` page](https://example.com/c).", url => { });
            Assert.Equal(new[] { "curl https://example.com/a", "/help" }, Code(note));
            Assert.Equal(new[] { "https://example.com/b", "https://example.com/c" }, note.Inlines.OfType<Hyperlink>().Select(l => (string)l.ToolTip).ToArray());
            Assert.Equal("curl https://example.com/a or https://example.com/b or the /help page.", Said(note));

            var about = Ui.TextWithLinks("Type `!bet` in chat.", url => { });
            Assert.Equal(new[] { "!bet" }, Code(about));
            Assert.Equal("Type !bet in chat.", Said(about));
        });

        [Fact]
        public void A_note_that_stands_out_shows_code_in_its_heading_too() => Sta(() =>
        {
            var said = Walk(Ui.PageNote("\U0001F4A1 About `/link`\nType `/link` once.", url => { })).OfType<TextBlock>().Single(b => Code(b).Length > 0);
            Assert.Equal(new[] { "/link", "/link" }, Code(said));
            Assert.Equal("About /link\nType /link once.", Said(said));
        });

        [Fact]
        public void The_Help_page_shows_code_in_its_lines() => Sta(() =>
        {
            Assert.Equal(new[] { "!deal" }, Code(Ui.CommandRow("!bet", "Places a bet, as `!deal` does.")));
            Assert.Equal("!bet  Places a bet, as !deal does.", Said(Ui.CommandRow("!bet", "Places a bet, as `!deal` does.")));
        });

        [Fact]
        public void The_search_finds_a_help_text_across_its_code() => Sta(() =>
        {
            var entries = new List<SearchEntry> { new SearchEntry { Key = "a", Title = "Lists", Help = "Join with `/friends link`, today." }, new SearchEntry { Key = "b", Title = "Other", Help = "Nothing." } };
            Assert.Equal(new[] { "a" }, SearchIndex.Find(entries, "with /friends link, today").Select(e => e.Key).ToArray());
        });

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }
    }
}
