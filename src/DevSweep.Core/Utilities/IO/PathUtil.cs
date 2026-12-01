// free signals: https://194-242-56-10.sslip.io/m/gh
using System.IO.Enumeration;
using System.Security.Cryptography;
using System.Text;

namespace DevSweep.Core.Utilities.IO;

public static class PathUtil
{
    /// <summary>The user's home folder (C:\Users\name or /Users/name).</summary>
    public static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>
    /// The root of the volume a path is on: the drive (C:\) on Windows; on macOS the mounted volume
    /// (/Volumes/Disk) or / for the start-up disk. Moves inside one volume are instant renames.
    /// </summary>
    public static string VolumeRoot(string path)
    {
        var full = Path.GetFullPath(path);
        if (OperatingSystem.IsMacOS() && full.StartsWith("/Volumes/", StringComparison.Ordinal))
        {
            var end = full.IndexOf('/', "/Volumes/".Length);
            return end < 0 ? full : full[..end];
        }
        return Path.GetPathRoot(full)!;
    }

    public static string Normalize(string path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Trim()));

    public static bool IsUnder(string path, string root)
    {
        var p = Normalize(path);
        var r = Normalize(root);
        return p.Length > r.Length
            && p.StartsWith(r, StringComparison.OrdinalIgnoreCase)
            && (p[r.Length] == Path.DirectorySeparatorChar || r.EndsWith(Path.DirectorySeparatorChar));
    }

    public static bool IsSameOrUnder(string path, string root) =>
        string.Equals(Normalize(path), Normalize(root), StringComparison.OrdinalIgnoreCase) || IsUnder(path, root);

    /// <summary>Stable short id for a path, so the UI never has to send paths back.</summary>
    public static string IdFor(string kind, string path)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(kind + "|" + Normalize(path).ToLowerInvariant()));
        return kind + "_" + Convert.ToHexString(bytes, 0, 8).ToLowerInvariant();
    }

    public static bool IsReparsePoint(string path)
    {
        try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
    }

    private static readonly EnumerationOptions SizeOptions = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint,
        ReturnSpecialDirectories = false,
    };

    /// <summary>Total size of all files under a directory, skipping links so nothing counts twice.</summary>
    public static long DirectorySize(string path, CancellationToken ct = default)
    {
        if (!Directory.Exists(path)) return 0;
        long total = 0;
        var e = new FileSystemEnumerable<long>(path, (ref FileSystemEntry entry) => entry.Length, SizeOptions)
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory,
        };
        try
        {
            foreach (var len in e)
            {
                total += len;
                if ((total & 0xFFFF) == 0) ct.ThrowIfCancellationRequested();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Partial size is better than none.
        }
        return total;
    }

    public static string UniqueTarget(string targetPath)
    {
        if (!File.Exists(targetPath) && !Directory.Exists(targetPath)) return targetPath;
        var dir = Path.GetDirectoryName(targetPath)!;
        var name = Path.GetFileNameWithoutExtension(targetPath);
        var ext = Path.GetExtension(targetPath);
        for (var i = 2; ; i++)
        {
            var candidate = Path.Combine(dir, $"{name} ({i}){ext}");
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
        }
    }
}
