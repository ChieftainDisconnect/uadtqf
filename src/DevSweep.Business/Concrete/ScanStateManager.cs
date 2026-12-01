// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

/// <summary>
/// Holds the last scan and disk report and keeps them in step with clean-ups and undos, so neither needs
/// a new scan. Both are saved, so the app opens with its last results.
/// </summary>
public sealed class ScanStateManager : IScanStateService
{
    private readonly IStateDal _stateDal;
    private readonly ISettingsService _settings;

    public ScanStateManager(IStateDal stateDal, ISettingsService settingsService)
    {
        _stateDal = stateDal;
        _settings = settingsService;
        LoadSavedState();
    }

    public Lock Gate { get; } = new();
    public ScanResult? LastScan { get; private set; }
    public DiskReport? LastDisk { get; private set; }

    public void SetScan(ScanResult scan) => LastScan = scan;

    public void SetDisk(DiskReport disk) => LastDisk = disk;

    public void Persist() => _stateDal.Save(LastScan, LastDisk);

    private void LoadSavedState()
    {
        var saved = _stateDal.Get();
        if (saved is null) return;
        // Drive sizes change all the time, so they are read fresh instead of from the file.
        if (saved.Scan is { } s) LastScan = s.With();
        if (saved.Disk is { } d) LastDisk = d with { Drives = d.Drives.Select(WithFreshSpace).ToList() };
    }

