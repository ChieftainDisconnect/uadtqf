using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace DevSweep.Infrastructure.Mail;

/// <summary>Sends through the user's own SMTP server. Errors come back as plain Turkish sentences.</summary>
public sealed class SmtpMailSender : IMailSender
{
    public async Task SendAsync(SmtpOptions s, string? password, MimeMessage message, CancellationToken ct)
    {
        var security = s.Security switch
        {
            "ssl" => SecureSocketOptions.SslOnConnect,
            "starttls" => SecureSocketOptions.StartTls,
            "none" => SecureSocketOptions.None,
            // Auto: SSL on 465, STARTTLS whenever the server offers it elsewhere.
            _ => SecureSocketOptions.Auto,
        };
        using var client = new SmtpClient { Timeout = 20_000 };
        try
        {
            await client.ConnectAsync(s.Host, s.Port, security, ct);
            if (s.User.Length > 0) await client.AuthenticateAsync(s.User, password ?? "", ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (Exception ex) when (Explain(ex, s) is { } why)
        {
            throw new InvalidOperationException(why, ex);
        }
    }

    private static string? Explain(Exception ex, SmtpOptions s) => ex switch
    {
        AuthenticationException => "SMTP sunucusu kullanıcı adını ya da parolayı kabul etmedi. Gmail ve Outlook için hesabın uygulama parolasını kullan.",
        SslHandshakeException => "Güvenli bağlantı kurulamadı. Güvenlik ayarını değiştirmeyi dene (465 için SSL, 587 için STARTTLS).",
        SocketException => $"{s.Host}:{s.Port} adresine bağlanılamadı. Sunucu adını, portu ve internet bağlantısını kontrol et.",
        TimeoutException or OperationCanceledException => $"{s.Host} yanıt vermedi (zaman aşımı).",
        SmtpCommandException c when c.ErrorCode == SmtpErrorCode.RecipientNotAccepted => $"Sunucu alıcıyı kabul etmedi: {c.Mailbox}",
        SmtpCommandException c when c.ErrorCode == SmtpErrorCode.SenderNotAccepted => $"Sunucu gönderen adresini kabul etmedi: {c.Mailbox}. Gönderen, SMTP hesabının adresi olmalı.",
        SmtpCommandException c => $"SMTP sunucusu reddetti ({(int)c.StatusCode}): {c.Message}",
        SmtpProtocolException p => $"SMTP sunucusuyla iletişim bozuldu: {p.Message}",
        ServiceNotConnectedException or ServiceNotAuthenticatedException => "SMTP sunucusuna giriş yapılamadı.",
        _ => null,
    };
}
