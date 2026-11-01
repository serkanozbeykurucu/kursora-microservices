using AutoMapper;
using Kursora.Ordering.Application.Dtos.EnrollmentDtos;
using Kursora.Ordering.Application.Dtos.OrderDtos;
using Kursora.Ordering.Domain.Entities;

namespace Kursora.Ordering.Application.Mappings;

public class OrderProfile : Profile
{
    public OrderProfile()
    {
        CreateMap<OrderItem, OrderItemDto>();

        CreateMap<Order, OrderDto>()
            .ForMember(
                destination => destination.Status,
                options => options.MapFrom(source => source.Status.ToString()));

        CreateMap<Enrollment, EnrollmentDto>();
    }
}
