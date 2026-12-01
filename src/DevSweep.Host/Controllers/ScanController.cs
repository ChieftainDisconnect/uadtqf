// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host.Controllers;

public sealed class ScanController(IScanService scans, IBridgeClient client) : BridgeControllerBase
{
    private CancellationTokenSource? _cts;

    [BridgeMethod("scan")]
    public async Task<IResult> Scan()
    {
        _cts = new CancellationTokenSource();
        var last = DateTime.MinValue;
        var progress = new Progress<ScanProgress>(sp =>
        {
            // At most about eight updates a second; the last one always goes out.
            if (sp.Phase != "done" && (DateTime.UtcNow - last).TotalMilliseconds < 120) return;
            last = DateTime.UtcNow;
            client.PostEvent("scanProgress", sp);
        });
        return await scans.ScanAsync(progress, _cts.Token);
    }

    [BridgeMethod("cancelScan")]
    public IResult Cancel()
    {
        _cts?.Cancel();
        return Ok(true);
    }

    [BridgeMethod("setProtected")]
    public IResult SetProtected(BridgeRequest r) => scans.SetProtected(r.String("id"), r.Bool("protected"));
}
