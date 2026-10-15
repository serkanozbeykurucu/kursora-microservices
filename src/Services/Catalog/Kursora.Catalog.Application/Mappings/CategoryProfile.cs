using AutoMapper;
using Kursora.Catalog.Application.Dtos.CategoryDtos;
using Kursora.Catalog.Domain.Entities;

namespace Kursora.Catalog.Application.Mappings;

public class CategoryProfile : Profile
{
    public CategoryProfile()
    {
        CreateMap<Category, CategoryDto>();

        CreateMap<CreateCategoryRequest, Category>()
            .ForMember(destination => destination.Slug, options => options.Ignore())
            .ForMember(destination => destination.Courses, options => options.Ignore())
            .IgnoreAuditFields();

        CreateMap<UpdateCategoryRequest, Category>()
            .ForMember(destination => destination.Slug, options => options.Ignore())
            .ForMember(destination => destination.Courses, options => options.Ignore())
            .IgnoreAuditFields();
    }
}
