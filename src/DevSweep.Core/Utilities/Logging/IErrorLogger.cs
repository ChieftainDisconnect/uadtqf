// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Logging;

/// <summary>Writes unexpected errors somewhere the user can send them in. Never throws.</summary>
public interface IErrorLogger
{
    void Log(Exception ex, string? context = null);
}
