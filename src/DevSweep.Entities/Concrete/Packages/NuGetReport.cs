// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Packages;

public sealed record NuGetReport(
    string CachePath,
    bool Exists,
    int VersionCount,
    int UsedVersionCount,
    int UnusedVersionCount,
    long TotalBytes,
    long UnusedBytes,
    int ProjectsWithAssets,
    int ProjectsWithoutAssets,
    IReadOnlyList<PackageFinding> Packages) : IEntity;
