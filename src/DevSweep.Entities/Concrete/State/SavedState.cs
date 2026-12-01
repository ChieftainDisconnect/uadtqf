using DevSweep.Core.Entities;
using DevSweep.Entities.Concrete.Disk;
using DevSweep.Entities.Concrete.Scans;

namespace DevSweep.Entities.Concrete.State;

/// <summary>The last scan and disk report, kept on disk so the app opens with them after a restart.</summary>
public sealed record SavedState(int Version, ScanResult? Scan, DiskReport? Disk) : IEntity;
