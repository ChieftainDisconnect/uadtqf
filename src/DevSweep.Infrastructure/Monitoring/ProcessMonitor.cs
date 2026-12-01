// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using System.Diagnostics;

namespace DevSweep.Infrastructure.Monitoring;

/// <summary>The programs using the most CPU or memory right now, for the alert mail.</summary>
public sealed class ProcessMonitor : IProcessMonitor
{
    /// <summary>
    /// Measures every process twice, one second apart, and returns the busiest programs.
    /// Processes the user may not read (other users, system) are skipped.
    /// </summary>
    public IReadOnlyList<ProcessUsage> Top(string kind, int count = 5)
    {
        var first = Read();
        var clock = Stopwatch.StartNew();
        Thread.Sleep(1000);
        var second = Read();
        var elapsedMs = clock.Elapsed.TotalMilliseconds * Environment.ProcessorCount;

        var usage = second
            .Select(p =>
            {
                var cpu = first.TryGetValue(p.Key, out var before) && p.Value.Cpu >= before.Cpu
                    ? (p.Value.Cpu - before.Cpu).TotalMilliseconds / elapsedMs * 100
                    : 0;
                return (p.Value.Name, Cpu: cpu, p.Value.Memory);
            })
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ProcessUsage(g.Key, g.Count(), Math.Round(g.Sum(p => p.Cpu), 1), g.Sum(p => p.Memory)));

        return (kind == "cpu" ? usage.OrderByDescending(u => u.CpuPercent) : usage.OrderByDescending(u => u.MemoryBytes))
            .Take(count)
            .ToList();
    }

    private static Dictionary<int, (string Name, TimeSpan Cpu, long Memory)> Read()
    {
        var list = new Dictionary<int, (string, TimeSpan, long)>();
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    if (p.Id == 0) continue; // the Windows idle process is not a program
                    TimeSpan cpu;
                    try { cpu = p.TotalProcessorTime; }
                    catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { cpu = TimeSpan.Zero; }
                    list[p.Id] = (p.ProcessName, cpu, p.WorkingSet64);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    // Exited between listing and reading, or not ours to read.
                }
            }
        }
        return list;
    }
}
