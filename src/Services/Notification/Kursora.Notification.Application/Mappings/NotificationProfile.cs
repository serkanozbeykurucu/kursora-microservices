using AutoMapper;
using Kursora.Notification.Application.Dtos.NotificationDtos;
using NotificationEntity = Kursora.Notification.Domain.Entities.Notification;

namespace Kursora.Notification.Application.Mappings;

public class NotificationProfile : Profile
{
    public NotificationProfile()
    {
        CreateMap<NotificationEntity, NotificationDto>()
            .ForMember(
                destination => destination.Type,
                options => options.MapFrom(source => source.Type.ToString()));
    }
}
