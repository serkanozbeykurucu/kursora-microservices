using AutoMapper;
using AutoMapper.QueryableExtensions;
using FluentValidation;
using Kursora.Catalog.Application.Dtos.CategoryDtos;
using Kursora.Catalog.Application.Interfaces.Infrastructure;
using Kursora.Catalog.Application.Interfaces.Repositories;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Application.Settings;
using Kursora.Catalog.Application.Slugs;
using Kursora.Catalog.Application.Validators;
using Kursora.Catalog.Domain.Entities;
using Kursora.Core.Constants;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kursora.Catalog.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IGenericRepository<Category> _categoryRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly ICacheService _cacheService;
    private readonly IValidator<CreateCategoryRequest> _createValidator;
    private readonly IMapper _mapper;
    private readonly ILogger<CategoryService> _logger;
    private readonly IOptionsMonitor<CatalogCacheSettings> _catalogCacheSettings;

    public CategoryService(
        IGenericRepository<Category> categoryRepository,
        ICourseRepository courseRepository,
        ICacheService cacheService,
        IValidator<CreateCategoryRequest> createValidator,
        IMapper mapper,
        ILogger<CategoryService> logger,
        IOptionsMonitor<CatalogCacheSettings> catalogCacheSettings)
    {
        _categoryRepository = categoryRepository;
        _courseRepository = courseRepository;
        _cacheService = cacheService;
        _createValidator = createValidator;
        _mapper = mapper;
        _logger = logger;
        _catalogCacheSettings = catalogCacheSettings;
    }

    public async Task<IServiceResponse> GetListAsync(PaginationRequestDto request, CancellationToken cancellationToken = default)
    {
        var categoriesTtl = TimeSpan.FromSeconds(_catalogCacheSettings.CurrentValue.CategoriesTtlSeconds);
        var page = await _cacheService.GetOrCreateAsync(
            CacheKeyConstants.CategoriesPage(request.PageNumber, request.PageSize),
            async cacheCancellationToken =>
            {
                var categoriesQuery = _categoryRepository.GetQueryable().AsNoTracking().OrderBy(category => category.Name);

                var totalCount = await categoriesQuery.CountAsync(cacheCancellationToken);
                var categories = await categoriesQuery
                    .Skip((request.PageNumber - 1) * request.PageSize)
                    .Take(request.PageSize)
                    .ProjectTo<CategoryDto>(_mapper.ConfigurationProvider)
                    .ToListAsync(cacheCancellationToken);

                return new PaginatedResponse<CategoryDto>
                {
                    Items = categories,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize,
                    TotalCount = totalCount
                };
            },
            categoriesTtl, new List<string> { CacheKeyConstants.CategoriesTag }, cancellationToken);

        return new Response<PaginatedResponse<CategoryDto>>(ResponseCode.Success, page);
    }

    public async Task<IServiceResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var categorySlug = GenerateSlugOrNull(request.Name);
        if (categorySlug is null)
        {
            return new Response(ResponseCode.BadRequest, "Name must produce a valid slug.");
        }

        var matchingSlugCount = await _categoryRepository.CountAsync(category => category.Slug == categorySlug, cancellationToken);

        if (matchingSlugCount > 0)
        {
            return new Response(ResponseCode.Conflict, "A category with this name already exists.");
        }

        var category = _mapper.Map<Category>(request);
        category.Slug = categorySlug;

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CategoriesTag, cancellationToken);

        _logger.LogInformation("Category created. CategoryId: {CategoryId}", category.Id);

        return new Response<CategoryDto>(ResponseCode.Created, _mapper.Map<CategoryDto>(category), "Category created.");
    }

    public async Task<IServiceResponse> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new UpdateCategoryRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var categoryToUpdate = await _categoryRepository.GetAsync(category => category.Id == id, cancellationToken);
        if (categoryToUpdate is null)
        {
            return new Response(ResponseCode.NotFound, "Category not found.");
        }

        var categorySlug = GenerateSlugOrNull(request.Name);
        if (categorySlug is null)
        {
            return new Response(ResponseCode.BadRequest, "Name must produce a valid slug.");
        }

        var matchingSlugCount = await _categoryRepository.CountAsync(category => category.Slug == categorySlug && category.Id != id, cancellationToken);

        if (matchingSlugCount > 0)
        {
            return new Response(ResponseCode.Conflict, "A category with this name already exists.");
        }

        _mapper.Map(request, categoryToUpdate);
        categoryToUpdate.Slug = categorySlug;

        await _categoryRepository.UpdateAsync(categoryToUpdate, cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CategoriesTag, cancellationToken);

        _logger.LogInformation("Category updated. CategoryId: {CategoryId}", categoryToUpdate.Id);

        return new Response<CategoryDto>(ResponseCode.Success, _mapper.Map<CategoryDto>(categoryToUpdate), "Category updated.");
    }

    public async Task<IServiceResponse> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var categoryToDelete = await _categoryRepository.GetAsync(category => category.Id == id, cancellationToken);
        if (categoryToDelete is null)
        {
            return new Response(ResponseCode.NotFound, "Category not found.");
        }

        var courseCount = await _courseRepository.CountAsync(course => course.CategoryId == id, cancellationToken);

        if (courseCount > 0)
        {
            return new Response(ResponseCode.Conflict, "Category has courses.");
        }

        await _categoryRepository.DeleteAsync(categoryToDelete, cancellationToken);
        await _cacheService.RemoveByTagAsync(CacheKeyConstants.CategoriesTag, cancellationToken);

        _logger.LogInformation("Category deleted. CategoryId: {CategoryId}", categoryToDelete.Id);

        return new Response(ResponseCode.NoContent, "Category deleted.");
    }

    private static string? GenerateSlugOrNull(string name)
    {
        var categorySlug = SlugGenerator.Generate(name);
        if (string.IsNullOrWhiteSpace(categorySlug))
        {
            return null;
        }

        return categorySlug;
    }
}
