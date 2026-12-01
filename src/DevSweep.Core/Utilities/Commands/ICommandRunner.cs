// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Core.Utilities.Commands;

/// <summary>Runs a command-line tool. Behind an interface so tests can give canned output.</summary>
public interface ICommandRunner
{
    CommandResult Run(string file, IReadOnlyList<string> args, TimeSpan timeout);
}
