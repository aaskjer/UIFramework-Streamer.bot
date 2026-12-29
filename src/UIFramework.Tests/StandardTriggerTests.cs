using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>The triggers UIFramework fires itself (UiWindow.StandardTriggers): declared in one line, listed as the
    /// project's own, and fired after a save and around a Twitch ad break. The update's is in UpdateNoticeTests.</summary>
    [Collection("AdBreak")]
    public class StandardTriggerTests : IDisposable
    {
        public void Dispose() => UiAdBreak.End();

        // The project's window, for one test: the template's own is empty.
        internal static void WithWindow(UiWindow window, Action test)
        {
            var field = typeof(UiSchema).GetField("Window");
            object before = field.GetValue(null);
            try
            {
                field.SetValue(null, window);
                test();
            }
            finally { field.SetValue(null, before); }
        }

        private static UiWindow Demo(bool saved = true, bool adBreaks = false) =>
            new UiWindow("Demo Game", releases: "aaskjer/Demo").StandardTriggers("Demo", "demo", saved: saved, adBreaks: adBreaks);

        private static string[] Codes(UiWindow window) => window.TriggerList.Select(t => (string)t["code"]).ToArray();

        private static bool Save(FakeCph cph, Action<UiSettings> saved = null) => UiHost.Handle(new Dictionary<string, object>
        {
            ["uiframework.request"] = "saved", ["uiframework.values"] = "{ \"token\": \"secret\" }", ["uiframework.var"] = "answer"
        }, cph, "Demo Game", "demo", "v1.0.0", "Demo Game/settings.json", saved: saved);

        [Fact]
        public void One_line_declares_them_and_leaves_out_what_the_project_cannot_fire()
        {
            Assert.Equal(new[] { "demo_onSettingsSaved", "demo_onUpdateAvailable" }, Codes(Demo()));
            Assert.Equal(new[] { "demo_onUpdateAvailable", "demo_onAdBreak", "demo_onAdBreakEnd" }, Codes(Demo(saved: false, adBreaks: true)));
            // Without a repository nothing can tell of a newer release.
            Assert.Equal(new[] { "demo_onSettingsSaved" }, Codes(new UiWindow("Demo Game").StandardTriggers("Demo", "demo")));
        }

        [Fact]
        public void They_are_registered_listed_and_tried_out_as_the_project_s_own()
        {
            var window = Demo(adBreaks: true);
            var cph = new FakeCph();
            UiTriggers.RegisterFrom(window, cph, "Demo Game");
            Assert.Equal("Demo: Settings Saved|demo_onSettingsSaved|Demo Game", cph.Registered[0]);
            Assert.Equal(4, cph.Registered.Count);

            var spec = SpecJson.Parse(window.ToJson());
            Assert.Equal(new[] { "Demo: Settings Saved", "Demo: Update Available", "Demo: Ad Break Started", "Demo: Ad Break Ended" }, spec.Triggers.Select(t => t.Name));
            Assert.All(spec.Triggers, t => Assert.NotEmpty(t.Args));

            Assert.Equal("fired", UiTriggers.FireFrom(window, cph, "demo_onUpdateAvailable"));
            Assert.Equal("https://github.com/aaskjer/Demo/releases", cph.Arguments["updateUrl"]);
            Assert.Equal(false, cph.Arguments["updatePrerelease"]);
        }

        [Fact]
        public void Every_language_has_their_descriptions()
        {
            foreach (string code in new[] { "de", "es", "fr", "pt-BR" })
            {
                var texts = Conventions.Load(code).Lang.Texts;
                Assert.All(Demo(adBreaks: true).TriggerList, t => Assert.True(texts.ContainsKey((string)t["what"]), code + ": " + t["what"]));
            }
        }

        [Fact]
        public void A_save_fires_after_the_project_s_own_work_and_carries_no_setting() => WithWindow(Demo(), () =>
        {
            var cph = new FakeCph();
            var order = new List<string>();
            cph.OnFiredWith = code => order.Add(code);
            Assert.True(Save(cph, s => order.Add("project")));
            Assert.Equal(new[] { "project", "demo_onSettingsSaved" }, order);
            var args = Assert.Single(cph.FiredWith).Value;
            Assert.Equal(new[] { "settingsFile=Demo Game/settings.json", "settingsProject=Demo Game" }, args.Select(a => a.Key + "=" + a.Value).OrderBy(a => a));
            Assert.Equal("", cph.Globals["answer"]);
        });

        [Fact]
        public void A_save_is_told_also_when_the_project_s_work_fails_and_a_failing_trigger_does_not_fail_the_save() => WithWindow(Demo(), () =>
        {
            var cph = new FakeCph();
            Assert.True(Save(cph, s => throw new InvalidOperationException("overlay")));
            Assert.Single(cph.FiredWith);
            Assert.Contains(cph.Log, l => l.Contains("overlay"));

            cph = new FakeCph { OnFiredWith = code => throw new InvalidOperationException("no event") };
            Assert.True(Save(cph));
            Assert.Equal("", cph.Globals["answer"]);
            Assert.Contains(cph.Log, l => l.StartsWith("error") && l.Contains("demo_onSettingsSaved") && l.Contains("no event"));
        });

        [Fact]
        public void Nothing_fires_that_the_window_does_not_declare()
        {
            var cph = new FakeCph();
            Assert.True(Save(cph));                                    // the bare template: no window at all
            WithWindow(new UiWindow("Demo Game").Trigger("Demo: Won", "demo_onWin"), () =>
            {
                Assert.True(Save(cph));
                Assert.Equal(1, UiAdBreak.Begin(cph, new Dictionary<string, object> { ["adLength"] = 1 }));
            });
            Assert.Empty(cph.FiredWith);
        }

        [Fact]
        public void An_ad_break_fires_at_its_start_and_once_its_length_has_passed() => WithWindow(Demo(adBreaks: true), () =>
        {
            var cph = new FakeCph();
            bool active = false, ended = false;
            cph.OnFiredWith = code => { if (code == "demo_onAdBreak") active = UiAdBreak.Active; };
            Assert.Equal(1, UiAdBreak.Begin(cph, new Dictionary<string, object> { ["adLength"] = 1L }, () => { ended = true; throw new InvalidOperationException(); }));
            Assert.True(active);
            Assert.Equal("demo_onAdBreak", Assert.Single(cph.FiredWith).Key);

            for (int i = 0; i < 100 && cph.FiredCount < 2; i++) Thread.Sleep(50);
            Assert.True(ended);                                        // the project's own work first, whatever becomes of it
            Assert.Equal(new[] { "demo_onAdBreak", "demo_onAdBreakEnd" }, cph.FiredWith.Select(f => f.Key));
            Assert.All(cph.FiredWith, f => Assert.Equal(1, f.Value["adLength"]));
        });

        [Fact]
        public void No_length_no_trigger_and_a_break_ended_early_fires_no_end() => WithWindow(Demo(adBreaks: true), () =>
        {
            var cph = new FakeCph();
            Assert.Equal(0, UiAdBreak.Begin(cph, new Dictionary<string, object>()));
            Assert.Empty(cph.FiredWith);

            UiAdBreak.Begin(cph, new Dictionary<string, object> { ["adLength"] = 1 });
            UiAdBreak.End();
            Thread.Sleep(1300);
            Assert.Equal("demo_onAdBreak", Assert.Single(cph.FiredWith).Key);
        });
    }
}
