// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DevSweep.Business.Utilities.Scanning;

public static partial class GitInfo
{
    /// <summary>Walks up from <paramref name="dir"/> (not above <paramref name="stopAt"/>) to find a repo root.</summary>
    public static string? FindRepoRoot(string dir, string stopAt)
    {
        var current = new DirectoryInfo(dir);
        while (current is not null && PathUtil.IsSameOrUnder(current.FullName, stopAt))
        {
            var git = Path.Combine(current.FullName, ".git");
            if (Directory.Exists(git) || File.Exists(git)) return current.FullName;
            current = current.Parent;
        }
        return null;
    }

    [GeneratedRegex(@"> (\d{9,11}) [+-]\d{4}\t")]
    private static partial Regex ReflogTimestamp();

    /// <summary>
    /// Last activity in a repo: the newer of the last HEAD reflog entry and the index file time.
    /// No process is started, so this is cheap enough for hundreds of repos.
    /// </summary>
    public static DateTimeOffset? LastActivity(string repoRoot)
    {
        var gitDir = Path.Combine(repoRoot, ".git");
        if (!Directory.Exists(gitDir)) return null;
        DateTimeOffset? best = null;
        try
        {
            var log = Path.Combine(gitDir, "logs", "HEAD");
            if (File.Exists(log))
            {
                var last = ReadLastLine(log);
                var m = last is null ? null : ReflogTimestamp().Match(last);
                if (m is { Success: true } && long.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var secs))
                    best = DateTimeOffset.FromUnixTimeSeconds(secs);
            }
            var index = Path.Combine(gitDir, "index");
            if (File.Exists(index))
            {
                var t = new DateTimeOffset(File.GetLastWriteTimeUtc(index));
                if (best is null || t > best) best = t;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return best;
    }

    private static string? ReadLastLine(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var len = fs.Length;
        if (len == 0) return null;
        var take = (int)Math.Min(len, 8192);
        fs.Seek(-take, SeekOrigin.End);
        var buf = new byte[take];
        fs.ReadExactly(buf);
        var text = System.Text.Encoding.UTF8.GetString(buf).TrimEnd('\n', '\r');
        var i = text.LastIndexOf('\n');
        return i >= 0 ? text[(i + 1)..] : text;
    }

    /// <summary>True when tracked files have uncommitted changes. Null when git is unavailable.</summary>
    public static async Task<bool?> HasUncommittedChangesAsync(string repoRoot, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo("git")
            {
                ArgumentList = { "-C", repoRoot, "status", "--porcelain", "--untracked-files=no" },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p is null) return null;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            var outTask = p.StandardOutput.ReadToEndAsync(timeout.Token);
            _ = p.StandardError.ReadToEndAsync(timeout.Token);
            try { await p.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException)
            {
                try { p.Kill(entireProcessTree: true); } catch { /* already gone */ }
                ct.ThrowIfCancellationRequested();
                return null;
            }
            if (p.ExitCode != 0) return null;
            return (await outTask).Trim().Length > 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null; // git not installed
        }
    }
}
