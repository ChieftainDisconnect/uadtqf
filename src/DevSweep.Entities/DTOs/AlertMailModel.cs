// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;
using DevSweep.Core.Utilities.Monitoring;

namespace DevSweep.Entities.DTOs;

/// <summary>What a mail reports. Kind: cpu | ram | test.</summary>
public sealed record AlertMailModel(
    string Kind,
    double Value,
    int Threshold,
    double Average,
    double Peak,
    TimeSpan Duration,
    SystemMetrics Now,
    int CooldownMinutes,
    IReadOnlyList<ProcessUsage> Top,
    string Machine,
    string Os,
    string Version) : IDto;
