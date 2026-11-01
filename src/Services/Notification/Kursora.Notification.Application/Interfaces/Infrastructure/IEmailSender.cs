namespace Kursora.Notification.Application.Interfaces.Infrastructure;

public interface IEmailSender
{
    Task SendAsync(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
