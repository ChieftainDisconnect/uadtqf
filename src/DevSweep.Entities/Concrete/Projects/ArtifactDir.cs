// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Projects;

/// <summary>A regenerable folder (bin, obj, node_modules…) inside a project.</summary>
public sealed record ArtifactDir(string Id, string Name, string Path, string ProjectPath, long Bytes) : IEntity;
