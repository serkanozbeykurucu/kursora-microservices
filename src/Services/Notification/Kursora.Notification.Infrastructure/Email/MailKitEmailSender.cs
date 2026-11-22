using Kursora.Notification.Application.Interfaces.Infrastructure;
using Kursora.Notification.Application.Settings;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Kursora.Notification.Infrastructure.Email;

public class MailKitEmailSender : IEmailSender
{
    private readonly IOptionsMonitor<EmailSettings> _emailSettings;
    private readonly ILogger<MailKitEmailSender> _logger;

    public MailKitEmailSender(IOptionsMonitor<EmailSettings> emailSettings, ILogger<MailKitEmailSender> logger)
    {
        _emailSettings = emailSettings;
        _logger = logger;
    }

    public async Task SendAsync(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var settings = _emailSettings.CurrentValue;
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(toAddress));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var smtpClient = new SmtpClient();
        await smtpClient.ConnectAsync(settings.SmtpHost, settings.SmtpPort, MailKit.Security.SecureSocketOptions.None, cancellationToken);
        await smtpClient.SendAsync(new SmtpSendRequest(message), cancellationToken);
        await smtpClient.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Email sent. To: {ToAddress} Subject: {Subject}", toAddress, subject);
    }
}
