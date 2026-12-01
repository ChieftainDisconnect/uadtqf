using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Disk;

public sealed record DiskCategoryUse(string Key, long Bytes, long Files) : IEntity;
