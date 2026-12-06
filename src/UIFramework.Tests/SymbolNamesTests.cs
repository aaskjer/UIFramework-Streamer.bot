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
    /// <summary>2.10.0: a name list whose options name symbols (<c>",|Comma"</c>) takes a symbol typed on its own as its
    /// name, in the window's language; a comma, a semicolon or an @ typed into the empty box is the symbol, not a
    /// separator. A name list without such options works as before.</summary>
    public class SymbolNamesTests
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

        private static readonly string RightQuote = ((char)0x2019).ToString();

        private static string Schema(string language) => @"{ ""host"": ""demo"", ""version"": ""v1"", ""settings"": [
            { ""key"": ""excludedSymbols"", ""default"": ""Apostrophe"", ""kind"": ""namelist"", ""label"": ""Symbols left out"",
              ""options"": [ "",|Comma"", ""'|Apostrophe"", """ + RightQuote + @"|Apostrophe"", "";|Semicolon"", ""@|At sign"", "".|Full stop"" ] },
            { ""key"": ""blockedUsers"", ""default"": """", ""kind"": ""namelist"" } ]"
            + (language == null ? "" : @", ""lang"": { """ + language + @""": { ""texts"": { ""Comma"": ""Komma"", ""Apostrophe"": ""Apostroph"", ""Semicolon"": ""Semikolon"", ""At sign"": ""At-Zeichen"" } } }")
            + " }";

        private static WindowSpec Prepared(string schemaJson, string language)
        {
            try
            {
                var schema = UIFramework.Schema.Parse(schemaJson);
                var spec = Entry.SpecFor(schema, Path.GetTempFileName());
                spec.Language = language;
                Entry.Prepare(spec, schema);
                return spec;
            }
            finally { Text.Use(Conventions.Default.Lang); }
        }

        /// <summary>A name list of the schema as the window builds it, shown, with its box and the store behind its chips.</summary>
        private sealed class NameField : IDisposable
        {
            public readonly FrameworkElement Element;
            public readonly TextBox Input, Store;
            private readonly Window _window;

            public NameField(WindowSpec spec, string key)
            {
                var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), null, null);
                Element = SchemaPage.Render(ctx, spec.ResolvedSettings.First(s => s.Key == key));
                var boxes = Find<TextBox>(Element).ToList();
                Input = boxes.Single(b => !(b.Tag is FieldTag));
                Store = boxes.Single(b => b.Tag is FieldTag);
                _window = new Window { Width = 500, Height = 300, Content = Element, ShowInTaskbar = false, ShowActivated = false, Left = -20000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual };
                _window.Show();
            }

            /// <summary>Types the text a key at a time: what the box does not take goes in as typed.</summary>
            public void Type(string text)
            {
                foreach (char c in text)
                {
                    var typed = new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, Input, c.ToString())) { RoutedEvent = TextCompositionManager.PreviewTextInputEvent };
                    Input.RaiseEvent(typed);
                    if (!typed.Handled) Input.Text += c;
                }
            }

            public void Enter()
            {
                var press = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(Input), 0, Key.Enter) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                Input.RaiseEvent(press);
                Assert.True(press.Handled);
            }

            public void Add(string text) { Type(text); Enter(); }

            public List<string> Chips => Find<TextBlock>(Element).Select(t => t.Text).Where(t => Fields.SplitNames(Store.Text).Contains(t)).ToList();

            public void Dispose() => _window.Close();
        }

        private static IEnumerable<T> Find<T>(object node) where T : class
        {
            if (node is T hit) yield return hit;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Find<T>(child))
                        yield return found;
        }

        [Fact]
        public void An_option_of_one_character_with_a_name_names_a_symbol()
        {
            var options = new JToken[] { ",|Comma", "'|Apostrophe", RightQuote + "|Apostrophe", ",|Other comma", "steam|Steam", "x", " |Space", "a|A, B", new JObject { ["value"] = ";", ["label"] = "Semicolon" } }
                .Select(SettingOption.Parse).ToList();
            var symbols = SymbolNames.From(options);
            Assert.Equal("Comma", symbols.Named(","));                       // the first option of a character counts
            Assert.Equal("Comma", symbols.Named(" , "));
            Assert.Equal("Apostrophe", symbols.Named(RightQuote));
            Assert.Equal("Semicolon", symbols.Named(";"));
            Assert.Null(symbols.Named("steam"));                             // a value of several characters names none
            Assert.Null(symbols.Named("x"));                                 // nor one without a name of its own
            Assert.Null(symbols.Named("a"));                                 // a comma in the name would split it when stored
            Assert.Null(symbols.Named(" "));
            Assert.Null(symbols.Named(""));
            Assert.True(symbols.Has(","));
            Assert.False(symbols.Has(" , "));
            // Several characters share a name: the name, either character and the other's name mean the same.
            Assert.True(symbols.Same("Apostrophe", RightQuote));
            Assert.True(symbols.Same("'", RightQuote));
            Assert.True(symbols.Same("comma", ","));
            Assert.False(symbols.Same("Comma", "Apostrophe"));
            Assert.True(symbols.Same("alice", "ALICE"));
            Assert.False(symbols.Same("alice", "bob"));

            Assert.Null(SymbolNames.From(new[] { "steam|Steam", "x" }.Select(o => SettingOption.Parse(o))));
            Assert.Null(SymbolNames.From(null));
        }

        [Fact]
        public void A_symbol_typed_on_its_own_goes_in_by_its_name_in_the_windows_language() => Sta(() =>
        {
            var spec = Prepared(Schema("de"), "de");
            using (var field = new NameField(spec, "excludedSymbols"))
            {
                Assert.Equal("Apostrophe", field.Store.Text);
                // A comma into the empty box is the symbol: it stays in the box, and Enter adds it by its name.
                field.Type(",");
                Assert.Equal(",", field.Input.Text);
                field.Enter();
                Assert.Equal("", field.Input.Text);
                Assert.Equal("Apostrophe,Komma", field.Store.Text);
                Assert.Contains("Komma", field.Chips);
                // A semicolon and an @ alone are symbols too, and so is any other declared character, spaces around it aside.
                field.Add(";");
                field.Add("@");
                field.Add(" . ");
                Assert.Equal("Apostrophe,Komma,Semikolon,At-Zeichen,Full stop", field.Store.Text);
                // What means a symbol the list has already is not added again: the same character, its name in either
                // language, another character of the same name.
                field.Add(",");
                field.Add("Comma");
                field.Add("'");
                field.Add(RightQuote);
                field.Add("apostroph");
                Assert.Equal("Apostrophe,Komma,Semikolon,At-Zeichen,Full stop", field.Store.Text);
                // A comma behind what is typed still separates, and a symbol among several names goes in by its name.
                field.Type("x,");
                Assert.Equal("", field.Input.Text);
                field.Add("y;:");
                Assert.Equal("Apostrophe,Komma,Semikolon,At-Zeichen,Full stop,x,y,:", field.Store.Text);
                // Leaving the box adds what is in it.
                field.Store.Text = "";
                field.Type(",");
                field.Input.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, field.Input, null) { RoutedEvent = Keyboard.LostKeyboardFocusEvent });
                Assert.Equal("Komma", field.Store.Text);
            }
            Text.Use(Conventions.Default.Lang);
        });

        [Fact]
        public void In_English_a_symbol_goes_in_by_the_name_the_project_declared() => Sta(() =>
        {
            var spec = Prepared(Schema(null), "en");
            using (var field = new NameField(spec, "excludedSymbols"))
            {
                field.Add(",");
                field.Add(RightQuote);
                Assert.Equal("Apostrophe,Comma", field.Store.Text);
            }
        });

        [Fact]
        public void A_name_list_without_symbols_separates_at_a_comma_as_before() => Sta(() =>
        {
            var spec = Prepared(Schema("de"), "de");
            using (var field = new NameField(spec, "blockedUsers"))
            {
                field.Type(",");
                Assert.Equal("", field.Input.Text);
                field.Add(";");
                field.Add("@");
                Assert.Equal("", field.Store.Text);
                field.Add("@alice; Bob");
                field.Type("ALICE,");
                Assert.Equal("alice,Bob", field.Store.Text);
            }
            Text.Use(Conventions.Default.Lang);
        });

        [Fact]
        public void Hangmans_symbols_left_out_turn_a_comma_into_Komma_in_German() => Sta(() =>
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "UIFramework.slnx")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            string schema = File.ReadAllText(Path.Combine(dir.FullName, "hosts", "hangman", "schema.json"));
            var spec = Prepared(schema, "de");
            Assert.Equal("Ausgelassene Zeichen", spec.ResolvedSettings.First(s => s.Key == "excludedSymbols").Label);
            using (var field = new NameField(spec, "excludedSymbols"))
            {
                field.Add(",");
                field.Add(RightQuote);
                Assert.Equal("Apostrophe,Komma", field.Store.Text);
            }
            Text.Use(Conventions.Default.Lang);
        });
    }
}
