using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.8.0: a name list whose options name what a name belongs to (<c>"twitch|Twitch"</c>) has a dropdown
    /// before its box, on one line with it whatever the list holds, and stores <c>twitch:alice</c>.</summary>
    public class NamePrefixesTests
    {
        private static void Sta(Action body)
        {
            Exception failure = null;
            var thread = new Thread(() => { try { body(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) throw failure;
        }

        private static NamePrefixes Platforms(params string[] options) =>
            NamePrefixes.From((options.Length > 0 ? options : new[] { "twitch|Twitch", "youtube|YouTube", "kick|Kick" }).Select(o => SettingOption.Parse(o)));

        private static IEnumerable<T> Find<T>(object node) where T : class
        {
            if (node is T hit) yield return hit;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Find<T>(child))
                        yield return found;
        }

        private sealed class NameField : IDisposable
        {
            public readonly FrameworkElement Element;
            public readonly TextBox Input, Store;
            public readonly ComboBox Combo;
            private readonly Window _window;

            public NameField(string stored = "", string options = @"[ ""twitch|Twitch"", ""youtube|YouTube"", ""kick|Kick"" ]", string kind = "namelist")
            {
                var schema = UIFramework.Schema.Parse(@"{ ""host"": ""demo"", ""version"": ""v1"", ""settings"": [
                    { ""key"": ""admins"", ""default"": """", ""kind"": """ + kind + @""", ""label"": ""Also allowed"", ""options"": " + options + " } ] }");
                var spec = Entry.SpecFor(schema, Path.GetTempFileName());
                spec.Language = "en";
                Entry.Prepare(spec, schema);
                Assert.Empty(spec.Problems);
                var ctx = Entry.ContextFor(spec, new JObject { ["admins"] = stored }, new WindowParts(), null, null);
                Element = SchemaPage.Render(ctx, spec.ResolvedSettings.First(s => s.Key == "admins"));
                Input = Find<TextBox>(Element).Single(b => !(b.Tag is FieldTag));
                Store = Find<TextBox>(Element).Single(b => b.Tag is FieldTag);
                Combo = Find<ComboBox>(Element).SingleOrDefault();
                _window = new Window { Width = 500, Height = 300, Content = Element, ShowInTaskbar = false, ShowActivated = false, Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual };
                _window.Show();
            }

            public void Add(string text)
            {
                Input.Text = text;
                Input.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(Input), 0, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
                Element.UpdateLayout();
            }

            public Rect Place(FrameworkElement part) => part.TransformToAncestor(Element).TransformBounds(new Rect(part.RenderSize));
            public bool Shows(string text) => Find<TextBlock>(Element).Any(t => t.Text == text);
            public void Dispose() => _window.Close();
        }

        [Fact]
        public void Options_of_several_characters_name_prefixes()
        {
            Assert.Equal(new[] { "Twitch", "YouTube", "Kick" }, Platforms().Labels);
            Assert.Equal(new[] { "steam" }, Platforms("steam").Labels);
            Assert.Null(NamePrefixes.From(null));
            Assert.Null(Platforms(",|Comma"));                      // a symbol
            Assert.Null(Platforms("twitch|Twitch", ",|Comma"));     // not both in one list
            Assert.Null(Platforms("a:b|Colon"));
        }

        [Theory]
        [InlineData("alice", 0, "twitch:alice")]
        [InlineData(" @alice ", 2, "kick:alice")]
        [InlineData("kick:bob", 0, "kick:bob")]                     // typed with a prefix: that one
        [InlineData("KICK: @bob", 0, "kick:bob")]
        [InlineData("discord:bob", 1, "youtube:discord:bob")]       // no prefix of this list: part of the name
        [InlineData("alice", -1, "twitch:alice")]
        [InlineData("kick:", 0, null)]
        [InlineData(" @ ", 0, null)]
        public void A_name_is_stored_with_its_prefix(string typed, int picked, string stored) => Assert.Equal(stored, Platforms().Stored(typed, picked));

        [Fact]
        public void The_dropdown_gives_the_next_name_its_prefix() => Sta(() =>
        {
            using (var field = new NameField())
            {
                field.Add("@alice");
                field.Combo.SelectedIndex = 2;
                Assert.Equal("twitch:alice", field.Store.Text);     // what is in the list stays
                field.Add("alice");
                field.Add("ALICE");                                 // there already
                field.Add("bob; carl");
                Assert.Equal("twitch:alice,kick:alice,kick:bob,kick:carl", field.Store.Text);
                Assert.True(field.Shows("Twitch: alice"));
                Assert.True(field.Shows("Kick: alice"));
                Assert.Equal("", field.Input.Text);
            }
        });

        [Fact]
        public void The_dropdown_stands_before_the_box_on_one_line_whatever_the_list_holds() => Sta(() =>
        {
            foreach (string stored in new[] { "", "twitch:alice", "youtube:UCabcdefghijklmnopqrstuv,youtube:UCbbcdefghijklmnopqrstuv,twitch:alice,kick:bob,kick:carl" })
                using (var field = new NameField(stored))
                {
                    Rect combo = field.Place(field.Combo), input = field.Place(field.Input);
                    Assert.Equal(combo.Top, input.Top, 1);
                    Assert.Equal(combo.Height, input.Height, 1);
                    Assert.True(combo.Right < input.Left);
                    foreach (TextBlock chip in Find<TextBlock>(field.Element).Where(t => t.Text.Contains(": ")))
                        Assert.True(field.Place(chip).Top > input.Bottom);
                }
        });

        [Fact]
        public void The_box_of_a_plain_list_stays_put_and_its_names_stand_under_it() => Sta(() =>
        {
            using (var field = new NameField("", "[]"))
            {
                field.Element.UpdateLayout();
                Rect before = field.Place(field.Input);
                foreach (string name in new[] { "alice", "a_rather_long_viewer_name_1", "a_rather_long_viewer_name_2", "a_rather_long_viewer_name_3" })
                    field.Add(name);
                Assert.Equal(before, field.Place(field.Input));
                Assert.All(Find<TextBlock>(field.Element).Where(t => t.Text.Contains("alice") || t.Text.Contains("viewer_name")), t => Assert.True(field.Place(t).Top > before.Bottom));
            }
        });

        [Fact]
        public void A_group_list_takes_the_dropdown_too() => Sta(() =>
        {
            using (var field = new NameField("", kind: "grouplist"))
            {
                field.Combo.SelectedIndex = 1;
                field.Add("Bots");
                Assert.Equal("youtube:Bots", field.Store.Text);
            }
            // Taken for YouTube, it is still offered for Kick.
            Assert.Equal("Bots", Platforms().Chosen("youtube:Bots,Mods,kick:VIPs", 1));
            Assert.Equal("VIPs", Platforms().Chosen("youtube:Bots,Mods,kick:VIPs", 2));
        });

        [Fact]
        public void A_stored_name_without_a_prefix_stays_as_it_is() => Sta(() =>
        {
            using (var field = new NameField("olduser"))
            {
                Assert.True(field.Shows("olduser"));
                field.Add("bob");
                Assert.Equal("olduser,twitch:bob", field.Store.Text);
            }
        });

        [Fact]
        public void A_list_without_such_options_has_no_dropdown() => Sta(() =>
        {
            foreach (string options in new[] { "[]", @"[ "",|Comma"" ]" })
                using (var field = new NameField("", options))
                {
                    Assert.Null(field.Combo);
                    field.Add("alice");
                    Assert.Equal("alice", field.Store.Text);
                }
        });
    }
}
