// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.DTOs;

public sealed record DiskProgress(string Drive, string? Current, long Files, long Bytes) : IDto;
