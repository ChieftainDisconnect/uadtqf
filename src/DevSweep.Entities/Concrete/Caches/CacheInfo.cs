// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Caches;

public sealed record CacheInfo(string Key, string Label, string Path, bool Exists, long Bytes) : IEntity;
