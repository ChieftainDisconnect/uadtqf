// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Commands;

public sealed record CommandResult(int ExitCode, string Output, string Error)
{
    public bool Ok => ExitCode == 0;
}
