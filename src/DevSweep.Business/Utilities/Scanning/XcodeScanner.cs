using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevSweep.Business.Utilities.Scanning;

/// <summary>
/// Finds what Xcode and its simulators leave behind under ~/Library/Developer: simulator runtimes and
/// devices, device support files, DerivedData, archives and caches. Read-only.
/// </summary>
public sealed partial class XcodeScanner(AppSettings settings, string home, ICommandRunner runner)
{
    private static readonly TimeSpan SimctlTimeout = TimeSpan.FromSeconds(60);

    /// <summary>Archives this old (and not among the two newest of their app) are suggested for removal.</summary>
    public const int ArchiveAgeDays = 90;

    /// <summary>Simulators not started for this long are suggested for removal.</summary>
    public const int DeviceAgeDays = 180;

    public string Developer => System.IO.Path.Combine(home, "Library", "Developer");

    /// <summary>The runner simctl removals go through, the same one the scan used.</summary>
    internal ICommandRunner Runner => runner;
    private string Xcode => System.IO.Path.Combine(Developer, "Xcode");
    private string DerivedData => System.IO.Path.Combine(Xcode, "DerivedData");
    private string Archives => System.IO.Path.Combine(Xcode, "Archives");

    private static readonly string[] DeviceSupportFolders = ["iOS DeviceSupport", "watchOS DeviceSupport", "tvOS DeviceSupport", "visionOS DeviceSupport", "macOS DeviceSupport"];

    /// <summary>Folders that hold removable items; anything removed must be inside one of them.</summary>
    public IReadOnlyList<string> RemovableRoots =>
    [
        DerivedData,
        Archives,
        .. DeviceSupportFolders.Select(f => System.IO.Path.Combine(Xcode, f)),
        .. Caches().Select(c => c.Path),
    ];

    private (string Key, string Name, string Path, string Detail)[] Caches() =>
    [
        ("moduleCache", "Modül önbelleği", System.IO.Path.Combine(DerivedData, "ModuleCache.noindex"), "Derlenmiş Clang/Swift modülleri; ilk derlemede yeniden oluşur"),
        ("xcodeCache", "Xcode önbelleği", System.IO.Path.Combine(home, "Library", "Caches", "com.apple.dt.Xcode"), "Xcode'un genel önbelleği"),
        ("previews", "SwiftUI önizlemeleri", System.IO.Path.Combine(Xcode, "UserData", "Previews"), "Önizleme simülatörleri ve derlemeleri"),
        ("simCaches", "Simülatör önbelleği", System.IO.Path.Combine(Developer, "CoreSimulator", "Caches"), "Simülatör dyld ve çalışma önbellekleri"),
        ("deviceLogs", "Cihaz günlükleri", System.IO.Path.Combine(Xcode, "iOS Device Logs"), "Bağlanan cihazlardan alınan günlükler"),
        ("products", "Xcode Cloud ürünleri", System.IO.Path.Combine(Xcode, "Products"), "Xcode Cloud'dan indirilen derlemeler"),
    ];

    public XcodeReport Scan(CancellationToken ct)
    {
        var groups = new List<XcodeGroup>();
        var simctl = runner.Run("/usr/bin/xcrun", ["simctl", "help"], SimctlTimeout).Ok;

        if (simctl)
        {
            Add(groups, "runtimes", "Simülatör sürümleri", "Eski iOS, watchOS, tvOS ve visionOS simülatör sürümleri. Her biri birkaç GB yer tutar; gerekirse Xcode > Settings > Components'tan yeniden indirilir.", Runtimes(ct));
            Add(groups, "devices", "Simülatör cihazları", "Simülatör cihazları ve içlerindeki uygulama verileri. Sürümü silinmiş (kullanılamayan) cihazlar ve uzun süredir açılmayanlar önerilir.", Devices(ct));
        }
        Add(groups, "deviceSupport", "Cihaz destek dosyaları", "Gerçek cihaz bağlandığında Xcode'un indirdiği sembol dosyaları. Her platformun en yeni sürümü dışındakiler önerilir; cihaz yeniden bağlanınca tekrar indirilir.", DeviceSupport(ct));
        Add(groups, "derivedData", "DerivedData", "Projelerin derleme çıktıları ve indeksleri. Bir sonraki derlemede yeniden oluşur. Projesi silinmiş ya da son " + settings.StaleDays + " günde açılmamış olanlar önerilir.", DerivedDataItems(ct));
        Add(groups, "archives", "Arşivler", "Product > Archive ile alınan derlemeler. dSYM dosyaları içerir: yayındaki sürümlerin çökme raporlarını çözmek için bunları saklamak isteyebilirsin.", ArchiveItems(ct));
        Add(groups, "caches", "Önbellekler", "Xcode'un yeniden oluşturduğu önbellekler. Silmeden önce Xcode'u kapat.", CacheItems(ct));

        var all = groups.SelectMany(g => g.Items).ToList();
        return new XcodeReport(Directory.Exists(Developer), simctl, groups, all.Sum(i => i.Bytes), all.Where(i => i.Recommended && !i.IsLocked).Sum(i => i.Bytes));
    }

