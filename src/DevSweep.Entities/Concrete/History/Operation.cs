// free signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.History;

public sealed class Operation : IEntity
{
    public required string Id { get; init; }
    public DateTimeOffset Time { get; init; }
    /// <summary>artifacts | packages | desktop</summary>
    public required string Kind { get; init; }
    public required string Title { get; init; }
    public string Detail { get; set; } = "";
    public long Bytes { get; set; }
    /// <summary>quarantine | move</summary>
    public required string Mode { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    /// <summary>active | undone | partial | purged</summary>
    public string State { get; set; } = "active";
    public List<OperationItem> Items { get; init; } = [];
    public List<string> Errors { get; init; } = [];
}
