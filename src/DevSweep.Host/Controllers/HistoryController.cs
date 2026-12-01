// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Host.Controllers;

public sealed class HistoryController(IHistoryService history, IScanStateService state) : BridgeControllerBase
{
    [BridgeMethod("getHistory")]
    public IResult GetAll() => history.GetAll();

    [BridgeMethod("undo")]
    public IResult Undo(BridgeRequest r)
    {
        var result = history.Undo(r.String("id"));
        return result.Success
            ? Ok(new { operation = result.Data, history = history.GetAll().Data, scan = state.LastScan, disk = state.LastDisk })
            : Error(result);
    }
}
