// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Alerts;

/// <summary>What the settings page shows about the alerts.</summary>
public sealed record AlertStatus(bool HasPassword, DateTimeOffset? LastSentAt, string? LastSubject, string? LastError, DateTimeOffset? LastErrorAt) : IEntity;
