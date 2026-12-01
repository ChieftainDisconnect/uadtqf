using System.Text.Json;

namespace DevSweep.Business.Utilities.Scanning;

/// <summary>Finds versions in the NuGet global packages folder that no scanned project uses.</summary>
public sealed class NuGetScanner(AppSettings settings)
{
    public static string DefaultCachePath()
    {
        var env = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
        if (!string.IsNullOrWhiteSpace(env)) return PathUtil.Normalize(env);
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
    }

    /// <summary>Reads package/version pairs from obj/project.assets.json of each .NET project.</summary>
    public static (Dictionary<string, int> Uses, int WithAssets, int WithoutAssets) ReadUsage(IEnumerable<string> dotnetProjectDirs)
    {
        var uses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int with = 0, without = 0;
        foreach (var dir in dotnetProjectDirs)
        {
            var assets = Path.Combine(dir, "obj", "project.assets.json");
            if (!File.Exists(assets)) { without++; continue; }
            try
            {
                using var stream = File.OpenRead(assets);
                using var doc = JsonDocument.Parse(stream);
                if (!doc.RootElement.TryGetProperty("libraries", out var libs)) { without++; continue; }
                with++;
                foreach (var lib in libs.EnumerateObject())
                {
                    if (lib.Value.TryGetProperty("type", out var type) && type.GetString() != "package") continue;
                    var key = lib.Name.ToLowerInvariant();
                    uses[key] = uses.GetValueOrDefault(key) + 1;
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                without++;
            }
        }
        return (uses, with, without);
    }

    public NuGetReport Scan(IEnumerable<string> dotnetProjectDirs, CancellationToken ct)
    {
        var cache = DefaultCachePath();
        var (uses, with, without) = ReadUsage(dotnetProjectDirs);
        if (!Directory.Exists(cache))
            return new NuGetReport(cache, false, 0, 0, 0, 0, 0, with, without, []);

        var recentLimit = DateTimeOffset.UtcNow.AddDays(-settings.NuGetRecentDays);
        var packages = new System.Collections.Concurrent.ConcurrentBag<PackageFinding>();
        var pkgDirs = SafeDirs(cache);

        Parallel.ForEach(pkgDirs, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, pkgDir =>
        {
            var id = Path.GetFileName(pkgDir);
            var versions = SafeDirs(pkgDir)
                .Select(v => (Version: Path.GetFileName(v), Path: v))
                .Where(v => SemVer.TryParse(v.Version, out _))
                .OrderByDescending(v => v.Version, SemVer.Comparer)
                .ToList();
            if (versions.Count == 0) return;

            var used = new List<PackageVersionUse>();
            var unused = new List<PackageVersionItem>();
            long total = 0;
            for (var i = 0; i < versions.Count; i++)
            {
                var (ver, path) = versions[i];
                var bytes = PathUtil.DirectorySize(path, ct);
                total += bytes;
                var count = uses.GetValueOrDefault($"{id}/{ver}".ToLowerInvariant());
                if (count > 0) { used.Add(new PackageVersionUse(ver, count)); continue; }

                var downloaded = new DateTimeOffset(Directory.GetCreationTimeUtc(path), TimeSpan.Zero);
                var keepLatest = settings.NuGetKeepLatest && i == 0;
                var recent = downloaded > recentLimit;
                if (keepLatest || recent) continue;
                unused.Add(new PackageVersionItem(PathUtil.IdFor("n", path), id, ver, path, bytes, downloaded));
            }
            packages.Add(new PackageFinding(id, used, unused, unused.Sum(u => u.Bytes), total));
        });

        var list = packages.OrderByDescending(p => p.UnusedBytes).ThenBy(p => p.PackageId).ToList();
        return new NuGetReport(
            cache, true,
            VersionCount: CountVersions(cache),
            UsedVersionCount: list.Sum(p => p.UsedVersions.Count),
            UnusedVersionCount: list.Sum(p => p.UnusedVersions.Count),
            TotalBytes: list.Sum(p => p.TotalBytes),
            UnusedBytes: list.Sum(p => p.UnusedBytes),
            ProjectsWithAssets: with,
            ProjectsWithoutAssets: without,
            Packages: list);
    }

    private static int CountVersions(string cache) => SafeDirs(cache).Sum(d => SafeDirs(d).Count);

    private static List<string> SafeDirs(string path)
    {
        try { return Directory.GetDirectories(path).Where(d => !PathUtil.IsReparsePoint(d)).ToList(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }
}

/// <summary>Minimal NuGet/SemVer 2 ordering: numeric parts, then release above pre-release.</summary>
public static class SemVer
{
    public static readonly IComparer<string> Comparer = Comparer<string>.Create(Compare);

    public static bool TryParse(string s, out (long[] Nums, string? Pre) v)
    {
        v = default;
        var core = s.Split('+')[0];
        var dash = core.IndexOf('-');
        var nums = dash >= 0 ? core[..dash] : core;
        var pre = dash >= 0 ? core[(dash + 1)..] : null;
        var parts = nums.Split('.');
        if (parts.Length is < 1 or > 4) return false;
        var arr = new long[4];
        for (var i = 0; i < parts.Length; i++)
            if (!long.TryParse(parts[i], out arr[i])) return false;
        v = (arr, pre);
        return true;
    }

    public static int Compare(string? a, string? b)
    {
        if (!TryParse(a ?? "", out var x)) return TryParse(b ?? "", out _) ? -1 : string.CompareOrdinal(a, b);
        if (!TryParse(b ?? "", out var y)) return 1;
        for (var i = 0; i < 4; i++)
        {
            var c = x.Nums[i].CompareTo(y.Nums[i]);
            if (c != 0) return c;
        }
        if (x.Pre is null && y.Pre is null) return 0;
        if (x.Pre is null) return 1;
        if (y.Pre is null) return -1;
        var xp = x.Pre.Split('.');
        var yp = y.Pre.Split('.');
        for (var i = 0; i < Math.Min(xp.Length, yp.Length); i++)
        {
            var xn = long.TryParse(xp[i], out var xi);
            var yn = long.TryParse(yp[i], out var yi);
            var c = xn && yn ? xi.CompareTo(yi)
                : xn ? -1 : yn ? 1
                : string.Compare(xp[i], yp[i], StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
        }
        return xp.Length.CompareTo(yp.Length);
    }
}
