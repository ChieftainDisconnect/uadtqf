// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Monitoring;

/// <summary>Reads the computer's load. The implementation depends on the operating system.</summary>
public interface ISystemMonitor : IDisposable
{
    /// <summary>Load since the previous call. Call about once a second.</summary>
    SystemMetrics Sample();
}
