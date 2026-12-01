// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.Runtime.InteropServices;

namespace DevSweep.Infrastructure.Monitoring;

/// <summary>Picks the load reader for this operating system.</summary>
public static class SystemMonitorFactory
{
    public static ISystemMonitor Create() =>
        OperatingSystem.IsWindows() ? new WindowsSystemMonitor()
        : OperatingSystem.IsMacOS() ? new MacSystemMonitor()
        : new NullSystemMonitor();

    private sealed class NullSystemMonitor : ISystemMonitor
    {
        public SystemMetrics Sample() => new(DateTimeOffset.Now, 0, 0, 0, null, null, null, Environment.TickCount64 / 1000);
        public void Dispose() { }
    }
}

/// <summary>
/// Reads CPU, memory and disk load the way Task Manager does: CPU from system times,
/// memory from the memory status, disk from the PhysicalDisk performance counters.
/// </summary>
internal sealed class WindowsSystemMonitor : ISystemMonitor
{
    private long _idle, _kernel, _user;
    private IntPtr _query;
    private IntPtr _diskIdle, _diskRead, _diskWrite;

    public WindowsSystemMonitor()
    {
        GetSystemTimes(out _idle, out _kernel, out _user);
        // Disk counters are optional: if performance counters are disabled the rest still works.
        if (PdhOpenQueryW(null, IntPtr.Zero, out _query) == 0)
        {
            PdhAddEnglishCounterW(_query, @"\PhysicalDisk(_Total)\% Idle Time", IntPtr.Zero, out _diskIdle);
            PdhAddEnglishCounterW(_query, @"\PhysicalDisk(_Total)\Disk Read Bytes/sec", IntPtr.Zero, out _diskRead);
            PdhAddEnglishCounterW(_query, @"\PhysicalDisk(_Total)\Disk Write Bytes/sec", IntPtr.Zero, out _diskWrite);
            PdhCollectQueryData(_query);
        }
    }

    public SystemMetrics Sample()
    {
        GetSystemTimes(out var idle, out var kernel, out var user);
        var dIdle = idle - _idle;
        var dTotal = kernel - _kernel + (user - _user); // kernel time includes idle time
        (_idle, _kernel, _user) = (idle, kernel, user);
        var cpu = dTotal > 0 ? Math.Clamp(100.0 * (dTotal - dIdle) / dTotal, 0, 100) : 0;

        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        GlobalMemoryStatusEx(ref mem);

        double diskActive = 0, read = 0, write = 0;
        if (_query != IntPtr.Zero && PdhCollectQueryData(_query) == 0)
        {
            diskActive = 100 - Math.Clamp(Read(_diskIdle), 0, 100);
            read = Math.Max(0, Read(_diskRead));
            write = Math.Max(0, Read(_diskWrite));
        }

        return new SystemMetrics(
            DateTimeOffset.Now,
            Math.Round(cpu, 1),
            (long)(mem.ullTotalPhys - mem.ullAvailPhys),
            (long)mem.ullTotalPhys,
            Math.Round(diskActive, 1),
            Math.Round(read),
            Math.Round(write),
            Environment.TickCount64 / 1000);
    }

    private static double Read(IntPtr counter)
    {
        if (counter == IntPtr.Zero) return 0;
        return PdhGetFormattedCounterValue(counter, PDH_FMT_DOUBLE | PDH_FMT_NOCAP100, IntPtr.Zero, out var v) == 0 && v.CStatus == 0
            ? v.DoubleValue
            : 0;
    }

    public void Dispose()
    {
        if (_query != IntPtr.Zero) PdhCloseQuery(_query);
        _query = IntPtr.Zero;
    }

    private const uint PDH_FMT_DOUBLE = 0x00000200;
    private const uint PDH_FMT_NOCAP100 = 0x00008000;

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PDH_FMT_COUNTERVALUE
    {
        [FieldOffset(0)] public uint CStatus;
        [FieldOffset(8)] public double DoubleValue;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX buffer);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhOpenQueryW(string? dataSource, IntPtr userData, out IntPtr query);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr userData, out IntPtr counter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr query);

    [DllImport("pdh.dll")]
    private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, out PDH_FMT_COUNTERVALUE value);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(IntPtr query);
}

/// <summary>
/// Reads CPU and memory load the way Activity Monitor does, from the Mach host statistics:
/// CPU from the tick counters, "memory used" as app memory + wired + compressed.
/// </summary>
internal sealed class MacSystemMonitor : ISystemMonitor
{
    private const string LibSystem = "/usr/lib/libSystem.dylib";
    private const int HOST_CPU_LOAD_INFO = 3;
    private const int HOST_VM_INFO64 = 4;
    private const int CPU_STATE_MAX = 4; // user, system, idle, nice
    private const int HOST_VM_INFO64_COUNT = 38; // sizeof(vm_statistics64) / sizeof(int)

    private readonly uint _host = mach_host_self(); // mach_port_t is 32-bit
    private readonly long _totalRam = TotalRam();
    private uint[] _ticks;

    public MacSystemMonitor() => _ticks = CpuTicks() ?? new uint[CPU_STATE_MAX];

    public SystemMetrics Sample()
    {
        double cpu = 0;
        if (CpuTicks() is { } now)
        {
            // Counters are 32-bit and wrap; unsigned subtraction handles that.
            var user = now[0] - _ticks[0];
            var sys = now[1] - _ticks[1];
            var idle = now[2] - _ticks[2];
            var nice = now[3] - _ticks[3];
            var total = (double)user + sys + idle + nice;
            if (total > 0) cpu = Math.Clamp(100.0 * (user + sys + nice) / total, 0, 100);
            _ticks = now;
        }

        long used = 0;
        var vm = new int[HOST_VM_INFO64_COUNT];
        var count = HOST_VM_INFO64_COUNT;
        if (host_statistics64(_host, HOST_VM_INFO64, vm, ref count) == 0)
        {
            long page = Environment.SystemPageSize;
            long wired = (uint)vm[3];
            long purgeable = (uint)vm[22];
            long compressed = (uint)vm[32];
            long internalPages = (uint)vm[35];
            used = Math.Max(0, (internalPages - purgeable + wired + compressed) * page);
        }

        return new SystemMetrics(DateTimeOffset.Now, Math.Round(cpu, 1), Math.Min(used, _totalRam), _totalRam,
            null, null, null, Environment.TickCount64 / 1000);
    }

    private uint[]? CpuTicks()
    {
        var info = new uint[CPU_STATE_MAX];
        var count = CPU_STATE_MAX;
        return host_statistics(_host, HOST_CPU_LOAD_INFO, info, ref count) == 0 ? info : null;
    }

    private static long TotalRam()
    {
        long value = 0;
        var size = (IntPtr)sizeof(long);
        return sysctlbyname("hw.memsize", ref value, ref size, IntPtr.Zero, IntPtr.Zero) == 0 ? value : 0;
    }

    public void Dispose() { }

    [DllImport(LibSystem)]
    private static extern uint mach_host_self();

    [DllImport(LibSystem)]
    private static extern int host_statistics(uint host, int flavor, [Out] uint[] info, ref int count);

    [DllImport(LibSystem)]
    private static extern int host_statistics64(uint host, int flavor, [Out] int[] info, ref int count);

    [DllImport(LibSystem)]
    private static extern int sysctlbyname([MarshalAs(UnmanagedType.LPUTF8Str)] string name, ref long value, ref IntPtr size, IntPtr newValue, IntPtr newSize);
}
