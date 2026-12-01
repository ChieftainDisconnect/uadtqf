namespace DevSweep.Business.Abstract;

/// <summary>Live CPU, memory and disk load.</summary>
public interface IMetricsService
{
    /// <summary>Takes a new reading and feeds it to the alerts. Call about once a second.</summary>
    SystemMetrics Sample();

    /// <summary>The last reading, or a new one when there is none yet.</summary>
    SystemMetrics Current();
}
