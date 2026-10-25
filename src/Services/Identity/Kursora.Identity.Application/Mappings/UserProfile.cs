using AutoMapper;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Domain.Entities;

namespace Kursora.Identity.Application.Mappings;

public class UserProfile : Profile
{
    public UserProfile()
    {
        CreateMap<RegisterRequest, ApplicationUser>()
            .IgnoreAuditFields()
            .ForMember(user => user.UserName, options => options.MapFrom(request => request.Email))
            .ForMember(user => user.Email, options => options.MapFrom(request => request.Email))
            .ForMember(user => user.FullName, options => options.MapFrom(request => request.FullName))
            .ForMember(user => user.EmailConfirmed, options => options.Ignore())
            .ForMember(user => user.PasswordHash, options => options.Ignore())
            .ForMember(user => user.SecurityStamp, options => options.Ignore())
            .ForMember(user => user.ConcurrencyStamp, options => options.Ignore())
            .ForMember(user => user.PhoneNumber, options => options.Ignore())
            .ForMember(user => user.PhoneNumberConfirmed, options => options.Ignore())
            .ForMember(user => user.TwoFactorEnabled, options => options.Ignore())
            .ForMember(user => user.LockoutEnd, options => options.Ignore())
            .ForMember(user => user.LockoutEnabled, options => options.Ignore())
            .ForMember(user => user.AccessFailedCount, options => options.Ignore())
            .ForMember(user => user.NormalizedEmail, options => options.Ignore())
            .ForMember(user => user.NormalizedUserName, options => options.Ignore());

        CreateMap<ApplicationUser, RegisteredUserDto>()
            .ForMember(dto => dto.Role, options => options.Ignore());

        CreateMap<ApplicationUser, UserDto>()
            .ForMember(dto => dto.Role, options => options.Ignore());

        CreateMap<UpdateProfileRequest, ApplicationUser>()
            .IgnoreAuditFields()
            .ForMember(user => user.UserName, options => options.Ignore())
            .ForMember(user => user.Email, options => options.Ignore())
            .ForMember(user => user.EmailConfirmed, options => options.Ignore())
            .ForMember(user => user.PasswordHash, options => options.Ignore())
            .ForMember(user => user.SecurityStamp, options => options.Ignore())
            .ForMember(user => user.ConcurrencyStamp, options => options.Ignore())
            .ForMember(user => user.PhoneNumber, options => options.Ignore())
            .ForMember(user => user.PhoneNumberConfirmed, options => options.Ignore())
            .ForMember(user => user.TwoFactorEnabled, options => options.Ignore())
            .ForMember(user => user.LockoutEnd, options => options.Ignore())
            .ForMember(user => user.LockoutEnabled, options => options.Ignore())
            .ForMember(user => user.AccessFailedCount, options => options.Ignore())
            .ForMember(user => user.NormalizedEmail, options => options.Ignore())
            .ForMember(user => user.NormalizedUserName, options => options.Ignore());
    }
}
