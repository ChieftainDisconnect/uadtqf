// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Utilities.FileOperations;

/// <summary>
/// Moves items to a hidden folder on the same drive (an instant rename) so they can be restored.
/// Items are deleted for good only after the retention period.
/// </summary>
public sealed class Quarantine(string fallbackRoot, string? fixedRoot = null)
{
    public const string FolderName = "DevSweep.Quarantine";

    /// <summary>Quarantine on each item's drive, with the app data folder as the fallback.</summary>
    public Quarantine(AppOptions options) : this(options.DataDir, options.QuarantineRoot) { }

    /// <summary>True when the path lies inside a quarantine folder.</summary>
    public static bool IsInQuarantine(string path) =>
        path.Split(Path.DirectorySeparatorChar).Contains(FolderName, StringComparer.OrdinalIgnoreCase);

    /// <summary>Removes the operation's batch folders once nothing is left in them.</summary>
    public static void RemoveEmptyBatches(Operation op)
    {
        foreach (var batch in op.Items.Select(i => i.To).Where(IsInQuarantine)
                     .Select(t => FindBatchDir(t, op.Id)).OfType<string>().Distinct())
        {
            try
            {
                if (Directory.Exists(batch) && !Directory.EnumerateFiles(batch, "*", SearchOption.AllDirectories).Any())
                    Directory.Delete(batch, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static string? FindBatchDir(string path, string opId)
    {
        var dir = new DirectoryInfo(path);
        while (dir is not null && dir.Name != opId) dir = dir.Parent;
        return dir?.FullName;
    }

    /// <summary>Deletes one file for good; returns the error text, or null on success.</summary>
    public static string? TryDeleteFile(string path)
    {
        try
        {
            File.Delete(path);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Messages.CouldNotDelete(e.Message, path);
        }
    }

    /// <summary>Deletes a folder for good; returns the error text, or null on success.</summary>
    public static string? TryDeleteFolder(string path)
    {
        try
        {
            DeleteForGood(path);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Messages.CouldNotDelete(e.Message, path);
        }
    }

    public string RootFor(string path)
    {
        if (fixedRoot is not null) { Directory.CreateDirectory(fixedRoot); return fixedRoot; }
        var drive = PathUtil.VolumeRoot(path);
        // The macOS start-up disk root is read-only, so items there go to the app data folder, which is
        // on the same (data) volume as the user's files.
        var isMacSystemRoot = OperatingSystem.IsMacOS() && drive == "/";
        var candidate = Path.Combine(drive, FolderName);
        if (!isMacSystemRoot && TryEnsure(candidate)) return candidate;
        // Fall back to the app data folder when the drive root is not writable.
        var fallback = Path.Combine(fallbackRoot, FolderName);
        Directory.CreateDirectory(fallback);
        return fallback;
    }

    private static bool TryEnsure(string dir)
    {
        try
        {
            var di = Directory.CreateDirectory(dir);
            if (OperatingSystem.IsWindows()) di.Attributes |= FileAttributes.Hidden;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>Moves a file or folder; returns the error text, or null on success.</summary>
    public static string? Move(string from, string to)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (Directory.Exists(from)) Directory.Move(from, to);
            else if (File.Exists(from)) File.Move(from, to);
            else return Messages.NotFound(from);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"{Path.GetFileName(from)}: {ex.Message}";
        }
    }

    public static void DeleteForGood(string path)
    {
        if (Directory.Exists(path))
        {
            try { Directory.Delete(path, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Read-only files block Directory.Delete; clear them and retry once.
                foreach (var f in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                {
                    try { File.SetAttributes(f, FileAttributes.Normal); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
                Directory.Delete(path, recursive: true);
            }
        }
        else if (File.Exists(path))
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
    }
}
