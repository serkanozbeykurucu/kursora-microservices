using System.Security.Claims;
using AutoMapper;
using FluentValidation;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.Core.Utilities;
using Kursora.EventBus.Messages.Events;
using Kursora.Identity.Application.Dtos.UserDtos;
using Kursora.Identity.Application.Interfaces.Infrastructure;
using Kursora.Identity.Application.Interfaces.Repositories;
using Kursora.Identity.Application.Interfaces.Services;
using Kursora.Identity.Application.Validators;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Kursora.Identity.Application.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly IUserReadRepository _userReadRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly IMapper _mapper;
    private readonly UserUtility _userUtility;
    private readonly ILogger<UserService> _logger;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IUserReadRepository userReadRepository,
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        IMapper mapper,
        UserUtility userUtility,
        ILogger<UserService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _userReadRepository = userReadRepository;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _mapper = mapper;
        _userUtility = userUtility;
        _logger = logger;
    }

    public async Task<IServiceResponse> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = _userUtility.GetUserId();
        var currentUser = await _userManager.FindByIdAsync(currentUserId.ToString());
        if (currentUser is null)
        {
            return new Response(ResponseCode.NotFound, "User not found.");
        }

        var userDto = await MapUserDtoAsync(currentUser);
        return new Response<UserDto>(ResponseCode.Success, userDto);
    }

    public async Task<IServiceResponse> UpdateMeAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new UpdateProfileRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var currentUserId = _userUtility.GetUserId();
        var currentUser = await _userManager.FindByIdAsync(currentUserId.ToString());
        if (currentUser is null)
        {
            return new Response(ResponseCode.NotFound, "User not found.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            currentUser.FullName = request.FullName;

            var updateResult = await _userManager.UpdateAsync(currentUser);
            if (!updateResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(updateResult));
            }

            await ReplaceFullNameClaimAsync(currentUser);

            var userDto = await MapUserDtoAsync(currentUser);
            return new Response<UserDto>(ResponseCode.Success, userDto, "Profile updated.");
        }, cancellationToken);
    }

    public async Task<IServiceResponse> GetListAsync(UserSearchRequest request, CancellationToken cancellationToken = default)
    {
        var searchPage = await _userReadRepository.SearchAsync(request, cancellationToken);
        var pageItems = searchPage.Items.Select(row => new UserDto
        {
            Id = row.Id,
            Email = row.Email,
            FullName = row.FullName,
            Role = row.Role,
            CreatedAt = row.CreatedAt
        }).ToList();

        var page = new PaginatedResponse<UserDto>
        {
            Items = pageItems,
            PageNumber = searchPage.PageNumber,
            PageSize = searchPage.PageSize,
            TotalCount = searchPage.TotalCount
        };

        return new Response<PaginatedResponse<UserDto>>(ResponseCode.Success, page);
    }

    public async Task<IServiceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return new Response(ResponseCode.NotFound, "User not found.");
        }

        var userDto = await MapUserDtoAsync(user);
        return new Response<UserDto>(ResponseCode.Success, userDto);
    }

    public async Task<IServiceResponse> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await new UpdateUserRequestValidator().ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var userToUpdate = await _userManager.FindByIdAsync(id.ToString());
        if (userToUpdate is null)
        {
            return new Response(ResponseCode.NotFound, "User not found.");
        }

        if (!await _roleManager.RoleExistsAsync(request.Role))
        {
            return new Response(ResponseCode.BadRequest, $"Role {request.Role} does not exist.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            userToUpdate.FullName = request.FullName;

            var updateResult = await _userManager.UpdateAsync(userToUpdate);
            if (!updateResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(updateResult));
            }

            await ReplaceFullNameClaimAsync(userToUpdate);

            var currentRoles = await _userManager.GetRolesAsync(userToUpdate);
            var removeRolesResult = await _userManager.RemoveFromRolesAsync(userToUpdate, currentRoles);
            if (!removeRolesResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(removeRolesResult));
            }

            var addRoleResult = await _userManager.AddToRoleAsync(userToUpdate, request.Role);
            if (!addRoleResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(addRoleResult));
            }

            var stampResult = await _userManager.UpdateSecurityStampAsync(userToUpdate);
            if (!stampResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(stampResult));
            }

            _logger.LogInformation("User updated by admin. ActorId: {ActorId} TargetId: {TargetId}", _userUtility.GetUserId(), id);

            var userDto = await MapUserDtoAsync(userToUpdate);
            return new Response<UserDto>(ResponseCode.Success, userDto, "User updated.");
        }, cancellationToken);
    }

    public async Task<IServiceResponse> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var userToDelete = await _userManager.FindByIdAsync(id.ToString());
        if (userToDelete is null)
        {
            return new Response(ResponseCode.NotFound, "User not found.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            userToDelete.IsDeleted = true;

            var updateResult = await _userManager.UpdateAsync(userToDelete);
            if (!updateResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(updateResult));
            }

            var stampResult = await _userManager.UpdateSecurityStampAsync(userToDelete);
            if (!stampResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(stampResult));
            }

            await _eventPublisher.PublishAsync(new UserDeleted(id), transactionToken);
            await _unitOfWork.SaveChangesAsync(transactionToken);

            _logger.LogInformation("User soft-deleted. ActorId: {ActorId} TargetId: {TargetId}", _userUtility.GetUserId(), id);

            return new Response(ResponseCode.NoContent, "User deleted.");
        }, cancellationToken);
    }

    private async Task ReplaceFullNameClaimAsync(ApplicationUser user)
    {
        var existingClaims = await _userManager.GetClaimsAsync(user);
        var fullNameClaims = existingClaims.Where(claim => claim.Type == KursoraClaimTypes.FullName).ToList();

        if (fullNameClaims.Count > 0)
        {
            await _userManager.RemoveClaimsAsync(user, fullNameClaims);
        }

        await _userManager.AddClaimAsync(user, new Claim(KursoraClaimTypes.FullName, user.FullName));
    }

    private async Task<UserDto> MapUserDtoAsync(ApplicationUser user)
    {
        var userDto = _mapper.Map<UserDto>(user);
        var roles = await _userManager.GetRolesAsync(user);
        userDto.Role = roles.FirstOrDefault() ?? string.Empty;
        return userDto;
    }

    private static string JoinIdentityErrors(IdentityResult identityResult)
    {
        return string.Join("; ", identityResult.Errors.Select(error => error.Description));
    }
}
