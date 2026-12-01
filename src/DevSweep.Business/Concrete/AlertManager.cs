// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using DevSweep.Business.Utilities.Alerts;
using DevSweep.Business.Utilities.Mail;
using DevSweep.Core.Utilities.Logging;
using DevSweep.Core.Utilities.Mail;
using DevSweep.Core.Utilities.Security;
using MimeKit;

namespace DevSweep.Business.Concrete;

/// <summary>
/// Load alerts by e-mail: the threshold rules (<see cref="AlertMonitor"/>), the mail itself and the
/// SMTP password, which is kept in the OS secret store and never in the settings file.
/// </summary>
public sealed class AlertManager : IAlertService
{
    private readonly ISettingsService _settings;
    private readonly IMailSender _mailer;
    private readonly ISecretStore _secrets;
    private readonly IProcessMonitor _processes;
    private readonly IErrorLogger _log;
    private readonly AlertMonitor _monitor;
    private bool? _hasPassword;

    public AlertManager(ISettingsService settings, IMailSender mailer, ISecretStore secrets, IProcessMonitor processes, IErrorLogger log)
    {
        _settings = settings;
        _mailer = mailer;
        _secrets = secrets;
        _processes = processes;
        _log = log;
        _monitor = new AlertMonitor(() => _settings.Current.Alerts, SendAlertAsync);
        _monitor.StatusChanged += _ => StatusChanged?.Invoke(Status());
    }

    public event Action<AlertStatus>? StatusChanged;

    public void Feed(SystemMetrics metrics) => _monitor.Feed(metrics);

    public IDataResult<AlertStatus> GetStatus() => new SuccessDataResult<AlertStatus>(Status());

    public void ResetCooldowns() => _monitor.ResetCooldowns();

    public IResult SetPassword(string? password)
    {
        _secrets.Set(password);
        _hasPassword = null;
        return new SuccessResult();
    }

    public async Task<IDataResult<string>> SendTestMailAsync(AlertSettings settings, string? password, SystemMetrics now)
    {
        var s = settings.Normalize();
        if (s.MissingForSending() is { } missing) return new ErrorDataResult<string>(missing);
        var model = new AlertMailModel("test", now.CpuPercent, s.CpuThreshold, now.CpuPercent, now.CpuPercent, TimeSpan.Zero,
            now, s.CooldownMinutes, _processes.Top("cpu"), Environment.MachineName, AppInfo.OsName(), AppInfo.Version);
        MimeMessage message;
        try { message = AlertMail.Build(model, s); }
        catch (ParseException) { return new ErrorDataResult<string>(Messages.InvalidMailAddress); }
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            await _mailer.SendAsync(Smtp(s), password ?? SafeGetPassword(), message, cts.Token);
        }
        catch (InvalidOperationException ex)
        {
            return new ErrorDataResult<string>(ex.Message);
        }
        return new SuccessDataResult<string>(string.Join(", ", s.Recipients()));
    }

    private AlertStatus Status() => _monitor.Status(HasPassword());

    /// <summary>Builds and sends one alert mail; returns its subject.</summary>
    private async Task<string> SendAlertAsync(AlertSettings s, AlertTrigger t)
    {
        var model = new AlertMailModel(t.Kind, t.Value, t.Threshold, t.Average, t.Peak, t.Duration, t.Now, s.CooldownMinutes,
            _processes.Top(t.Kind), Environment.MachineName, AppInfo.OsName(), AppInfo.Version);
        var message = AlertMail.Build(model, s);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await _mailer.SendAsync(Smtp(s), SafeGetPassword(), message, cts.Token);
        return message.Subject ?? "";
    }

    private static SmtpOptions Smtp(AlertSettings s) => new(s.SmtpHost, s.SmtpPort, s.SmtpSecurity, s.SmtpUser);

    private bool HasPassword() => _hasPassword ??= !string.IsNullOrEmpty(SafeGetPassword());

    private string? SafeGetPassword()
    {
        try { return _secrets.Get(); }
        catch (Exception ex) { _log.Log(ex); return null; }
    }
}
