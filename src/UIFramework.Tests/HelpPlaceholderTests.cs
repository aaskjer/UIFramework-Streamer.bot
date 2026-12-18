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
                  ""placeholders"": [ ""user"", ""amount"" ], ""help"": ""{user} is the winner, {amount} what they won."" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ ""messages"" ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(Folder(), "settings.json"));
            Entry.Prepare(spec, schema);
            Text.Use(Conventions.Default.Lang);
            var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), new QuietLog(), new NoHooks());
            var page = StandardPages.BuildMessages(ctx);
            var help = Walk(page).OfType<TextBlock>().Single(b => Said(b).EndsWith("what they won."));
            Assert.Equal("Game  ·  {user} is the winner, {amount} what they won.", Said(help));
            Assert.Equal(new[] { "{user}", "{amount}" }, Marked(help));
            // The message itself, in its box, is the text as saved.
            Assert.Equal("{user} wins {amount}", ctx.Parts.Boxes["msgWin"].Text);
        });

        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }
    }
}
