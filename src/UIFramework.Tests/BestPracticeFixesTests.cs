using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json.Linq;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>A pass over what .NET and WPF ask of a DLL that lives in another program's process: files shared
    /// with the project, what the window opens, web reads that stall, errors that went unseen, a window that was never
    /// shown, and what a screen reader hears in the customise mode.</summary>
    public class BestPracticeFixesTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "UIFramework.Tests", "bp-" + Guid.NewGuid().ToString("N"));

        public BestPracticeFixesTests() { Directory.CreateDirectory(_folder); }

        public void Dispose()
        {
            try
            {
                foreach (var file in Directory.GetFiles(_folder, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(_folder, true);
            }
            catch (Exception) { }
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

        private sealed class Lines : IHostLog
        {
            public readonly List<string> Said = new List<string>();
            public void Info(string message) { lock (Said) Said.Add("info: " + message); }
            public void Warn(string message) { lock (Said) Said.Add("warn: " + message); }
            public void Error(string message) { lock (Said) Said.Add("error: " + message); }
            public bool Has(string part) { lock (Said) return Said.Any(line => line.Contains(part)); }
        }

        private static readonly List<SettingColumn> Columns = new List<SettingColumn>
        {
            new SettingColumn { Key = "Date", Label = "Date" },
            new SettingColumn { Key = "Name", Label = "Name" },
            new SettingColumn { Key = "Note", Label = "Note" }
        };

        private static readonly Setting Birthdays = new Setting
            { Key = "birthdays", Kind = "list", File = "birthdays.json", Field = "birthdays", RowKey = "Date,Name", Columns = Columns };

        private const string Anna = "{'Date':'05-01','Name':'anna','Note':''}", Ben = "{'Date':'06-02','Name':'ben','Note':''}",
            Cleo = "{'Date':'07-03','Name':'cleo','Note':'from chat'}";

        // ---- A list file the project writes while the window saves -------------------------------------------

        [Fact]
        public void A_save_tried_again_merges_with_what_the_project_wrote_in_between()
        {
            string settingsPath = Path.Combine(_folder, "settings.json"), listPath = Path.Combine(_folder, "birthdays.json");
            File.WriteAllText(listPath, JObject.Parse("{'birthdays':[" + Anna + "," + Ben + "]}").ToString());
            var settings = new JObject { ["birthdays"] = JArray.Parse("[{'Date':'05-01','Name':'anna','Note':'cake'}," + Ben + "]") };
            var loaded = new Dictionary<string, JArray> { { "birthdays", JArray.Parse("[" + Anna + "," + Ben + "]") } };

            // The project has the file open while the window swaps its new one in, so the swap fails. The window has
            // read the file by then; before it tries again, the project lets go and writes a row a chat command added.
            // That happens in the pause between the tries, not on a thread of its own: timed against the pause, the
            // row could land between the next try's read and its swap, and be written over.
            var holder = new FileStream(listPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            bool projectWrote = false;
            Action<string> beforeRetry = SettingsStore.BeforeRetry;
            SettingsStore.BeforeRetry = path =>
            {
                if (projectWrote || !string.Equals(Path.GetFullPath(path), Path.GetFullPath(listPath), StringComparison.OrdinalIgnoreCase))
                {
                    beforeRetry(path);
                    return;
                }
                holder.Dispose();
                File.WriteAllText(listPath, JObject.Parse("{'birthdays':[" + Anna + "," + Ben + "," + Cleo + "]}").ToString());
                projectWrote = true;
            };
            try
            {
                Sidecars.Split(settings, new[] { Birthdays }, settingsPath, new HashSet<string> { "birthdays" }, null, loaded);
            }
            finally
            {
                SettingsStore.BeforeRetry = beforeRetry;
                holder.Dispose();
            }

            Assert.True(projectWrote, "the first swap went through, so the save was not tried again");
            var written = (JArray)JObject.Parse(File.ReadAllText(listPath))["birthdays"];
            Assert.Equal(new[] { "anna", "ben", "cleo" }, written.Select(row => (string)row["Name"]));
            Assert.Equal("cake", (string)written[0]["Note"]);
            Assert.True(JToken.DeepEquals(written, settings["birthdays"]), "the window does not get back what was written");
        }

        // ---- updates.json held by another program --------------------------------------------------------------

        [Fact]
        public void Update_state_that_could_not_be_read_is_not_written_over()
        {
            string folder = Path.Combine(_folder, "notices");
            Directory.CreateDirectory(folder);
            var keep = (Folder: UpdateNotices.Folder, InBackground: UpdateNotices.InBackground, Now: UpdateNotices.Now, Session: UpdateNotices.Session, Fetch: UpdateNotices.Fetch);
            UpdateNotices.Folder = folder;
            UpdateNotices.InBackground = false;
            UpdateNotices.Now = () => new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
            UpdateNotices.Session = () => "run-1";
            UpdateNotices.Fetch = url => throw new InvalidOperationException("offline");
            string state = "{ \"run\": { \"id\": \"run-1\", \"first\": \"2026-12-18T11:00:00.0000000Z\", \"notified\": true, \"games\": {} }, \"stubs\": { \"trivia\": \"0.9.0\" } }";
            File.WriteAllText(UpdateNotices.StatePath, state);
            try
            {
                // A virus scanner or a sync client holds the file: it cannot be read, but it could be replaced.
                string answer;
                using (new FileStream(UpdateNotices.StatePath, FileMode.Open, FileAccess.Read, FileShare.Delete))
                    answer = UpdateNotices.DueJson("hangman", "Hangman Game", "v13.1.1", null, null, null);
                Assert.Equal(state, File.ReadAllText(UpdateNotices.StatePath));
                Assert.Equal("", answer);          // asked again in a few seconds

                // Readable again: this run's notice was given, the state says so.
                Assert.Null(UpdateNotices.DueJson("hangman", "Hangman Game", "v13.1.1", null, null, null));
                Assert.Equal("0.9.0", (string)JObject.Parse(File.ReadAllText(UpdateNotices.StatePath))["stubs"]["trivia"]);
            }
            finally
            {
                UpdateNotices.Folder = keep.Folder;
                UpdateNotices.InBackground = keep.InBackground;
                UpdateNotices.Now = keep.Now;
                UpdateNotices.Session = keep.Session;
                UpdateNotices.Fetch = keep.Fetch;
            }
        }

        // ---- What the window opens ---------------------------------------------------------------------------

        [Fact]
        public void Files_Windows_runs_mounts_or_installs_are_not_opened()
        {
            foreach (string extension in new[] { ".chm", ".ws", ".wsc", ".py", ".pyw", ".xll", ".diagcab", ".iso", ".img", ".vhd", ".vhdx", ".theme", ".msu" })
            {
                string file = Path.Combine(_folder, "answer" + extension);
                File.WriteAllText(file, "");
                Assert.Null(Opener.Check(file, out string why));
                Assert.Equal(Text.T("open.program", Path.GetFullPath(file)), why);
            }
            // What only shows stays openable.
            string page = Path.Combine(_folder, "answer.html");
            File.WriteAllText(page, "");
            Assert.Equal(Path.GetFullPath(page), Opener.Check(page, out _));
        }

        [Fact]
        public void A_path_on_another_computer_is_refused_before_anything_looks_for_it()
        {
            foreach (string target in new[] { @"\\uiframework.invalid\share\a.html", "//uiframework.invalid/share/a.html", "file://uiframework.invalid/share/a.html" })
            {
                Assert.Null(Opener.Check(target, out string why));
                Assert.Equal(Text.T("open.network", target), why);
            }
            // A plain answer that starts like one is not looked for either: here a file that is there, by a device path.
            string file = Path.Combine(_folder, "there.txt");
            File.WriteAllText(file, "");
            Assert.True(Opener.LooksOpenable(file));
            Assert.False(Opener.LooksOpenable(@"\\?\" + file));
        }

        [Fact]
        public void A_link_the_project_declares_is_checked_before_it_is_opened()
        {
            var opened = new List<string>();
            var start = Opener.Start;
            var baseFolder = Opener.BaseFolder;
            Opener.Start = opened.Add;
            Opener.BaseFolder = () => _folder;
            try
            {
                // About, Help and the logo go through Web.OpenUrl, as a help text's link does.
                var log = new Lines();
                Web.OpenUrl(@"docs\missing-page.html", log, "[Demo]");
                Assert.Empty(opened);
                Assert.True(log.Has("[Demo] Not opened: "), string.Join(" | ", log.Said));

                Web.OpenUrl("https://github.com/aaskjer/UIFramework-Streamer.bot", log, "[Demo]");
                Assert.Equal(new[] { "https://github.com/aaskjer/UIFramework-Streamer.bot" }, opened);
            }
            finally
            {
                Opener.Start = start;
                Opener.BaseFolder = baseFolder;
            }
        }

        // ---- A damaged file whose .broken copy failed ----------------------------------------------------------

        [Fact]
        public void A_damaged_settings_file_without_its_copy_is_not_said_to_be_kept()
        {
            string path = Path.Combine(_folder, "settings.json");
            File.WriteAllText(path, "{ \"rounds\": 3, ");
            File.WriteAllText(path + ".broken", "an older copy");
            File.SetAttributes(path + ".broken", FileAttributes.ReadOnly);

            var load = new SettingsStore(path, new JObject { ["rounds"] = 5 }).Load();
            Assert.NotNull(load.Damaged);
            Assert.NotNull(load.NotKept);

            var text = (string)typeof(Shell).GetMethod("DamagedText", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { load, "settings.json" });
            Assert.DoesNotContain(Text.T("dialog.damaged.kept", "settings.json"), text);
            Assert.Contains(Text.T("dialog.damaged.notKept", "settings.json", load.NotKept), text);

            // Kept, it says so.
            File.SetAttributes(path + ".broken", FileAttributes.Normal);
            load = new SettingsStore(path, new JObject { ["rounds"] = 5 }).Load();
            Assert.Null(load.NotKept);
            text = (string)typeof(Shell).GetMethod("DamagedText", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { load, "settings.json" });
            Assert.Contains(Text.T("dialog.damaged.kept", "settings.json"), text);
        }

        [Fact]
        public void A_damaged_list_file_without_its_copy_leaves_a_warning()
        {
            string settingsPath = Path.Combine(_folder, "settings.json"), listPath = Path.Combine(_folder, "birthdays.json");
            File.WriteAllText(listPath, "{ \"birthdays\": [ ");
            File.WriteAllText(listPath + ".broken", "an older copy");
            File.SetAttributes(listPath + ".broken", FileAttributes.ReadOnly);
            var log = new Lines();
            Sidecars.Split(new JObject { ["birthdays"] = JArray.Parse("[" + Anna + "]") }, new[] { Birthdays }, settingsPath,
                new HashSet<string> { "birthdays" }, null, null, log, "[Demo]");
            Assert.True(log.Has("warn: [Demo] birthdays.json is damaged and could not be kept as birthdays.json.broken"), string.Join(" | ", log.Said));
        }

        // ---- Emote pictures ------------------------------------------------------------------------------------

        [Fact]
        public void An_emote_picture_is_decoded_at_the_size_it_is_shown() => Sta(() =>
        {
            var pixels = new byte[112 * 112 * 4];
            var source = BitmapSource.Create(112, 112, 96, 96, PixelFormats.Bgra32, null, pixels, 112 * 4);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source));
            byte[] png;
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                png = stream.ToArray();
            }
            var picture = (BitmapSource)typeof(EmotePictures).GetMethod("Decode", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { png });
            Assert.Equal(44, picture.PixelWidth);
            Assert.Equal(44, picture.PixelHeight);
        });

        [Fact]
        public void An_emote_lookup_whose_answer_stops_halfway_gives_up()
        {
            // A server that sends its headers and the first byte of the body, then nothing more.
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            TcpClient client = null;
            var serve = new Thread(() =>
            {
                try
                {
                    client = listener.AcceptTcpClient();
                    var stream = client.GetStream();
                    var request = new StringBuilder();
                    var buffer = new byte[1024];
                    while (!request.ToString().Contains("\r\n\r\n"))
                    {
                        int read = stream.Read(buffer, 0, buffer.Length);
                        if (read <= 0) return;
                        request.Append(Encoding.ASCII.GetString(buffer, 0, read));
                    }
                    var head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 1000\r\n\r\n[");
                    stream.Write(head, 0, head.Length);
                    stream.Flush();
                }
                catch (Exception) { }
            }) { IsBackground = true };
            serve.Start();
            Exception failed = null;
            var lookup = new Thread(() =>
            {
                try { typeof(EmotePictures).GetMethod("FetchPages", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { "http://127.0.0.1:" + port + "/emotes", null, null }); }
                catch (TargetInvocationException ex) { failed = ex.InnerException; }
            }) { IsBackground = true };
            lookup.Start();
            try
            {
                // Five seconds without a byte and it fails (the other sources still count); before, it waited five minutes.
                Assert.True(lookup.Join(TimeSpan.FromSeconds(20)), "the lookup still waits for the rest of the answer");
                Assert.NotNull(failed);
            }
            finally
            {
                serve.Join(5000);
                client?.Close();
                listener.Stop();
                lookup.Join(5000);
            }
        }

        // ---- The search ----------------------------------------------------------------------------------------

        [Fact]
        public void A_search_result_that_fails_reaches_the_window_s_handler() => Sta(() =>
        {
            var layers = new Grid { Width = 700, Height = 500 };
            var window = new Window { Content = layers, Width = 700, Height = 500, ShowInTaskbar = false, WindowStyle = WindowStyle.None, Left = -20000, Top = -20000 };
            var entries = new List<SearchEntry> { new SearchEntry { Key = "rounds", Title = "Rounds", Go = () => throw new InvalidOperationException("refresh failed") } };
            var bar = new SearchBar(window, layers, null, () => entries);
            bar.Open();
            bar.Box.Text = "rounds";
            // Out of the bar, as a rail click's failure: the window's dispatcher handler logs it and shows it under the red "i".
            var failure = Assert.Throws<InvalidOperationException>(() => bar.GoToSelected());
            Assert.Equal("refresh failed", failure.Message);
            Assert.False(bar.IsOpen);

            // So does a list of entries that cannot be made; the bar stays closed.
            var broken = new SearchBar(window, layers, null, () => throw new InvalidOperationException("no entries"));
            Assert.Equal("no entries", Assert.Throws<InvalidOperationException>(() => broken.Open()).Message);
            Assert.False(broken.IsOpen);
            Assert.Empty(layers.Children);
            window.Close();
        });

        // ---- A window whose build failed -----------------------------------------------------------------------

        private sealed class FailingPage : NoHooks
        {
            public Thread WindowThread;

            public override FrameworkElement BuildPage(string pageId, PageContext context)
            {
                WindowThread = Thread.CurrentThread;
                // The page's refresher fails when the page is first shown, while the window is still being built.
                context.Parts.OnShow(pageId, () => throw new InvalidOperationException("refresh failed"));
                return new TextBlock { Text = "probe" };
            }
        }

        [Fact]
        public void A_window_whose_build_failed_is_not_kept()
        {
            string settingsPath = Path.Combine(_folder, "settings.json");
            var schema = Schema.Parse(@"{ ""host"": ""broken"", ""version"": ""v1"", ""settingsFile"": ""x"", ""settings"": [],
                ""window"": { ""title"": ""Broken"", ""pages"": [ { ""id"": ""probe"", ""title"": ""Probe"", ""custom"": true } ] } }");
            var spec = Entry.SpecFor(schema, settingsPath);
            var hooks = new FailingPage();
            var log = new Lines();
            var runner = new Thread(() => { try { Entry.Show(spec, schema, log, hooks); } catch (Exception) { } }) { IsBackground = true };
            runner.Start();
            if (!runner.Join(20000))
            {
                Shell.Close(settingsPath);
                runner.Join(15000);
                Assert.Fail("the window was shown: its build did not fail");
            }
            Assert.True(log.Has("GUI thread error"), string.Join(" | ", log.Said));
            Assert.NotNull(hooks.WindowThread);
            var tipWindows = (HashSet<Window>)typeof(Ui).GetField("TipWindows", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            lock (tipWindows)
                Assert.DoesNotContain(tipWindows, window => window.Dispatcher.Thread == hooks.WindowThread);
        }

        // ---- The customise mode and a screen reader ------------------------------------------------------------

        [Fact]
        public void Fields_and_headings_in_the_customise_mode_are_named_for_a_screen_reader() => Sta(() =>
        {
            var schema = Schema.Parse(@"{ ""host"": ""demo"", ""settings"": [
                { ""key"": ""answerTime"", ""default"": 30, ""label"": ""Answer time"", ""section"": ""Rounds"" },
                { ""key"": ""blitz"", ""default"": false, ""label"": ""Blitz rounds"", ""section"": ""Rounds"" } ],
                ""window"": { ""title"": ""Demo"" } }");
            var spec = Entry.SpecFor(schema, Path.Combine(_folder, "settings.json"));
            spec.Customizing = true;
            Entry.Prepare(spec, schema);
            var ctx = Entry.ContextFor(spec, (JObject)spec.Defaults.DeepClone(), new WindowParts(), null, null);
            string pageId = spec.ResolvedSettings.First(s => s.Key == "answerTime").Page;
            var page = SchemaPage.Build(ctx, spec.ResolvedSettings, pageId);
            var frames = Walk(page).OfType<Border>().Where(b => b.Focusable).ToList();

            foreach (var (key, label) in new[] { ("answerTime", "Answer time"), ("blitz", "Blitz rounds") })
            {
                var box = frames.Single(b => Equals(b.Tag, key));
                var peer = UIElementAutomationPeer.CreatePeerForElement(box);
                Assert.NotNull(peer);
                Assert.Equal(label, peer.GetName());
            }
            var heading = frames.Single(b => Equals(b.ToolTip, Text.T("cust.drag.section")));
            var headingPeer = UIElementAutomationPeer.CreatePeerForElement(heading);
            Assert.NotNull(headingPeer);
            Assert.Equal("Rounds", headingPeer.GetName());
        });

        private static IEnumerable<DependencyObject> Walk(DependencyObject root)
        {
            yield return root;
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
                foreach (var below in Walk(child))
                    yield return below;
        }
    }
}
