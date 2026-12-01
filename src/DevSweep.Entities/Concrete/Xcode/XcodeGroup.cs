// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Xcode;

public sealed record XcodeGroup(string Key, string Title, string Description, IReadOnlyList<XcodeItem> Items, long Bytes) : IEntity;
