using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Disk;

/// <summary>One big file or folder found on a drive.</summary>
public sealed record DiskEntry(
    string Id,
    string Name,
    string Path,
    string Drive,
    string Category,
    long Bytes,
    DateTimeOffset Modified,
    bool IsLocked,
    string? Note) : IEntity;
