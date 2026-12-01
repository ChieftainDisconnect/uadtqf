// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Monitoring;

/// <summary>One program's share of the load; several processes with the same name are added up.</summary>
public sealed record ProcessUsage(string Name, int Count, double CpuPercent, long MemoryBytes);
