// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Xcode;

public sealed record XcodeReport(
    bool DeveloperFolderFound,
    bool SimctlAvailable,
    IReadOnlyList<XcodeGroup> Groups,
    long TotalBytes,
    long RecommendedBytes) : IEntity;
