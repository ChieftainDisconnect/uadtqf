// free signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Results;

/// <summary>The outcome of a service call: whether it worked and a message for the user.</summary>
public interface IResult
{
    bool Success { get; }
    string? Message { get; }
}
