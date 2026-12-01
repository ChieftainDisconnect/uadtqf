// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Utilities.Scanning;

/// <summary>Finds project roots and their regenerable folders under the scan roots.</summary>
public sealed class ProjectScanner(AppSettings settings)
{
    public sealed record ProjectType(string Key, string Label, string[] MarkerPatterns, string[] ArtifactDirs);

    public static readonly ProjectType[] Types =
    [
        new("dotnet", ".NET", ["*.csproj", "*.fsproj", "*.vbproj"], ["bin", "obj"]),
        new("node", "Node/Angular", ["package.json"], ["node_modules", "dist", ".angular"]),
        new("flutter", "Flutter", ["pubspec.yaml"], ["build", ".dart_tool"]),
        new("swift", "Swift paketi", ["Package.swift"], [".build"]),
    ];

    private static readonly HashSet<string> NeverDescend = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", ".idea", ".vscode", "node_modules", "$RECYCLE.BIN", "System Volume Information",
        Quarantine.FolderName, "Windows", "Program Files", "Program Files (x86)", "ProgramData", "AppData",
        // macOS: app data and bundles never hold projects; Pods are restored by "pod install".
        "Library", ".Trash", "Pods", "DerivedData",
    };

    private const int MaxDepth = 14;

    /// <summary>A project folder found during the walk.</summary>
    public sealed record RawProject(string Path, string ScanRoot, List<string> Kinds, List<(string Name, string Path)> Artifacts);

    public List<RawProject> FindProjects(IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var found = new List<RawProject>();
        foreach (var root in settings.ScanRoots)
        {
            if (!Directory.Exists(root)) continue;
            Walk(root, root, 0, found, progress, ct);
        }
        return found;
    }

    public static bool IsArtifactOfProject(string artifactPath)
    {
        var name = Path.GetFileName(artifactPath);
        var parent = Path.GetDirectoryName(artifactPath);
        if (parent is null) return false;
        foreach (var t in Types)
        {
            if (!t.ArtifactDirs.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
            if (t.MarkerPatterns.Any(p => SafeAny(Directory.EnumerateFiles(parent, p)))) return true;
        }
        return false;
    }

    private static bool SafeAny(IEnumerable<string> e)
    {
        try { return e.Any(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private bool IsExcluded(string dir) => settings.ExcludedPaths.Any(x => PathUtil.IsSameOrUnder(dir, x));

    private void Walk(string dir, string scanRoot, int depth, List<RawProject> found, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (depth > MaxDepth || IsExcluded(dir)) return;

        string[] files, dirs;
        try
        {
            files = Directory.GetFiles(dir).Select(Path.GetFileName).ToArray()!;
            dirs = Directory.GetDirectories(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }

        var kinds = new List<string>();
        var artifacts = new List<(string, string)>();
        var skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in Types)
        {
            var match = t.MarkerPatterns.Any(p => files.Any(f => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(p, f!)));
            if (!match) continue;
            kinds.Add(t.Key);
            foreach (var a in t.ArtifactDirs)
            {
                skip.Add(a);
                var ap = Path.Combine(dir, a);
                if (Directory.Exists(ap) && !PathUtil.IsReparsePoint(ap)) artifacts.Add((a, ap));
            }
        }

        if (kinds.Count > 0)
        {
            found.Add(new RawProject(dir, scanRoot, kinds, artifacts));
            progress?.Report(new ScanProgress("projects", dir, found.Count));
        }

        foreach (var sub in dirs)
        {
            var name = Path.GetFileName(sub);
            if (skip.Contains(name) || NeverDescend.Contains(name)) continue;
            if (PathUtil.IsReparsePoint(sub)) continue;
            Walk(sub, scanRoot, depth + 1, found, progress, ct);
        }
    }

    /// <summary>Groups raw projects by repository and measures them.</summary>
    public async Task<List<ProjectFinding>> BuildFindingsAsync(List<RawProject> raw, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var groups = raw
            .GroupBy(p => GitInfo.FindRepoRoot(p.Path, p.ScanRoot) ?? p.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var results = new System.Collections.Concurrent.ConcurrentBag<ProjectFinding>();
        var now = DateTimeOffset.UtcNow;
        var measured = 0;

        await Parallel.ForEachAsync(groups, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, async (g, token) =>
        {
            var root = g.Key;
            var hasGit = Directory.Exists(Path.Combine(root, ".git")) || File.Exists(Path.Combine(root, ".git"));
            var artifacts = g.SelectMany(p => p.Artifacts.Select(a => (a.Name, a.Path, Project: p.Path)))
                .DistinctBy(a => a.Path, StringComparer.OrdinalIgnoreCase)
                .Select(a => new ArtifactDir(PathUtil.IdFor("a", a.Path), a.Name, a.Path, a.Project, PathUtil.DirectorySize(a.Path, token)))
                .Where(a => a.Bytes > 0)
                .OrderByDescending(a => a.Bytes)
                .ToList();

            var gitLast = hasGit ? GitInfo.LastActivity(root) : null;
            var source = gitLast is null ? "files" : "commit";
            var last = gitLast ?? FallbackActivity(g.Select(p => p.Path));
            // A project you build or run every day is in use even without commits.
            var lastBuild = LastBuildTime(artifacts.Select(a => a.Path), token);
            if (lastBuild is not null && (last is null || lastBuild > last)) { last = lastBuild; source = "build"; }
            int? age = last is null ? null : (int)Math.Max(0, (now - last.Value).TotalDays);
            var isProtected = settings.ProtectedPaths.Any(x => string.Equals(x, PathUtil.Normalize(root), StringComparison.OrdinalIgnoreCase));

            bool dirty = false;
            if (hasGit && artifacts.Count > 0)
                dirty = await GitInfo.HasUncommittedChangesAsync(root, token) ?? false;

            var status = dirty ? ProjectStatus.Dirty
                : age is null || age >= settings.StaleDays ? ProjectStatus.Stale
                : ProjectStatus.Active;
            var total = artifacts.Sum(a => a.Bytes);

            if (artifacts.Count > 0)
            {
                results.Add(new ProjectFinding(
                    PathUtil.IdFor("p", root),
                    Path.GetFileName(root),
                    root,
                    g.SelectMany(p => p.Kinds).Distinct().ToList(),
                    g.Count(),
                    last,
                    source,
                    lastBuild,
                    age,
                    status,
                    hasGit,
                    artifacts,
                    total,
                    status == ProjectStatus.Stale && !isProtected,
                    isProtected));
            }
            var n = Interlocked.Increment(ref measured);
            progress?.Report(new ScanProgress("measure", root, n));
        });

        return results.OrderByDescending(r => r.DefaultSelected).ThenByDescending(r => r.TotalBytes).ToList();
    }

    /// <summary>Newest file time in the project folders, ignoring regenerable folders.</summary>
    private static DateTimeOffset? FallbackActivity(IEnumerable<string> projectDirs)
    {
        DateTime best = DateTime.MinValue;
        var skip = new HashSet<string>(Types.SelectMany(t => t.ArtifactDirs).Concat(NeverDescend), StringComparer.OrdinalIgnoreCase);
        foreach (var dir in projectDirs)
        {
            try
            {
                foreach (var f in Directory.EnumerateFiles(dir))
                    best = Max(best, File.GetLastWriteTimeUtc(f));
                foreach (var sub in Directory.EnumerateDirectories(dir))
                {
                    if (skip.Contains(Path.GetFileName(sub))) continue;
                    foreach (var f in Directory.EnumerateFiles(sub))
                        best = Max(best, File.GetLastWriteTimeUtc(f));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return best == DateTime.MinValue ? null : new DateTimeOffset(best, TimeSpan.Zero);
    }

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    private static readonly EnumerationOptions BuildScan = new()
    {
        RecurseSubdirectories = true,
        MaxRecursionDepth = 4,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
    };

    /// <summary>
    /// Newest write time inside the regenerable folders: a build, restore or run rewrites files there.
    /// node_modules is only checked at its top, since npm rewrites .package-lock.json on every install.
    /// </summary>
    public static DateTimeOffset? LastBuildTime(IEnumerable<string> artifactPaths, CancellationToken ct)
    {
        var best = DateTime.MinValue;
        foreach (var path in artifactPaths)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var dir = new DirectoryInfo(path);
                if (!dir.Exists) continue;
                best = Max(best, dir.LastWriteTimeUtc);
                if (string.Equals(dir.Name, "node_modules", StringComparison.OrdinalIgnoreCase))
                {
                    var lockFile = new FileInfo(Path.Combine(path, ".package-lock.json"));
                    if (lockFile.Exists) best = Max(best, lockFile.LastWriteTimeUtc);
                    continue;
                }
                foreach (var f in dir.EnumerateFiles("*", BuildScan).Take(20_000))
                    best = Max(best, f.LastWriteTimeUtc);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        return best == DateTime.MinValue ? null : new DateTimeOffset(best, TimeSpan.Zero);
    }
}
