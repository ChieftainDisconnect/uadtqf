// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Xcode;

/// <summary>
/// One thing Xcode keeps on disk that can be removed. Kind is "dir" (a folder that is deleted or sent to
/// the Trash), "simDevice" or "simRuntime" (removed with simctl, so Xcode's own records stay right).
/// </summary>
public sealed record XcodeItem(
    string Id,
    string Kind,
    string Name,
    string Detail,
    string? Path,
    long Bytes,
    DateTimeOffset? LastUsed,
    bool Recommended,
    bool IsLocked,
    string? Note,
    string? Handle) : IEntity;
