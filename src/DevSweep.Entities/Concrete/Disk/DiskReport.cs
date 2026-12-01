// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Disk;

public sealed record DiskReport(
    DateTimeOffset ScannedAt,
    double DurationSeconds,
    IReadOnlyList<DiskDriveReport> Drives,
    IReadOnlyList<DiskEntry> Files,
    IReadOnlyList<DiskEntry> Folders) : IEntity;
