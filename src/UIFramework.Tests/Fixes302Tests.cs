using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.0.2: a field without help opens no empty tooltip, what a table without rows says stands under its
    /// column headers instead of over them, and a known key's options are its own copy.</summary>
    public class Fixes302Tests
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

        // Everything the window's thread has queued, layout and what follows it included.
        private static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

        private static IEnumerable<object> Walk(object node)
        {
            yield return node;
            if (node is DependencyObject d)
                foreach (var child in LogicalTreeHelper.GetChildren(d))
                    foreach (var found in Walk(child))
                        yield return found;
        }

        private const string Head = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settings"": [ ";

        private static WindowSpec Prepared(string schemaJson)
        {
            try
            {
                var schema = Schema.Parse(schemaJson);
                var spec = Entry.SpecFor(schema, null);
                Entry.Prepare(spec, schema);
                return spec;
            }
            finally { Text.Use(Conventions.Default.Lang); }
        }

        private sealed class Game : NoHooks
        {
            public string Rows = "[]";
            public override string ReadTable(string key) => Rows;
        }

        // ---- Tooltips ----------------------------------------------------------------------------------------

        private static string EveryKind(string help) => string.Join(",", new[]
        {
            @"{ ""key"": ""rounds"", ""default"": 3",
            @"{ ""key"": ""on"", ""default"": true",
            @"{ ""key"": ""name"", ""default"": """"",
            @"{ ""key"": ""message"", ""default"": ""Hi {user}"", ""kind"": ""template""",
            @"{ ""key"": ""mode"", ""default"": ""a"", ""options"": [ ""a"", ""b"" ]",
            @"{ ""key"": ""accent"", ""default"": ""#FF0000"", ""kind"": ""colour""",
            @"{ ""key"": ""start"", ""default"": ""09:00"", ""kind"": ""time""",
            @"{ ""key"": ""volume"", ""default"": 5, ""kind"": ""slider"", ""min"": 0, ""max"": 10",
            @"{ ""key"": ""tryIt"", ""default"": """", ""kind"": ""action"", ""label"": ""Try""",
            @"{ ""key"": ""standings"", ""default"": [], ""kind"": ""table"", ""columns"": [ ""name"", ""points"" ]"
        }.Select(field => field + (help == null ? "" : @", ""help"": """ + help + @"""") + " }"));

        [Fact]
        public void A_field_without_help_has_no_tooltip_and_one_with_help_has_its_help() => Sta(() =>
        {
            foreach (string help in new[] { null, "Says what it does." })
            {
                var spec = Prepared(Head + EveryKind(help) + " ] }");
                try
                {
                    var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), null, new Game());
                    foreach (var setting in spec.ResolvedSettings)
                    {
                        var tips = Walk(SchemaPage.Render(ctx, setting)).OfType<FrameworkElement>().Select(e => e.ToolTip).OfType<string>().ToList();
                        if (help == null)
                            Assert.True(tips.All(t => !string.IsNullOrWhiteSpace(t)), setting.Key + " carries an empty tooltip");
                        else
                            Assert.True(tips.Any(t => t.Contains(help)), setting.Key + " lost its help");   // a colour adds how to pick one
                    }
                }
                finally { Text.Use(Conventions.Default.Lang); }
            }
        });

        private static ToolTipEventArgs Opening()
        {
            // As WPF raises it when the mouse rests on an element; its constructor is WPF's own.
            var args = (ToolTipEventArgs)Activator.CreateInstance(typeof(ToolTipEventArgs), BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { true }, null);
            args.RoutedEvent = ToolTipService.ToolTipOpeningEvent;
            return args;
        }

        [Fact]
        public void An_empty_tooltip_text_does_not_open_in_the_window() => Sta(() =>
        {
            var empty = new TextBox { ToolTip = "" };
            var blank = new TextBox { ToolTip = "  " };
            var said = new TextBox { ToolTip = "Says what it does." };
            var panel = new StackPanel();
            foreach (var box in new[] { empty, blank, said }) panel.Children.Add(box);
            var window = new Window { Width = 300, Height = 200, Content = panel, ShowInTaskbar = false, WindowStyle = WindowStyle.None, Left = -5000, Top = -5000 };
            Ui.WrapToolTips(window);
            window.Show();
            try
            {
                foreach (var box in new[] { empty, blank })
                {
                    var args = Opening();
                    box.RaiseEvent(args);
                    Assert.True(args.Handled);      // WPF opens no tooltip for it
                }
                var opened = Opening();
                said.RaiseEvent(opened);
                Assert.False(opened.Handled);
                var tip = Assert.IsType<ToolTip>(said.ToolTip);
                Assert.Equal("Says what it does.", Assert.IsType<TextBlock>(tip.Content).Text);
            }
            finally { window.Close(); }
        });

        // ---- The conventions' options ------------------------------------------------------------------------

        [Fact]
        public void A_known_key_gets_its_own_copy_of_the_conventions_options()
        {
            // The window translates a setting's option labels in place; the conventions are shared by every window.
            var known = Conventions.Default.Keys["cpBetMode"];
            var setting = Conventions.Default.Complete(new Setting { Key = "cpBetMode" });
            Assert.Equal(known.Options.Select(o => o.Value), setting.Options.Select(o => o.Value));
            Assert.NotSame(known.Options, setting.Options);
            string label = known.Options[0].Label;
            setting.Options[0].Label = "Eingabe";
            Assert.Equal(label, known.Options[0].Label);
        }

        // ---- A table without rows ----------------------------------------------------------------------------

        [Fact]
        public void What_a_table_without_rows_says_stands_under_its_headers() => Sta(() =>
        {
            var spec = Prepared(Head + @"{ ""key"": ""standings"", ""default"": [], ""kind"": ""table"", ""label"": ""Standings"", ""columns"": [ ""name"", ""points"" ] } ] }");
            try
            {
                var game = new Game();
                var parts = new WindowParts();
                var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), parts, null, game);
                var setting = spec.ResolvedSettings.Single();
                var table = SchemaPage.Render(ctx, setting);
                var window = new Window { Width = 500, Height = 600, Content = table, ShowInTaskbar = false, WindowStyle = WindowStyle.None, Left = -5000, Top = -5000 };
                window.Show();
                try
                {
                    var all = Walk(table).ToList();
                    var grid = all.OfType<DataGrid>().Single();
                    var note = all.OfType<TextBlock>().Single(b => b.Text == Text.T("table.empty"));
                    var frame = all.OfType<Border>().Single(b => b.Child is Panel p && p.Children.Contains(grid));

                    parts.Refresh(setting.Page ?? "");
                    Settle();
                    Assert.Equal(Visibility.Visible, note.Visibility);
                    Assert.Empty(grid.Items);
                    // Below the grid, which is no more than its headers now, and inside the table's frame.
                    double top = note.TranslatePoint(new Point(0, 0), grid).Y;
                    Assert.True(top >= grid.ActualHeight, "the note starts " + top + " down, the headers end at " + grid.ActualHeight);
                    Assert.True(frame.ActualHeight >= grid.ActualHeight + note.ActualHeight + 2, "the frame is " + frame.ActualHeight + " high");

                    // With rows the note goes, and the frame holds the grid alone, as it did.
                    game.Rows = @"[ { ""name"": ""alice"", ""points"": 300 }, { ""name"": ""bob"", ""points"": 120 } ]";
                    parts.Refresh(setting.Page ?? "");
                    Settle();
                    Assert.Equal(2, grid.Items.Count);
                    Assert.Equal(Visibility.Collapsed, note.Visibility);
                    Assert.Equal(grid.ActualHeight + 2, frame.ActualHeight, 1);
                    Assert.Equal(new Thickness(1), frame.BorderThickness);
                    Assert.Equal(new Thickness(0), grid.BorderThickness);
                }
                finally { window.Close(); }
            }
            finally { Text.Use(Conventions.Default.Lang); }
        });
    }
}
