using Asp.Versioning;
using Kursora.Catalog.Application.Dtos.CategoryDtos;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Constants;
using Kursora.Core.Requests;
using Kursora.Core.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Catalog.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(Response<PaginatedResponse<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetList([FromQuery] PaginationRequestDto request, CancellationToken cancellationToken)
    {
        return await _categoryService.GetListAsync(request, cancellationToken);
    }

    [HttpPost]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(typeof(Response<CategoryDto>), StatusCodes.Status201Created)]
    public async Task<IServiceResponse> Create([FromBody] CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        return await _categoryService.CreateAsync(request, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(typeof(Response<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Update(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        return await _categoryService.UpdateAsync(id, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IServiceResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _categoryService.DeleteAsync(id, cancellationToken);
    }
}
