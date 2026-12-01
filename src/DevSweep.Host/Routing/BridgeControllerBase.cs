namespace DevSweep.Host.Routing;

/// <summary>Base for the bridge controllers. Actions take a <see cref="BridgeRequest"/> (or nothing) and return an <see cref="IResult"/>.</summary>
public abstract class BridgeControllerBase
{
    /// <summary>A successful reply carrying <paramref name="data"/>.</summary>
    protected static IDataResult<object> Ok(object? data) => new SuccessDataResult<object>(data!);

    /// <summary>A failed reply with the message of <paramref name="result"/>.</summary>
    protected static IDataResult<object> Error(IResult result) => new ErrorDataResult<object>(result.Message);
}
