using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>What a screen reader meets outside the rail (RailGroupTests has the rail): a pill that opens something,
    /// a button that shows a glyph, a slider over stops, and the search bar while the cursor stays in its box.</summary>
    public class ScreenReaderTests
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

        private static AutomationPeer PeerOf(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element);

        private static IEnumerable<DependencyObject> All(DependencyObject node)
        {
            yield return node;
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
                foreach (var below in All(child))
                    yield return below;
        }

        [Fact]
        public void APillThatOpensSomethingIsAButtonForTheKeyboardAndAScreenReader() => Sta(() =>
        {
            int pressed = 0;
            var pill = Ui.Pill("Update v2.11.0", Colors.Red, Colors.White, () => pressed++);
            var plain = Ui.Pill("Free game off", Colors.Gray, Colors.White);
            Assert.True(pill.Focusable);
            Assert.False(plain.Focusable);

            var peer = PeerOf(pill);
            Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());
            Assert.Equal("Update v2.11.0", peer.GetName());     // the pill's text, read once
            Assert.Null(peer.GetChildren());
            ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
            Assert.Equal(1, pressed);
            Ui.SetPill(pill, "Update v2.12.0", Colors.Red, Colors.White);
            Assert.Equal("Update v2.12.0", peer.GetName());

            var window = new Window { Width = 200, Height = 100, ShowInTaskbar = false, ShowActivated = false, Left = -20000, Top = -20000,
                WindowStartupLocation = WindowStartupLocation.Manual, Content = new StackPanel { Children = { pill } } };
            window.Show();
            try
            {
                void Press(Key key) => pill.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(pill), 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
                Press(Key.Enter);
                Press(Key.Space);
                Press(Key.A);
                Assert.Equal(3, pressed);
            }
            finally { window.Close(); }
        });

        [Fact]
        public void AnIconButtonIsNamedByItsTooltipAndItsGlyphIsNotReadOnItsOwn() => Sta(() =>
        {
            var button = Ui.IconButton(Icons.Edit, Icons.Font, "Customise");
            var peer = PeerOf(button);
            Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());
            Assert.Equal("Customise", peer.GetName());
            Assert.Null(peer.GetChildren());
            Assert.NotNull(peer.GetPattern(PatternInterface.Invoke));
        });

        private static List<SettingOption> Stops(params string[] values) =>
            values.Select(v => new SettingOption { Value = v.Split('|')[0], Label = v.Split('|').Last() }).ToList();

        [Fact]
        public void ASliderOverStopsSaysTheStopsCaptionNotItsIndex() => Sta(() =>
        {
            var slider = new OptionSlider { Options = Stops("off|Off", "low|Low", "high|High"), Minimum = 0, Maximum = 2, TickFrequency = 1 };
            Assert.True(slider.Put(new JValue("low")));
            var peer = PeerOf(slider);
            Assert.Equal(AutomationControlType.Slider, peer.GetAutomationControlType());
            Assert.NotNull(peer.GetPattern(PatternInterface.RangeValue));
            var value = (IValueProvider)peer.GetPattern(PatternInterface.Value);
            Assert.Equal("Low", value.Value);
            Assert.False(value.IsReadOnly);

            value.SetValue("High");                          // by its caption
            Assert.Equal("high", slider.StoredText);
            Assert.Equal("High", value.Value);
            value.SetValue("off");                           // or by its value
            Assert.Equal("Off", value.Value);
            Assert.Throws<ArgumentException>(() => value.SetValue("Medium"));
            Assert.Equal("off", slider.StoredText);

            // A stored value no stop offers is said as it is stored, until a stop is chosen.
            var kept = new OptionSlider { Options = Stops("off|Off", "low|Low"), Minimum = 0, Maximum = 1, TickFrequency = 1 };
            kept.Keep(new JValue("medium"));
            var keptValue = (IValueProvider)PeerOf(kept).GetPattern(PatternInterface.Value);
            Assert.Equal("medium", keptValue.Value);
            keptValue.SetValue("Off");                       // the stop it sits on: lets go of the kept value
            Assert.False(kept.IsKept);
            Assert.Equal("Off", keptValue.Value);

            // A number range has no words: its number says it.
            var range = new OptionSlider { Minimum = 0, Maximum = 10 };
            Assert.Null(PeerOf(range).GetPattern(PatternInterface.Value));
            Assert.NotNull(PeerOf(range).GetPattern(PatternInterface.RangeValue));
        });

        [Fact]
        public void TheSearchSaysTheSelectedResultWithWhereItIsAndThatNothingIsFound() => Sta(() =>
        {
            var entries = new List<SearchEntry>
            {
                new SearchEntry { Key = "answerTimeSeconds", Title = "Answer time", Where = "Game › Rounds" },
                new SearchEntry { Key = "blitzAnswerTimeSeconds", Title = "Answer time", Where = "Game › Blitz rounds" },
                new SearchEntry { Kind = SearchEntry.Page, Key = "game", Title = "Game" }
            };
            var layers = new Grid { Width = 700, Height = 500 };
            var window = new Window { Content = layers, Width = 700, Height = 500, ShowInTaskbar = false, WindowStyle = WindowStyle.None, Left = -20000, Top = -20000 };
            var bar = new SearchBar(window, layers, null, () => entries);
            bar.Open();
            bar.Box.Text = "answer";

            List<TextBlock> Titles() => All(layers).OfType<Border>().Where(b => b.Tag as string == SearchBar.RowTag)
                .Select(row => (TextBlock)((StackPanel)row.Child).Children[0]).ToList();
            bool Said(TextBlock title) => AutomationProperties.GetLiveSetting(title) == AutomationLiveSetting.Polite;
            var titles = Titles();
            Assert.Equal(new[] { "Answer time, Game › Rounds", "Answer time, Game › Blitz rounds" }, titles.Select(AutomationProperties.GetName));
            Assert.True(Said(titles[0]));                    // the first is selected
            // A letter more that leaves the same result first: not said again.
            bar.Box.Text = "answer t";
            titles = Titles();
            Assert.Equal("Answer time, Game › Rounds", AutomationProperties.GetName(titles[0]));
            Assert.False(Said(titles[0]));
            bar.Move(1);
            Assert.True(Said(titles[1]));

            bar.Box.Text = "zebra";
            var none = All(layers).OfType<TextBlock>().Single(t => t.Text == Text.T("search.none", "zebra"));
            Assert.True(AutomationProperties.GetLiveSetting(none) == AutomationLiveSetting.Polite);
            bar.Close();
            window.Close();
        });
    }
}
