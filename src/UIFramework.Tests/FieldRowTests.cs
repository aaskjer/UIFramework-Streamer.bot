using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>Fields side by side go on more lines when the window is too narrow for them, instead of running into
    /// each other or out of the window, and come back onto one line with room again.</summary>
    public class FieldRowTests
    {
        private sealed class QuietLog : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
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

        /// <summary>A labelled field whose control needs <paramref name="least"/> pixels, as a colour box with its
        /// swatch and picker button does; its label is longer than that and may end in an ellipsis.</summary>
        private static FrameworkElement Field(double least) =>
            Ui.Labeled("A label that is longer than the field itself", new Border { Width = least, Height = 26 });

        private static void Lay(FrameworkElement row, double width)
        {
            var host = new Border { Child = row, Width = width };
            host.Measure(new Size(width, 2000));
            host.Arrange(new Rect(0, 0, width, 2000));
            host.UpdateLayout();
            host.Child = null;
        }

        [Fact]
        public void Four_fields_too_wide_for_one_line_go_two_and_two_and_back() => Sta(() =>
        {
            var cells = Enumerable.Range(0, 4).Select(_ => Field(150)).ToArray();
            var row = (FieldRow)Ui.Row(cells);
            Lay(row, 900);
            Assert.Equal(1, row.LineCount);
            Lay(row, 450);   // three would fit, but two and two keeps them even
            Assert.Equal(2, row.LineCount);
            Assert.Equal(new[] { 0, 0, 1, 1 }, cells.Select(row.LineOf).ToArray());
            Assert.All(cells, c => Assert.True(c.ActualWidth >= 150));
            // Alike cells keep one width on every line, and none runs past the row's edge.
            Assert.Single(cells.Select(c => Math.Round(c.ActualWidth)).Distinct());
            Assert.All(cells, c => Assert.True(c.TranslatePoint(new Point(c.ActualWidth, 0), row).X <= 450.5));
            Lay(row, 200);
            Assert.Equal(4, row.LineCount);
            Lay(row, 900);
            Assert.Equal(1, row.LineCount);
        });

        [Fact]
        public void A_long_label_does_not_push_a_field_onto_another_line() => Sta(() =>
        {
            var cells = Enumerable.Range(0, 3).Select(_ => Field(60)).ToArray();
            var row = (FieldRow)Ui.Row(cells);
            Lay(row, 300);
            Assert.Equal(1, row.LineCount);
        });

        [Fact]
        public void Beside_a_button_a_field_goes_on_the_next_line_where_it_no_longer_fits() => Sta(() =>
        {
            var first = Field(150);
            var second = Field(150);
            var button = new Button { Content = "Try it out", Width = 100 };
            var row = (FieldRow)Ui.Row(new[] { 1.0, 1.0, 0.0 }, first, second, button);
            Lay(row, 600);
            Assert.Equal(1, row.LineCount);
            Assert.Equal(100, button.ActualWidth, 0);
            Lay(row, 300);
            Assert.Equal(new[] { 0, 1, 1 }, new FrameworkElement[] { first, second, button }.Select(row.LineOf).ToArray());
            Assert.True(second.ActualWidth >= 150);
        });

        [Fact]
        public void A_long_value_or_paragraph_does_not_move_the_fields() => Sta(() =>
        {
            var box = new TextBox { Text = "" };
            var cells = new FrameworkElement[]
            {
                Ui.Labeled("Webhook", box),
                Ui.Labeled("Name", new TextBox { Text = "Short" }),
                new TextBlock { Text = string.Join(" ", Enumerable.Repeat("A paragraph that wraps.", 20)), TextWrapping = TextWrapping.Wrap }
            };
            var row = (FieldRow)Ui.Row(cells);
            Lay(row, 400);
            Assert.Equal(1, row.LineCount);
            // Typing a long value leaves the fields where they are: the box scrolls its text.
            box.Text = "https://discord.com/api/webhooks/123456789012345678/" + new string('x', 68);
            Lay(row, 400);
            Assert.Equal(1, row.LineCount);
        });

        /// <summary>A bot token in a masked field counted as room the field needs, so two fields of half the width
        /// stood one under the other, each over the whole line.</summary>
        [Fact]
        public void A_long_masked_value_does_not_move_the_fields() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""rows"", ""version"": ""v1.0.0"", ""settingsFile"": ""Rows/settings.json"",
                ""settings"": [
                  { ""key"": ""run"", ""default"": true, ""page"": ""p"" },
                  { ""key"": ""token"", ""default"": """", ""masked"": true, ""page"": ""p"" } ],
                ""window"": { ""title"": ""Rows"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }");
            string settings = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "UIFramework.Tests", "rows-" + Guid.NewGuid().ToString("N"), "settings.json");
            var spec = Entry.SpecFor(schema, settings);
            Entry.Prepare(spec, schema);
            foreach (Setting setting in spec.ResolvedSettings)
                setting.Half = true;
            var values = new Newtonsoft.Json.Linq.JObject { ["run"] = true, ["token"] = new string('x', 72) };
            foreach (bool customizing in new[] { false, true })
            {
                spec.Customizing = customizing;
                var ctx = Entry.ContextFor(spec, values, new WindowParts(), new QuietLog(), null);
                var page = (StackPanel)((ScrollViewer)SchemaPage.Build(ctx, spec.ResolvedSettings.ToList(), "p")).Content;
                var row = page.Children.OfType<FieldRow>().Single();
                page.Children.Remove(row);
                Lay(row, 580);
                Assert.Equal(1, row.LineCount);
            }
        });

        private static CheckBox Switch(string label) => new CheckBox
        {
            Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap },
            Template = Ui.SwitchTemplate(),
            HorizontalAlignment = HorizontalAlignment.Left
        };

        [Fact]
        public void A_switchs_long_label_wraps_and_leaves_room_for_the_one_beside_it() => Sta(() =>
        {
            var loot = Switch("Free loot, betas and in-game items");
            var demos = Switch("Popular new demos");
            var row = (FieldRow)Ui.Row(loot, demos);
            Lay(row, 700);
            Assert.Equal(1, row.LineCount);
            double oneLine = loot.ActualHeight;
            Lay(row, 380);
            Assert.Equal(1, row.LineCount);
            Assert.True(loot.ActualHeight > oneLine + 5, "the label did not wrap");
            Assert.True(loot.ActualWidth <= 186.5, "the switch is " + loot.ActualWidth + " wide");
            // Too narrow for a readable label: one under the other, over the whole line.
            Lay(row, 260);
            Assert.Equal(2, row.LineCount);
        });

        [Fact]
        public void A_switchs_longest_word_stays_whole() => Sta(() =>
        {
            var cells = new FrameworkElement[] { Switch("Benachrichtigungseinstellungen anzeigen"), Switch("Demos") };
            var row = (FieldRow)Ui.Row(cells);
            Lay(row, 340);
            Assert.Equal(2, row.LineCount);
        });

        [Fact]
        public void A_twitch_only_switch_wraps_too_and_keeps_its_pill() => Sta(() =>
        {
            var toggle = Switch("Free loot, betas and in-game items");
            Fields.TwitchOnly(toggle);
            var row = (FieldRow)Ui.Row(toggle, Switch("Popular new demos"));
            Lay(row, 520);
            Assert.Equal(1, row.LineCount);
            var pill = ((Grid)toggle.Content).Children.OfType<Border>().Single();
            Assert.True(pill.ActualWidth >= pill.DesiredSize.Width - pill.Margin.Left - pill.Margin.Right - 0.5);
            Assert.True(pill.TranslatePoint(new Point(pill.ActualWidth, 0), row).X <= 256.5);
        });

        [Fact]
        public void A_hidden_field_needs_no_room() => Sta(() =>
        {
            var cells = Enumerable.Range(0, 3).Select(_ => Field(150)).ToArray();
            var row = (FieldRow)Ui.Row(cells);
            Lay(row, 300);
            Assert.Equal(3, row.LineCount);
            foreach (var cell in cells.Skip(1)) cell.Visibility = Visibility.Collapsed;
            Lay(row, 300);
            // The hidden ones leave no gap under the one that shows.
            Assert.True(cells[0].ActualWidth >= 150);
            Assert.Equal(cells[0].DesiredSize.Height, row.DesiredSize.Height, 1);
        });

        [Fact]
        public void Fields_on_a_page_that_share_a_row_wrap_too() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""rows"", ""version"": ""v1.0.0"", ""settingsFile"": ""Rows/settings.json"",
                ""settings"": [
                  { ""key"": ""a"", ""kind"": ""colour"", ""default"": ""#9146FF"", ""page"": ""p"", ""row"": ""c"" },
                  { ""key"": ""b"", ""kind"": ""colour"", ""default"": ""#FF0000"", ""page"": ""p"", ""row"": ""c"" },
                  { ""key"": ""c"", ""kind"": ""colour"", ""default"": ""#00E701"", ""page"": ""p"", ""row"": ""c"" },
                  { ""key"": ""d"", ""kind"": ""colour"", ""default"": ""#f15f09"", ""page"": ""p"", ""row"": ""c"" } ],
                ""window"": { ""title"": ""Rows"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }");
            string settings = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "UIFramework.Tests", "rows-" + Guid.NewGuid().ToString("N"), "settings.json");
            var spec = Entry.SpecFor(schema, settings);
            Entry.Prepare(spec, schema);
            var ctx = Entry.ContextFor(spec, new Newtonsoft.Json.Linq.JObject(), new WindowParts(), new QuietLog(), null);
            var page = (StackPanel)((ScrollViewer)spec.Pages.First(p => p.Id == "p").Build(ctx)).Content;
            var row = page.Children.OfType<FieldRow>().Single();
            page.Children.Remove(row);
            Lay(row, 1000);
            Assert.Equal(1, row.LineCount);
            Lay(row, 400);
            Assert.Equal(2, row.LineCount);
        });
    }
}
