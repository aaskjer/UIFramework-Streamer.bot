using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace UIFramework.Tests
{
    /// <summary>3.0.4, stub 1.0.1: a dialog of the settings action runs on a background thread, so one nobody answered
    /// closes with Streamer.bot instead of keeping its process alive. A test shows no message box, so this one reads
    /// stub/Stub.cs: every thread the stub starts is a background one.</summary>
    public class Fixes304Tests
    {
        private static string Repo([System.Runtime.CompilerServices.CallerFilePath] string here = null) =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", ".."));

        private static string Stub() => File.ReadAllText(Path.Combine(Repo(), "stub", "Stub.cs")).Replace("\r\n", "\n");

        [Fact]
        public void EveryThreadTheStubStartsIsABackgroundOne()
        {
            string stub = Stub();
            var threads = Regex.Matches(stub, @"var (\w+) = new Thread\(").Cast<Match>().ToList();
            // A thread made another way would slip past the check below: make it the same way, or teach this test.
            Assert.Equal(Regex.Matches(stub, @"new Thread\(").Count, threads.Count);
            Assert.True(threads.Count >= 2, "the stub's dialogs (_tell, _ask) each start a thread");
            foreach (var thread in threads)
            {
                string name = thread.Groups[1].Value;
                int start = stub.IndexOf(name + ".Start();", thread.Index, StringComparison.Ordinal);
                Assert.True(start > thread.Index, "the thread at offset " + thread.Index + " is started as " + name + ".Start()");
                string setup = stub.Substring(thread.Index, start - thread.Index);
                Assert.True(Regex.IsMatch(setup, @"\{\s*IsBackground\s*=\s*true\s*\}|\b" + name + @"\.IsBackground\s*=\s*true\s*;"),
                    "a thread of the stub is a foreground one and would keep Streamer.bot alive after it closed:\n" + setup);
            }
        }

        [Fact]
        public void TheDialogTheStubWaitsOnIsOneOfThem()
        {
            string stub = Stub();
            int ask = stub.IndexOf("_ask = (text, buttons, icon) =>", StringComparison.Ordinal);
            Assert.True(ask > 0, "_ask is where it was");
            int join = stub.IndexOf("thread.Join();", ask, StringComparison.Ordinal);
            Assert.True(join > ask);
            Assert.Contains("{ IsBackground = true }", stub.Substring(ask, join - ask));
        }
    }
}
