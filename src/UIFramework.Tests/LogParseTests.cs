using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The Log page's reading of a game's log lines: the current format, fields with
    /// a fallback key, quoted values.</summary>
    public class LogParseTests
    {
        [Fact]
        public void TheCurrentFormatReads()
        {
            var e = LogEntry.Parse("[2026-11-07 13:35:50] WIN | User: alice | Platform: twitch | Guess: high | Word: 'apfel' | Change: +1234");
            Assert.Equal(new System.DateTime(2026, 11, 7, 13, 35, 50), e.Timestamp);
            Assert.Equal("WIN", e.Result);
            Assert.Equal("alice", e.User);
            Assert.Equal("twitch", e.Platform);
            Assert.Equal("high", e.Field("Guess"));
            Assert.Equal("apfel", e.Field("Word"));   // one pair of quotes is dropped
            Assert.Equal("+1234", e.Field("change"));  // keys ignore case
        }

        [Fact]
        public void ALineInTheColumnsFromBefore1_0_0StaysRaw()
        {
            var e = LogEntry.Parse("2026-10-25 11:27:02 MISS-LTTR   alice                       Letter: 'x' | Lives: 5/6");
            Assert.Equal(System.DateTime.MinValue, e.Timestamp);
            Assert.Equal("", e.User);
            Assert.Equal("", e.Field("Lives"));
            Assert.StartsWith("2026-10-25 11:27:02 MISS-LTTR", e.Raw);
        }

        [Fact]
        public void AHostInCodeNamesAnOutcomeAndItsColourItself()
        {
            var spec = new LogSpec();
            spec.Outcomes.Add(new System.Collections.Generic.KeyValuePair<string, string>("DUEL WIN", "WIN"));
            Assert.Equal("WIN", LogPage.OutcomeOf(spec, "DUEL WIN"));
            spec.Outcome = raw => "MINE";
            Assert.Equal("MINE", LogPage.OutcomeOf(spec, "DUEL WIN"));
            spec.ResultStyle = outcome => outcome == "MINE" ? PillStyle.Accent : PillStyle.None;
            Assert.Equal(PillStyle.Accent, LogPage.StyleOf(spec, "DUEL WIN"));
        }

        [Fact]
        public void AFieldCanNameSeveralKeys()
        {
            var e = LogEntry.Parse("[2026-11-07 13:35:50] GAME-OVER | User: bob | Platform: kick | Word was: apfel");
            Assert.Equal("apfel", e.Field("Word, Word was"));
            Assert.Equal("", e.Field("Nothing,Neither"));
        }

        [Fact]
        public void WhatIsNoLogLineStaysRaw()
        {
            foreach (var line in new[] { "", "hello there", "2026-13-45 99:99:99 X", "[not a time] WIN | User: a" })
            {
                var e = LogEntry.Parse(line);
                Assert.Equal(line, e.Raw);
                if (!line.StartsWith("[")) Assert.Equal(System.DateTime.MinValue, e.Timestamp);
            }
        }
    }
}
