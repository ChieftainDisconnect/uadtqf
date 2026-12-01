// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Folders;

/// <summary>A group of loose files and what to do with them. Action is "move" or "delete".</summary>
public sealed record DesktopSuggestion(
    string Id,
    string Title,
    string Action,
    string TargetLabel,
    string Reason,
    IReadOnlyList<DesktopFile> Files,
    long Bytes) : IEntity;