    public string? FindPath(string id)
    {
        var disk = LastDisk;
        var diskPath = disk?.Files.FirstOrDefault(f => f.Id == id)?.Path ?? disk?.Folders.FirstOrDefault(f => f.Id == id)?.Path;
        if (diskPath is not null) return diskPath;
        var scan = LastScan;
        if (scan is null) return null;
        return scan.Projects.FirstOrDefault(p => p.Id == id)?.RootPath
            ?? scan.Projects.SelectMany(p => p.Artifacts).FirstOrDefault(a => a.Id == id)?.Path
            ?? scan.Folders.SelectMany(r => r.Suggestions).SelectMany(s => s.Files).FirstOrDefault(f => f.Id == id)?.Path
            ?? scan.Xcode?.Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.Id == id)?.Path
            ?? scan.Caches.FirstOrDefault(c => c.Key == id)?.Path
            ?? (id == "nuget" ? scan.NuGet.CachePath : null)
            ?? scan.Folders.FirstOrDefault(r => r.Key == id)?.Path;
    }

    private static DiskDriveReport WithFreshSpace(DiskDriveReport d)
    {
        if (d.Name.Length > 3) return d; // a folder report (tests), not a drive
        try
        {
            var di = new DriveInfo(d.Name);
            return di.IsReady ? d with { FreeBytes = di.AvailableFreeSpace, TotalBytes = di.TotalSize } : d;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return d;
        }
    }

    /// <summary>Puts items an undo brought back into the scan result they were removed from.</summary>
    public void RestoreIntoScan(Operation op, List<OperationItem> restored)
    {
        var scan = LastScan;
        if (scan is null || restored.Count == 0) return;
        switch (op.Kind)
        {
            case "artifacts":
            {
                var projects = scan.Projects.ToList();
                foreach (var item in restored)
                {
                    var idx = projects.FindIndex(p => PathUtil.IsUnder(item.From, p.RootPath));
                    if (idx < 0) continue;
                    var p = projects[idx];
                    var id = PathUtil.IdFor("a", item.From);
                    if (p.Artifacts.Any(a => a.Id == id)) continue;
                    var artifacts = p.Artifacts
                        .Append(new ArtifactDir(id, Path.GetFileName(item.From), item.From, Path.GetDirectoryName(item.From)!, item.Bytes))
                        .OrderByDescending(a => a.Bytes)
                        .ToList();
                    projects[idx] = p with
                    {
                        Artifacts = artifacts,
                        TotalBytes = artifacts.Sum(a => a.Bytes),
                        DefaultSelected = p.Status == ProjectStatus.Stale && !p.IsProtected,
                    };
                }
                LastScan = scan.With(projects: projects);
                break;
            }
            case "packages":
            {
                var packages = scan.NuGet.Packages.ToList();
                foreach (var item in restored)
                {
                    var version = Path.GetFileName(item.From);
                    var packageId = Path.GetFileName(Path.GetDirectoryName(item.From));
                    var idx = packages.FindIndex(p => string.Equals(p.PackageId, packageId, StringComparison.OrdinalIgnoreCase));
                    if (idx < 0) continue;
                    var p = packages[idx];
                    var id = PathUtil.IdFor("n", item.From);
                    if (p.UnusedVersions.Any(v => v.Id == id)) continue;
                    var unused = p.UnusedVersions
                        .Append(new PackageVersionItem(id, p.PackageId, version, item.From, item.Bytes, new DateTimeOffset(Directory.GetCreationTime(item.From))))
                        .ToList();
                    packages[idx] = p with { UnusedVersions = unused, UnusedBytes = unused.Sum(v => v.Bytes) };
                }
                var nuget = scan.NuGet with
                {
                    Packages = packages,
                    UnusedVersionCount = packages.Sum(p => p.UnusedVersions.Count),
                    UnusedBytes = packages.Sum(p => p.UnusedBytes),
                };
                LastScan = scan.With(nuget: nuget);
                break;
            }
            case "desktop":
            {
                // Only the top of each folder is read, so reading the touched folders again is quicker
                // and more exact than patching suggestions.
                var analyzer = new FolderAnalyzer(_settings.Current);
                var touched = restored.Select(i => PathUtil.Normalize(Path.GetDirectoryName(i.From)!)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var folders = scan.Folders
                    .Select(r => touched.Contains(PathUtil.Normalize(r.Path)) ? analyzer.Analyze(r.Key, r.Label, r.Path, CancellationToken.None) : r)
                    .ToList();
                LastScan = scan.With(folders: folders);
                break;
            }
        }
    }

    private sealed class DriveTally(DiskDriveReport report)
    {
        public DiskDriveReport Report { get; } = report;
        public long ScannedBytes = report.ScannedBytes;
        public long FileCount = report.FileCount;
        public readonly Dictionary<string, (long Bytes, long Files)> Cats = report.Categories.ToDictionary(c => c.Key, c => (c.Bytes, c.Files));

        public DiskDriveReport Build() => WithFreshSpace(Report with
        {
            ScannedBytes = Math.Max(0, ScannedBytes),
            FileCount = Math.Max(0, FileCount),
            Categories = Report.Categories.Select(c => c with { Bytes = Math.Max(0, Cats[c.Key].Bytes), Files = Math.Max(0, Cats[c.Key].Files) }).ToList(),
        });
    }

    /// <summary>
    /// Updates the disk report for what an operation (or its undo) moved: what left a place stops counting
    /// there, what arrived starts counting. Moves into quarantine only leave, since quarantine is not scanned.
    /// </summary>
    public void ApplyDiskChanges(Operation op, bool isUndo, IEnumerable<OperationItem> items)
    {
        var disk = LastDisk;
        if (disk is null) return;
        var isDir = op.Kind is "artifacts" or "packages" or "xcode";
        var gone = new List<(string Path, long Bytes)>();
        var back = new List<(string Path, long Bytes)>();
        foreach (var i in items)
        {
            // Simulators removed with simctl are listed by name, not by a path.
            if (!Path.IsPathFullyQualified(i.From)) continue;
            var toIsPlace = i.To.Length > 0 && Path.IsPathFullyQualified(i.To) && !Quarantine.IsInQuarantine(i.To);
            if (isUndo)
            {
                back.Add((i.From, i.Bytes));
                if (toIsPlace) gone.Add((i.To, i.Bytes));
            }
            else
            {
                gone.Add((i.From, i.Bytes));
                if (toIsPlace) back.Add((i.To, i.Bytes));
            }
        }
        if (gone.Count == 0 && back.Count == 0) return;

        var analyzer = new DiskAnalyzer(_settings.Current.ScanRoots);
        var files = disk.Files.ToList();
        var folders = disk.Folders.ToList();
        var drives = disk.Drives.Select(d => new DriveTally(d)).ToList();

        DriveTally? DriveOf(string path) => drives
            .Where(d => PathUtil.IsSameOrUnder(path, d.Report.Name))
            .MaxBy(d => d.Report.Name.Length);

        void Shift(string path, long bytes, string category, int sign)
        {
            var d = DriveOf(path);
            if (d is null) return;
            d.ScannedBytes += sign * bytes;
            if (!isDir) d.FileCount += sign;
            if (d.Cats.TryGetValue(category, out var c))
                d.Cats[category] = (c.Bytes + sign * bytes, c.Files + (isDir ? 0 : sign));
            for (var k = 0; k < folders.Count; k++)
                if (PathUtil.IsUnder(path, folders[k].Path))
                    folders[k] = folders[k] with { Bytes = Math.Max(0, folders[k].Bytes + sign * bytes) };
        }

        foreach (var (path, bytes) in gone)
        {
            var listed = files.FirstOrDefault(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase));
            var category = listed?.Category ?? analyzer.Classify(isDir ? path + @"\x" : path);
            files.RemoveAll(f => PathUtil.IsSameOrUnder(f.Path, path));
            folders.RemoveAll(f => PathUtil.IsSameOrUnder(f.Path, path));
            Shift(path, bytes, category, -1);
        }

        foreach (var (path, bytes) in back)
        {
            if (isDir)
            {
                Shift(path, bytes, analyzer.Classify(path + @"\x"), +1);
                continue;
            }
            var drive = DriveOf(path);
            var entry = drive is null ? null : analyzer.EntryForFile(path, drive.Report.Name);
            if (entry is null) continue;
            files.RemoveAll(f => f.Id == entry.Id);
            // Only files big enough for the top list get a row; every file still counts in the totals.
            if (files.Count < DiskAnalyzer.TopFiles || entry.Bytes > files.Min(f => f.Bytes)) files.Add(entry);
            Shift(path, entry.Bytes, entry.Category, +1);
        }

        LastDisk = disk with
        {
            Drives = drives.Select(d => d.Build()).ToList(),
            Files = files.OrderByDescending(f => f.Bytes).Take(DiskAnalyzer.TopFiles).ToList(),
            Folders = folders.OrderByDescending(f => f.Bytes).ToList(),
        };
    }
}
