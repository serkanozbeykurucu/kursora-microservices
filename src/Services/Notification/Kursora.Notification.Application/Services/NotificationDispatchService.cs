using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Notification.Application.Interfaces.Infrastructure;
using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Application.Interfaces.Services;
using Kursora.Notification.Domain.Enums;
using Microsoft.Extensions.Logging;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Application.Services;

public class NotificationDispatchService : INotificationDispatchService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<NotificationDispatchService> _logger;

    public NotificationDispatchService(INotificationRepository notificationRepository, IEmailSender emailSender, ILogger<NotificationDispatchService> logger)
    {
        _notificationRepository = notificationRepository;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<IServiceResponse> DispatchUserRegisteredAsync(UserRegistered message, CancellationToken cancellationToken = default)
    {
        return await DispatchAsync(
            message.Id,
            message.UserId,
            message.Email,
            NotificationType.Welcome,
            "Welcome to Kursora",
            $"Hi {message.FullName}, welcome to Kursora. Start exploring courses today.",
            $"Welcome to Kursora, {message.FullName}!",
            BuildWelcomeEmailBody(message.FullName),
            cancellationToken);
    }

    public async Task<IServiceResponse> DispatchOrderCompletedAsync(OrderCompleted message, CancellationToken cancellationToken = default)
    {
        var courseList = string.Join(", ", message.Items.Select(item => item.Title));
        var title = $"Order {message.OrderNumber} confirmed";
        var body = $"Your order {message.OrderNumber} for {courseList} totaling {message.TotalAmount:0.00} PLN is confirmed.";

        return await DispatchAsync(
            message.Id,
            message.UserId,
            message.UserEmail,
            NotificationType.OrderConfirmed,
            title,
            body,
            title,
            BuildOrderCompletedEmailBody(message),
            cancellationToken);
    }

    public async Task<IServiceResponse> DispatchOrderPaymentFailedAsync(OrderPaymentFailed message, CancellationToken cancellationToken = default)
    {
        var title = "Payment failed";
        var body = $"Payment for order {message.OrderNumber} failed: {message.Reason}";

        return await DispatchAsync(
            message.Id,
            message.UserId,
            message.UserEmail,
            NotificationType.PaymentFailed,
            title,
            body,
            title,
            BuildPaymentFailedEmailBody(message),
            cancellationToken);
    }

    public async Task<IServiceResponse> DispatchCoursePublishedAsync(CoursePublished message, CancellationToken cancellationToken = default)
    {
        var title = "Your course is live";
        var body = $"Your course \"{message.Title}\" is now published and available to students.";

        return await DispatchAsync(
            message.Id,
            message.InstructorId,
            message.InstructorEmail,
            NotificationType.CoursePublished,
            title,
            body,
            title,
            BuildCoursePublishedEmailBody(message),
            cancellationToken);
    }

    private async Task<IServiceResponse> DispatchAsync(
        Guid sourceEventId,
        Guid userId,
        string emailAddress,
        NotificationType notificationType,
        string title,
        string body,
        string emailSubject,
        string emailHtmlBody,
        CancellationToken cancellationToken)
    {
        var existingNotification = await _notificationRepository.GetBySourceEventIdAsync(sourceEventId, cancellationToken);
        if (existingNotification is not null)
        {
            return new Response(ResponseCode.Success, "Notification already dispatched.");
        }

        try
        {
            await _emailSender.SendAsync(emailAddress, emailSubject, emailHtmlBody, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Email send failed. SourceEventId: {SourceEventId} UserId: {UserId}",
                sourceEventId,
                userId);
            return new Response(ResponseCode.ServiceUnavailable, "Email delivery is temporarily unavailable.");
        }

        var notification = new NotificationEntity
        {
            UserId = userId,
            Type = notificationType,
            Title = title,
            Body = body,
            SentAt = DateTime.UtcNow,
            SourceEventId = sourceEventId
        };

        await _notificationRepository.AddAsync(notification, cancellationToken);

        _logger.LogInformation(
            "Notification dispatched. Type: {Type} SourceEventId: {SourceEventId} UserId: {UserId}",
            notificationType,
            sourceEventId,
            userId);

        return new Response(ResponseCode.Success, "Notification dispatched.");
    }

    private static string BuildWelcomeEmailBody(string fullName)
    {
        return $"<p>Hi {fullName},</p><p>Welcome to Kursora. Start exploring courses today.</p>";
    }

    private static string BuildOrderCompletedEmailBody(OrderCompleted message)
    {
        var courseRows = string.Join(
            string.Empty,
            message.Items.Select(item => $"<li>{item.Title} — {item.Price:0.00} PLN</li>"));

        return $"<p>Hi {message.UserFullName},</p>"
            + $"<p>Your order <strong>{message.OrderNumber}</strong> is confirmed.</p>"
            + $"<ul>{courseRows}</ul>"
            + $"<p>Total: <strong>{message.TotalAmount:0.00} PLN</strong></p>";
    }

    private static string BuildPaymentFailedEmailBody(OrderPaymentFailed message)
    {
        return $"<p>Payment for order <strong>{message.OrderNumber}</strong> failed.</p>"
            + $"<p>Reason: {message.Reason}</p>"
            + "<p>Your cart was kept so you can try again.</p>";
    }

    private static string BuildCoursePublishedEmailBody(CoursePublished message)
    {
        return $"<p>Hi {message.InstructorName},</p>"
            + $"<p>Your course <strong>{message.Title}</strong> is now live on Kursora.</p>";
    }
}
