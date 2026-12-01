// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Drives;

public sealed record DriveSummary(string Name, string Label, bool IsSystem, long TotalBytes, long FreeBytes) : IEntity;
