using AutoMapper;
using Kursora.Catalog.Application.Dtos.LessonDtos;
using Kursora.Catalog.Domain.Entities;

namespace Kursora.Catalog.Application.Mappings;

public class LessonProfile : Profile
{
    public LessonProfile()
    {
        CreateMap<CreateLessonRequest, Lesson>()
            .ForMember(destination => destination.SectionId, options => options.Ignore())
            .ForMember(destination => destination.Section, options => options.Ignore())
            .IgnoreAuditFields();

        CreateMap<UpdateLessonRequest, Lesson>()
            .ForMember(destination => destination.SectionId, options => options.Ignore())
            .ForMember(destination => destination.Section, options => options.Ignore())
            .IgnoreAuditFields();
    }
}
