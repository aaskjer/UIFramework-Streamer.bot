using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Newtonsoft.Json.Linq;

namespace UIFramework;

/// <summary>Opening links, loading logos, asking GitHub for the newest release.</summary>
public static class Web
{
    /// <summary>Opens a link: one the project declares (About, Help, its logo, a help text's), or a file of the
    /// window's own. It is checked as a project's answer is (<see cref="Opener"/>): a web address, a file or a
    /// folder, never a program or another kind of address; what is not opened leaves a line in the log.</summary>
    public static void OpenUrl(string url, IHostLog log, string prefix)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;
        Opener.Open(url, log, prefix);
    }

    /// <summary>What shows a folder in Explorer once it is there. Tests put their own in.</summary>
    public static Action<string> ShowFolder = folder => Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true })?.Dispose();

    /// <summary>Creates the folder where it is missing and shows it in Explorer; a warning in the log when that
    /// fails.</summary>
    public static void OpenFolder(string folder, IHostLog log, string prefix)
    {
        try
        {
            Directory.CreateDirectory(folder);
            ShowFolder(folder);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException
            || ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
        {
            log?.Warn($"{prefix ?? "[UIFramework]"} Could not open folder {ex.Message}");
        }
    }

    /// <summary>Downloads a picture in the background, then shows it in <paramref name="target"/> and hands it to
    /// <paramref name="onLoaded"/> on the image's thread; one that does not load leaves the image as it was.</summary>
    public static void LoadImageAsync(Image target, string url, Action<ImageSource> onLoaded = null)
    {
        if (string.IsNullOrWhiteSpace(url) || target == null)
            return;
        Dispatcher dispatcher = target.Dispatcher;
        Task.Run(() =>
        {
            try
            {
                byte[] bytes;
                using (var client = new System.Net.WebClient())
                    bytes = client.DownloadData(url);

                using var ms = new MemoryStream(bytes);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.StreamSource = ms;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();

                dispatcher.BeginInvoke(new Action(() =>
                {
                    target.Source = bmp;
                    onLoaded?.Invoke(bmp);
                }));
            }
            // On a task of its own, which nothing else guards: whatever fails, the image stays as it was.
            catch
            {
            }
        });
    }

    /// <summary>How long the release check waits for GitHub's answer. It runs beside the window and holds nothing
    /// up, so the wait is a generous one: in Streamer.bot's first minute after a start, an answer GitHub gives at
    /// once can take seconds to be handled, and three were too few.</summary>
    public static TimeSpan ReleaseCheckTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Asks GitHub for the newest release and returns its tag only when it is genuinely newer than
    /// the running version. Comparing the strings instead would announce an "update" for every tag that is
    /// merely different, an older one included.</summary>
    public static string LatestRelease(string gitHubRepo, string currentVersion, IHostLog log, string prefix) =>
        LatestReleaseOf(gitHubRepo, currentVersion, false, log, prefix)?.Tag;

    /// <summary>As <see cref="LatestRelease"/>, with whether the release is a pre-release; with
    /// <paramref name="stableOnly"/> the newest stable release only (<see cref="LoaderSettings.StableOnly"/>).</summary>
    public static ReleaseTag LatestReleaseOf(string gitHubRepo, string currentVersion, bool stableOnly, IHostLog log, string prefix)
    {
        if (string.IsNullOrWhiteSpace(gitHubRepo))
            return null;
        try
        {
            using var client = new HttpClient { Timeout = ReleaseCheckTimeout };
            client.DefaultRequestHeaders.Add("User-Agent", "StreamerbotVersionChecker/1.0");
            client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
            string json = client.GetStringAsync(ReleasesUrl(gitHubRepo)).GetAwaiter().GetResult();
            ReleaseTag latest = NewestRelease(json, stableOnly);
            if (latest == null || !IsNewerVersion(latest.Tag, currentVersion))
                return null;
            log?.Info($"{prefix} Update available {latest.Tag}" + (latest.Prerelease ? " (pre-release)" : " (stable)"));
            return latest;
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is InvalidOperationException
            || ex is FormatException || ex is ArgumentException || ex is Newtonsoft.Json.JsonException)
        {
            log?.Warn($"{prefix} Version check failed {ex.Message}");
            return null;
        }
    }

    /// <summary>A repository's recent releases, pre-releases included: only a round X.0.0 is a stable release, so
    /// GitHub's "latest release" would miss every version between them.</summary>
    public static string ReleasesUrl(string gitHubRepo) => $"https://api.github.com/repos/{gitHubRepo.Trim()}/releases?per_page=20";

    /// <summary>The highest version among the published releases of a <see cref="ReleasesUrl"/> answer, pre-releases
    /// included, drafts left out; null when there is none.</summary>
    public static string NewestTag(string releasesJson) => NewestRelease(releasesJson)?.Tag;

    /// <summary>The newest published release of a <see cref="ReleasesUrl"/> answer and whether it is a pre-release;
    /// with <paramref name="stableOnly"/> the newest that is none. Drafts are left out; null when there is none.</summary>
    public static ReleaseTag NewestRelease(string releasesJson, bool stableOnly = false)
    {
        ReleaseTag best = null;
        Version bestVersion = null;
        foreach (JObject release in JArray.Parse(releasesJson).OfType<JObject>())
        {
            bool prerelease = (bool?)release["prerelease"] == true;
            if ((bool?)release["draft"] == true || (stableOnly && prerelease))
                continue;
            string tag = (string)release["tag_name"];
            Version version = ParseVersion(tag);
            if (version != null && (bestVersion == null || version > bestVersion))
            {
                best = new ReleaseTag { Tag = tag, Prerelease = prerelease };
                bestVersion = version;
            }
        }
        return best;
    }

    /// <summary>Whether the release is newer than the game's version. A version that is no number ("", "dev") is never
    /// behind: .NET Framework's Version comparison throws on null.</summary>
    public static bool IsNewerVersion(string latestTag, string currentTag)
    {
        Version latest = ParseVersion(latestTag);
        Version current = ParseVersion(currentTag);
        return latest != null && current != null && latest > current;
    }

    /// <summary>A tag such as "v2.10.0", "2.1-beta" or "3" as a version with all four parts (missing ones 0), the
    /// leading v and any -suffix, +build or text after a space left out; null when it is no version.</summary>
    public static Version ParseVersion(string tag)
    {
        string text = (tag ?? "").Trim().TrimStart('v', 'V');
        int suffix = text.IndexOfAny(['-', '+', ' ']);
        if (suffix >= 0)
            text = text.Substring(0, suffix);
        if (!text.Contains("."))
            text += ".0";
        if (!Version.TryParse(text, out Version parsed))
            return null;
        return new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build), Math.Max(0, parsed.Revision));
    }
}

/// <summary>A release by its tag, and whether GitHub marks it a pre-release.</summary>
public sealed class ReleaseTag
{
    /// <summary>The release's tag ("v3.4.0").</summary>
    public string Tag;
    /// <summary>True for a pre-release, false for a stable release.</summary>
    public bool Prerelease;
}
