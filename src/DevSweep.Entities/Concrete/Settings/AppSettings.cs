using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Settings;

/// <summary>Everything the user can set. Kept in settings.json; the rules that clamp the values are in Business.</summary>
public sealed class AppSettings : IEntity
{
    public List<string> ScanRoots { get; set; } = [];
    public List<string> ExcludedPaths { get; set; } = [];
    public int StaleDays { get; set; } = 30;
    public bool NuGetKeepLatest { get; set; } = true;
    public int NuGetRecentDays { get; set; } = 14;
    public int QuarantineDays { get; set; } = 7;
    public int DesktopRecentDays { get; set; } = 7;
    public int ArchiveAgeDays { get; set; } = 30;
    /// <summary>Big downloads untouched for this many days are offered for deletion.</summary>
    public int OldDownloadDays { get; set; } = 90;
    /// <summary>Projects (repository roots) the user marked as protected; never selected for cleaning.</summary>
    public List<string> ProtectedPaths { get; set; } = [];
    /// <summary>light | dark | system</summary>
    public string Theme { get; set; } = "system";
    /// <summary>E-mail when CPU or memory stays high. The SMTP password is kept apart, in the OS secret store.</summary>
    public AlertSettings Alerts { get; set; } = new();
}
