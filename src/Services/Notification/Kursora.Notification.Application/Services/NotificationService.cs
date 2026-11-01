using AutoMapper;
using AutoMapper.QueryableExtensions;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.Notification.Application.Dtos.NotificationDtos;
using Kursora.Notification.Application.Interfaces.Repositories;
using Kursora.Notification.Application.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursora.Notification.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(INotificationRepository notificationRepository, IMapper mapper, UserUtility userUtility, ILogger<NotificationService> logger)
    {
        _notificationRepository = notificationRepository;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> GetMineAsync(PaginationRequestDto request, CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var notificationsQuery = _notificationRepository.GetQueryable()
            .AsNoTracking()
            .Where(notification => notification.UserId == currentUserId)
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id);

        var totalCount = await notificationsQuery.CountAsync(cancellationToken);
        var notifications = await notificationsQuery
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectTo<NotificationDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        var page = new PaginatedResponse<NotificationDto>
        {
            Items = notifications,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };

        return new Response<PaginatedResponse<NotificationDto>>(ResponseCode.Success, page, "Notifications retrieved.");
    }

    public async Task<IServiceResponse> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var unreadCount = await _notificationRepository.CountAsync(notification => notification.UserId == currentUserId && notification.ReadAt == null, cancellationToken);

        return new Response<UnreadCountDto>(ResponseCode.Success, new UnreadCountDto { Count = unreadCount }, "Unread count retrieved.");
    }

    public async Task<IServiceResponse> MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var notification = await _notificationRepository.GetAsync(item => item.Id == notificationId, cancellationToken);

        if (notification is null)
        {
            return new Response(ResponseCode.NotFound, "Notification not found.");
        }

        if (notification.UserId != currentUserId)
        {
            return new Response(ResponseCode.Forbidden, "You cannot update this notification.");
        }

        if (notification.ReadAt is null)
        {
            notification.ReadAt = DateTime.UtcNow;
            await _notificationRepository.UpdateAsync(notification, cancellationToken);
        }

        _logger.LogInformation("Notification marked as read. NotificationId: {NotificationId} UserId: {UserId}", notificationId, currentUserId);

        return new Response(ResponseCode.NoContent, "Notification marked as read.");
    }
}
