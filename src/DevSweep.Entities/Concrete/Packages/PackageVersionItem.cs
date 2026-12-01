using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Packages;

public sealed record PackageVersionItem(string Id, string PackageId, string Version, string Path, long Bytes, DateTimeOffset Downloaded) : IEntity;
