// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Projects;

/// <summary>A repository (or standalone project folder) with its regenerable folders.</summary>
public sealed record ProjectFinding(
    string Id,
    string Name,
    string RootPath,
    IReadOnlyList<string> Kinds,
    int ProjectCount,
    DateTimeOffset? LastActivity,
    /// <summary>commit | build | files: which signal gave LastActivity.</summary>
    string ActivitySource,
    DateTimeOffset? LastBuild,
    int? AgeDays,
    ProjectStatus Status,
    bool HasGit,
    IReadOnlyList<ArtifactDir> Artifacts,
    long TotalBytes,
    bool DefaultSelected,
    bool IsProtected) : IEntity;
