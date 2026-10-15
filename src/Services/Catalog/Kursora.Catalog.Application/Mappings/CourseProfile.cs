using AutoMapper;
using Kursora.Catalog.Application.Dtos.CourseDtos;
using Kursora.Catalog.Domain.Entities;

namespace Kursora.Catalog.Application.Mappings;

public class CourseProfile : Profile
{
    public CourseProfile()
    {
        CreateMap<Course, CourseSummaryDto>()
            .ForMember(destination => destination.CategoryName, options => options.MapFrom(source => source.Category.Name))
            .ForMember(destination => destination.Level, options => options.MapFrom(source => source.Level.ToString()))
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()));

        CreateMap<Course, CourseDetailDto>()
            .ForMember(destination => destination.CategoryName, options => options.MapFrom(source => source.Category.Name))
            .ForMember(destination => destination.Level, options => options.MapFrom(source => source.Level.ToString()))
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()))
            .ForMember(
                destination => destination.Sections,
                options => options.MapFrom(source => source.Sections.OrderBy(section => section.Order)));

        CreateMap<Section, SectionDto>()
            .ForMember(
                destination => destination.Lessons,
                options => options.MapFrom(source => source.Lessons.OrderBy(lesson => lesson.Order)));

        CreateMap<Lesson, LessonDto>();

        CreateMap<Course, CourseLookupDto>()
            .ForMember(destination => destination.Status, options => options.MapFrom(source => source.Status.ToString()));

        CreateMap<CreateCourseRequest, Course>()
            .ForMember(destination => destination.Slug, options => options.Ignore())
            .ForMember(destination => destination.Status, options => options.Ignore())
            .ForMember(destination => destination.PublishedAt, options => options.Ignore())
            .ForMember(destination => destination.InstructorId, options => options.Ignore())
            .ForMember(destination => destination.InstructorName, options => options.Ignore())
            .ForMember(destination => destination.AverageRating, options => options.Ignore())
            .ForMember(destination => destination.RatingCount, options => options.Ignore())
            .ForMember(destination => destination.EnrollmentCount, options => options.Ignore())
            .ForMember(destination => destination.Category, options => options.Ignore())
            .ForMember(destination => destination.Sections, options => options.Ignore())
            .IgnoreAuditFields();

        CreateMap<UpdateCourseRequest, Course>()
            .ForMember(destination => destination.Slug, options => options.Ignore())
            .ForMember(destination => destination.Status, options => options.Ignore())
            .ForMember(destination => destination.PublishedAt, options => options.Ignore())
            .ForMember(destination => destination.InstructorId, options => options.Ignore())
            .ForMember(destination => destination.InstructorName, options => options.Ignore())
            .ForMember(destination => destination.AverageRating, options => options.Ignore())
            .ForMember(destination => destination.RatingCount, options => options.Ignore())
            .ForMember(destination => destination.EnrollmentCount, options => options.Ignore())
            .ForMember(destination => destination.Category, options => options.Ignore())
            .ForMember(destination => destination.Sections, options => options.Ignore())
            .IgnoreAuditFields();
    }
}
