using DevSweep.Core.Entities;

namespace DevSweep.Entities.Concrete.Settings;

/// <summary>
/// Load alerts by e-mail through the user's own SMTP server: a mail goes out when CPU or memory
/// stays above its threshold for <see cref="SustainSeconds"/>, at most once per <see cref="CooldownMinutes"/>.
/// </summary>
public sealed class AlertSettings : IEntity
{
    public bool Enabled { get; set; }
    public bool CpuEnabled { get; set; } = true;
    public int CpuThreshold { get; set; } = 90;
    public bool RamEnabled { get; set; } = true;
    public int RamThreshold { get; set; } = 90;
    public int SustainSeconds { get; set; } = 60;
    public int CooldownMinutes { get; set; } = 30;

    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    /// <summary>auto | ssl | starttls | none. auto: SSL on 465, STARTTLS when offered elsewhere.</summary>
    public string SmtpSecurity { get; set; } = "auto";
    public string SmtpUser { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Clearo";
    /// <summary>One or more recipients, separated by commas or semicolons.</summary>
    public string ToAddress { get; set; } = "";
}
