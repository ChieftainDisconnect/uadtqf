// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Disk;

public sealed record DiskDriveReport(
    string Name,
    string Label,
    bool IsSystem,
    long TotalBytes,
    long FreeBytes,
    long ScannedBytes,
    long FileCount,
    int InaccessibleDirs,
    IReadOnlyList<DiskCategoryUse> Categories) : IEntity;
