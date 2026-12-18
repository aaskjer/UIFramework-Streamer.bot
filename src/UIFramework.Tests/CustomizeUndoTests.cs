using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.2.0: Ctrl+Z and the bar's undo take back the customise mode's last change, the layout file and a
    /// language of the user's own with it.</summary>
    public class CustomizeUndoTests : IDisposable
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

        private const string SchemaJson = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""g1"", ""default"": ""x"", ""page"": ""general"", ""section"": ""General"" },
            { ""key"": ""k1"", ""default"": """", ""page"": ""general"", ""section"": ""SteamGrid DB"" },
            { ""key"": ""k2"", ""default"": """", ""page"": ""general"", ""section"": ""SteamGrid DB"" },
            { ""key"": ""g2"", ""default"": ""x"", ""page"": ""general"", ""section"": ""Other"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""general"", ""title"": ""General"" } ],
              ""sections"": [ { ""name"": ""SteamGrid DB"", ""keepFields"": true } ] } }";

        /// <summary>A window in the customise mode; <paramref name="files"/> writes into the project's folder first.</summary>
        private WindowSpec Window(out Schema schema, out string folder, Action<string> files = null)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "undo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            string settings = Path.Combine(root, "settings.json");
            folder = ProjectFolder.Of(settings);
            Directory.CreateDirectory(folder);
            files?.Invoke(folder);
            schema = Schema.Parse(SchemaJson);
            var spec = Entry.SpecFor(schema, settings);
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            return spec;
        }

        private static PageContext Context(WindowSpec spec) => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);

        /// <summary>Resolves again, as the window does after every change.</summary>
        private static void Again(WindowSpec spec, Schema schema)
        {
            spec.Layout = null;
            Entry.Prepare(spec, schema);
        }

        private static Setting Field(WindowSpec spec, string key) => spec.ResolvedSettings.First(s => s.Key == key);

        private static void Click(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

        private static MenuItem Keep(WindowSpec spec, string head)
        {
            SectionRun run = SchemaPage.Runs(spec.ResolvedSettings.Where(s => s.Page == "general").OrderBy(s => s.Order)).First(r => r.Fields[0].Key == head);
            var heading = (Border)Customize.WrapHeading(Context(spec), run, new TextBlock { Text = run.Title }, "general");
            return heading.ContextMenu.Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.keepFields"));
        }

        private static ContextMenu FieldMenu(WindowSpec spec, string key) =>
            ((Border)Customize.Wrap(Context(spec), Field(spec, key), new TextBlock(), "general")).ContextMenu;

        private static IEnumerable<T> All<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T found)
                    yield return found;
                foreach (T below in All<T>(child))
                    yield return below;
            }
        }

        private static Button UndoButton(WindowSpec spec)
        {
            FrameworkElement bar = Customize.Bar(Context(spec), () => { });
            return All<Button>(bar).First(b => (b.ToolTip as string)?.StartsWith(Text.T("cust.undo"), StringComparison.Ordinal) == true);
        }

        [Fact]
        public void Changes_are_taken_back_one_at_a_time_the_last_first() => Sta(() =>
        {
            var spec = Window(out var schema, out _);
            Assert.Equal(0, Customize.UndoCount(Context(spec)));
            Assert.False(Customize.Undo(Context(spec)));

            Click(FieldMenu(spec, "g1").Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.moveToSection"))
                .Items.OfType<MenuItem>().First(i => (string)i.Header == "Other"));
            Again(spec, schema);
            Click(Keep(spec, "g2"));
            Again(spec, schema);
            Assert.Equal("Other", Field(spec, "g1").SectionId);
            Assert.True(Field(spec, "g2").SectionKeepsFields);
            Assert.Equal(2, Customize.UndoCount(Context(spec)));

            // The bond goes first; the field stays where it was moved.
            Assert.True(Customize.Undo(Context(spec)));
            Again(spec, schema);
            Assert.False(Field(spec, "g2").SectionKeepsFields);
            Assert.Equal("Other", Field(spec, "g1").SectionId);
            Assert.Equal(1, Customize.UndoCount(Context(spec)));

            // Then the move, and the layout file has nothing of the user's left.
            Assert.True(Customize.Undo(Context(spec)));
            Again(spec, schema);
            Assert.Equal("General", Field(spec, "g1").SectionId);
            Assert.Null(spec.Layout.Root["sections"]);
            Assert.Null(spec.Layout.Root["fields"]);
            Assert.Equal(0, Customize.UndoCount(Context(spec)));
            Assert.False(Customize.Undo(Context(spec)));
        });

        [Fact]
        public void A_name_in_a_language_of_the_users_own_comes_back_with_it() => Sta(() =>
        {
            string language = null;
            var spec = Window(out var schema, out _, folder =>
            {
                language = Path.Combine(folder, "uiframework.lang.mine.json");
                File.WriteAllText(language, @"{ ""name"": ""Mine"", ""base"": ""en"", ""keys"": { ""g1"": { ""label"": ""My field"" } } }");
                File.WriteAllText(Path.Combine(folder, LayoutFile.FileName), @"{ ""language"": ""own:mine"" }");
            });
            Assert.Equal("Mine", spec.OwnLanguage?.Name);

            Click(FieldMenu(spec, "g1").Items.OfType<MenuItem>().First(i => (string)i.Header == Text.T("cust.resetField")));
            Again(spec, schema);
            Assert.Null(JObject.Parse(File.ReadAllText(language))["keys"]);

            Assert.True(Customize.Undo(Context(spec)));
            Again(spec, schema);
            Assert.Equal("My field", (string)JObject.Parse(File.ReadAllText(language))["keys"]["g1"]["label"]);
            Assert.Equal("own:mine", spec.Layout.Language);
        });

        [Fact]
        public void A_language_made_by_the_change_goes_again_and_the_bar_shows_what_is_left() => Sta(() =>
        {
            var spec = Window(out var schema, out string folder);
            // The bar begins the history as the mode opens, before any language of the user's is there.
            Assert.False(UndoButton(spec).IsEnabled);

            // What a new language does: its file is written with the change that names it as the window's.
            string made = Path.Combine(folder, "uiframework.lang.new-one.json");
            File.WriteAllText(made, @"{ ""name"": ""New one"", ""base"": ""en"" }");
            // A copy beside the languages is none of them, and stays.
            string copy = Path.Combine(folder, "uiframework.lang.new-one - Kopie.json");
            File.WriteAllText(copy, "{}");
            spec.Layout.Language = "own:new-one";
            Click(Keep(spec, "g2"));
            Again(spec, schema);
            Assert.True(UndoButton(spec).IsEnabled);

            Assert.True(Customize.Undo(Context(spec)));
            Again(spec, schema);
            Assert.False(File.Exists(made));
            Assert.True(File.Exists(copy));
            Assert.Null(spec.Layout.Language);
            Assert.False(Field(spec, "g2").SectionKeepsFields);
            Assert.False(UndoButton(spec).IsEnabled);
        });

        [Fact]
        public void The_history_holds_the_last_fifty_changes() => Sta(() =>
        {
            var spec = Window(out var schema, out _);
            for (int i = 0; i < 52; i++)
            {
                Click(Keep(spec, "g2"));
                Again(spec, schema);
            }
            Assert.Equal(50, Customize.UndoCount(Context(spec)));
            for (int i = 0; i < 50; i++)
                Assert.True(Customize.Undo(Context(spec)));
            Again(spec, schema);
            // 52 changes: the first two cannot be taken back, so the section is as after the second, not bound.
            Assert.False(Field(spec, "g2").SectionKeepsFields);
            Assert.False(Customize.Undo(Context(spec)));
        });
    }
}