    private static void Add(List<XcodeGroup> groups, string key, string title, string description, List<XcodeItem> items)
    {
        if (items.Count == 0) return;
        var ordered = items.OrderByDescending(i => i.Recommended).ThenByDescending(i => i.Bytes).ToList();
        groups.Add(new XcodeGroup(key, title, description, ordered, ordered.Sum(i => i.Bytes)));
    }

    // ---------- simulators ----------

    private List<XcodeItem> Runtimes(CancellationToken ct)
    {
        var r = runner.Run("/usr/bin/xcrun", ["simctl", "runtime", "list", "-j"], SimctlTimeout);
        return r.Ok ? ParseRuntimes(r.Output, DateTimeOffset.UtcNow) : [];
    }

    /// <summary>Parses "xcrun simctl runtime list -j" (Xcode 15 and later).</summary>
    internal static List<XcodeItem> ParseRuntimes(string json, DateTimeOffset now)
    {
        var raw = new List<(string Id, string Platform, string Version, string Build, long Bytes, DateTimeOffset? LastUsed, bool Deletable, string State, string? Path)>();
        using (var doc = JsonDocument.Parse(json))
        {
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                var e = p.Value;
                var id = Str(e, "identifier") ?? p.Name;
                raw.Add((id, PlatformName(Str(e, "platformIdentifier")), Str(e, "version") ?? "?", Str(e, "build") ?? "",
                    Long(e, "sizeBytes"), DateValue(e, "lastUsedAt"), Bool(e, "deletable") ?? true, Str(e, "state") ?? "", Str(e, "mountPath") ?? Str(e, "path")));
            }
        }
        var newest = raw.GroupBy(x => x.Platform).ToDictionary(g => g.Key, g => g.Max(x => VersionKey(x.Version)));
        return raw.Select(x =>
        {
            var isNewest = VersionKey(x.Version) == newest[x.Platform];
            var locked = !x.Deletable;
            var note = locked ? "Xcode ile birlikte gelir; Xcode'la birlikte kaldırılır"
                : isNewest ? "Bu platformun en yeni sürümü" : null;
            var detail = x.LastUsed is { } lu ? $"Son kullanım {lu.LocalDateTime:d MMM yyyy}" : "Hiç kullanılmamış";
            return new XcodeItem(PathUtil.IdFor("xr", x.Id), "simRuntime", $"{x.Platform} {x.Version}" + (x.Build.Length > 0 ? $" ({x.Build})" : ""),
                detail, x.Path, x.Bytes, x.LastUsed, Recommended: !isNewest && !locked, IsLocked: locked, note, x.Id);
        }).ToList();
    }

    private List<XcodeItem> Devices(CancellationToken ct)
    {
        var r = runner.Run("/usr/bin/xcrun", ["simctl", "list", "devices", "-j"], SimctlTimeout);
        return r.Ok ? ParseDevices(r.Output, DateTimeOffset.UtcNow, ct) : [];
    }

    /// <summary>Parses "xcrun simctl list devices -j".</summary>
    internal static List<XcodeItem> ParseDevices(string json, DateTimeOffset now, CancellationToken ct)
    {
        var items = new List<XcodeItem>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("devices", out var byRuntime)) return items;
        foreach (var rt in byRuntime.EnumerateObject())
        {
            var runtime = RuntimeName(rt.Name);
            foreach (var d in rt.Value.EnumerateArray())
            {
                ct.ThrowIfCancellationRequested();
                var udid = Str(d, "udid");
                if (udid is null) continue;
                var dataPath = Str(d, "dataPath");
                var folder = dataPath is null ? null : System.IO.Path.GetDirectoryName(dataPath);
                var bytes = Long(d, "dataPathSize");
                if (bytes == 0 && folder is not null) bytes = PathUtil.DirectorySize(folder, ct);
                var available = Bool(d, "isAvailable") ?? true;
                var booted = string.Equals(Str(d, "state"), "Booted", StringComparison.OrdinalIgnoreCase);
                var lastBooted = DateValue(d, "lastBootedAt");
                var old = lastBooted is { } lb ? now - lb > TimeSpan.FromDays(DeviceAgeDays) : false;
                var note = booted ? "Açık; silmeden önce kapat"
                    : !available ? "Kullanılamıyor: " + (Str(d, "availabilityError") ?? "simülatör sürümü yok")
                    : null;
                var detail = runtime + " · " + (lastBooted is { } l ? $"son açılış {l.LocalDateTime:d MMM yyyy}" : "hiç açılmamış");
                items.Add(new XcodeItem(PathUtil.IdFor("xd", udid), "simDevice", Str(d, "name") ?? udid, detail, folder, bytes, lastBooted,
                    Recommended: !booted && (!available || old), IsLocked: booted, note, udid));
            }
        }
        return items;
    }

    // ---------- folders ----------

    private List<XcodeItem> DeviceSupport(CancellationToken ct)
    {
        var items = new List<XcodeItem>();
        foreach (var folder in DeviceSupportFolders)
        {
            var root = System.IO.Path.Combine(Xcode, folder);
            var platform = folder.Split(' ')[0];
            var dirs = SafeDirs(root).Select(d => (Dir: d, Version: VersionIn(d.Name))).ToList();
            if (dirs.Count == 0) continue;
            var newest = dirs.Max(d => VersionKey(d.Version));
            foreach (var (dir, version) in dirs)
            {
                ct.ThrowIfCancellationRequested();
                var isNewest = VersionKey(version) == newest;
                items.Add(new XcodeItem(PathUtil.IdFor("xs", dir.FullName), "dir", $"{platform} {dir.Name}", $"Son değişiklik {dir.LastWriteTime:d MMM yyyy}",
                    dir.FullName, PathUtil.DirectorySize(dir.FullName, ct), dir.LastWriteTimeUtc, Recommended: !isNewest, IsLocked: false,
                    isNewest ? "Bu platformun en yeni sürümü" : null, null));
            }
        }
        return items;
    }

    private List<XcodeItem> DerivedDataItems(CancellationToken ct)
    {
        var items = new List<XcodeItem>();
        var staleLimit = DateTimeOffset.UtcNow.AddDays(-settings.StaleDays);
        foreach (var dir in SafeDirs(DerivedData))
        {
            ct.ThrowIfCancellationRequested();
            if (dir.Name.EndsWith(".noindex", StringComparison.OrdinalIgnoreCase)) continue; // caches, listed there
            var info = Plist.Read(System.IO.Path.Combine(dir.FullName, "info.plist"), runner);
            info.TryGetValue("WorkspacePath", out var workspace);
            var lastUsed = Plist.Date(info, "LastAccessedDate") ?? new DateTimeOffset(dir.LastWriteTimeUtc, TimeSpan.Zero);
            var exists = workspace is not null && (Directory.Exists(workspace) || File.Exists(workspace));
            var dash = dir.Name.LastIndexOf('-');
            var name = workspace is not null ? System.IO.Path.GetFileName(workspace) : dash > 0 ? dir.Name[..dash] : dir.Name;
            var detail = workspace is null ? "Proje yolu bilinmiyor" : exists ? workspace : $"Proje bulunamadı: {workspace}";
            items.Add(new XcodeItem(PathUtil.IdFor("xg", dir.FullName), "dir", name, detail, dir.FullName,
                PathUtil.DirectorySize(dir.FullName, ct), lastUsed, Recommended: !exists || lastUsed < staleLimit, IsLocked: false,
                workspace is not null && !exists ? "Projesi artık yok" : null, null));
        }
        return items;
    }

    private List<XcodeItem> ArchiveItems(CancellationToken ct)
    {
        var raw = new List<(DirectoryInfo Dir, string App, string Version, DateTimeOffset Created)>();
        foreach (var day in SafeDirs(Archives))
        foreach (var archive in SafeDirs(day.FullName).Where(d => d.Name.EndsWith(".xcarchive", StringComparison.OrdinalIgnoreCase)))
        {
            ct.ThrowIfCancellationRequested();
            var info = Plist.Read(System.IO.Path.Combine(archive.FullName, "Info.plist"), runner);
            var app = info.GetValueOrDefault("Name") ?? System.IO.Path.GetFileNameWithoutExtension(archive.Name);
            var version = info.GetValueOrDefault("ApplicationProperties.CFBundleShortVersionString") ?? "";
            var build = info.GetValueOrDefault("ApplicationProperties.CFBundleVersion");
            if (build is not null) version += $" ({build})";
            var created = Plist.Date(info, "CreationDate") ?? new DateTimeOffset(archive.CreationTimeUtc, TimeSpan.Zero);
            raw.Add((archive, app, version.Trim(), created));
        }
        var limit = DateTimeOffset.UtcNow.AddDays(-ArchiveAgeDays);
        var keep = raw.GroupBy(r => r.App).SelectMany(g => g.OrderByDescending(r => r.Created).Take(2)).Select(r => r.Dir.FullName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return raw.Select(r =>
        {
            var isKept = keep.Contains(r.Dir.FullName);
            return new XcodeItem(PathUtil.IdFor("xa", r.Dir.FullName), "dir", r.App + (r.Version.Length > 0 ? " " + r.Version : ""),
                $"Arşivlendi {r.Created.LocalDateTime:d MMM yyyy}", r.Dir.FullName, PathUtil.DirectorySize(r.Dir.FullName, ct), r.Created,
                Recommended: !isKept && r.Created < limit, IsLocked: false, isKept ? "Bu uygulamanın en yeni iki arşivinden biri" : null, null);
        }).ToList();
    }

    private List<XcodeItem> CacheItems(CancellationToken ct)
    {
        var items = new List<XcodeItem>();
        foreach (var (_, name, path, detail) in Caches())
        {
            ct.ThrowIfCancellationRequested();
            if (!Directory.Exists(path)) continue;
            var bytes = PathUtil.DirectorySize(path, ct);
            if (bytes == 0) continue;
            DateTimeOffset? modified = null;
            try { modified = new DateTimeOffset(Directory.GetLastWriteTimeUtc(path), TimeSpan.Zero); } catch (IOException) { }
            items.Add(new XcodeItem(PathUtil.IdFor("xc", path), "dir", name, detail, path, bytes, modified, Recommended: true, IsLocked: false, null, null));
        }
        return items;
    }

    // ---------- helpers ----------

    private static List<DirectoryInfo> SafeDirs(string path)
    {
        try
        {
            return Directory.Exists(path)
                ? new DirectoryInfo(path).GetDirectories().Where(d => (d.Attributes & FileAttributes.ReparsePoint) == 0).ToList()
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    [GeneratedRegex(@"\d+(?:\.\d+)+")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"SimRuntime\.([A-Za-z]+)-([\d-]+)$")]
    private static partial Regex RuntimePattern();

    /// <summary>"17.5 (21F79)" or "iPhone15,2 17.5 (21F79)" → "17.5".</summary>
    internal static string VersionIn(string name) => VersionPattern().Match(name) is { Success: true } m ? m.Value : "0";

    /// <summary>Sortable form of a dotted version: 17.5 → 017.005.000.000.</summary>
    internal static string VersionKey(string version) =>
        string.Join('.', version.Split('.').Concat(["0", "0", "0"]).Take(4)
            .Select(p => int.TryParse(new string(p.TakeWhile(char.IsDigit).ToArray()), out var n) ? n.ToString("D3", CultureInfo.InvariantCulture) : "000"));

    /// <summary>"com.apple.CoreSimulator.SimRuntime.iOS-17-5" → "iOS 17.5".</summary>
    internal static string RuntimeName(string runtimeId)
    {
        var m = RuntimePattern().Match(runtimeId);
        return m.Success ? $"{m.Groups[1].Value} {m.Groups[2].Value.Replace('-', '.')}" : runtimeId;
    }

    private static string PlatformName(string? platformId) => platformId switch
    {
        "com.apple.platform.iphonesimulator" => "iOS",
        "com.apple.platform.watchsimulator" => "watchOS",
        "com.apple.platform.appletvsimulator" => "tvOS",
        "com.apple.platform.xrsimulator" => "visionOS",
        null => "?",
        _ => platformId,
    };

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static long Long(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : 0;

    private static bool? Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

    private static DateTimeOffset? DateValue(JsonElement e, string name) =>
        Str(e, name) is { } s && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d) ? d : null;
}
