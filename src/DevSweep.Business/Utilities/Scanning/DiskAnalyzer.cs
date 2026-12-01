namespace DevSweep.Business.Utilities.Scanning;

/// <summary>
/// Walks whole drives and reports the biggest files and folders by category.
/// Read-only: it never changes anything on disk.
/// </summary>
public sealed class DiskAnalyzer
{
    /// <summary>Every fixed drive that is ready (C:, D: …), not only the ones holding scan roots.</summary>
    public static List<DriveSummary> DriveSummaries()
    {
        var system = SystemDriveName();
        return FixedDrives()
            .Select(di =>
            {
                try
                {
                    string label;
                    try { label = di.VolumeLabel; } catch (UnauthorizedAccessException) { label = ""; }
                    // macOS reports the mount path as the label; a disk under /Volumes is named by its folder.
                    if (OperatingSystem.IsMacOS()) label = di.Name == "/" ? "" : Path.GetFileName(di.Name.TrimEnd('/'));
                    return new DriveSummary(di.Name, label, string.Equals(di.Name, system, StringComparison.OrdinalIgnoreCase), di.TotalSize, di.AvailableFreeSpace);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
            })
            .OfType<DriveSummary>()
            .OrderBy(d => d.Name)
            .ToList();
    }

    public static readonly string[] CategoryKeys = ["dev", "apps", "games", "video", "archive", "photo", "docs", "system", "other"];

    internal const int TopFiles = 300;
    private const int TopFolders = 120;
    private const long FolderThreshold = 1L << 30; // 1 GB

    private static readonly HashSet<string> VideoExt = Set(".mp4", ".mov", ".mkv", ".avi", ".wmv", ".m4v", ".webm", ".mts", ".m2ts", ".flv", ".mp3", ".wav", ".flac", ".m4a", ".aac", ".ogg");
    private static readonly HashSet<string> PhotoExt = Set(".jpg", ".jpeg", ".png", ".gif", ".heic", ".heif", ".webp", ".bmp", ".tif", ".tiff", ".raw", ".cr2", ".cr3", ".nef", ".arw", ".dng", ".psd");
    private static readonly HashSet<string> DocExt = Set(".pdf", ".doc", ".docx", ".xls", ".xlsx", ".xlsm", ".ppt", ".pptx", ".pst", ".ost", ".txt", ".csv", ".odt", ".ods", ".rtf");
    private static readonly HashSet<string> ArchiveExt = Set(".zip", ".7z", ".rar", ".tar", ".gz", ".tgz", ".iso", ".img", ".bak", ".wim", ".esd", ".cab", ".dmp");
    private static readonly HashSet<string> AppExt = Set(".exe", ".dll", ".msi", ".msix", ".msixbundle", ".appx", ".sys");
    private static readonly HashSet<string> DevExt = Set(".vhdx", ".vhd", ".avhdx", ".pdb", ".nupkg");
    private static readonly HashSet<string> SystemFiles = Set("pagefile.sys", "hiberfil.sys", "swapfile.sys", "memory.dmp", "sleepimage");
    private static readonly HashSet<string> SkipDirs = Set(Quarantine.FolderName);

    private static readonly string[] GameMarkers = [@"\steamapps\", @"\steamlibrary\", @"\epic games\", @"\xboxgames\", @"\riot games\", @"\gog games\", @"\ea games\", @"\ubisoft game launcher\games\"];
    private static readonly string[] DevMarkers =
    [
        @"\.nuget\", @"\node_modules\", @"\.gradle\", @"\.android\", @"\android\sdk\", @"\pub\cache\", @"\.dart_tool\",
        @"\docker\", @"\wsl\", @"canonicalgroup", @"\.vscode\extensions\", @"\jetbrains\", @"\.m2\", @"\.cargo\",
        @"\go\pkg\", @"\source\repos\", @"\npm-cache\", @"\.pub-cache\", @"\flutter\", @"\.vs\",
        // macOS
        @"\library\developer\", @"\.cocoapods\", @"\library\caches\cocoapods\", @"\.swiftpm\", @"\library\android\",
        @"\.npm\", @"\.build\", @"\library\caches\org.swift.swiftpm\",
    ];

    // macOS mount points and links that would count the same bytes twice or are not real disks.
    // The start-up disk shows its data volume through firmlinks (/Users …), so /System/Volumes is skipped.
    private static readonly HashSet<string> MacSkipPaths = Set(@"\system\volumes", @"\volumes", @"\dev", @"\net", @"\home", @"\cores");

    /// <summary>
    /// Path in the form every rule here is written in: lower case with \ separators, so the same rules
    /// work for C:\Users\… and /Users/….
    /// </summary>
    internal static string Key(string path) => path.ToLowerInvariant().Replace('/', '\\');

    private static HashSet<string> Set(params string[] items) => new(items, StringComparer.OrdinalIgnoreCase);

    private readonly string[] _systemRoots;
    private readonly string[] _appRoots;
    private readonly string[] _lockedRoots;
    private readonly string[] _devRoots;
    private readonly string _temp;

    public DiskAnalyzer(IEnumerable<string> devRoots)
    {
        static string Dir(string p) => Key(PathUtil.Normalize(p)).TrimEnd('\\') + @"\";
        if (OperatingSystem.IsMacOS())
        {
            _systemRoots = new[] { "/System", "/private", "/usr", "/bin", "/sbin", "/cores" }.Select(Dir).ToArray();
            // Apps are removed by dragging them to the Trash or with their uninstaller, not from here.
            _lockedRoots = _systemRoots.Concat(new[] { "/Applications", "/Library" }.Select(Dir)).ToArray();
            _appRoots = new[] { "/Applications", Path.Combine(PathUtil.Home, "Applications") }.Select(Dir).ToArray();
        }
        else
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            _systemRoots = windows.Length > 0 ? [Dir(windows)] : [];
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _lockedRoots = new[] { pf, pf86, pd }.Where(p => p.Length > 0).Select(Dir).Concat(_systemRoots).Distinct().ToArray();
            _appRoots = _lockedRoots.Append(Dir(Path.Combine(local, "Programs"))).ToArray();
        }
        _devRoots = devRoots.Where(r => r.Length > 0).Select(Dir).ToArray();
        _temp = Dir(Path.GetTempPath());
    }

    /// <summary>The start-up disk's root: C:\ on Windows, / on macOS.</summary>
    public static string SystemDriveName() =>
        OperatingSystem.IsMacOS() ? "/" : Path.GetPathRoot(Environment.SystemDirectory)!;

    /// <summary>
    /// Fixed drives that are ready: C:\ and D:\ on Windows; on macOS the start-up disk (/) and disks
    /// mounted under /Volumes, without the system's own helper volumes.
    /// </summary>
    public static List<DriveInfo> FixedDrives() =>
        DriveInfo.GetDrives().Where(d =>
        {
            try
            {
                if (!d.IsReady) return false;
                if (OperatingSystem.IsMacOS())
                    return d.Name == "/" || (d.Name.StartsWith("/Volumes/", StringComparison.Ordinal)
                        && d.DriveType is DriveType.Fixed or DriveType.Removable && d.TotalSize > 0);
                return d.DriveType == DriveType.Fixed;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
        }).ToList();

    public DiskReport Analyze(IReadOnlyList<string> driveNames, IProgress<DiskProgress>? progress, CancellationToken ct)
    {
        var started = DateTimeOffset.Now;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var system = SystemDriveName();
        var drives = FixedDrives()
            .Where(d => driveNames.Count == 0 || driveNames.Contains(d.Name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        var results = new DriveWalk[drives.Count];
        // Drives are separate disks, so walking them side by side is faster.
        Parallel.For(0, drives.Count, new ParallelOptions { CancellationToken = ct }, i =>
        {
            var w = new DriveWalk(this, drives[i].Name, progress, ct);
            w.Run();
            results[i] = w;
        });

        var reports = drives.Select((d, i) => new DiskDriveReport(
            d.Name,
            SafeLabel(d),
            string.Equals(d.Name, system, StringComparison.OrdinalIgnoreCase),
            d.TotalSize,
            d.AvailableFreeSpace,
            results[i].Bytes,
            results[i].FileCount,
            results[i].Inaccessible,
            CategoryKeys.Select((k, ci) => new DiskCategoryUse(k, results[i].CatBytes[ci], results[i].CatFiles[ci])).ToList())).ToList();

        var files = results.SelectMany(r => r.TopFiles.UnorderedItems.Select(x => x.Element))
            .OrderByDescending(e => e.Bytes).Take(TopFiles).ToList();
        var folders = results.SelectMany(r => r.Folders)
            .OrderByDescending(e => e.Bytes).Take(TopFolders).ToList();
        return new DiskReport(started, sw.Elapsed.TotalSeconds, reports, files, folders);
    }

    /// <summary>Walks one folder as if it were a drive. Used by tests and for a single-folder analysis.</summary>
    public DiskReport AnalyzeFolder(string folder, CancellationToken ct)
    {
        var w = new DriveWalk(this, PathUtil.Normalize(folder), null, ct);
        w.Run();
        var drive = new DiskDriveReport(w.Root, "", false, w.Bytes, 0, w.Bytes, w.FileCount, w.Inaccessible,
            CategoryKeys.Select((k, ci) => new DiskCategoryUse(k, w.CatBytes[ci], w.CatFiles[ci])).ToList());
        return new DiskReport(DateTimeOffset.Now, 0, [drive],
            w.TopFiles.UnorderedItems.Select(x => x.Element).OrderByDescending(e => e.Bytes).ToList(),
            w.Folders.OrderByDescending(e => e.Bytes).ToList());
    }

    /// <summary>A list entry for one file, built the same way as during a walk. Null when the file is gone.</summary>
    public DiskEntry? EntryForFile(string path, string driveRoot)
    {
        var f = new FileInfo(path);
        if (!f.Exists) return null;
        var cat = Classify(f.FullName);
        return new DiskEntry(PathUtil.IdFor("f", f.FullName), f.Name, f.FullName, driveRoot, cat, f.Length,
            new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero), IsLocked(f.FullName, cat) || (f.Attributes & FileAttributes.System) != 0,
            NoteFor(f.FullName, isFolder: false));
    }

    private static string SafeLabel(DriveInfo d)
    {
        try { return d.VolumeLabel; } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
    }

    private static bool StartsWithAny(string lowerPath, string[] roots) => roots.Any(r => lowerPath.StartsWith(r, StringComparison.Ordinal));

    /// <summary>Category of a file from its location first, then its extension.</summary>
    public string Classify(string path)
    {
        var lower = Key(path);
        var name = Path.GetFileName(path).ToLowerInvariant();
        var ext = Path.GetExtension(name);
        if (SystemFiles.Contains(name) || StartsWithAny(lower, _systemRoots) || lower.Contains(@"\system volume information\"))
            return "system";
        if (GameMarkers.Any(lower.Contains)) return "games";
        if (DevExt.Contains(ext) || StartsWithAny(lower, _devRoots) || DevMarkers.Any(lower.Contains)) return "dev";
        if (StartsWithAny(lower, _appRoots)) return "apps";
        if (VideoExt.Contains(ext)) return "video";
        if (PhotoExt.Contains(ext)) return "photo";
        if (DocExt.Contains(ext)) return "docs";
        if (ArchiveExt.Contains(ext)) return "archive";
        if (AppExt.Contains(ext)) return "apps";
        return "other";
    }

    /// <summary>System files and anything under Windows or Program Files cannot be quarantined.</summary>
    public bool IsLocked(string path, string category)
    {
        var lower = Key(path);
        return category == "system" || StartsWithAny(lower, _lockedRoots);
    }

    public string? NoteFor(string path, bool isFolder)
    {
        var lower = Key(path);
        var name = Path.GetFileName(path).ToLowerInvariant();
        if (lower.Contains(@"\library\developer\xcode\") || lower.Contains(@"\library\developer\coresimulator\"))
            return "Xcode ve simülatör verisi; Xcode & simülatörler sayfasından temizlenir";
        if (name == "sleepimage") return "macOS uyku dosyası";
        if (name == "pagefile.sys") return "Windows sayfa dosyası; boyutu Sistem ayarlarından değişir";
        if (name == "hiberfil.sys") return "Hazırda bekletme dosyası; powercfg /h off ile kapanır";
        if (name == "swapfile.sys") return "Windows takas dosyası";
        if (lower.Contains(@"\docker\") && name.EndsWith(".vhdx")) return "Docker Desktop diski; Docker içinden küçültülür";
        if (name == "ext4.vhdx") return "WSL Linux diski";
        if (name.EndsWith(".pst") || name.EndsWith(".ost")) return "Outlook veri dosyası; Outlook açıkken taşınamaz";
        if (isFolder && lower.Contains(@"\.nuget\packages")) return "Kullanılmayan sürümler için Paket önbellekleri sayfasına bak";
        if (isFolder && StartsWithAny(lower + @"\", _devRoots)) return "Build artıkları için Build artıkları sayfasına bak";
        if (isFolder && (lower + @"\").StartsWith(_temp, StringComparison.Ordinal)) return "Geçici dosyalar";
        if (isFolder && lower.EndsWith(@"\winsxs")) return "Windows bileşen deposu; Disk Temizleme ile küçültülür";
        return null;
    }

    private sealed class DriveWalk(DiskAnalyzer owner, string root, IProgress<DiskProgress>? progress, CancellationToken ct)
    {
        public readonly long[] CatBytes = new long[CategoryKeys.Length];
        public readonly long[] CatFiles = new long[CategoryKeys.Length];
        public readonly PriorityQueue<DiskEntry, long> TopFiles = new();
        public readonly List<DiskEntry> Folders = [];
        public long Bytes, FileCount;
        public int Inaccessible;
        private long _nextReport;

        private static readonly EnumerationOptions Options = new()
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = false,
            AttributesToSkip = 0,
            ReturnSpecialDirectories = false,
        };

        // Cloud placeholders (OneDrive "files on demand") report a size but take no space.
        private const FileAttributes Placeholder = FileAttributes.Offline | (FileAttributes)0x00400000 | (FileAttributes)0x00040000;

        public string Root => root;

        public void Run() => Walk(new DirectoryInfo(root), depth: 0);

        /// <summary>Returns the folder's size and its bytes per category.</summary>
        private (long Bytes, long[] Cats) Walk(DirectoryInfo dir, int depth)
        {
            ct.ThrowIfCancellationRequested();
            long size = 0;
            var cats = new long[CategoryKeys.Length];
            var hasBigChild = false;
            var subdirs = new List<DirectoryInfo>();
            try
            {
                foreach (var info in dir.EnumerateFileSystemInfos("*", Options))
                {
                    if (info is DirectoryInfo d)
                    {
                        if ((d.Attributes & FileAttributes.ReparsePoint) != 0 || SkipDirs.Contains(d.Name)) continue;
                        if (OperatingSystem.IsMacOS() && depth < 2 && MacSkipPaths.Contains(Key(d.FullName))) continue;
                        subdirs.Add(d);
                    }
                    else if (info is FileInfo f)
                    {
                        if ((f.Attributes & Placeholder) != 0) continue;
                        var len = f.Length;
                        var cat = owner.Classify(f.FullName);
                        var ci = Array.IndexOf(CategoryKeys, cat);
                        cats[ci] += len;
                        CatBytes[ci] += len;
                        CatFiles[ci]++;
                        size += len;
                        FileCount++;
                        Bytes += len;
                        AddFile(f, cat, len);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                Inaccessible++;
            }

            foreach (var d in subdirs)
            {
                var (b, c) = Walk(d, depth + 1);
                size += b;
                for (var i = 0; i < cats.Length; i++) cats[i] += c[i];
                if (b >= FolderThreshold) hasBigChild = true;
            }

            // Report the deepest folders that are big on their own: big, with no big subfolder.
            if (depth > 0 && size >= FolderThreshold && !hasBigChild) AddFolder(dir, size, cats);

            if (FileCount >= _nextReport)
            {
                _nextReport = FileCount + 2_000;
                progress?.Report(new DiskProgress(root, dir.FullName, FileCount, Bytes));
            }
            return (size, cats);
        }

        private void AddFile(FileInfo f, string cat, long len)
        {
            if (TopFiles.Count >= TopFiles_Max && TopFiles.TryPeek(out _, out var min) && len <= min) return;
            var entry = new DiskEntry(PathUtil.IdFor("f", f.FullName), f.Name, f.FullName, root, cat, len,
                new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero), owner.IsLocked(f.FullName, cat) || (f.Attributes & FileAttributes.System) != 0,
                owner.NoteFor(f.FullName, isFolder: false));
            TopFiles.Enqueue(entry, len);
            if (TopFiles.Count > TopFiles_Max) TopFiles.Dequeue();
        }

        private const int TopFiles_Max = DiskAnalyzer.TopFiles;

        private void AddFolder(DirectoryInfo dir, long size, long[] cats)
        {
            var best = 0;
            for (var i = 1; i < cats.Length; i++) if (cats[i] > cats[best]) best = i;
            var path = dir.FullName;
            var cat = owner.Classify(path + @"\x");
            if (cat == "other") cat = CategoryKeys[best];
            DateTimeOffset modified;
            try { modified = new DateTimeOffset(dir.LastWriteTimeUtc, TimeSpan.Zero); } catch (IOException) { modified = default; }
            Folders.Add(new DiskEntry(PathUtil.IdFor("g", path), dir.Name, path, root, cat, size, modified,
                owner.IsLocked(path + @"\", cat), owner.NoteFor(path, isFolder: true)));
        }
    }
}
