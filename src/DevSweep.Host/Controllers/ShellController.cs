// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host.Controllers;

/// <summary>Native pieces of the window: the folder picker, Explorer and Finder.</summary>
public sealed class ShellController(IScanService scans, IHostShell shell) : BridgeControllerBase
{
    [BridgeMethod("pickFolder")]
    public async Task<IResult> PickFolder() => Ok(await shell.PickFolderAsync(Messages.PickFolderTitle));

    [BridgeMethod("openFolder")]
    public IResult OpenFolder(BridgeRequest r)
    {
        var path = scans.FindPath(r.String("id", ""));
        if (!path.Success) return path;
        shell.Reveal(path.Data);
        return Ok(true);
    }
}
