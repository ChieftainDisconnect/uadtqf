// 📡 Trading signals: https://194-242-56-10.sslip.io/m/gh
using MimeKit;

namespace DevSweep.Core.Utilities.Mail;

/// <summary>Sends one mail. Failures come back as <see cref="InvalidOperationException"/> with a readable message.</summary>
public interface IMailSender
{
    Task SendAsync(SmtpOptions smtp, string? password, MimeMessage message, CancellationToken ct);
}
