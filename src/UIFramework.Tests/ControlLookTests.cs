using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>How the controls look and stand: disabled ones faded, text readable on any accent, one corner radius, table
    /// titles that say they are cut, pills that answer the mouse, and the same room between any two fields.</summary>
    public class ControlLookTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
            Text.Use(Conventions.Default.Lang);
            foreach (var folder in _folders)
                try { Directory.Delete(folder, true); } catch (Exception) { }
        }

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

        private static IEnumerable<T> All<T>(DependencyObject node) where T : DependencyObject
        {
            for (int i = 0, n = VisualTreeHelper.GetChildrenCount(node); i < n; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(node, i);
                if (child is T found)
                    yield return found;
                foreach (T inner in All<T>(child))
                    yield return inner;
            }
        }

        private static T Lay<T>(T element, double width = 500, double height = 1200) where T : FrameworkElement
        {
            element.Measure(new Size(width, height));
            element.Arrange(new Rect(0, 0, width, height));
            element.UpdateLayout();
            return element;
        }

        private static FrameworkElement Part(Control control, string name)
        {
            control.ApplyTemplate();
            return Assert.IsAssignableFrom<FrameworkElement>(control.Template.FindName(name, control));
        }

        private static Color Ink(Brush brush) => Assert.IsType<SolidColorBrush>(brush).Color;

        private static double Contrast(Color a, Color b)
        {
            double la = Colours.Luminance(a), lb = Colours.Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        /// <summary>Runs <paramref name="body"/> with an accent the user picked; null for the theme's own.</summary>
        private static void WithAccent(string hex, Action body)
        {
            var was = Theme.AccentOverride;
            try
            {
                Theme.AccentOverride = hex == null ? (Color?)null : (Color)ColorConverter.ConvertFromString(hex);
                body();
            }
            finally { Theme.AccentOverride = was; }
        }

        // ---- Disabled -------------------------------------------------------------------------------

        [Fact]
        public void A_disabled_button_box_or_check_is_faded_and_comes_back() => Sta(() =>
        {
            var text = new TextBox();
            Ui.StyleInput(text);
            var secret = new PasswordBox();
            Ui.StyleInput(secret);
            var controls = new (Control Control, string Part)[]
            {
                (Ui.TextButton("Remove row", false), "Face"),
                (Ui.TextButton("Save", true), "Face"),
                (Ui.IconButton("x", null, "Reset"), "Face"),
                (text, "Face"),
                (secret, "Face"),
                (new CheckBox { Template = Ui.CheckTemplate() }, "Root")
            };
            foreach (var (control, part) in controls)
            {
                Assert.Equal(1.0, Part(control, part).Opacity);
                control.IsEnabled = false;
                Assert.Equal(0.5, Part(control, part).Opacity);
                control.IsEnabled = true;
                Assert.Equal(1.0, Part(control, part).Opacity);
            }
        });

        /// <summary>A field its <c>requires</c> greys out is faded as a whole: its box must not fade a second time.</summary>
        [Fact]
        public void A_greyed_field_fades_once() => Sta(() =>
        {
            var box = new TextBox();
            Ui.StyleInput(box);
            Button button = Ui.TextButton("Browse", false);
            var field = Ui.Labeled("Folder", new StackPanel { Children = { box, button } });
            Lay(field);
            SchemaPage.Grey(field, true);
            Assert.Equal(0.5, field.Opacity);
            Assert.False(box.IsEnabled);
            Assert.Equal(1.0, Part(box, "Face").Opacity);
            Assert.Equal(1.0, Part(button, "Face").Opacity);
            SchemaPage.Grey(field, false);
            button.IsEnabled = false;
            Assert.Equal(0.5, Part(button, "Face").Opacity);
        });

        // ---- Accents --------------------------------------------------------------------------------

        [Theory]
        [InlineData(null, "#FFFFFF")]
        [InlineData("#F1C40F", "#000000")]
        [InlineData("#2ECC71", "#000000")]
        [InlineData("#5865F2", "#FFFFFF")]
        [InlineData("#FFFFFF", "#000000")]
        [InlineData("#767676", "#000000")]
        [InlineData("#111111", "#FFFFFF")]
        public void Text_on_the_accent_is_black_or_white_whichever_reads_better(string accent, string expected) => Sta(() => WithAccent(accent, () =>
        {
            var text = (Color)ColorConverter.ConvertFromString(expected);
            Button save = Ui.TextButton("Save", true);
            Assert.Equal(text, Ink(save.Foreground));
            Assert.True(Contrast(text, Theme.Primary) >= 4.5);
            // Under the mouse too, where the button looks different.
            Assert.NotEqual(Theme.Primary, Theme.PrimaryHover);
            Assert.True(Contrast(text, Theme.PrimaryHover) >= 4.5);
            var check = new CheckBox { Template = Ui.CheckTemplate(), IsChecked = true };
            var tick = Assert.IsType<System.Windows.Shapes.Path>(Part(check, "Tick"));
            Assert.True(Contrast(Ink(tick.Stroke), Theme.Accent) >= 4.5);
        }));

        [Fact]
        public void No_colour_leaves_its_text_under_the_contrast_that_reads()
        {
            for (int r = 0; r < 256; r += 15)
                for (int g = 0; g < 256; g += 15)
                    for (int b = 0; b < 256; b += 15)
                    {
                        Color c = Color.FromRgb((byte)r, (byte)g, (byte)b);
                        Assert.True(Contrast(Colours.TextOn(c), c) >= 4.5, c + " has unreadable text");
                    }
        }

        // ---- Corners --------------------------------------------------------------------------------

        [Fact]
        public void Buttons_boxes_and_dropdowns_have_the_same_corners() => Sta(() =>
        {
            var text = new TextBox();
            Ui.StyleInput(text);
            var paragraph = new TextBox { AcceptsReturn = true };
            Ui.StyleColors(paragraph);
            var secret = new PasswordBox();
            Ui.StyleInput(secret);
            var combo = Lay(Ui.PlainCombo("Pick", new[] { "One", "Two" }));
            var faces = new List<Border>
            {
                (Border)Part(text, "Face"),
                (Border)Part(paragraph, "Face"),
                (Border)Part(secret, "Face"),
                (Border)Part(Ui.TextButton("Save", true), "Face"),
                (Border)Part(Ui.TextButton("Cancel", false), "Face"),
                (Border)Part(Ui.IconButton("x", null, "Reset"), "Face"),
                (Border)Part(Ui.ChipButton("{user}", ""), "Face"),
                All<Border>(combo).First(),
                // The list that drops down.
                Assert.IsType<Border>(Assert.IsType<Popup>(combo.Template.FindName("PART_Popup", combo)).Child)
            };
            Assert.All(faces, face => Assert.Equal(new CornerRadius(4), face.CornerRadius));
        });

        [Fact]
        public void A_text_box_keeps_its_own_colours_and_shows_what_it_holds() => Sta(() =>
        {
            var box = new TextBox { Text = "points" };
            Ui.StyleInput(box);
            Lay(box, 200, 28);
            var face = (Border)Part(box, "Face");
            Assert.Equal(Theme.InputBg, Ink(face.Background));
            Assert.Equal(Theme.InputBorder, Ink(face.BorderBrush));
            var host = Assert.IsType<ScrollViewer>(Part(box, "PART_ContentHost"));
            Assert.True(host.ActualHeight >= box.FontSize, "the text has no room");
            Assert.True(host.ViewportWidth > 150);
            // A border another part of the window sets (a box with a wrong value) shows at once.
            box.BorderBrush = Brushes.Red;
            Assert.Equal(Colors.Red, Ink(face.BorderBrush));
        });

        // ---- Tables ---------------------------------------------------------------------------------

        [Fact]
        public void A_table_title_that_is_cut_ends_in_an_ellipsis_and_tells_the_rest() => Sta(() =>
        {
            var columns = new List<SettingColumn>
            {
                new SettingColumn { Key = "on", Kind = "bool", Label = "On" },
                new SettingColumn { Key = "q", Kind = "text", Label = "Question" },
                new SettingColumn { Key = "a", Kind = "string", Label = "A correct answer with a long title" },
                new SettingColumn { Key = "fixed", Kind = "bool", Label = "Seen", ReadOnly = true }
            };
            var table = new ListTable("Questions", columns, new JArray(), () => { });
            table.Set(new JArray(JObject.Parse(@"{ ""on"": true, ""q"": ""Why?"", ""a"": ""So"", ""fixed"": true }")));
            FrameworkElement shown = Lay(table.Element);
            var titles = All<DataGridColumnHeader>(shown).SelectMany(All<TextBlock>).ToList();
            TextBlock whole = titles.Single(t => t.Text == "Question"), cut = titles.Single(t => t.Text.StartsWith("A correct"));
            Assert.Equal(TextTrimming.CharacterEllipsis, cut.TextTrimming);
            Assert.Equal(cut.Text, cut.ToolTip);
            Assert.Null(whole.ToolTip);

            // Its switches are the window's own check boxes, in the middle of their column; a read-only one is faded.
            var checks = All<CheckBox>(shown).ToList();
            Assert.Equal(2, checks.Count);
            foreach (CheckBox check in checks)
            {
                Assert.NotNull(check.Template.FindName("Tick", check));
                Assert.Equal(16, check.ActualWidth, 1);
                var cell = (FrameworkElement)VisualTreeHelper.GetParent(check);
                double left = check.TranslatePoint(new Point(0, 0), cell).X;
                Assert.Equal(cell.ActualWidth - left - check.ActualWidth, left, 0);
                Assert.Equal(check.IsEnabled ? 1.0 : 0.5, Part(check, "Root").Opacity);
            }
            Assert.Single(checks, c => !c.IsEnabled);
        });

        // ---- Pills ----------------------------------------------------------------------------------

        private static Color Pixel(FrameworkElement element)
        {
            Lay(element, 60, 24);
            var shot = new RenderTargetBitmap(60, 24, 96, 96, PixelFormats.Pbgra32);
            shot.Render(element);
            var bytes = new byte[4];
            shot.CopyPixels(new Int32Rect(30, 2, 1, 1), bytes, 4, 0);
            return Color.FromArgb(bytes[3], bytes[2], bytes[1], bytes[0]);
        }

        /// <summary>Puts the mouse on an element, for its own IsMouseOver: WPF sets that from the real pointer only.</summary>
        private static void Over(UIElement element, bool over)
        {
            const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var flag = Enum.Parse(typeof(UIElement).Assembly.GetType("System.Windows.CoreFlags"), "IsMouseOverCache");
            typeof(UIElement).GetMethod("WriteFlag", Hidden).Invoke(element, new[] { flag, over });
            element.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = over ? Mouse.MouseEnterEvent : Mouse.MouseLeaveEvent });
        }

        [Theory]
        [InlineData("#DC2626", "#FFFFFF")]
        [InlineData("#F2F2F2", "#555555")]
        [InlineData("#1E3A5F", "#93C5FD")]
        public void A_pill_that_can_be_clicked_answers_the_mouse(string background, string foreground) => Sta(() =>
        {
            int clicks = 0;
            Color back = (Color)ColorConverter.ConvertFromString(background), fore = (Color)ColorConverter.ConvertFromString(foreground);
            Border pill = Ui.Pill("", back, fore, () => clicks++);
            pill.Margin = new Thickness(0);
            pill.VerticalAlignment = VerticalAlignment.Stretch;
            Assert.Equal(back, Pixel(pill));
            Over(pill, true);
            Color hover = Pixel(pill);
            Assert.NotEqual(back, hover);
            // The text on it is about as easy to read as before.
            Assert.True(Contrast(fore, hover) >= Math.Min(4.5, Contrast(fore, back)), "hard to read under the mouse");

            void Raise(RoutedEvent e) => pill.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = e });
            Raise(UIElement.MouseLeftButtonDownEvent);
            Assert.True(pill.Opacity < 1);
            Raise(UIElement.MouseLeftButtonUpEvent);
            Assert.Equal(1.0, pill.Opacity);
            Assert.Equal(1, clicks);

            // Dragged off it, the press is over.
            Raise(UIElement.MouseLeftButtonDownEvent);
            Over(pill, false);
            Assert.Equal(1.0, pill.Opacity);
            Assert.Equal(back, Pixel(pill));
            Assert.Equal(1, clicks);

            // And let go on it after a press elsewhere is no click.
            Over(pill, true);
            Raise(UIElement.MouseLeftButtonUpEvent);
            Assert.Equal(1, clicks);
        });

        // ---- Spacing --------------------------------------------------------------------------------

        private (FrameworkElement Page, PageContext Context) Page(string settings, double width = 500, Action<PageContext> before = null)
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "look-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [" + settings + @"],
                ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""Page"" } ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            Entry.Prepare(spec, schema);
            var context = Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            var page = (ScrollViewer)SchemaPage.Build(context, spec.ResolvedSettings.Where(s => s.Page == "p").ToList(), "p");
            before?.Invoke(context);
            Lay(page, width);
            return ((FrameworkElement)page.Content, context);
        }

        private static Rect Place(FrameworkElement part, FrameworkElement page) =>
            part.TransformToAncestor(page).TransformBounds(new Rect(part.RenderSize));

        /// <summary>The room between a box and the label of the field under it.</summary>
        private static double Between(FrameworkElement page, FrameworkElement above, string label) =>
            Place(All<TextBlock>(page).Single(t => t.Text == label), page).Top - Place(above, page).Bottom;

        [Fact]
        public void Fields_stand_apart_and_the_first_one_off_the_header() => Sta(() =>
        {
            var (page, context) = Page(@"
                { ""key"": ""a"", ""default"": """", ""page"": ""p"", ""label"": ""First"" },
                { ""key"": ""b"", ""default"": """", ""page"": ""p"", ""label"": ""Second"" },
                { ""key"": ""c"", ""default"": """", ""page"": ""p"", ""label"": ""Third"" }");
            Assert.Equal(12, Place(All<TextBlock>(page).Single(t => t.Text == "First"), page).Top, 0);
            Assert.Equal(8, Between(page, context.Parts.Boxes["a"], "Second"), 0);
            Assert.Equal(8, Between(page, context.Parts.Boxes["b"], "Third"), 0);
        });

        /// <summary>A switch has room of its own over and under it: it does not add up with the page's.</summary>
        [Fact]
        public void Switches_keep_the_distance_they_had_and_a_box_after_one_gets_the_same() => Sta(() =>
        {
            var (page, context) = Page(@"
                { ""key"": ""a"", ""default"": false, ""page"": ""p"", ""label"": ""One"" },
                { ""key"": ""b"", ""default"": false, ""page"": ""p"", ""label"": ""Two"" },
                { ""key"": ""c"", ""default"": false, ""page"": ""p"", ""label"": ""Three"" },
                { ""key"": ""d"", ""default"": """", ""page"": ""p"", ""label"": ""Fourth"" }");
            // Two to a line, the third under the first.
            CheckBox one = context.Parts.Switches["a"], three = context.Parts.Switches["c"];
            Assert.Equal(8, Place(three, page).Top - Place(one, page).Bottom, 0);
            Assert.Equal(8, Between(page, three, "Fourth"), 0);
        });

        /// <summary>A heading has its room over it already, on a line of its own and beside another one.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_heading_under_a_field_keeps_its_distance(bool beside) => Sta(() =>
        {
            string root = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "look-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            _folders.Add(root);
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""a"", ""default"": """", ""page"": ""p"", ""label"": ""First"" },
                { ""key"": ""b"", ""default"": """", ""page"": ""p"", ""section"": ""Left"", ""label"": ""Second"" },
                { ""key"": ""c"", ""default"": """", ""page"": ""p"", ""section"": ""Right"", ""label"": ""Third"" } ],
                ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""p"", ""title"": ""Page"" } ] } }");
            var spec = Entry.SpecFor(schema, Path.Combine(root, "settings.json"));
            Entry.Prepare(spec, schema);
            PageContext Context() => Entry.ContextFor(spec, new JObject(), new WindowParts(), new QuietLog(), null);
            if (beside)
            {
                Assert.True(Customize.PlaceSection(Context(), "p", "c", "b", false, true));
                spec.Layout.Save();
                spec.Layout = null;
                Entry.Prepare(spec, schema);
            }
            var context = Context();
            var scroll = (ScrollViewer)SchemaPage.Build(context, spec.ResolvedSettings.Where(s => s.Page == "p").ToList(), "p");
            Lay(scroll, 600);
            var page = (FrameworkElement)scroll.Content;
            Assert.Equal(20, Between(page, context.Parts.Boxes["a"], "Left"), 0);
            double left = Place(context.Parts.Boxes["b"], page).Top, right = Place(context.Parts.Boxes["c"], page).Top;
            Assert.Equal(beside, Math.Abs(left - right) < 1);
        });

        [Fact]
        public void A_hidden_field_leaves_no_gap() => Sta(() =>
        {
            const string Settings = @"
                { ""key"": ""a"", ""default"": """", ""page"": ""p"", ""label"": ""First"" },
                { ""key"": ""b"", ""default"": """", ""page"": ""p"", ""label"": ""Second"" },
                { ""key"": ""c"", ""default"": """", ""page"": ""p"", ""label"": ""Third"" }";
            var (page, context) = Page(Settings, before: c => c.Parts.Elements["b"].Visibility = Visibility.Collapsed);
            Assert.Equal(8, Between(page, context.Parts.Boxes["a"], "Third"), 0);
            // Nor does the first one, over the page.
            (page, _) = Page(Settings, before: c => c.Parts.Elements["a"].Visibility = Visibility.Collapsed);
            Assert.Equal(12, Place(All<TextBlock>(page).Single(t => t.Text == "Second"), page).Top, 0);
        });

        [Fact]
        public void Fields_of_a_row_that_wraps_stand_as_far_apart_as_fields_of_their_own() => Sta(() =>
        {
            var (page, context) = Page(@"
                { ""key"": ""a"", ""kind"": ""colour"", ""default"": ""#112233"", ""page"": ""p"", ""label"": ""First"", ""row"": ""r"" },
                { ""key"": ""b"", ""kind"": ""colour"", ""default"": ""#112233"", ""page"": ""p"", ""label"": ""Second"", ""row"": ""r"" },
                { ""key"": ""c"", ""default"": """", ""page"": ""p"", ""label"": ""Third"" }", 240);
            Assert.Equal(2, All<FieldRow>(page).First().LineCount);
            Assert.Equal(8, Between(page, context.Parts.Boxes["a"], "Second"), 1);
            Assert.Equal(8, Between(page, context.Parts.Boxes["b"], "Third"), 1);
        });
    }
}
