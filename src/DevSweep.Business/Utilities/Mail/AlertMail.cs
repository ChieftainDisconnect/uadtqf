// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using System.Globalization;
using System.Net;
using System.Text;
using MimeKit;

namespace DevSweep.Business.Utilities.Mail;

/// <summary>Builds the alert mail from the HTML template in AlertMail.html, with a plain-text part.</summary>
public static class AlertMail
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private const string Violet = "#7C3AED";
    private const string Red = "#DC2626";

    public static (string Subject, string Html, string Text) Render(AlertMailModel m)
    {
        var isTest = m.Kind == "test";
        var isRam = m.Kind == "ram";
        var metric = isRam ? "Bellek" : "İşlemci";
        var value = Pct(m.Value);
        var over = !isTest && m.Value >= m.Threshold;
        var duration = Duration(m.Duration);
        var ramNow = Percent(m.Now.RamUsedBytes, m.Now.RamTotalBytes);

        var subject = isTest
            ? "[Clearo] Deneme e-postası"
            : $"[Clearo] {m.Machine}: {metric} %{value} (eşik %{m.Threshold})";
        var headline = isTest
            ? "E-posta bildirimleri çalışıyor"
            : $"{metric} kullanımı {duration} boyunca %{m.Threshold} eşiğinin üstünde";
        var lead = isTest
            ? "Bu bir deneme e-postası. İşlemci ya da bellek kullanımı belirlediğin eşiği aştığında Clearo bu görünümde bir e-posta gönderecek."
            : $"{m.Machine} bilgisayarında {metric.ToLower(Tr)} kullanımı belirlediğin eşiğin üstünde kaldı. "
              + (isRam ? "En çok bellek kullanan programlar aşağıda." : "En çok işlemci kullanan programlar aşağıda.");

        var detail = isRam
            ? $"{Bytes(m.Now.RamUsedBytes)} / {Bytes(m.Now.RamTotalBytes)}"
            : isTest ? "Şu anki kullanım" : $"Ortalama %{Pct(m.Average)} · en yüksek %{Pct(m.Peak)}";
        if (isRam && !isTest) detail += $"<br>Ortalama %{Pct(m.Average)} · en yüksek %{Pct(m.Peak)}";

        var facts = new List<(string, string)>
        {
            ("Bilgisayar", m.Machine),
            ("Zaman", m.Now.At.ToLocalTime().ToString("d MMMM yyyy, HH:mm:ss", Tr)),
        };
        if (!isTest) facts.Add(("Eşiğin üstünde geçen süre", duration));
        facts.Add(("İşlemci (şu an)", $"%{Pct(m.Now.CpuPercent)}"));
        facts.Add(("Bellek (şu an)", $"%{Pct(ramNow)} · {Bytes(m.Now.RamUsedBytes)} / {Bytes(m.Now.RamTotalBytes)}"));
        facts.Add(("Açık kalma süresi", Duration(TimeSpan.FromSeconds(m.Now.UptimeSeconds))));
        if (!isTest) facts.Add(("Sonraki uyarı", $"Yük sürerse en erken {m.CooldownMinutes} dakika sonra"));

        var processTitle = isRam ? "En çok bellek kullanan programlar"
            : isTest ? "Şu an en çok işlemci kullanan programlar"
            : "En çok işlemci kullanan programlar";

        var footer = $"Bu e-postayı Clearo, {m.Machine} bilgisayarında senin girdiğin SMTP hesabıyla gönderdi. "
                     + $"Aynı uyarı en fazla {m.CooldownMinutes} dakikada bir gelir. "
                     + "Eşikleri değiştirmek ya da bildirimleri kapatmak için Clearo'da Bildirimler sayfasını aç.";

        var values = new Dictionary<string, string>
        {
            ["Subject"] = Enc(subject),
            ["Preheader"] = Enc(isTest ? "Clearo e-posta ayarların doğru çalışıyor." : $"{metric} %{value}, eşik %{m.Threshold}. {m.Machine}"),
            ["Badge"] = isTest ? "Deneme" : "Eşik aşıldı",
            ["BadgeBackground"] = isTest ? Violet : Red,
            ["BadgeColor"] = "#FFFFFF",
            ["Eyebrow"] = Enc(isTest ? "Deneme bildirimi" : $"{metric} uyarısı"),
            ["Headline"] = Enc(headline),
            ["Lead"] = Enc(lead),
            ["MetricLabel"] = Enc(isTest ? "İşlemci kullanımı" : $"{metric} kullanımı"),
            ["Value"] = value,
            ["ValueColor"] = over ? Red : Violet,
            ["Threshold"] = m.Threshold.ToString(Tr),
            ["MetricDetail"] = detail.Contains("<br>") ? string.Join("<br>", detail.Split("<br>").Select(Enc)) : Enc(detail),
            ["BarPercent"] = Math.Clamp((int)Math.Round(m.Value), 1, 100).ToString(CultureInfo.InvariantCulture),
            ["FactRows"] = FactRows(facts),
            ["ProcessTitle"] = Enc(processTitle),
            ["ProcessRows"] = ProcessRows(m.Top, isRam),
            ["FooterNote"] = Enc(footer),
            ["Version"] = Enc(m.Version),
            ["Machine"] = Enc(m.Machine),
            ["Os"] = Enc(m.Os),
        };

        var html = Template();
        foreach (var (key, v) in values) html = html.Replace("{{" + key + "}}", v);

        var text = new StringBuilder()
            .AppendLine(headline).AppendLine()
            .AppendLine(lead).AppendLine()
            .AppendLine($"{(isTest ? "İşlemci" : metric)}: %{value} (eşik %{m.Threshold})");
        foreach (var (k, v) in facts) text.AppendLine($"{k}: {v}");
        if (m.Top.Count > 0)
        {
            text.AppendLine().AppendLine(processTitle + ":");
            foreach (var p in m.Top) text.AppendLine($"- {Name(p)}: işlemci %{Pct(p.CpuPercent)}, bellek {Bytes(p.MemoryBytes)}");
        }
        text.AppendLine().AppendLine(footer);
        return (subject, html, text.ToString());
    }

    /// <summary>The mail with the logo embedded, ready for the SMTP client.</summary>
    public static MimeMessage Build(AlertMailModel m, AlertSettings s)
    {
        var (subject, html, text) = Render(m);
        var message = new MimeMessage { Subject = subject };
        message.From.Add(new MailboxAddress(s.FromName, s.FromAddress));
        foreach (var to in s.Recipients()) message.To.Add(MailboxAddress.Parse(to));

        var body = new BodyBuilder { TextBody = text };
        using (var logo = Resource("Clearo.AlertMail.png"))
        {
            var image = body.LinkedResources.Add("clearo-logo.png", logo, new ContentType("image", "png"));
            image.ContentId = "clearo-logo";
        }
        body.HtmlBody = html;
        message.Body = body.ToMessageBody();
        return message;
    }

    private static string FactRows(IEnumerable<(string Label, string Value)> facts) =>
        string.Concat(facts.Select(f =>
            "<tr>"
            + $"<td style=\"padding:9px 0;border-top:1px solid #EFEFF3;color:#5B5B66;width:44%;\">{Enc(f.Label)}</td>"
            + $"<td style=\"padding:9px 0;border-top:1px solid #EFEFF3;color:#101014;font-weight:500;\">{Enc(f.Value)}</td>"
            + "</tr>"));

    private static string ProcessRows(IReadOnlyList<ProcessUsage> top, bool byMemory)
    {
        if (top.Count == 0)
            return "<tr><td colspan=\"3\" style=\"padding:10px 12px;border-top:1px solid #E5E5EA;color:#5B5B66;\">Program listesi alınamadı.</td></tr>";
        return string.Concat(top.Select((p, i) =>
        {
            var strongCpu = byMemory ? "" : "font-weight:600;color:#101014;";
            var strongMem = byMemory ? "font-weight:600;color:#101014;" : "";
            return "<tr>"
                   + $"<td style=\"padding:9px 12px;border-top:1px solid #E5E5EA;color:#101014;\">{i + 1}. {Enc(Name(p))}</td>"
                   + $"<td align=\"right\" style=\"padding:9px 12px;border-top:1px solid #E5E5EA;color:#5B5B66;{strongCpu}\">%{Pct(p.CpuPercent)}</td>"
                   + $"<td align=\"right\" style=\"padding:9px 12px;border-top:1px solid #E5E5EA;color:#5B5B66;{strongMem}\">{Bytes(p.MemoryBytes)}</td>"
                   + "</tr>";
        }));
    }

    private static string Name(ProcessUsage p) => p.Count > 1 ? $"{p.Name} ({p.Count})" : p.Name;

    private static string Enc(string s) => WebUtility.HtmlEncode(s);

    private static string Pct(double v) => Math.Round(v).ToString("0", Tr);

    private static double Percent(long part, long total) => total > 0 ? part * 100.0 / total : 0;

    internal static string Bytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double v = bytes;
        var u = 0;
        while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
        return v.ToString(u >= 3 ? "0.0" : "0", Tr) + " " + units[u];
    }

    internal static string Duration(TimeSpan t)
    {
        if (t.TotalDays >= 1) return $"{(int)t.TotalDays} gün {t.Hours} saat";
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours} saat {t.Minutes} dakika";
        if (t.TotalMinutes >= 1) return t.Seconds > 0 ? $"{(int)t.TotalMinutes} dakika {t.Seconds} saniye" : $"{(int)t.TotalMinutes} dakika";
        return $"{Math.Max(1, (int)Math.Round(t.TotalSeconds))} saniye";
    }

    private static string? _template;
    private static string Template()
    {
        if (_template is not null) return _template;
        using var reader = new StreamReader(Resource("Clearo.AlertMail.html"), Encoding.UTF8);
        // The template's comments are notes for developers; they stay out of the mail.
        return _template = System.Text.RegularExpressions.Regex.Replace(reader.ReadToEnd(), @"\s*<!--.*?-->", "", System.Text.RegularExpressions.RegexOptions.Singleline);
    }

    private static Stream Resource(string name) =>
        typeof(AlertMail).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"Kaynak bulunamadı: {name}");
}
