using AutoMapper;
using Kursora.Catalog.Application.Dtos.SectionDtos;
using Kursora.Catalog.Domain.Entities;

namespace Kursora.Catalog.Application.Mappings;

public class SectionProfile : Profile
{
    public SectionProfile()
    {
        CreateMap<CreateSectionRequest, Section>()
            .ForMember(destination => destination.CourseId, options => options.Ignore())
            .ForMember(destination => destination.Course, options => options.Ignore())
            .ForMember(destination => destination.Lessons, options => options.Ignore())
            .IgnoreAuditFields();

        CreateMap<UpdateSectionRequest, Section>()
            .ForMember(destination => destination.CourseId, options => options.Ignore())
            .ForMember(destination => destination.Course, options => options.Ignore())
            .ForMember(destination => destination.Lessons, options => options.Ignore())
            .IgnoreAuditFields();
    }
}
