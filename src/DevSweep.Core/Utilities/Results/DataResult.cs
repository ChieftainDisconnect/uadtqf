// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Results;

public class DataResult<T>(T data, bool success, string? message = null) : Result(success, message), IDataResult<T>
{
    public T Data { get; } = data;
}
