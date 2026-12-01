// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Utilities.Scanning;

/// <summary>Builds a <see cref="ScanResult"/> and keeps its totals and drive sizes right after a change.</summary>
public static class ScanResults
{
    public static ScanResult Compose(DateTimeOffset at, double seconds, IReadOnlyList<string> roots,
        IReadOnlyList<ProjectFinding> projects, NuGetReport nuget, IReadOnlyList<CacheInfo> caches, IReadOnlyList<FolderReport> folders, XcodeReport? xcode)
    {
        var reclaimable = projects.Where(p => p.DefaultSelected).Sum(p => p.TotalBytes) + nuget.UnusedBytes;
        return new ScanResult(at, seconds, roots, projects, nuget, caches, folders, xcode, DiskAnalyzer.DriveSummaries(), reclaimable);
    }

    /// <summary>The same scan with some parts replaced. Totals and drive sizes are worked out again.</summary>
    public static ScanResult With(this ScanResult scan, IReadOnlyList<ProjectFinding>? projects = null, NuGetReport? nuget = null,
        IReadOnlyList<FolderReport>? folders = null, XcodeReport? xcode = null) =>
        Compose(scan.ScannedAt, scan.DurationSeconds, scan.Roots, projects ?? scan.Projects, nuget ?? scan.NuGet, scan.Caches,
            folders ?? scan.Folders, xcode ?? scan.Xcode);
}
