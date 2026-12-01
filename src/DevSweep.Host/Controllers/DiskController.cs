// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host.Controllers;

public sealed class DiskController(IDiskService disk, IScanStateService state, IBridgeClient client) : BridgeControllerBase
{
    private CancellationTokenSource? _cts;

    [BridgeMethod("getDrives")]
    public IResult GetDrives() => disk.GetDrives();

    [BridgeMethod("scanDisk")]
    public async Task<IResult> Scan(BridgeRequest r)
    {
        _cts = new CancellationTokenSource();
        var last = DateTime.MinValue;
        var progress = new Progress<DiskProgress>(dp =>
        {
            if ((DateTime.UtcNow - last).TotalMilliseconds < 150) return;
            last = DateTime.UtcNow;
            client.PostEvent("diskProgress", dp);
        });
        return await disk.ScanAsync(r.Strings("drives"), progress, _cts.Token);
    }

    [BridgeMethod("cancelDiskScan")]
    public IResult Cancel()
    {
        _cts?.Cancel();
        return Ok(true);
    }

    [BridgeMethod("removeDiskFiles")]
    public IResult RemoveFiles(BridgeRequest r)
    {
        var result = disk.RemoveFiles(r.Ids(), r.String("mode"));
        return result.Success ? Ok(new { operation = result.Data, disk = state.LastDisk }) : Error(result);
    }
}
