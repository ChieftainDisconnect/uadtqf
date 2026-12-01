// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.History;

public sealed class OperationItem : IEntity
{
    public required string From { get; init; }
    public required string To { get; init; }
    public long Bytes { get; init; }
    public bool Restored { get; set; }
}
