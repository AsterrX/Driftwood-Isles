using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace Driftwood;

/// <summary>
/// Updates the game in place. At start it asks GitHub for the newest release; when there's a newer one the title screen
/// offers it. Yes downloads the installer for this computer, checks it against the release's SHA256SUMS.txt, closes the
/// game, installs it over this copy and opens it again. Saves live elsewhere (Paths.Data), so nothing is lost.
/// Mac: the .app is swapped for the one in the .dmg. Windows: the installer runs silently into the same folder.
/// </summary>
public static class Updater
{
    const string Repo = "AsterrX/Driftwood-Isles";
    public static string Releases => $"https://github.com/{Repo}/releases/latest";

    /// <summary>idle, found (a newer version is out), downloading, installing, failed.</summary>
    public static volatile string State = "idle";
    public static string Latest, Error;
    public static float Progress;
    static string assetUrl, assetName, sumsUrl;

    static readonly HttpClient http = MakeClient();
    static HttpClient MakeClient()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("DriftwoodIsles-Updater");    // GitHub wants a User-Agent; nothing about the player
        return h;
    }

    /// <summary>The running version. DI_FAKE_VERSION pretends to be older, to try the updater out.</summary>
    static string Current => Environment.GetEnvironmentVariable("DI_FAKE_VERSION") ?? PatchNotes.Current;

    /// <summary>On a Mac, the .app this copy runs from (null when it isn't one, like when testing from the build folder).</summary>
    static string AppBundle
    {
        get
        {
            var over = Environment.GetEnvironmentVariable("DI_UPDATE_TARGET");    // tests swap a copy, not the real one
            if (over != null) return over.TrimEnd('/');
            var d = AppContext.BaseDirectory;
            int i = d.IndexOf(".app/", StringComparison.Ordinal);
            return i < 0 ? null : d[..(i + 4)];
        }
    }

    /// <summary>Which file of a release is the one for this computer.</summary>
    static string Suffix =>
        OperatingSystem.IsWindows() ? "-Windows-Setup.exe" :
        OperatingSystem.IsMacOS() ? (RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "-Mac-AppleSilicon.dmg" : "-Mac-Intel.dmg") : null;

    public static bool CanInstall => Suffix != null && (OperatingSystem.IsWindows() || AppBundle != null);

    /// <summary>Looks for a newer version, in the background. Quietly does nothing when offline.</summary>
    public static void Check()
    {
        if (Suffix == null || State != "idle") return;
        Task.Run(async () =>
        {
            try
            {
                using var doc = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
                var root = doc.RootElement;
                string tag = root.GetProperty("tag_name").GetString()?.TrimStart('v');
                if (tag == null || !Version.TryParse(tag, out var latest) || !Version.TryParse(Current, out var now) || latest <= now) { Console.WriteLine($"update check: {tag} is not newer than {Current}"); return; }
                if (Game.Settings.SkipUpdate == tag) { Console.WriteLine($"update check: {tag} was skipped"); return; }
                foreach (var a in root.GetProperty("assets").EnumerateArray())
                {
                    string name = a.GetProperty("name").GetString(), url = a.GetProperty("browser_download_url").GetString();
                    if (name.EndsWith(Suffix)) { assetName = name; assetUrl = url; }
                    if (name == "SHA256SUMS.txt") sumsUrl = url;
                }
                if (assetUrl == null) return;
                Latest = tag;
                State = "found";
            }
            catch (Exception e) { Console.WriteLine("update check: " + e.Message); }
        });
    }

    public static void Later(bool skipThisOne)
    {
        if (skipThisOne && Latest != null) { Game.Settings.SkipUpdate = Latest; Game.Settings.Save(); }
        State = "idle-dismissed";
    }

    /// <summary>Downloads, checks and installs. When it's ready the game closes and the new one opens.</summary>
    public static void Start()
    {
        if (State != "found" && State != "failed") return;
        if (!CanInstall) { Fail("This copy can't update itself. Get the new version from the website."); return; }
        State = "downloading"; Progress = 0; Error = null;
        Task.Run(async () =>
        {
            try
            {
                string dir = Path.Combine(Path.GetTempPath(), "driftwood-update-" + Latest);
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, assetName);
                await Download(assetUrl, file);
                if (sumsUrl != null)
                {
                    string sums = await http.GetStringAsync(sumsUrl);
                    string want = sums.Split('\n').Select(l => l.Trim()).Where(l => l.EndsWith(assetName)).Select(l => l.Split(' ')[0]).FirstOrDefault();
                    string got;
                    using (var fs = File.OpenRead(file)) got = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
                    if (want == null || want != got) throw new Exception("the download didn't check out. Try again");
                }
                State = "installing";
                if (OperatingSystem.IsMacOS()) InstallMac(dir, file); else InstallWindows(dir, file);
                // the helper waits for us to close, then swaps the files and opens the new version
                Game.Running = false;
            }
            catch (Exception e) { Fail("Couldn't update: " + e.Message.TrimEnd('.') + "."); }
        });
    }

    static void Fail(string why) { Error = why; State = "failed"; }

    static async Task Download(string url, string to)
    {
        using var res = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        res.EnsureSuccessStatusCode();
        long total = res.Content.Headers.ContentLength ?? 0, got = 0;
        await using var src = await res.Content.ReadAsStreamAsync();
        await using var dst = File.Create(to);
        var buf = new byte[1 << 16];
        int n;
        while ((n = await src.ReadAsync(buf)) > 0)
        {
            await dst.WriteAsync(buf.AsMemory(0, n));
            got += n;
            if (total > 0) Progress = (float)got / total;
        }
    }

    static string Q(string s) => "'" + s.Replace("'", "'\\''") + "'";     // quoted for bash

    static void InstallMac(string dir, string dmg)
    {
        string app = AppBundle, parent = Path.GetDirectoryName(app);
        if (!IsWritable(parent)) throw new Exception($"no permission to change {parent}. Open the downloaded file in {dir} instead");
        string mnt = Path.Combine(dir, "mnt");
        Directory.CreateDirectory(mnt);
        Run("/usr/bin/hdiutil", "attach", "-nobrowse", "-readonly", "-noautoopen", "-mountpoint", mnt, dmg);
        string fresh = Directory.GetDirectories(mnt, "*.app").FirstOrDefault() ?? throw new Exception("the download has no game in it");
        string script = Path.Combine(dir, "update.sh");
        File.WriteAllText(script, $"""
            #!/bin/bash
            # waits for the game to close, swaps in the new one (putting the old one back if anything fails), then opens it
            while kill -0 {Environment.ProcessId} 2>/dev/null; do sleep 0.3; done
            OLD={Q(app)}
            rm -rf "$OLD.old"
            if mv "$OLD" "$OLD.old" && /usr/bin/ditto {Q(fresh)} "$OLD"; then rm -rf "$OLD.old"; else rm -rf "$OLD"; mv "$OLD.old" "$OLD"; fi
            /usr/bin/xattr -dr com.apple.quarantine "$OLD" 2>/dev/null
            /usr/bin/hdiutil detach {Q(mnt)} -quiet
            [ -z "$DI_UPDATE_NO_OPEN" ] && /usr/bin/open "$OLD"
            echo done > {Q(Path.Combine(dir, "finished"))}
            """.Replace("\r", ""));
        Process.Start(new ProcessStartInfo("/bin/bash") { UseShellExecute = false, ArgumentList = { script } });
    }

    static void InstallWindows(string dir, string setup)
    {
        string here = AppContext.BaseDirectory.TrimEnd('\\', '/');
        string cmd = Path.Combine(dir, "update.cmd");
        // NSIS: /S is silent, /D= picks the folder and must come last, unquoted
        File.WriteAllText(cmd, $"""
            @echo off
            :wait
            tasklist /FI "PID eq {Environment.ProcessId}" 2>nul | find " {Environment.ProcessId} " >nul && (timeout /t 1 /nobreak >nul & goto wait)
            "{setup}" /S /D={here}
            start "" "{Path.Combine(here, "DriftwoodIsles.exe")}"
            """);
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"{cmd}\"") { UseShellExecute = false, CreateNoWindow = true });
    }

    static bool IsWritable(string folder)
    {
        try { string probe = Path.Combine(folder, ".driftwood-write-test"); File.WriteAllText(probe, ""); File.Delete(probe); return true; }
        catch { return false; }
    }

    static void Run(string exe, params string[] args)
    {
        var p = new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) p.ArgumentList.Add(a);
        using var pr = Process.Start(p);
        pr.WaitForExit(60000);
        if (pr.ExitCode != 0) throw new Exception(pr.StandardError.ReadToEnd().Trim());
    }

    /// <summary>Opens the releases page, for when updating in place isn't possible.</summary>
    public static void OpenPage() => Raylib_cs.Raylib.OpenURL(Releases);
}
