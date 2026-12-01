namespace DevSweep.Host.Controllers;

/// <summary>Everything the page needs when it opens.</summary>
public sealed class StateController(
    ISettingsService settings,
    IScanService scans,
    IDiskService disk,
    IScanStateService state,
    IHistoryService history,
    IMetricsService metrics,
    IAlertService alerts,
    IHostShell shell) : BridgeControllerBase
{
    [BridgeMethod("getState")]
    public IResult GetState() => Ok(new
    {
        settings = settings.Current,
        scan = state.LastScan,
        scanning = scans.IsScanning,
        disk = state.LastDisk,
        diskScanning = disk.IsScanning,
        drives = disk.GetDrives().Data,
        history = history.GetAll().Data,
        metrics = metrics.Current(),
        alertStatus = alerts.GetStatus().Data,
        platform = shell.Platform,
        version = AppInfo.Version,
    });
}
