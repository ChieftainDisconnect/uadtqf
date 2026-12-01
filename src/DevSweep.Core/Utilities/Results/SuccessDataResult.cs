// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Results;

public sealed class SuccessDataResult<T>(T data, string? message = null) : DataResult<T>(data, true, message);
