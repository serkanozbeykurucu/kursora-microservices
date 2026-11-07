using AutoMapper;
using Kursora.Review.Application.Dtos.ReviewDtos;
using ReviewEntity = Kursora.Review.Domain.Entities.Review;

namespace Kursora.Review.Application.Mappings;

public class ReviewProfile : Profile
{
    public ReviewProfile()
    {
        CreateMap<ReviewEntity, ReviewDto>();

        CreateMap<CreateReviewRequest, ReviewEntity>()
            .IgnoreAuditFields()
            .ForMember(destination => destination.UserId, options => options.Ignore())
            .ForMember(destination => destination.UserName, options => options.Ignore());

        CreateMap<UpdateReviewRequest, ReviewEntity>()
            .IgnoreAuditFields()
            .ForMember(destination => destination.CourseId, options => options.Ignore())
            .ForMember(destination => destination.UserId, options => options.Ignore())
            .ForMember(destination => destination.UserName, options => options.Ignore());
    }
}
