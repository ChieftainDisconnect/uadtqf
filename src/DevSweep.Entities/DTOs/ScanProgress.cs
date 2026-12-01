// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.DTOs;

public sealed record ScanProgress(string Phase, string? Current, int ProjectsFound) : IDto;
