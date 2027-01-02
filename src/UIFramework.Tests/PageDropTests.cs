using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>What the mouse does on a page of the customise mode, let go over a page laid out as in the window: fields and
    /// sections into empty places, gaps and sections of the user's own.</summary>
    public class PageDropTests : IDisposable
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

        private const string Json = @"{ ""host"": ""demo"", ""settings"": [
            { ""key"": ""t1"", ""default"": """", ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""c1"", ""default"": false, ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""n1"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" }, { ""key"": ""n2"", ""default"": 1, ""page"": ""p"", ""section"": ""A"" },
            { ""key"": ""t2"", ""default"": """", ""page"": ""p"", ""section"": ""B"" }, { ""key"": ""c2"", ""default"": false, ""page"": ""p"", ""section"": ""B"" } ],
            ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }";

        private WindowSpec _spec;
        private Schema _schema;
        private ScrollViewer _page;

        private void Open(string layout = null)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "drops-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            _schema = Schema.Parse(Json);
            _spec = Entry.SpecFor(_schema, Path.Combine(root, "settings.json"));
            _spec.Customizing = true;
            if (layout != null)
            {
                string file = new LayoutFile(Path.Combine(root, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, layout);
            }
            Show();
        }

        private void Show()
        {
            Entry.Prepare(_spec, _schema);
            var ctx = Entry.ContextFor(_spec, new JObject(), new WindowParts(), new QuietLog(), null);
            _page = All<ScrollViewer>((DependencyObject)_spec.Pages.First(p => p.Id == "p").Build(ctx)).First();
            _page.Measure(new Size(800, 1000));
            _page.Arrange(new Rect(0, 0, 800, 1000));
            _page.UpdateLayout();
        }

        private static IEnumerable<T> All<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            foreach (object child in LogicalTreeHelper.GetChildren(root))
                if (child is DependencyObject next)
                    foreach (T found in All<T>(next))
                        yield return found;
        }

        private Border Box(string key) => All<Border>(_page).Single(b => (b.Tag as string) == key);

        // The frame of a section: the one around its heading that the mode marks.
        private Border Frame(string title) => All<Border>(_page).Where(b => b.Tag != null && !(b.Tag is string) && All<TextBlock>(b).Any(t => t.Text == title)).Last();

        private Border Gap(string mate, int nth = 0) => ((FieldRow)Box(mate).Parent).Children.OfType<Border>().Where(b => b.Tag == null).ElementAt(nth);

        /// <summary>Drags something over a point of an element (0 to 1 each way) and lets go there; false where the pointer says it
        /// cannot.</summary>
        private bool Drop(string format, string key, FrameworkElement onto, double x, double y, DragDropKeyStates keys = DragDropKeyStates.None)
        {
            Point at = onto.TranslatePoint(new Point(onto.ActualWidth * x, onto.ActualHeight * y), _page);
            DependencyObject over = VisualTreeHelper.HitTest(_page, at)?.VisualHit;
            // As Windows picks what takes the drag: nothing that is disabled.
            while (over != null && !(over is UIElement { IsEnabled: true }))
                over = VisualTreeHelper.GetParent(over);
            Assert.NotNull(over);
            var data = new DataObject("UIFramework." + format, key);
            data.SetData("UIFramework.Layout", _spec.Layout.Path);
            DragEventArgs Args(RoutedEvent routed)
            {
                var args = (DragEventArgs)typeof(DragEventArgs).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).First(c => c.GetParameters().Length == 5)
                    .Invoke(new object[] { data, keys, DragDropEffects.Move, _page, at });
                args.RoutedEvent = routed;
                return args;
            }
            DragEventArgs moving = Args(DragDrop.DragOverEvent);
            ((UIElement)over).RaiseEvent(moving);
            if (moving.Effects == DragDropEffects.None)
                return false;
            ((UIElement)over).RaiseEvent(Args(DragDrop.DropEvent));
            Show();
            return true;
        }

        /// <summary>"A: t1 / c1 / n1 n2 _ | B: …", a section in another one in braces behind that one's own fields.</summary>
        private string Lines()
        {
            var runs = SchemaPage.Runs(_spec.ResolvedSettings.Where(s => s.Page == "p").OrderBy(s => s.Order));
            string Of(string holder) => string.Join(" | ", runs.Where(r => r.In == holder).Select(run =>
            {
                var lines = new List<string>();
                object last = null;
                foreach (Setting field in run.Fields.Where(f => f.Key[0] != '~'))
                {
                    Border box = Box(field.Key);
                    if (box.Parent == last && last is FieldRow)
                        continue;
                    last = box.Parent;
                    lines.Add(last is FieldRow row ? string.Join(" ", row.Children.Cast<FrameworkElement>().Select(c => c.Tag as string ?? "_")) : field.Key);
                }
                string inside = run.Added ? Of(run.Id) : "";
                return (run.Id + ": " + string.Join(" / ", lines)).TrimEnd() + (inside == "" ? "" : " {" + inside + "}");
            }));
            return Of(null);
        }

        [Fact]
        public void A_field_goes_into_the_empty_place_it_is_dropped_on() => Sta(() =>
        {
            Open(@"{ ""fields"": { ""c1"": { ""half"": true } } }");
            Assert.Equal("A: t1 / c1 _ / n1 n2 _ | B: t2 / c2", Lines());
            Assert.True(Drop("Field", "c1", Gap("c1"), 0.5, 0.5));
            Assert.Equal("A: t1 / _ c1 / n1 n2 _ | B: t2 / c2", Lines());
            Assert.True(Drop("Field", "n1", Gap("n1"), 0.9, 0.2));
            Assert.Equal("A: t1 / _ c1 / _ n2 n1 | B: t2 / c2", Lines());
            // One of another section goes there, too.
            Assert.True(Drop("Field", "c2", Gap("c1"), 0.1, 0.9));
            Assert.Equal("A: t1 / c2 c1 / _ n2 n1 | B: t2", Lines());
        });

        [Fact]
        public void Above_and_below_another_field_the_side_it_is_dropped_on_counts() => Sta(() =>
        {
            Open(@"{ ""fields"": { ""c1"": { ""half"": true } } }");
            Assert.True(Drop("Field", "c1", Box("t2"), 0.6, 0.9));
            Assert.Equal("A: t1 / n1 n2 _ | B: t2 / _ c1 / c2", Lines());
            Assert.True(Drop("Field", "c1", Box("t1"), 0.4, 0.1));
            Assert.Equal("A: c1 _ / t1 / n1 n2 _ | B: t2 / c2", Lines());
            // Beside another one it shares that one's line.
            Assert.True(Drop("Field", "c2", Box("n1"), 0.1, 0.5));
            Assert.Equal("A: c1 _ / t1 / c2 n1 n2 | B: t2", Lines());
            // With Ctrl the two change places.
            Assert.True(Drop("Field", "c1", Box("n2"), 0.5, 0.5, DragDropKeyStates.ControlKey));
            Assert.Equal("A: n2 _ / t1 / c2 n1 c1 | B: t2", Lines());
        });

        [Fact]
        public void Over_a_heading_or_below_all_a_field_gets_a_line_of_its_own() => Sta(() =>
        {
            Open();
            Border heading = All<Border>(Frame("B")).First(b => b.Focusable);
            Assert.True(Drop("Field", "c1", heading, 0.3, 0.5));
            Assert.Equal("A: t1 / n1 n2 _ | B: c1 / t2 / c2", Lines());
            // The free spot at the page's end, below a switch it would have shared a line with.
            Point end = Frame("B").TranslatePoint(new Point(0, Frame("B").ActualHeight + 60), _page);
            Assert.True(Drop("Field", "n1", _page, 0.2, end.Y / _page.ActualHeight));
            Assert.Equal("A: t1 / _ n2 _ | B: c1 / t2 / c2 / n1 _", Lines());
            Assert.True(Drop("Field", "c1", _page, 0.2, Math.Min(0.99, (end.Y + 60) / _page.ActualHeight)));
            Assert.Equal("A: t1 / _ n2 _ | B: t2 / c2 / n1 _ / c1", Lines());
        });

        [Fact]
        public void Fields_and_sections_go_into_an_empty_section_and_out_of_it() => Sta(() =>
        {
            Open(@"{ ""sections"": { ""p"": { ""G"": { ""added"": true, ""order"": 1000 } } } }");
            Assert.Equal("A: t1 / c1 / n1 n2 _ | B: t2 / c2 | G:", Lines());
            Assert.True(Drop("Field", "t1", Box("~p/G"), 0.5, 0.5));
            Assert.Equal("A: c1 / n1 n2 _ | B: t2 / c2 | G: t1", Lines());
            // Sections too, over what is in it or beside that.
            Assert.True(Drop("Section", "t2", Frame("G"), 0.5, 0.5));
            Assert.Equal("A: c1 / n1 n2 _ | G: t1 {B: t2 / c2}", Lines());
            Assert.True(Drop("Section", "c1", Frame("G"), 0.5, 0.2));
            Assert.Equal("G: t1 {A: c1 / n1 n2 _ | B: t2 / c2}", Lines());
            // At its edge a section goes beside it, above or below it: not into what it is in itself.
            Assert.False(Drop("Section", "~p/G", Frame("B"), 0.5, 0.5));
            Assert.True(Drop("Section", "c1", Frame("G"), 0.5, 0.995));
            Assert.Equal("G: t1 {B: t2 / c2} | A: c1 / n1 n2 _", Lines());
            // A single field out of the section in it, to above that one.
            Assert.True(Drop("Field", "t2", Box("t1"), 0.5, 0.9));
            Assert.Equal("G: t1 / t2 {B: c2} | A: c1 / n1 n2 _", Lines());
            Assert.True(Drop("Section", "c2", Frame("A"), 0.1, 0.5));
            Assert.Equal("G: t1 / t2 | B: c2 | A: c1 / n1 n2", Lines());
        });

        [Fact]
        public void An_empty_section_takes_a_whole_section_dropped_on_its_place() => Sta(() =>
        {
            Open(@"{ ""sections"": { ""p"": { ""G"": { ""added"": true, ""order"": 1 } } } }");
            Assert.True(Drop("Section", "t2", Box("~p/G"), 0.5, 0.5));
            Assert.Contains("G: {B: t2 / c2}", Lines());
            // Then a field dropped on its heading stands above that one.
            Border heading = All<Border>(Frame("G")).First(b => b.Focusable);
            Assert.True(Drop("Field", "c2", heading, 0.5, 0.5));
            Assert.Contains("G: c2 {B: t2}", Lines());
        });
    }
}
