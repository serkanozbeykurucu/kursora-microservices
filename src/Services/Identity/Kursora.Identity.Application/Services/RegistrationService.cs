using System.Security.Claims;
using AutoMapper;
using FluentValidation;
using Kursora.Core.Constants;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Application.Interfaces.Infrastructure;
using Kursora.Identity.Application.Interfaces.Repositories;
using Kursora.Identity.Application.Interfaces.Services;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Kursora.Identity.Application.Services;

public class RegistrationService : IRegistrationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IMapper _mapper;
    private readonly ILogger<RegistrationService> _logger;

    public RegistrationService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        IValidator<RegisterRequest> registerValidator,
        IMapper mapper,
        ILogger<RegistrationService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _registerValidator = registerValidator;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IServiceResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return new Response(ResponseCode.BadRequest, string.Join("; ", validation.Errors.Select(error => error.ErrorMessage)));
        }

        var roleName = request.Role.ToString();
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            return new Response(ResponseCode.BadRequest, $"Role {roleName} does not exist.");
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
        {
            var newUser = _mapper.Map<ApplicationUser>(request);

            var createUserResult = await _userManager.CreateAsync(newUser, request.Password);
            if (!createUserResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(createUserResult));
            }

            var addRoleResult = await _userManager.AddToRoleAsync(newUser, roleName);
            if (!addRoleResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(addRoleResult));
            }

            var addClaimResult = await _userManager.AddClaimAsync(newUser, new Claim(KursoraClaimTypes.FullName, newUser.FullName));
            if (!addClaimResult.Succeeded)
            {
                return new Response(ResponseCode.BadRequest, JoinIdentityErrors(addClaimResult));
            }

            await _eventPublisher.PublishAsync(new UserRegistered(newUser.Id, newUser.Email!, newUser.FullName, roleName), transactionToken);
            await _unitOfWork.SaveChangesAsync(transactionToken);

            var registeredUser = _mapper.Map<RegisteredUserDto>(newUser);
            registeredUser.Role = roleName;

            _logger.LogInformation("User registered. UserId: {UserId}", newUser.Id);

            return new Response<RegisteredUserDto>(ResponseCode.Created, registeredUser, "Account created.");
        }, cancellationToken);
    }

    private static string JoinIdentityErrors(IdentityResult identityResult)
    {
        return string.Join("; ", identityResult.Errors.Select(error => error.Description));
    }
}
