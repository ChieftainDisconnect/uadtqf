namespace DevSweep.Core.Utilities.Mail;

/// <summary>How to reach an SMTP server. Security: auto | ssl | starttls | none.</summary>
public sealed record SmtpOptions(string Host, int Port, string Security, string User);
