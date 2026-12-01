// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Monitoring;

/// <summary>
/// One reading of how busy the computer is right now. The disk activity values are null where the
/// platform gives no cheap way to read them (macOS); the UI then shows how full the disk is instead.
/// </summary>
public sealed record SystemMetrics(
    DateTimeOffset At,
    double CpuPercent,
    long RamUsedBytes,
    long RamTotalBytes,
    double? DiskActivePercent,
    double? DiskReadBytesPerSec,
    double? DiskWriteBytesPerSec,
    long UptimeSeconds);
