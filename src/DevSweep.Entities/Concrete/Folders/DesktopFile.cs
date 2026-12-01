// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Folders;

public sealed record DesktopFile(string Id, string Name, string Path, long Bytes, DateTimeOffset Modified, string Target) : IEntity;
