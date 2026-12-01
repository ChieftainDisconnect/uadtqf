// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Entities.Concrete.History;

namespace DevSweep.Host.Controllers;

/// <summary>The clean-ups that change the scan. Each reply carries the operation and the updated reports.</summary>
public sealed class CleanupController(ICleanupService cleanup, IScanStateService state) : BridgeControllerBase
{
    [BridgeMethod("cleanArtifacts")]
    public IResult CleanArtifacts(BridgeRequest r) => Reply(cleanup.CleanArtifacts(r.Ids()));

    [BridgeMethod("cleanPackages")]
    public IResult CleanPackages(BridgeRequest r) => Reply(cleanup.CleanPackages(r.Ids()));

    [BridgeMethod("applyFolders")]
    public IResult ApplyFolders(BridgeRequest r) => Reply(cleanup.ApplyFolders(r.Ids(), r.String("mode", "move")));

    [BridgeMethod("cleanXcode")]
    public IResult CleanXcode(BridgeRequest r) => Reply(cleanup.CleanXcode(r.Ids(), r.String("mode")));

    private IResult Reply(IDataResult<Operation> result) =>
        result.Success ? Ok(new { operation = result.Data, scan = state.LastScan, disk = state.LastDisk }) : Error(result);
}
