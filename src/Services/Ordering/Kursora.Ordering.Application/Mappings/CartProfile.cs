using AutoMapper;
using Kursora.Ordering.Application.Dtos.CartDtos;
using Kursora.Ordering.Domain.Entities;

namespace Kursora.Ordering.Application.Mappings;

public class CartProfile : Profile
{
    public CartProfile()
    {
        CreateMap<CartItem, CartItemDto>();

        CreateMap<Cart, CartDto>()
            .ForMember(
                destination => destination.TotalAmount,
                options => options.MapFrom(source => source.Items.Sum(item => item.Price)));
    }
}
