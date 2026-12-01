// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Concrete;

public sealed class MetricsManager(ISystemMonitor monitor, IAlertService alerts) : IMetricsService
{
    private SystemMetrics? _last;

    public SystemMetrics Sample()
    {
        var sample = _last = monitor.Sample();
        // The alerts see every reading, also while the window is hidden.
        alerts.Feed(sample);
        return sample;
    }

    public SystemMetrics Current() => _last ?? monitor.Sample();
}
