namespace DevSweep.Entities.Concrete.Scans;

/// <summary>Everything one scan found, with what can be cleaned up.</summary>
public sealed record ScanResult(
    DateTimeOffset ScannedAt,
    double DurationSeconds,
    IReadOnlyList<string> Roots,
    IReadOnlyList<ProjectFinding> Projects,
    NuGetReport NuGet,
    IReadOnlyList<CacheInfo> Caches,
    IReadOnlyList<FolderReport> Folders,
    /// <summary>Xcode and simulator data; only on macOS, null elsewhere.</summary>
    XcodeReport? Xcode,
    IReadOnlyList<DriveSummary> Drives,
    long ReclaimableBytes) : IEntity;
