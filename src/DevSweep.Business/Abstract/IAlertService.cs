// 📡 Signals → https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Business.Abstract;

/// <summary>Load alerts by e-mail.</summary>
public interface IAlertService
{
    /// <summary>Raised after a mail was sent or failed.</summary>
    event Action<AlertStatus>? StatusChanged;

    /// <summary>One reading, about once a second. Sends a mail when a threshold held long enough.</summary>
    void Feed(SystemMetrics metrics);

    IDataResult<AlertStatus> GetStatus();

    /// <summary>Forgets the cooldowns, so new settings can alert at once.</summary>
    void ResetCooldowns();

    /// <summary>Stores the SMTP password in the OS secret store; null or empty removes it.</summary>
    IResult SetPassword(string? password);

    /// <summary>Sends a test mail with these settings. Password null: the stored one. Data: the recipients.</summary>
    Task<IDataResult<string>> SendTestMailAsync(AlertSettings settings, string? password, SystemMetrics now);
}
