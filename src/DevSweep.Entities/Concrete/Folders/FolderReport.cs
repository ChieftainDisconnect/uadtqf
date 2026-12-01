// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Folders;

/// <summary>Suggestions for one organised folder. Key is desktop, documents or downloads.</summary>
public sealed record FolderReport(
    string Key,
    string Label,
    string Path,
    int TotalFiles,
    int KeptFiles,
    IReadOnlyList<DesktopSuggestion> Suggestions) : IEntity;
