// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Monitoring;

/// <summary>The programs using the most CPU or memory right now.</summary>
public interface IProcessMonitor
{
    /// <summary>The busiest programs by CPU (<paramref name="kind"/> "cpu") or by memory (any other value).</summary>
    IReadOnlyList<ProcessUsage> Top(string kind, int count = 5);
}
