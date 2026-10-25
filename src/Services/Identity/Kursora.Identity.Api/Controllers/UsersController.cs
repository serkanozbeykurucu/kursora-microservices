using Asp.Versioning;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kursora.Identity.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(Response<UserDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetMe(CancellationToken cancellationToken)
    {
        return await _userService.GetMeAsync(cancellationToken);
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(Response<UserDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> UpdateMe([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        return await _userService.UpdateMeAsync(request, cancellationToken);
    }

    [HttpGet]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(typeof(Response<PaginatedResponse<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetList([FromQuery] UserSearchRequest request, CancellationToken cancellationToken)
    {
        return await _userService.GetListAsync(request, cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(typeof(Response<UserDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> GetById(Guid id, CancellationToken cancellationToken)
    {
        return await _userService.GetByIdAsync(id, cancellationToken);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(typeof(Response<UserDto>), StatusCodes.Status200OK)]
    public async Task<IServiceResponse> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        return await _userService.UpdateAsync(id, request, cancellationToken);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleConstants.Admin)]
    [ProducesResponseType(typeof(Response), StatusCodes.Status204NoContent)]
    public async Task<IServiceResponse> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await _userService.DeleteAsync(id, cancellationToken);
    }
}
