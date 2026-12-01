// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Results;

/// <summary>A result that also carries data.</summary>
public interface IDataResult<out T> : IResult
{
    T Data { get; }
}
