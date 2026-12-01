// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Core.Utilities.Logging;

namespace DevSweep.Infrastructure.Logging;

/// <summary>Appends errors to errors.log in the app data folder.</summary>
public sealed class FileErrorLogger(string filePath) : IErrorLogger
{
    private readonly Lock _gate = new();

    public void Log(Exception ex, string? context = null)
    {
        lock (_gate)
        {
            try { File.AppendAllText(filePath, $"{DateTime.Now:o} {(context is null ? "" : context + ": ")}{ex}\n"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
