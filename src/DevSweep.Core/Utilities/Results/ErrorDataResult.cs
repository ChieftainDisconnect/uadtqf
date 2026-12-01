// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Results;

public sealed class ErrorDataResult<T>(string? message = null, T data = default!) : DataResult<T>(data, false, message);
