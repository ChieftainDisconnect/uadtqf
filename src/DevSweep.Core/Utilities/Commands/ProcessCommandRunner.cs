using System.Diagnostics;

namespace DevSweep.Core.Utilities.Commands;

public sealed class ProcessCommandRunner : ICommandRunner
{
    public CommandResult Run(string file, IReadOnlyList<string> args, TimeSpan timeout)
    {
        var psi = new ProcessStartInfo(file)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi);
            if (p is null) return new CommandResult(-1, "", $"{file} başlatılamadı");
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeout))
            {
                try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                return new CommandResult(-1, "", $"{file} zaman aşımına uğradı");
            }
            return new CommandResult(p.ExitCode, stdout.Result, stderr.Result);
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            // The tool is not installed (no Xcode or Command Line Tools).
            return new CommandResult(-1, "", ex.Message);
        }
    }
}
