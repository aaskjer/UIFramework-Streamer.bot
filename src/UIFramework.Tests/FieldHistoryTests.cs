using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The footer's button for the page in front: it takes back the last unsaved change on that page, and resets
    /// the page once none is left.</summary>
    public class FieldHistoryTests : IDisposable
    {
        private readonly List<string> _folders = new List<string>();

        public void Dispose()
        {
            Text.Use(Conventions.Default.Lang);
            foreach (var folder in _folders)
                try { Directory.Delete(folder, true); } catch (Exception) { }
        }

        private const string Fields = @"{ ""host"": ""demo"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [
                { ""key"": ""name"", ""default"": ""Ann"", ""page"": ""one"", ""label"": ""Name"" },
                { ""key"": ""bet"", ""default"": 10, ""page"": ""one"", ""label"": ""Bet"" },
                { ""key"": ""open"", ""default"": false, ""page"": ""one"", ""label"": ""Open"" },
                { ""key"": ""mode"", ""default"": ""a"", ""kind"": ""options"", ""options"": [ ""a"", ""b"", ""c"" ], ""page"": ""one"", ""label"": ""Mode"" },
                { ""key"": ""speed"", ""default"": 1, ""kind"": ""slider"", ""options"": [ ""1"", ""2"", ""3"" ], ""page"": ""one"", ""label"": ""Speed"" },
                { ""key"": ""stores"", ""default"": ""steam"", ""kind"": ""multi"", ""options"": [ ""steam"", ""gog"", ""epic"" ], ""page"": ""one"", ""label"": ""Stores"" },
                { ""key"": ""mods"", ""default"": """", ""kind"": ""namelist"", ""page"": ""one"", ""label"": ""Mods"" },
                { ""key"": ""words"", ""default"": [ { ""word"": ""a"", ""hint"": ""x"" } ], ""kind"": ""list"", ""page"": ""one"", ""label"": ""Words"", ""columns"": [ ""word"", ""hint"" ] },
                { ""key"": ""fill"", ""default"": """", ""kind"": ""action"", ""page"": ""one"", ""label"": ""Fill in"" },
                { ""key"": ""preset"", ""default"": ""easy"", ""kind"": ""options"", ""options"": [ ""easy"", ""hard"" ], ""ask"": true, ""page"": ""two"", ""label"": ""Preset"" },
                { ""key"": ""lives"", ""default"": 3, ""page"": ""two"", ""label"": ""Lives"" },
                { ""key"": ""time"", ""default"": 60, ""page"": ""two"", ""label"": ""Time"" },
                { ""key"": ""first"", ""default"": ""1"", ""page"": ""tabbed"", ""tab"": ""left"", ""label"": ""First"" },
                { ""key"": ""second"", ""default"": ""2"", ""page"": ""tabbed"", ""tab"": ""right"", ""label"": ""Second"" }MORE ],
              ""window"": { ""title"": ""Demo"", ""pages"": [ { ""id"": ""one"", ""title"": ""One"" }, { ""id"": ""two"", ""title"": ""Two"" },
                { ""id"": ""tabbed"", ""title"": ""Tabbed"", ""tabs"": [ { ""id"": ""left"", ""title"": ""Left"" }, { ""id"": ""right"", ""title"": ""Right"" } ] },
                PAGES{ ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }";

        private const string Weights = @", { ""key"": ""weights"", ""default"": [ { ""name"": ""a"", ""weight"": 2 }, { ""name"": ""b"", ""weight"": 1 } ], ""kind"": ""list"", ""page"": ""two"", ""label"": ""Weights"", ""columns"": [ { ""key"": ""name"", ""kind"": ""string"" }, { ""key"": ""weight"", ""kind"": ""int"" } ] },
                { ""key"": ""single"", ""default"": [ { ""v"": ""apple"" }, { ""v"": ""pear"" } ], ""kind"": ""list"", ""page"": ""two"", ""label"": ""Single"", ""columns"": [ { ""key"": ""v"", ""kind"": ""string"" } ] }";

        private const string Quiz = @", { ""key"": ""quiz"", ""default"": [ { ""q"": ""one"", ""a"": ""1"" } ], ""kind"": ""list"", ""page"": ""two"", ""label"": ""Quiz"", ""columns"": [ { ""key"": ""q"", ""kind"": ""text"" }, { ""key"": ""a"", ""kind"": ""string"" } ] }";

        private static string LongList(int rows) =>
            new JObject { ["words"] = new JArray(Enumerable.Range(0, rows).Select(i => new JObject { ["word"] = "word " + i, ["hint"] = "hint " + i })) }.ToString();

        private Opened Open(Func<string, JObject, string> answer = null, string settings = null, string more = "", string pages = "", bool customizing = false)
        {
            string folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "history-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            _folders.Add(folder);
            if (settings != null)
                File.WriteAllText(Path.Combine(folder, "settings.json"), settings);
            return new Opened(Fields.Replace("MORE", more).Replace("PAGES", pages), folder, answer, customizing);
        }

        // ---- One step back after the other -----------------------------------------------------------------

        [Fact]
        public void EachClickTakesBackTheLastChangeAndThenThePageCanBeReset()
        {
            using (var w = Open())
            {
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                w.Type("name", "Bob");
                w.On(() => w.Parts.Switches["open"].IsChecked = true);
                w.Type("bet", "25");
                Assert.Equal(Text.T("tip.undoPage"), w.PageButtonSays());
                Assert.Equal(Text.T("status.unsaved.many", 3), w.Status());

                w.PageButton();
                Assert.Equal("10", w.Box("bet"));
                Assert.Equal(Text.T("status.unsaved.many", 2), w.Status());
                w.PageButton();
                Assert.False(w.On(() => w.Parts.Switches["open"].IsChecked == true));
                Assert.Equal("Bob", w.Box("name"));
                w.PageButton();
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal(Text.T("status.clean"), w.Status());
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void EveryKindOfFieldGetsItsValueBack()
        {
            using (var w = Open())
            {
                w.Pick("mode", "b");
                w.Pick("mode", "c");                                        // gone through: one change, as the footer says
                w.On(() => w.Parts.Sliders["speed"].Value = 1);
                w.On(() => w.Parts.Sliders["speed"].Value = 2);
                w.On(() => w.Parts.Boxes["stores"].Text = "steam,gog");
                w.On(() => w.Parts.Boxes["stores"].Text = "steam,gog,epic");
                w.On(() => w.Parts.Boxes["mods"].Text = "ann");
                w.On(() => w.Parts.Boxes["mods"].Text = "ann,bob");
                Assert.Equal(Text.T("status.unsaved.many", 6), w.Status());

                w.PageButton();
                Assert.Equal("ann", w.Box("mods"));                         // names and boxes one by one
                w.PageButton();
                Assert.Equal("", w.Box("mods"));
                w.PageButton();
                Assert.Equal("steam,gog", w.Box("stores"));
                w.PageButton();
                Assert.Equal("steam", w.Box("stores"));
                Assert.Equal(Text.T("status.unsaved.many", 2), w.Status());
                w.PageButton();
                Assert.Equal("1", w.On(() => w.Parts.Sliders["speed"].StoredText));
                w.PageButton();
                Assert.Equal("a", w.Picked("mode"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void TypingIsOneChangeUntilAnotherFieldIsChanged()
        {
            using (var w = Open())
            {
                foreach (string typed in new[] { "B", "Bo", "Bob" })
                    w.Type("name", typed);
                w.Type("bet", "1");
                w.Type("name", "Bobby");
                w.PageButton();
                Assert.Equal("Bob", w.Box("name"));
                w.PageButton();
                Assert.Equal("10", w.Box("bet"));
                w.PageButton();
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void AFieldPutBackByHandIsNoChangeToTakeBack()
        {
            using (var w = Open())
            {
                w.Type("name", "Bob");
                w.Type("bet", "25");
                w.Type("name", "Ann");
                w.PageButton();
                Assert.Equal("10", w.Box("bet"));
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void AListGoesBackCellByCellAndRowByRow()
        {
            using (var w = Open(more: Weights))
            {
                string Rows() => w.On(() => w.Parts.Lists["weights"].Serialized);
                w.Go("two");
                string saved = Rows();
                w.TypeIn("weights", 0, "A", "Al", "Ali");
                string cell = Rows();
                w.TypeIn("weights", 1, "25");
                string other = Rows();
                w.Press("weights", Text.T("list.add"));
                w.TypeIn("weights", 4, "K", "Ka", "Kappa");                 // its weight is 0 meanwhile
                string row = Rows();
                w.RemoveRow("weights", 0);
                Assert.Equal(Text.T("status.unsaved.one"), w.Status());

                foreach (string before in new[] { row, other, cell, saved })
                {
                    w.PageButton();
                    Assert.Equal(before, Rows());
                }
                Assert.Equal(Text.T("status.clean"), w.Status());
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void ACellEmptiedAndTypedAnewIsOneChange()
        {
            using (var w = Open(more: Weights))
            {
                w.Go("two");
                string saved = w.On(() => w.Parts.Lists["single"].Serialized);
                w.TypeIn("single", 0, "appl", "a", "", "f", "fig");         // with nothing in it the row does not count
                w.PageButton();
                Assert.Equal(saved, w.On(() => w.Parts.Lists["single"].Serialized));
                // Emptied only: what it held comes back in its place, and no empty row stays beside it.
                w.TypeIn("single", 0, "");
                w.PageButton();
                Assert.Equal(new[] { "apple", "pear" }, w.Cells("single"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void ARowAddedAndTakenOutIsNoChange()
        {
            using (var w = Open(more: Weights))
            {
                w.Go("two");
                w.TypeIn("single", 1, "plum");
                w.Press("single", Text.T("list.add"));
                w.TypeIn("single", 2, "fig");
                w.RemoveRow("single", 2);
                w.PageButton();
                Assert.Equal(new[] { "apple", "pear" }, w.Cells("single"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void TheOtherRowsOfAListStayWhenOneGoesBack()
        {
            using (var w = Open(settings: LongList(60)))
            {
                List<TextBox> before = w.On(() => w.In<TextBox>(w.Parts.Lists["words"]));
                w.TypeIn("words", 20, "typed");
                w.PageButton();
                List<TextBox> after = w.On(() => w.In<TextBox>(w.Parts.Lists["words"]));
                Assert.Equal("word 10", w.On(() => after[w.FirstCell("words") + 20].Text));
                // Built anew is the one row, its two cells: all of them took a second with a hundred rows.
                Assert.Equal(2, after.Except(before).Count());
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void ATableGoesBackRowByRowAndShowsWhere()
        {
            using (var w = Open(more: Quiz, settings: @"{ ""quiz"": " + new JArray(Enumerable.Range(0, 80).Select(i => new JObject { ["q"] = "question " + i, ["a"] = "answer " + i })) + " }"))
            {
                w.Go("two");
                DataGrid grid = w.On(() => w.In<DataGrid>(w.Parts.Lists["quiz"]).Single());
                string saved = w.On(() => w.Parts.Lists["quiz"].Serialized);
                w.TypeInTable("quiz", 60, 1, "typed");
                w.On(() => w.Button().Focus());                             // leaves the cell, as a click on the button does
                w.On(() => grid.ScrollIntoView(grid.Items[0]));
                w.Settle();
                w.Next();
                Assert.Equal("typed", w.RowInTable("quiz"));
                w.PageButton();
                Assert.Equal(saved, w.On(() => w.Parts.Lists["quiz"].Serialized));
                Assert.Equal("question 60", w.RowInTable("quiz"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void ACellStillBeingTypedInIsTheChangeTakenBack()
        {
            using (var w = Open(more: Quiz))
            {
                w.Go("two");
                w.Type("lives", "5");
                w.TypeInTable("quiz", 0, 1, "one, typed");
                w.PageButton();                                             // pressed without the keyboard leaving the cell
                Assert.Equal("one", w.On(() => (string)w.Parts.Lists["quiz"].Value[0]["q"]));
                Assert.Equal("5", w.Box("lives"));
                w.PageButton();
                Assert.Equal("3", w.Box("lives"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void ABoxTickedAndClearedIsNoChange()
        {
            using (var w = Open())
            {
                w.On(() => w.Parts.Boxes["stores"].Text = "steam,gog");
                w.On(() => w.Parts.Boxes["stores"].Text = "steam,gog,epic");
                w.On(() => w.Parts.Boxes["stores"].Text = "steam,gog");
                w.PageButton();
                Assert.Equal("steam", w.Box("stores"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void AValueNoStopOffersComesBackToItsSlider()
        {
            using (var w = Open(settings: @"{ ""speed"": 7 }"))
            {
                Assert.Equal("7", w.On(() => w.Parts.Sliders["speed"].StoredText));
                w.On(() => w.Parts.Sliders["speed"].Value = 2);
                Assert.Equal("3", w.On(() => w.Parts.Sliders["speed"].StoredText));
                w.PageButton();
                Assert.True(w.On(() => w.Parts.Sliders["speed"].IsKept));
                Assert.Equal(JTokenType.Integer, w.On(() => w.Parts.Sliders["speed"].Stored.Type));
                Assert.Equal("7", w.On(() => w.Parts.Sliders["speed"].StoredText));
                Assert.Equal(Text.T("status.clean"), w.Status());
                // And moved again it lets go, as the first time.
                w.On(() => w.Parts.Sliders["speed"].Value = 1);
                Assert.Equal("2", w.On(() => w.Parts.Sliders["speed"].StoredText));
            }
        }

        // ---- The page in front -----------------------------------------------------------------------------

        [Fact]
        public void OnlyThePageInFrontIsTouched()
        {
            using (var w = Open())
            {
                w.Type("name", "Bob");
                w.Go("two");
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                w.Type("lives", "5");
                Assert.Equal(Text.T("tip.undoPage"), w.PageButtonSays());
                w.Go("one");
                w.PageButton();                                             // the last change was on the other page
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal("5", w.Box("lives"));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                Assert.Equal(Text.T("status.unsaved.one"), w.Status());
                w.Go("two");
                Assert.Equal(Text.T("tip.undoPage"), w.PageButtonSays());
                Assert.Equal(Text.T("tip.undoPage"), w.On(() => AutomationProperties.GetName(w.Button())));
            }
        }

        [Fact]
        public void AChangeOnAnotherTabComesToTheFront()
        {
            using (var w = Open())
            {
                w.Go("tabbed");
                w.Type("second", "22");
                PageTabs tabs = w.On(() => w.All<PageTabs>().Single());
                w.On(() => tabs.Select(0, false));
                w.PageButton();
                Assert.Equal(new[] { "second" }, w.Blinking());
                Assert.Equal("2", w.Box("second"));
                Assert.Equal(1, w.On(() => tabs.Selected));
            }
        }

        [Fact]
        public void AMessageThatIsNotTheOnePickedComesToTheFront()
        {
            const string messages = @", { ""key"": ""msgHi"", ""default"": ""Hi"", ""kind"": ""template"", ""page"": ""messages"", ""label"": ""Hello"" },
                { ""key"": ""msgBye"", ""default"": ""Bye"", ""kind"": ""template"", ""page"": ""messages"", ""label"": ""Goodbye"" }";
            using (var w = Open(more: messages, pages: @"""messages"", "))
            {
                ComboBox picker = w.On(() => w.All<ComboBox>().Single(c => c.Name == "MessagePicker"));
                void Message(string key) => w.On(() => picker.SelectedItem = picker.Items.OfType<ComboBoxItem>().First(i => i.Tag as string == key));
                w.Go(w.On(() => w.PageTitle("messages")));
                Message("msgBye");
                w.Type("msgBye", "See you");
                Message("msgHi");
                w.PageButton();
                Assert.Equal("Bye", w.Box("msgBye"));
                Assert.Equal("msgBye", w.On(() => ((ComboBoxItem)picker.SelectedItem).Tag as string));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        // ---- Resetting, saving ---------------------------------------------------------------------------------

        [Fact]
        public void AResetPageIsOneChange()
        {
            using (var w = Open(settings: @"{ ""name"": ""Zoe"", ""bet"": 99, ""lives"": 7 }"))
            {
                w.Answering(6 /* Yes */, () => w.Click(w.Button()));
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal("10", w.Box("bet"));
                Assert.Equal(Text.T("status.unsaved.many", 2), w.Status());
                w.PageButton();
                Assert.Equal(new[] { "name", "bet" }, w.Blinking());
                Assert.Equal("Zoe", w.Box("name"));
                Assert.Equal("99", w.Box("bet"));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                Assert.Equal("7", w.Box("lives"));
            }
        }

        [Fact]
        public void WhatIsSavedIsNotTakenBack()
        {
            using (var w = Open())
            {
                w.Type("name", "Bob");
                w.On(() => w.Click(w.All<Button>().First(b => b.Content as string == Text.T("btn.save"))));
                Assert.Equal(Text.T("status.saved"), w.Status());
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                w.Type("name", "Cleo");
                w.PageButton();
                Assert.Equal("Bob", w.Box("name"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void TheCustomiseModeHasNothingToTakeBack()
        {
            using (var w = Open(customizing: true))
            {
                Assert.False(w.On(() => w.Button().IsEnabled));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        // ---- The project's answers ----------------------------------------------------------------------------

        [Fact]
        public void WhatAButtonsAnswerSetsIsOneChangeAndTypingOnIsAnother()
        {
            using (var w = Open((name, settings) => name == "fill" ? @"{ ""set"": { ""name"": ""Set"", ""bet"": 50 } }" : null))
            {
                w.On(() => w.Click(w.All<Button>().First(b => b.Content as string == "Fill in")));
                Assert.True(w.Until(() => w.Box("bet") == "50"));
                w.Type("bet", "51");
                w.PageButton();
                Assert.Equal("50", w.Box("bet"));
                Assert.Equal("Set", w.Box("name"));
                w.PageButton();
                Assert.Equal("10", w.Box("bet"));
                Assert.Equal("Ann", w.Box("name"));
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(600)]
        public void WhatAFieldAskedForGoesBackWithIt(int slow)
        {
            // The user has other lives and another time than easy gives: what the project says to easy must not replace them.
            int asked = 0;
            string Answer(string name, JObject settings)
            {
                if (name != "preset") return null;
                Interlocked.Increment(ref asked);
                Thread.Sleep(slow);
                return (string)settings["preset"] == "hard" ? @"{ ""set"": { ""lives"": 1 } }" : @"{ ""set"": { ""lives"": 3, ""time"": 60 } }";
            }
            using (var w = Open(Answer, @"{ ""lives"": 4, ""time"": 45 }"))
            {
                w.Go("two");
                w.Pick("preset", "hard");
                Assert.True(w.Until(() => w.Box("lives") == "1"));
                w.PageButton();
                w.Wait(slow + 300);
                Assert.Equal("easy 4 45", w.Picked("preset") + " " + w.Box("lives") + " " + w.Box("time"));
                Assert.Equal(1, asked);
                Assert.Equal(Text.T("status.clean"), w.Status());
                // Taken back before the answer is there: it has nothing to go with any more.
                w.Pick("preset", "hard");
                w.PageButton();
                w.Wait(slow + 300);
                Assert.Equal("easy 4 45", w.Picked("preset") + " " + w.Box("lives") + " " + w.Box("time"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void AResetPageAndWhatItsFieldAskedForAreOneChange()
        {
            var late = new ManualResetEventSlim();
            string Answer(string name, JObject settings)
            {
                if (name != "preset") return null;
                // After the reset: a quick answer comes in the middle of it, and the defaults go over what it set.
                late.Wait(10000);
                return (string)settings["preset"] == "hard" ? @"{ ""set"": { ""lives"": 1, ""time"": 30 } }" : @"{ ""set"": { ""lives"": 5 } }";
            }
            using (var w = Open(Answer, @"{ ""preset"": ""hard"", ""lives"": 4, ""time"": 30 }"))
            {
                w.Go("two");
                w.Answering(6 /* Yes */, () => w.Click(w.Button()));
                late.Set();
                Assert.True(w.Until(() => w.Box("lives") == "5"));
                w.PageButton();
                w.Wait(500);
                Assert.Equal("hard 4 30", w.Picked("preset") + " " + w.Box("lives") + " " + w.Box("time"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(150)]
        public void ASliderOfPresetsThatIsNeverSavedGoesBackWithWhatItSet(int slow)
        {
            string Answer(string name, JObject settings)
            {
                if (name != "level") return null;
                Thread.Sleep(slow);
                return @"{ ""set"": { ""lives"": " + (string)settings["level"] + "0 } }";
            }
            using (var w = Open(Answer, more: @", { ""key"": ""level"", ""default"": 1, ""kind"": ""slider"", ""options"": [ ""1"", ""2"", ""3"", ""4"" ], ""transient"": true, ""ask"": true, ""page"": ""two"", ""label"": ""Level"" }"))
            {
                string Level() => w.On(() => w.Parts.Sliders["level"].StoredText);
                w.Go("two");
                w.Type("time", "61");
                for (int stop = 1; stop <= 3; stop++)
                {
                    int to = stop;
                    w.On(() => w.Parts.Sliders["level"].Value = to);
                    Assert.True(w.Until(() => w.Box("lives") == (to + 1) + "0"));
                }
                w.PageButton();                                             // dragged over three stops: one change
                w.Wait(slow + 300);
                Assert.Equal("1 3 61", Level() + " " + w.Box("lives") + " " + w.Box("time"));
                w.PageButton();
                Assert.Equal("60", w.Box("time"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void ASliderThatIsNeverSavedIsNoChangeByItself()
        {
            using (var w = Open(more: @", { ""key"": ""level"", ""default"": 1, ""kind"": ""slider"", ""options"": [ ""1"", ""2"" ], ""transient"": true, ""ask"": true, ""page"": ""two"", ""label"": ""Level"" }"))
            {
                w.Go("two");
                w.On(() => w.Parts.Sliders["level"].Value = 1);
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                w.Type("lives", "5");
                w.On(() => w.Parts.Sliders["level"].Value = 0);
                w.PageButton();
                Assert.Equal("3", w.Box("lives"));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void APresetWhoseAnswerCameAfterAnotherChangeGoesBackInTheEnd()
        {
            var late = new ManualResetEventSlim();
            string Answer(string name, JObject settings)
            {
                if (name != "level") return null;
                late.Wait(10000);
                return @"{ ""set"": { ""lives"": 20 } }";
            }
            using (var w = Open(Answer, more: @", { ""key"": ""level"", ""default"": 1, ""kind"": ""slider"", ""options"": [ ""1"", ""2"" ], ""transient"": true, ""ask"": true, ""page"": ""two"", ""label"": ""Level"" }"))
            {
                w.Go("two");
                w.On(() => w.Parts.Sliders["level"].Value = 1);
                w.Type("time", "61");
                late.Set();
                Assert.True(w.Until(() => w.Box("lives") == "20"));
                w.PageButton();
                Assert.Equal("3 61", w.Box("lives") + " " + w.Box("time"));
                w.PageButton();
                Assert.Equal("60", w.Box("time"));
                Assert.Equal("1", w.On(() => w.Parts.Sliders["level"].StoredText));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void AFieldThatIsNeverSavedAndAsksNothingStaysWhereItIs()
        {
            // The dropdown that picks what the page is about: undoing an edit does not turn to another.
            using (var w = Open(more: @", { ""key"": ""about"", ""default"": ""x"", ""kind"": ""options"", ""options"": [ ""x"", ""y"" ], ""transient"": true, ""page"": ""two"", ""label"": ""About"" }"))
            {
                w.Go("two");
                w.Pick("about", "y");
                w.Type("lives", "5");
                w.PageButton();
                Assert.Equal("3 y", w.Box("lives") + " " + w.Picked("about"));
            }
        }

        [Fact]
        public void APanelThatMovesAFieldThatAsksGoesBackWithAllOfIt()
        {
            string Answer(string name, JObject settings) =>
                name == "level" ? @"{ ""set"": { ""lives"": " + ((string)settings["level"] == "1" ? 3 : 1) + " } }"
                : name == "now" ? @"{ ""set"": { ""level"": " + ((int)settings["time"] >= 60 ? 1 : 2) + " } }" : null;
            using (var w = Open(Answer, @"{ ""lives"": 9 }", @", { ""key"": ""level"", ""default"": ""1"", ""kind"": ""slider"", ""options"": [ ""1"", ""2"" ], ""ask"": true, ""page"": ""two"", ""label"": ""Level"" },
                { ""key"": ""now"", ""default"": """", ""kind"": ""action"", ""auto"": true, ""page"": ""two"", ""label"": ""Now"" }"))
            {
                w.Go("two");
                w.Wait(700);
                w.Type("time", "30");
                Assert.True(w.Until(() => w.Box("lives") == "1"));
                w.PageButton();
                w.Wait(900);                                                // the panel asks again
                Assert.Equal("1 9 60", w.On(() => w.Parts.Sliders["level"].StoredText) + " " + w.Box("lives") + " " + w.Box("time"));
                Assert.Equal(Text.T("status.clean"), w.Status());
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void WhatIsSetAgainWhileTheSaveRunsGoesBackToWhatWasSaved()
        {
            string Answer(string name, JObject settings)
            {
                if (name != "preset") return null;
                if ((string)settings["preset"] == "easy") Thread.Sleep(500);
                return @"{ ""set"": { ""lives"": " + ((string)settings["preset"] == "hard" ? 1 : 2) + " } }";
            }
            using (var w = Open(Answer, @"{ ""lives"": 4 }"))
            {
                w.Check = settings => { Thread.Sleep(1200); return null; };
                w.Go("two");
                w.Pick("preset", "hard");
                Assert.True(w.Until(() => w.Box("lives") == "1"));
                w.Pick("preset", "easy");                                   // its answer comes while the save is checked
                w.Save();
                Assert.True(w.Until(() => w.Box("lives") == "2"));
                Assert.Equal(Text.T("status.unsaved.one"), w.Status());
                w.PageButton();
                Assert.Equal("1", w.Box("lives"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void APanelThatSetsAFieldByItselfDoesNotHoldTheUndoUp()
        {
            // The panel follows the fields and keeps the bet at a hundred times the length of the name.
            string Answer(string name, JObject settings) =>
                name == "odds" ? @"{ ""set"": { ""bet"": " + ((string)settings["name"]).Length * 100 + " } }" : null;
            using (var w = Open(Answer, more: @", { ""key"": ""odds"", ""default"": """", ""kind"": ""action"", ""auto"": true, ""page"": ""one"", ""label"": ""Odds"" }"))
            {
                Assert.True(w.Until(() => w.Box("bet") == "300"));
                // Nobody changed anything: there is nothing to take back.
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                w.On(() => w.Parts.Switches["open"].IsChecked = true);
                w.Type("name", "Robert");
                Assert.True(w.Until(() => w.Box("bet") == "600"));
                w.PageButton();
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal("300", w.Box("bet"));
                w.PageButton();
                Assert.False(w.On(() => w.Parts.Switches["open"].IsChecked == true));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
            }
        }

        [Fact]
        public void RowsTheProjectHandsOverAreNoChangeToTakeBack()
        {
            string Answer(string name, JObject settings) =>
                name == ProjectRows.RowsRequest + "notes" ? new JObject { ["rows"] = new JArray(new JObject { ["text"] = "of " + (string)settings["mode"] }) }.ToString() : null;
            using (var w = Open(Answer, more: @", { ""key"": ""notes"", ""default"": [], ""kind"": ""list"", ""rowsFrom"": ""mode"", ""page"": ""one"", ""label"": ""Notes"", ""columns"": [ { ""key"": ""text"", ""kind"": ""string"" } ] }"))
            {
                string Rows() => w.On(() => w.Parts.Lists["notes"].Serialized);
                Assert.True(w.Until(() => Rows().Contains("of a")));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                w.Pick("mode", "b");
                Assert.True(w.Until(() => Rows().Contains("of b")));
                w.PageButton();
                Assert.Equal("a", w.Picked("mode"));
                Assert.True(w.Until(() => Rows().Contains("of a")));
                Assert.Equal(Text.T("tip.resetPage"), w.PageButtonSays());
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        private const string Notes = @", { ""key"": ""notes"", ""default"": [], ""kind"": ""list"", ""rowsFrom"": ""mode"", ""page"": ""two"", ""label"": ""Notes"", ""columns"": [ { ""key"": ""text"", ""kind"": ""string"" } ] }";

        private static string OfMode(JObject settings) => new JObject { ["rows"] = new JArray(new JObject { ["text"] = "of " + (string)settings["mode"] }) }.ToString();

        [Fact]
        public void AFieldAListWithUnsavedRowsHoldsBackStaysTheLastChange()
        {
            using (var w = Open((name, settings) => name == ProjectRows.RowsRequest + "notes" ? OfMode(settings) : null, more: Notes))
            {
                bool Has(string row) => w.Until(() => w.Cells("notes").SequenceEqual(new[] { row }));
                Assert.True(Has("of a"));
                w.Type("name", "Bob");
                w.Pick("mode", "b");
                Assert.True(Has("of b"));
                w.Go("two");
                w.TypeIn("notes", 0, "edited");
                w.Go("one");
                w.PageButton();
                Assert.Equal("b Bob", w.Picked("mode") + " " + w.Box("name"));      // not the change before it
                Assert.Equal(Text.T("list.rows.saveFirst", "Notes"), w.Status());
                Assert.Equal(Text.T("tip.undoPage"), w.PageButtonSays());
                // Once the list is as it was, it goes.
                w.Go("two");
                w.PageButton();
                w.Go("one");
                w.PageButton();
                Assert.Equal("a Bob", w.Picked("mode") + " " + w.Box("name"));
                Assert.True(Has("of a"));
                w.PageButton();
                Assert.Equal("Ann", w.Box("name"));
                Assert.Equal(Text.T("status.clean"), w.Status());
            }
        }

        [Fact]
        public void RowsThatComeWhileTheUserTypesAreWhatTheListGoesBackTo()
        {
            var late = new ManualResetEventSlim();
            string Answer(string name, JObject settings)
            {
                if (name != ProjectRows.RowsRequest + "notes") return null;
                late.Wait(10000);
                return OfMode(settings);
            }
            using (var w = Open(Answer, more: Notes))
            {
                w.Go("two");
                w.Press("notes", Text.T("list.add"));
                w.TypeIn("notes", 0, "mine");
                late.Set();
                Assert.True(w.Until(() => w.On(() => w.Parts.Lists["notes"].LoadedRows?.Count == 1)));
                Assert.Equal(new[] { "mine" }, w.Cells("notes"));
                w.PageButton();
                Assert.Equal(new[] { "of a" }, w.Cells("notes"));
                Assert.Equal(Text.T("status.clean"), w.Status());
                // And the field that names the rows is free.
                w.Pick("mode", "b");
                Assert.True(w.Until(() => w.Cells("notes").SequenceEqual(new[] { "of b" })));
            }
        }

        // ---- From the number of unsaved changes to the changes ------------------------------------------------

        [Theory]
        [InlineData(0.0)]
        [InlineData(0.5)]
        [InlineData(1.0)]
        public void OfALongListTheRowComesIntoView(double from)
        {
            using (var w = Open(settings: LongList(60)))
            {
                ScrollViewer page = w.On(() => PageTabs.ScrollerOf((UIElement)w.Above(w.Parts.Lists["words"]).First(e => e is ScrollViewer)));
                void Scroll() { w.On(() => page.ScrollToVerticalOffset(page.ScrollableHeight * from)); w.Settle(); }
                // The one row with a ring, and whether all of it shows.
                string Pointed() => w.On(() =>
                {
                    Grid row = w.Ringed().OfType<Grid>().Single();
                    double top = row.TranslatePoint(new Point(0, 0), page).Y;
                    return w.In<TextBox>(row)[0].Text + (top >= 0 && top + row.ActualHeight <= page.ViewportHeight ? "" : " out of view");
                });
                w.TypeIn("words", 6, "typed");
                Scroll();
                w.Next();
                Assert.Equal("typed", Pointed());
                Scroll();
                w.PageButton();
                Assert.Equal("word 3", Pointed());
                // A row taken out: the one that stands there now.
                w.RemoveRow("words", 4);
                Scroll();
                w.Next();
                Assert.Equal("word 5", Pointed());
            }
        }

        [Fact]
        public void TheRoundStartsAnewOnceAllIsSaved()
        {
            using (var w = Open())
            {
                w.Go("two");
                w.Type("lives", "5");
                w.Type("time", "61");
                Assert.Equal("lives on two", w.Next());
                w.Save();
                w.Type("lives", "6");
                w.Type("time", "62");
                Assert.Equal("lives on two", w.Next());
            }
        }

        [Fact]
        public void ANameTakenOutDuringTheRoundSkipsNone()
        {
            using (var w = Open(settings: @"{ ""mods"": ""ann"" }"))
            {
                w.On(() => w.Parts.Boxes["mods"].Text = "ann,bob,cleo,dan");
                w.Type("lives", "5");
                Assert.Equal("chip bob on one", w.Next());
                Assert.Equal("chip cleo on one", w.Next());
                w.On(() => w.Parts.Boxes["mods"].Text = "ann,cleo,dan");    // one before it
                Assert.Equal("chip dan on one", w.Next());
                Assert.Equal("lives on two", w.Next());
                w.Go("one");
                Assert.Equal("chip cleo on one", w.Next());
                w.On(() => w.Parts.Boxes["mods"].Text = "ann,dan");         // the one itself
                Assert.Equal("chip dan on one", w.Next());
                Assert.Equal("lives on two", w.Next());
            }
        }

        [Fact]
        public void AValueWithoutABoxIsPointedAtAsWell()
        {
            using (var w = Open())
            {
                w.On(() => w.Parts.Boxes["stores"].Text = "steam,gog,other");
                Assert.Equal(Text.T("status.unsaved.many", 2), w.Status());
                Assert.Equal("box gog on one", w.Next());
                Assert.Equal("stores on one", w.Next());
                Assert.Equal("box gog on one", w.Next());
            }
        }

        [Fact]
        public void TheRingsGoByThemselves()
        {
            using (var w = Open())
            {
                w.Type("name", "Bob");
                w.Type("bet", "11");
                w.Next();
                Assert.Equal("bet on one", w.Next());                       // the one before is gone at once
                Assert.True(w.Until(() => w.Blinking().Count == 0));
            }
        }

        [Fact]
        public void TheNumberOfUnsavedChangesGoesFromOneToTheNextWithoutEnd()
        {
            using (var w = Open())
            {
                Assert.Null(w.Link());                                      // nothing to go to
                w.Type("second", "22");
                w.Type("lives", "5");
                w.Type("bet", "25");
                w.Type("name", "Bob");
                Assert.Equal(Text.T("status.unsaved.many", 4), w.Status());
                // The number in front: in a narrow window the footer cuts it.
                Assert.Equal(Text.T("status.unsaved.many", 4) + "\n" + Text.T("tip.unsaved"), w.On(() => w.StatusLine().ToolTip as string));
                for (int round = 0; round < 3; round++)
                {
                    Assert.Equal("name on one", w.Next());                  // as they stand on the pages, not as they were typed
                    Assert.Equal("bet on one", w.Next());
                    Assert.Equal("lives on two", w.Next());
                    Assert.Equal("second on tabbed", w.Next());
                    Assert.Equal(1, w.On(() => w.All<PageTabs>().Single().Selected));
                }
                // One goes: the round goes on without it.
                Assert.Equal("name on one", w.Next());
                w.Type("bet", "10");
                Assert.Equal("lives on two", w.Next());
                // From another page the round starts there.
                w.Go("tabbed");
                Assert.Equal("second on tabbed", w.Next());
                w.Go("two");
                Assert.Equal("lives on two", w.Next());
            }
        }

        [Fact]
        public void OneUnsavedChangeIsPointedAtAgainAndAgain()
        {
            using (var w = Open())
            {
                w.Type("lives", "5");
                Assert.Equal("lives on two", w.Next());
                Hyperlink link = w.Link();
                Assert.Equal("lives on two", w.Next());
                w.Type("lives", "6");
                w.Type("time", "61");
                Assert.Same(link, w.Link());                                // the keyboard stays on it while it counts
                w.On(() => w.Click(w.All<Button>().First(b => b.Content as string == Text.T("btn.save"))));
                Assert.Equal(Text.T("status.saved"), w.Status());
                Assert.Null(w.Link());
                w.Type("time", "62");
                Assert.Same(link, w.Link());
                Assert.Equal("time on two", w.Next());
            }
        }

        [Fact]
        public void EachBoxAndEachNameIsPointedAtForItself()
        {
            using (var w = Open(settings: @"{ ""stores"": ""steam"", ""mods"": ""ann,bob"" }"))
            {
                w.On(() => w.Parts.Boxes["stores"].Text = "gog,epic");
                w.On(() => w.Parts.Boxes["mods"].Text = "ann,cleo,dan");
                Assert.Equal(Text.T("status.unsaved.many", 6), w.Status());
                for (int round = 0; round < 2; round++)
                {
                    Assert.Equal("box steam on one", w.Next());
                    Assert.Equal("box gog on one", w.Next());
                    Assert.Equal("box epic on one", w.Next());
                    Assert.Equal("chip cleo on one", w.Next());
                    Assert.Equal("chip dan on one", w.Next());
                    Assert.Equal("mods on one", w.Next());           // bob is gone: the field stands for him
                }
            }
        }

        [Fact]
        public void AChangeThatIsHiddenRightNowIsPointedAtWhereItWouldStand()
        {
            using (var w = Open(more: @", { ""key"": ""extra"", ""default"": ""x"", ""page"": ""two"", ""label"": ""Extra"", ""showWhen"": ""open"" }", settings: @"{ ""open"": true }"))
            {
                w.Type("extra", "y");
                w.On(() => w.Parts.Switches["open"].IsChecked = false);
                Assert.Equal("open on one", w.Next());
                string where = w.Next();
                Assert.EndsWith(" on two", where);
                Assert.DoesNotContain("extra", where);
                Assert.Equal("open on one", w.Next());
            }
        }

        // ---- The window ---------------------------------------------------------------------------------------

        private sealed class Quiet : IHostLog
        {
            public void Info(string message) { }
            public void Warn(string message) { }
            public void Error(string message) { }
        }

        private sealed class Opened : NoHooks, IDisposable
        {
            private readonly string _settings;
            private readonly Func<string, JObject, string> _answer;
            private readonly Thread _runner;
            private readonly ManualResetEventSlim _built = new ManualResetEventSlim();
            private volatile PageContext _context;
            private volatile FrameworkElement _probe;
            private uint _thread;

            public Opened(string schemaJson, string folder, Func<string, JObject, string> answer, bool customizing)
            {
                _settings = Path.Combine(folder, "settings.json");
                _answer = answer;
                var schema = UIFramework.Schema.Parse(schemaJson);
                var spec = Entry.SpecFor(schema, _settings);
                spec.Customizing = customizing;
                _runner = new Thread(() => { try { Entry.Show(spec, schema, new Quiet(), this); } catch (Exception) { } }) { IsBackground = true };
                _runner.SetApartmentState(ApartmentState.STA);
                _runner.Start();
                if (!_built.Wait(15000))
                    throw new TimeoutException("The window was not built.");
                Settle();
            }

            public Func<JObject, string> Check;
            public override string Validate(JObject settings) => Check?.Invoke(settings);
            public override string Test(string name, JObject settings) => _answer?.Invoke(name, settings);
            public override FrameworkElement BuildPage(string pageId, PageContext context)
            {
                _context = context;
                _probe = new TextBlock { Text = "probe" };
                _thread = GetCurrentThreadId();
                _built.Set();
                return _probe;
            }

            public WindowParts Parts => _context.Parts;
            public T On<T>(Func<T> body) => _probe.Dispatcher.Invoke(body);
            public void On(Action body) => _probe.Dispatcher.Invoke(body);
            public void Settle() => _probe.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            /// <summary>Lets what may still come arrive: nothing tells that nothing will.</summary>
            public void Wait(int milliseconds) { Thread.Sleep(milliseconds); Settle(); }
            public void Save() { On(() => Click(All<Button>().First(b => b.Content as string == Text.T("btn.save")))); Settle(); }

            public string Box(string key) => On(() => Parts.Boxes[key].Text);
            public void Type(string key, string text) => On(() => Parts.Boxes[key].Text = text);
            public string Picked(string key) => On(() => ((ComboBoxItem)Parts.Combos[key].SelectedItem).Tag.ToString());
            public void Pick(string key, string value) => On(() => Parts.Combos[key].SelectedItem = Parts.Combos[key].Items.OfType<ComboBoxItem>().First(i => i.Tag?.ToString() == value));

            public List<T> All<T>() => All(Window.GetWindow(_probe)).OfType<T>().ToList();
            public List<T> In<T>(object node) => All(node).OfType<T>().ToList();
            public IEnumerable<DependencyObject> Above(DependencyObject node)
            {
                for (; node != null; node = LogicalTreeHelper.GetParent(node)) yield return node;
            }

            // ---- A list, typed in as the user does: its cells are counted row by row ----

            /// <summary>Where its cells begin among its boxes: the first is the search.</summary>
            public int FirstCell(string list) => In<TextBox>(Parts.Lists[list]).FindIndex(box => LogicalTreeHelper.GetParent(box) is Grid row && row.Children.OfType<Button>().Any());
            public string[] Cells(string list) => On(() => In<TextBox>(Parts.Lists[list]).Skip(FirstCell(list)).Select(box => box.Text).ToArray());
            public void TypeIn(string list, int cell, params string[] typed)
            {
                TextBox box = On(() => In<TextBox>(Parts.Lists[list])[FirstCell(list) + cell]);
                foreach (string text in typed) On(() => box.Text = text);
                Settle();
            }
            public void Press(string list, string button) { On(() => Click(In<Button>(Parts.Lists[list]).First(b => b.Content as string == button))); Settle(); }
            public void RemoveRow(string list, int row) { On(() => Click(In<Button>(Parts.Lists[list]).Where(b => b.ToolTip as string == Text.T("list.removeRow")).ElementAt(row))); Settle(); }

            /// <summary>Types into a cell of a table and leaves the keyboard in it.</summary>
            public void TypeInTable(string list, int row, int column, string text)
            {
                DataGrid grid = On(() => In<DataGrid>(Parts.Lists[list]).Single());
                On(() => grid.ScrollIntoView(grid.Items[row]));
                Settle();
                On(() =>
                {
                    grid.CurrentCell = new DataGridCellInfo(grid.Items[row], grid.Columns[column]);
                    grid.Focus();
                    grid.BeginEdit();
                });
                Settle();
                On(() => ((TextBox)grid.Columns[column].GetCellContent(grid.Items[row])).Text = text);
            }

            /// <summary>The row of a table with a ring around it, by its question; it has to be in view.</summary>
            public string RowInTable(string list) => On(() =>
            {
                DataGrid grid = In<DataGrid>(Parts.Lists[list]).Single();
                DataGridRow row = Enumerable.Range(0, grid.Items.Count).Select(i => (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(i)).Single(r => r != null && Rings(r));
                double top = row.TranslatePoint(new Point(0, 0), grid).Y;
                Assert.InRange(top, 0, grid.ActualHeight - row.ActualHeight);
                return ((TextBlock)grid.Columns[1].GetCellContent(row)).Text;
            });
            private static IEnumerable<object> All(object node)
            {
                yield return node;
                if (node is DependencyObject d)
                    foreach (var child in LogicalTreeHelper.GetChildren(d))
                        foreach (var below in All(child))
                            yield return below;
            }

            public string PageTitle(string id) => _context.Spec.Pages.First(p => p.Id == id).Title;

            /// <summary>Goes to a page by its entry in the rail.</summary>
            public void Go(string page)
            {
                On(() =>
                {
                    var item = All<Border>().First(b => b.Name.StartsWith("Rail", StringComparison.Ordinal) && string.Equals(AutomationProperties.GetName(b), page, StringComparison.OrdinalIgnoreCase));
                    foreach (var e in new[] { UIElement.MouseLeftButtonDownEvent, UIElement.MouseLeftButtonUpEvent })
                        item.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = e });
                });
                Settle();
            }

            /// <summary>The footer's button for the page, whichever of the two it is right now.</summary>
            public Button Button() => All<Button>().Single(b => b.ToolTip as string == Text.T("tip.resetPage") || b.ToolTip as string == Text.T("tip.undoPage"));
            public string PageButtonSays() => On(() => Button().ToolTip as string);
            public void PageButton()
            {
                // A question would hold the test up: with something to take back the button asks none.
                Assert.Equal(Text.T("tip.undoPage"), PageButtonSays());
                On(() => Click(Button()));
                Settle();
            }

            public void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));

            public string Status() => On(() => StatusLine().Text);

            public TextBlock StatusLine() => All<TextBlock>().First(t => t.TextTrimming == TextTrimming.CharacterEllipsis && t.TextAlignment == TextAlignment.Right);

            /// <summary>The number of unsaved changes as a link; null while the status says something else.</summary>
            public Hyperlink Link() => On(() => StatusLine().Inlines.FirstInline as Hyperlink);

            /// <summary>Clicks it and says what blinks then, and on which page.</summary>
            public string Next()
            {
                Hyperlink link = Link();
                On(() => link.RaiseEvent(new RoutedEventArgs(Hyperlink.ClickEvent, link)));
                Settle();
                string page = On(() => _context.Spec.Pages.Single(p => p.Title == All<TextBlock>().First(t => t.FontSize == 15 && t.FontWeight == FontWeights.SemiBold && _context.Spec.Pages.Any(q => q.Title == t.Text)).Text).Id);
                return string.Join("+", Blinking()) + " on " + page;
            }

            private static bool Rings(FrameworkElement e) => AdornerLayer.GetAdornerLayer(e)?.GetAdorners(e)?.Any(a => a.GetType().Name == "Ring") == true;
            public List<FrameworkElement> Ringed() => All<FrameworkElement>().Where(Rings).ToList();

            /// <summary>What has a ring around it right now: a field by its key, a box or a name of one for itself.</summary>
            public List<string> Blinking() => On(() => Ringed().Select(e =>
                {
                    Assert.True(e.IsVisible, "what blinks does not show");
                    return e is CheckBox box && box.Tag is string value ? "box " + value
                        : e is Border chip && chip.Child is StackPanel row && row.Children[0] is TextBlock name ? "chip " + name.Text
                        : Parts.Elements.FirstOrDefault(p => ReferenceEquals(p.Value, e)).Key ?? e.GetType().Name;
                }).ToList());

            public bool Until(Func<bool> done)
            {
                for (var watch = Stopwatch.StartNew(); watch.ElapsedMilliseconds < 10000; Thread.Sleep(20))
                    if (done()) return true;
                return done();
            }

            /// <summary>Runs what asks a question on the window's thread and answers it.</summary>
            public void Answering(int button, Action body)
            {
                var done = new ManualResetEventSlim();
                _probe.Dispatcher.BeginInvoke(new Action(() => { try { body(); } finally { done.Set(); } }));
                IntPtr question = IntPtr.Zero;
                Assert.True(Until(() =>
                {
                    EnumThreadWindows(_thread, (hwnd, l) =>
                    {
                        var name = new System.Text.StringBuilder(64);
                        GetClassName(hwnd, name, name.Capacity);
                        if (name.ToString() == "#32770") question = hwnd;
                        return true;
                    }, IntPtr.Zero);
                    return question != IntPtr.Zero;
                }), "no question came");
                PostMessage(question, 0x0111 /* WM_COMMAND */, (IntPtr)button, IntPtr.Zero);
                Assert.True(done.Wait(15000), "the window did not go on after the answer");
                Settle();
            }

            private delegate bool EnumProc(IntPtr hwnd, IntPtr l);
            [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, EnumProc proc, IntPtr l);
            [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int size);
            [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr w, IntPtr l);
            [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

            public void Dispose()
            {
                Shell.Close(_settings);
                _runner.Join(15000);
                Text.Use(Conventions.Default.Lang);
            }
        }
    }
}
