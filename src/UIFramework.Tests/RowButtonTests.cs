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
    /// <summary>A button in a row of fields stands at their boxes, also one with an answer box, which goes under the row.</summary>
    public class RowButtonTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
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

        private static IEnumerable<T> In<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T hit)
                yield return hit;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                foreach (T found in In<T>(VisualTreeHelper.GetChild(root, i)))
                    yield return found;
        }

        private static Rect Place(FrameworkElement part, Visual root) => part.TransformToAncestor(root).TransformBounds(new Rect(part.RenderSize));

        private (Rect Button, Rect Box, Rect Answer) Draw(string action, string layout)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "button-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            string row = layout == null ? @", ""row"": ""r""" : "";
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""o"", ""default"": ""a"", ""page"": ""p"", ""label"": ""Pick"", ""options"": [ ""a"", ""b"" ]" + row + @" },
                { ""key"": ""t"", ""default"": """", ""page"": ""p"", ""label"": ""Text""" + row + @" },
                { ""key"": ""ask"", ""kind"": ""action"", ""page"": ""p"", ""label"": ""Try it""" + row + action + @" } ], ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""P"" } ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            if (layout != null)
            {
                string file = new LayoutFile(Path.Combine(root, "settings.json")).Path;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, layout);
            }
            Entry.Prepare(spec, schema);
            PageContext ctx = Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            var page = (FrameworkElement)spec.Pages.First(p => p.Id == "p").Build(ctx);
            Border answer = null;
            for (int pass = 0; pass < 2; pass++)
            {
                page.Measure(new Size(800, double.PositiveInfinity));
                page.Arrange(new Rect(0, 0, 800, page.DesiredSize.Height));
                page.UpdateLayout();
                answer = In<Border>(page).SingleOrDefault(b => b.Tag as string == "action-answer");
                if (answer == null)
                    break;
                // As it is once an answer came.
                answer.Visibility = Visibility.Visible;
                ((StackPanel)answer.Child).Height = 40;
            }
            return (Place(In<Button>(page).Single(b => b.ActualWidth > 0 && b.Tag as string != "clear"), page), Place(ctx.Parts.Boxes["t"], page), answer == null ? Rect.Empty : Place(answer, page));
        }

        private const string Placed = @"{ ""fields"": { ""o"": { ""columns"": 3, ""column"": 0, ""row"": ""x"" }, ""t"": { ""columns"": 3, ""column"": 1, ""row"": ""x"" }, ""ask"": { ""columns"": 3, ""column"": 2, ""row"": ""x"" } } }";

        [Theory]
        [InlineData("", null)]
        [InlineData(@", ""help"": ""Asks the project.""", null)]
        [InlineData("", Placed)]
        [InlineData(@", ""help"": ""Asks the project.""", Placed)]
        public void One_with_an_answer_box_stands_where_one_without_does(string help, string layout) => Sta(() =>
        {
            var plain = Draw(help, layout);
            var asking = Draw(help + @", ""panel"": true", layout);
            Assert.Equal(plain.Button.Top, asking.Button.Top, 1);
            Assert.Equal(plain.Button.Bottom, asking.Button.Bottom, 1);
            // At the boxes of the fields, not at their labels.
            Assert.InRange(asking.Button.Top - asking.Box.Top, -3, 3);
            Assert.InRange(asking.Button.Bottom - asking.Box.Bottom, -3, 3);
            // The answer under the whole row.
            Assert.True(asking.Answer.Top >= asking.Box.Bottom, $"{asking.Answer}, {asking.Box}");
            Assert.True(asking.Answer.Width > 600, $"{asking.Answer}");
        });
    }
}
