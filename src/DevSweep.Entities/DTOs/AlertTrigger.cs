// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;
using DevSweep.Core.Utilities.Monitoring;

namespace DevSweep.Entities.DTOs;

/// <summary>A reading that stayed above its threshold long enough to send a mail.</summary>
public sealed record AlertTrigger(string Kind, double Value, int Threshold, double Average, double Peak, TimeSpan Duration, SystemMetrics Now) : IDto;
