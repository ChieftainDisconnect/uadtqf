// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Results;

public sealed class SuccessResult(string? message = null) : Result(true, message);
