using Asp.Versioning;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Notification.Application.Dtos.NotificationDtos;
using Kursora.Notification.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Notification.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/notifications")]
[ApiVersion("1.0")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet("mine")]
    [ProducesResponseType(typeof(Response<PaginatedResponse<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetMine([FromQuery] PaginationRequestDto request, CancellationToken cancellationToken)
    {
        return await _notificationService.GetMineAsync(request, cancellationToken);
    }

    [HttpGet("mine/unread-count")]
    [ProducesResponseType(typeof(Response<UnreadCountDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetUnreadCount(CancellationToken cancellationToken)
    {
        return await _notificationService.GetUnreadCountAsync(cancellationToken);
    }

    [HttpPost("{id:guid}/mark-as-read")]
    [ProducesResponseType(typeof(Response), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status404NotFound)]
    public async Task<IServiceResponse> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        return await _notificationService.MarkAsReadAsync(id, cancellationToken);
    }
}
