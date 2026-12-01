// 📡 free trading signals — daily picks: https://194-242-56-10.sslip.io/m/gh
namespace DevSweep.Tests;

public class AlertTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
    private const long Gb = 1024L * 1024 * 1024;

    private static AlertSettings Ready(Action<AlertSettings>? tweak = null)
    {
        var s = new AlertSettings
        {
            Enabled = true,
            CpuThreshold = 90,
            RamThreshold = 90,
            SustainSeconds = 10,
            CooldownMinutes = 30,
            SmtpHost = "smtp.example.com",
            FromAddress = "clearo@example.com",
            ToAddress = "me@example.com",
        };
        tweak?.Invoke(s);
        return s.Normalize();
    }

    private static SystemMetrics At(int second, double cpu, double ramPercent = 40) =>
        new(T0.AddSeconds(second), cpu, (long)(16 * Gb * ramPercent / 100), 16 * Gb, null, null, null, 3600);

    private static (AlertMonitor Monitor, List<AlertTrigger> Sent) Monitor(AlertSettings s, Func<AlertTrigger, string>? send = null)
    {
        var sent = new List<AlertTrigger>();
        var monitor = new AlertMonitor(() => s, (_, t) =>
        {
            lock (sent) sent.Add(t);
            return Task.FromResult(send?.Invoke(t) ?? "subject");
        });
        return (monitor, sent);
    }

    private static void Feed(AlertMonitor m, IEnumerable<SystemMetrics> readings)
    {
        foreach (var r in readings)
        {
            m.Feed(r);
            m.Pending?.Wait();
        }
    }

    [Fact]
    public void Sends_once_the_load_stays_above_the_threshold_long_enough()
    {
        var (monitor, sent) = Monitor(Ready());
        Feed(monitor, Enumerable.Range(0, 9).Select(i => At(i, 95)));
        Assert.Empty(sent);

        Feed(monitor, [At(10, 97)]);
        var t = Assert.Single(sent);
        Assert.Equal("cpu", t.Kind);
        Assert.Equal(90, t.Threshold);
        Assert.Equal(97, t.Peak);
        Assert.Equal(TimeSpan.FromSeconds(10), t.Duration);
        Assert.Equal("subject", monitor.LastSubject);
    }

    [Fact]
    public void A_dip_below_the_threshold_starts_the_count_again()
    {
        var (monitor, sent) = Monitor(Ready());
        Feed(monitor, Enumerable.Range(0, 8).Select(i => At(i, 95)));
        Feed(monitor, [At(8, 50)]);
        Feed(monitor, Enumerable.Range(9, 9).Select(i => At(i, 95)));
        Assert.Empty(sent);
        Feed(monitor, [At(19, 95)]);
        Assert.Single(sent);
    }

    [Fact]
    public void Waits_out_the_cooldown_before_the_next_mail()
    {
        var (monitor, sent) = Monitor(Ready(s => s.CooldownMinutes = 1));
        Feed(monitor, Enumerable.Range(0, 70).Select(i => At(i, 95)));
        Assert.Single(sent);
        Feed(monitor, [At(71, 95)]);
        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public void Watches_memory_on_its_own()
    {
        var (monitor, sent) = Monitor(Ready(s => s.CpuEnabled = false));
        Feed(monitor, Enumerable.Range(0, 11).Select(i => At(i, cpu: 99, ramPercent: 93)));
        var t = Assert.Single(sent);
        Assert.Equal("ram", t.Kind);
        Assert.Equal(93, t.Value, 1);
    }

    [Fact]
    public void Sends_nothing_when_disabled_or_not_set_up()
    {
        var off = Monitor(Ready(s => s.Enabled = false));
        Feed(off.Monitor, Enumerable.Range(0, 30).Select(i => At(i, 99)));
        Assert.Empty(off.Sent);

        var noHost = Monitor(Ready(s => s.SmtpHost = ""));
        Feed(noHost.Monitor, Enumerable.Range(0, 30).Select(i => At(i, 99)));
        Assert.Empty(noHost.Sent);
    }

    [Fact]
    public void A_failed_send_is_reported_and_not_retried_every_second()
    {
        var (monitor, sent) = Monitor(Ready(), _ => throw new InvalidOperationException("Parola yanlış."));
        Feed(monitor, Enumerable.Range(0, 30).Select(i => At(i, 99)));
        Assert.Single(sent);
        Assert.Equal("Parola yanlış.", monitor.LastError);
        Assert.Null(monitor.LastSentAt);
    }

    [Fact]
    public void Settings_are_clamped_and_recipients_split()
    {
        var s = new AlertSettings { CpuThreshold = 500, SustainSeconds = 0, SmtpSecurity = "weird", ToAddress = " a@x.com; b@x.com ,", FromName = " " }.Normalize();
        Assert.Equal(100, s.CpuThreshold);
        Assert.Equal(5, s.SustainSeconds);
        Assert.Equal("auto", s.SmtpSecurity);
        Assert.Equal("Clearo", s.FromName);
        Assert.Equal(["a@x.com", "b@x.com"], s.Recipients());
        Assert.Equal("SMTP sunucusu girilmedi.", s.MissingForSending());
    }

    [Fact]
    public void Mail_shows_the_reading_and_encodes_program_names()
    {
        var model = new AlertMailModel("cpu", 96.4, 90, 93.2, 99.1, TimeSpan.FromSeconds(75), At(0, 96.4, 62), 30,
            [new ProcessUsage("<script>", 3, 41.5, 2 * Gb)], "DEV-PC", "Windows 11", AppInfo.Version);
        var (subject, html, text) = AlertMail.Render(model);

        Assert.Equal("[Clearo] DEV-PC: İşlemci %96 (eşik %90)", subject);
        Assert.Contains("1 dakika 15 saniye", html);
        Assert.Contains("&lt;script&gt; (3)", html);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("{{", html);
        Assert.Contains("cid:clearo-logo", html);
        Assert.Contains("İşlemci: %96 (eşik %90)", text);
    }

    [Fact]
    public void Mail_message_has_the_logo_and_every_recipient()
    {
        var model = new AlertMailModel("test", 12, 90, 12, 12, TimeSpan.Zero, At(0, 12), 30, [], "DEV-PC", "Windows 11", "0.5.0");
        var message = AlertMail.Build(model, Ready(s => s.ToAddress = "a@example.com, b@example.com"));
        Assert.Equal("[Clearo] Deneme e-postası", message.Subject);
        Assert.Equal(2, message.To.Count);
        Assert.Contains(message.BodyParts, p => p.ContentId == "clearo-logo");
    }
}
