// free signals: https://194-242-56-10.sslip.io/m/gh
using System.Text.Json;

namespace DevSweep.Host.Controllers;

public sealed class SettingsController(
    ISettingsService settings,
    IAlertService alerts,
    IMetricsService metrics,
    IHostShell shell) : BridgeControllerBase
{
    [BridgeMethod("setTheme")]
    public IResult SetTheme(BridgeRequest r)
    {
        var result = settings.SetTheme(r.String("theme"));
        shell.OnThemeChanged(result.Data.Theme);
        return result;
    }

    [BridgeMethod("saveSettings")]
    public IResult Save(BridgeRequest r)
    {
        var s = r.Object<AppSettings>("settings");
        // Roots must be existing folders; the UI only fills them from the native picker.
        s.ScanRoots = s.ScanRoots.Where(Directory.Exists).ToList();
        // smtpPassword: absent keeps the stored one, "" removes it. It never goes into the settings file.
        if (r.Has("smtpPassword")) alerts.SetPassword(r.OptionalString("smtpPassword"));

        var alertsBefore = JsonSerializer.Serialize(settings.Current.Alerts, JsonDefaults.Options);
        var saved = settings.Save(s).Data;
        if (JsonSerializer.Serialize(saved.Alerts, JsonDefaults.Options) != alertsBefore) alerts.ResetCooldowns();
        shell.OnThemeChanged(saved.Theme);
        return Ok(new { settings = saved, alertStatus = alerts.GetStatus().Data });
    }

    [BridgeMethod("sendTestMail")]
    public Task<IDataResult<string>> SendTestMail(BridgeRequest r) =>
        alerts.SendTestMailAsync(r.Object<AlertSettings>("alerts"), r.OptionalString("smtpPassword"), metrics.Current());
}
