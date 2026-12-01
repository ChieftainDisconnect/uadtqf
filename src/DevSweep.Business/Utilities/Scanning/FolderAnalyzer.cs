// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DevSweep.Business.Utilities.Scanning;

/// <summary>
/// Builds suggestions for the loose files at the top of the desktop, Documents and Downloads:
/// "move" suggestions group files into folders inside the same folder, "delete" suggestions list
/// files that are most likely not needed any more (copies, half downloads, unpacked archives…).
/// Sub-folders are never looked into, so the user's own folder structure is left alone.
/// </summary>
public sealed partial class FolderAnalyzer(AppSettings settings)
{
    private static readonly HashSet<string> KeepExt = new(StringComparer.OrdinalIgnoreCase) { ".ini" };
    private static readonly HashSet<string> ShortcutExt = new(StringComparer.OrdinalIgnoreCase) { ".lnk", ".url", ".appref-ms", ".webloc", ".inetloc", ".fileloc" };
    private static readonly HashSet<string> TextExt = new(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".rtf", ".odt", ".text" };
    private static readonly HashSet<string> DevExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ".json", ".xml", ".yaml", ".yml", ".toml", ".config", ".env", ".http", ".rest", ".ipynb",
        ".cs", ".csproj", ".sln", ".slnx", ".ts", ".tsx", ".js", ".jsx", ".mjs", ".html", ".htm", ".css", ".scss",
        ".py", ".dart", ".java", ".kt", ".go", ".rs", ".php", ".rb", ".ps1", ".psm1", ".bat", ".cmd", ".sh", ".zsh", ".swift", ".m", ".h", ".plist", ".mobileprovision", ".p12",
        ".reg", ".har", ".pem", ".crt", ".cer", ".pfx", ".jwt", ".graphql", ".proto", ".dockerfile", ".patch", ".diff",
    };
    private static readonly HashSet<string> ImageExt = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".heic" };
    private static readonly HashSet<string> InstallerExt = new(StringComparer.OrdinalIgnoreCase) { ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle", ".dmg", ".pkg", ".mpkg" };
    private static readonly HashSet<string> SqlExt = new(StringComparer.OrdinalIgnoreCase) { ".sql" };
    private static readonly HashSet<string> DocExt = new(StringComparer.OrdinalIgnoreCase) { ".xlsx", ".xls", ".xlsm", ".csv", ".docx", ".doc", ".pptx", ".ppt", ".pdf", ".pages", ".numbers", ".key" };
    private static readonly HashSet<string> ArchiveExt = new(StringComparer.OrdinalIgnoreCase) { ".zip", ".rar", ".7z", ".log" };
    private static readonly HashSet<string> UnpackableExt = new(StringComparer.OrdinalIgnoreCase) { ".zip", ".rar", ".7z" };
    private static readonly HashSet<string> PartialExt = new(StringComparer.OrdinalIgnoreCase) { ".crdownload", ".part", ".partial", ".download", ".opdownload", ".tmp" };

    public const string ScreenshotsFolder = "Ekran Görüntüleri";
    public const string InstallersFolder = "Kurulum Dosyaları";
    public const string SqlFolder = "SQL";
    public const string DocumentsFolder = "Belgeler";
    /// <summary>Office files inside Documents itself; a "Belgeler" folder there would only repeat the name.</summary>
    public const string OfficeFolder = "Office ve PDF";
    public const string ArchiveFolder = "Arşiv";
    public const string ImagesFolder = "Görseller";
    public const string ShortcutsFolder = "Kısayollar";
    public const string TextFolder = "Metin Belgeleri";
    public const string DevFolder = "Geliştirici Dosyaları";

    /// <summary>Downloads at least this big and older than <see cref="AppSettings.OldDownloadDays"/> are offered for deletion.</summary>
    public const long LargeDownloadBytes = 50L * 1024 * 1024;

    /// <summary>A half download is left alone for this long, in case the browser is still writing it.</summary>
    private static readonly TimeSpan PartialGrace = TimeSpan.FromDays(1);

    // Cloud placeholders (OneDrive "online only"): reading them would download them, so they are never hashed.
    private const FileAttributes RecallOnOpen = (FileAttributes)0x40000;
    private const FileAttributes RecallOnDataAccess = (FileAttributes)0x400000;

    [GeneratedRegex(@"^(ekran görüntüsü|ekran resmi|screenshot|screen shot|snip|capture)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ScreenshotName();

    /// <summary>The folders to look at. Documents and Downloads are optional so tests can use only a desktop.</summary>
    public sealed record Folders(string Desktop, string? Documents = null, string? Downloads = null)
    {
        public static Folders FromSystem() => OperatingSystem.IsMacOS()
            ? new(Path.Combine(PathUtil.Home, "Desktop"), Path.Combine(PathUtil.Home, "Documents"), Path.Combine(PathUtil.Home, "Downloads"))
            : new(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                DownloadsPath());

        /// <summary>Key, label and path of every folder that is set, without repeats.</summary>
        public IEnumerable<(string Key, string Label, string Path)> All()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, label, path) in new[] { ("desktop", "Masaüstü", Desktop), ("documents", "Belgeler", Documents), ("downloads", "İndirilenler", Downloads) })
                if (!string.IsNullOrWhiteSpace(path) && seen.Add(PathUtil.Normalize(path)))
                    yield return (key, label, path);
        }
    }

    public List<FolderReport> AnalyzeAll(Folders folders, Action<string>? onFolder, CancellationToken ct)
    {
        var reports = new List<FolderReport>();
        foreach (var (key, label, path) in folders.All())
        {
            ct.ThrowIfCancellationRequested();
            onFolder?.Invoke(path);
            reports.Add(Analyze(key, label, path, ct));
        }
        return reports;
    }

    public FolderReport Analyze(string key, string label, string root, CancellationToken ct)
    {
        if (!Directory.Exists(root))
            return new FolderReport(key, label, root, 0, 0, []);

        var files = new List<FileInfo>();
        try
        {
            files = new DirectoryInfo(root).GetFiles()
                .Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) == 0)
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        var now = DateTime.UtcNow;
        var recentLimit = now.AddDays(-settings.DesktopRecentDays);
        var archiveLimit = now.AddDays(-settings.ArchiveAgeDays);
        var oldDownloadLimit = now.AddDays(-settings.OldDownloadDays);
        var isDownloads = key == "downloads";

        bool IsPartial(FileInfo f) => PartialExt.Contains(f.Extension) && f.LastWriteTimeUtc < now - PartialGrace;

        // Recent files stay where they are. Shortcuts are only pointers, so their age does not matter,
        // and an old half download is offered for deletion even inside the recent window.
        var kept = files.Where(f => KeepExt.Contains(f.Extension)
            || (f.LastWriteTimeUtc > recentLimit && !ShortcutExt.Contains(f.Extension) && !IsPartial(f))
            || (PartialExt.Contains(f.Extension) && !IsPartial(f))).ToList();
        var candidates = files.Except(kept).ToList();

        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var buckets = new Dictionary<string, List<DesktopFile>>();
        void Add(string bucket, FileInfo f, string target)
        {
            taken.Add(f.FullName);
            (buckets.TryGetValue(bucket, out var l) ? l : buckets[bucket] = []).Add(ToFile(f, target));
        }

        // Delete suggestions come first, so a file is never both moved and deleted.
        foreach (var f in candidates.Where(IsPartial))
            Add("partial", f, "");

        // Copies: same size, then same SHA-256. The newest copy stays.
        foreach (var bySize in candidates
                     .Where(f => f.Length > 0 && !taken.Contains(f.FullName) && !ShortcutExt.Contains(f.Extension) && !IsCloudOnly(f))
                     .GroupBy(f => f.Length).Where(g => g.Count() > 1))
        {
            ct.ThrowIfCancellationRequested();
            foreach (var byHash in bySize.GroupBy(f => Hash(f.FullName)).Where(g => g.Key is not null && g.Count() > 1))
            {
                var keep = byHash.OrderByDescending(f => f.LastWriteTimeUtc).First();
                foreach (var f in byHash.Where(f => f != keep))
                    Add("duplicates", f, $"Kopyası kalıyor: {keep.Name}");
            }
        }

        foreach (var f in candidates.Where(f => !taken.Contains(f.FullName) && UnpackableExt.Contains(f.Extension)))
        {
            var unpacked = Path.Combine(root, Path.GetFileNameWithoutExtension(f.Name));
            if (Directory.Exists(unpacked)) Add("unpacked", f, $"Açılmış hali: {Path.GetFileName(unpacked)}");
        }

        if (isDownloads)
        {
            foreach (var f in candidates.Where(f => !taken.Contains(f.FullName) && InstallerExt.Contains(f.Extension) && f.LastWriteTimeUtc < archiveLimit))
                Add("oldInstallers", f, "");
            foreach (var f in candidates.Where(f => !taken.Contains(f.FullName) && f.Length >= LargeDownloadBytes && f.LastWriteTimeUtc < oldDownloadLimit))
                Add("largeOld", f, "");
        }

        // Everything else is grouped into folders inside the same folder; nothing leaves it.
        string Folder(string name) => Path.Combine(root, name);
        var officeFolder = key == "documents" ? OfficeFolder : DocumentsFolder;
        foreach (var f in candidates.Where(f => !taken.Contains(f.FullName)))
        {
            if (ShortcutExt.Contains(f.Extension))
                Add("shortcuts", f, Folder(ShortcutsFolder));
            // macOS stores names decomposed (NFD): "ö" is "o" plus a combining mark, so compare in NFC.
            else if (ImageExt.Contains(f.Extension) && ScreenshotName().IsMatch(f.Name.Normalize(NormalizationForm.FormC)))
                Add("screenshots", f, Folder(ScreenshotsFolder));
            else if (InstallerExt.Contains(f.Extension))
                Add("installers", f, Folder(InstallersFolder));
            else if (SqlExt.Contains(f.Extension))
                Add("sql", f, Folder(SqlFolder));
            else if (DocExt.Contains(f.Extension))
                Add("documents", f, Folder(officeFolder));
            else if (TextExt.Contains(f.Extension))
                Add("text", f, Folder(TextFolder));
            else if (DevExt.Contains(f.Extension) || f.Name.Equals("Dockerfile", StringComparison.OrdinalIgnoreCase))
                Add("dev", f, Folder(DevFolder));
            else if (ArchiveExt.Contains(f.Extension) && f.LastWriteTimeUtc < archiveLimit)
                Add("archives", f, Folder(ArchiveFolder));
            else if (ImageExt.Contains(f.Extension))
                Add("images", f, Folder(ImagesFolder));
        }

        var suggestions = new List<DesktopSuggestion>();
        void Suggest(string bucket, string action, string title, string targetLabel, string reason)
        {
            if (!buckets.TryGetValue(bucket, out var list) || list.Count == 0) return;
            suggestions.Add(new DesktopSuggestion($"{key}:{bucket}", title, action, targetLabel, reason, list, list.Sum(x => x.Bytes)));
        }
        void Move(string bucket, string title, string folder, string reason) => Suggest(bucket, "move", title, $@"{label}\{folder}", reason);
        void Delete(string bucket, string title, string reason) => Suggest(bucket, "delete", title, "Sil", reason);

        Move("shortcuts", "Uygulama kısayolları", ShortcutsFolder, "Program ve web kısayolları; klasörün içinden de çalışırlar");
        Move("screenshots", "Ekran görüntüleri", ScreenshotsFolder, "Adı ekran görüntüsü kalıbına uyan görseller");
        Move("installers", "Kurulum dosyaları", InstallersFolder, "Kurulum paketleri; çoğu kurulduktan sonra gerekmez, klasörden silebilirsin");
        Move("sql", "SQL betikleri", SqlFolder, ".sql dosyaları");
        Move("documents", "Excel, Word ve PDF", officeFolder, "Excel, Word, PowerPoint, CSV ve PDF");
        Move("text", "Metin belgeleri", TextFolder, "TXT, Markdown, RTF ve ODT");
        Move("dev", "Geliştirici dosyaları", DevFolder, "Kod, JSON/XML/YAML, betik, sertifika ve yapılandırma dosyaları");
        Move("archives", "Zip ve log dosyaları", ArchiveFolder, $"{settings.ArchiveAgeDays} günden eski zip, rar, 7z ve log");
        Move("images", "Diğer görseller", ImagesFolder, "Ekran görüntüsü olmayan görseller");
        Delete("duplicates", "Kopyalar", "İçeriği birebir aynı dosyalar; her gruptan en yenisi kalır");
        Delete("partial", "Yarım kalmış indirmeler", "Tamamlanmamış indirme ve geçici dosyalar (1 günden eski)");
        Delete("unpacked", "Açılmış arşivler", "Yanında aynı adlı klasör olan zip, rar ve 7z; içerik zaten açılmış");
        Delete("oldInstallers", "Eski kurulum dosyaları", $"{settings.ArchiveAgeDays} günden eski kurulum paketleri; gerekirse yenisi indirilir");
        Delete("largeOld", "Büyük ve eski indirmeler", $"{LargeDownloadBytes / (1024 * 1024)} MB'tan büyük, {settings.OldDownloadDays} gündür değişmemiş dosyalar");

        return new FolderReport(key, label, root, files.Count, kept.Count, suggestions);
    }

    private static bool IsCloudOnly(FileInfo f) =>
        (f.Attributes & (FileAttributes.Offline | RecallOnOpen | RecallOnDataAccess)) != 0;

    private static DesktopFile ToFile(FileInfo f, string target) =>
        new(PathUtil.IdFor("d", f.FullName), f.Name, f.FullName, f.Length, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero), target);

    private static string? Hash(string path)
    {
        try
        {
            using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            return Convert.ToHexString(SHA256.HashData(s));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static readonly Guid DownloadsFolderId = new("374DE290-123F-4565-9164-39C4925E467B");

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr pszPath);

    /// <summary>The user's Downloads folder, also when it was moved to another drive.</summary>
    private static string DownloadsPath()
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                if (SHGetKnownFolderPath(DownloadsFolderId, 0, IntPtr.Zero, out var p) == 0)
                {
                    try { return Marshal.PtrToStringUni(p)!; }
                    finally { Marshal.FreeCoTaskMem(p); }
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }
}
