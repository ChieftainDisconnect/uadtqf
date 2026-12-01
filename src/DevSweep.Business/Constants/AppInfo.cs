// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
using System.Runtime.InteropServices;

namespace DevSweep.Business.Constants;

public static class AppInfo
{
    public const string Name = "Clearo";
    public const string Version = "0.5.0";

    /// <summary>"Windows 11.26100", "macOS 15.3" and so on, for the alert mail.</summary>
    public static string OsName() =>
        OperatingSystem.IsWindows() ? $"Windows {Environment.OSVersion.Version.Major}.{Environment.OSVersion.Version.Build}"
        : OperatingSystem.IsMacOS() ? $"macOS {Environment.OSVersion.Version.Major}.{Environment.OSVersion.Version.Minor}"
        : RuntimeInformation.OSDescription;
}
