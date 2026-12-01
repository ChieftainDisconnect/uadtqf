namespace DevSweep.Business.ValidationRules;

/// <summary>Defaults and limits for the settings, so a bad settings file cannot make the app aggressive.</summary>
public static class SettingsRules
{
    public static AppSettings CreateDefault()
    {
        var s = new AppSettings();
        var home = PathUtil.Home;
        // Usual project folders; macOS users often keep code in ~/Developer or ~/Projects.
        string[] candidates = OperatingSystem.IsMacOS()
            ? [Path.Combine(home, "Developer"), Path.Combine(home, "Projects"), Path.Combine(home, "source", "repos"), Path.Combine(home, "Code")]
            : [Path.Combine(home, "source", "repos")];
        s.ScanRoots.AddRange(candidates.Where(Directory.Exists));
        return s;
    }

    /// <summary>Clamps values and cleans the folder lists. Returns the same object.</summary>
    public static AppSettings Normalize(this AppSettings s)
    {
        s.StaleDays = Math.Clamp(s.StaleDays, 1, 3650);
        s.NuGetRecentDays = Math.Clamp(s.NuGetRecentDays, 0, 3650);
        s.QuarantineDays = Math.Clamp(s.QuarantineDays, 1, 365);
        s.DesktopRecentDays = Math.Clamp(s.DesktopRecentDays, 0, 3650);
        s.ArchiveAgeDays = Math.Clamp(s.ArchiveAgeDays, 1, 3650);
        s.OldDownloadDays = Math.Clamp(s.OldDownloadDays, 7, 3650);
        s.ScanRoots = CleanPaths(s.ScanRoots);
        s.ExcludedPaths = CleanPaths(s.ExcludedPaths);
        s.ProtectedPaths = CleanPaths(s.ProtectedPaths);
        if (s.Theme is not ("light" or "dark" or "system")) s.Theme = "system";
        (s.Alerts ??= new()).Normalize();
        return s;
    }

    public static AlertSettings Normalize(this AlertSettings a)
    {
        a.CpuThreshold = Math.Clamp(a.CpuThreshold, 10, 100);
        a.RamThreshold = Math.Clamp(a.RamThreshold, 10, 100);
        a.SustainSeconds = Math.Clamp(a.SustainSeconds, 5, 3600);
        a.CooldownMinutes = Math.Clamp(a.CooldownMinutes, 1, 1440);
        a.SmtpPort = Math.Clamp(a.SmtpPort, 1, 65535);
        a.SmtpHost = (a.SmtpHost ?? "").Trim();
        a.SmtpUser = (a.SmtpUser ?? "").Trim();
        a.FromAddress = (a.FromAddress ?? "").Trim();
        a.FromName = string.IsNullOrWhiteSpace(a.FromName) ? AppInfo.Name : a.FromName.Trim();
        a.ToAddress = (a.ToAddress ?? "").Trim();
        if (a.SmtpSecurity is not ("auto" or "ssl" or "starttls" or "none")) a.SmtpSecurity = "auto";
        return a;
    }

    /// <summary>Recipients as a list, from the comma or semicolon separated <see cref="AlertSettings.ToAddress"/>.</summary>
    public static IReadOnlyList<string> Recipients(this AlertSettings a) =>
        a.ToAddress.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>What is missing before a mail can be sent, in the words the settings page uses; null when ready.</summary>
    public static string? MissingForSending(this AlertSettings a)
    {
        if (a.SmtpHost.Length == 0) return Messages.SmtpHostMissing;
        if (a.FromAddress.Length == 0) return Messages.FromAddressMissing;
        if (a.Recipients().Count == 0) return Messages.RecipientMissing;
        return null;
    }

    private static List<string> CleanPaths(List<string>? paths) =>
        (paths ?? []).Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(PathUtil.Normalize).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}
