using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Kursora.Core.Constants;
using Kursora.Identity.Application.Dtos.AuthDtos;
using Kursora.Identity.Domain.Entities;
using Kursora.Identity.Domain.Enums;
using Kursora.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Kursora.Identity.Api.Tests;

public class RegistrationRollbackTests : IdentityApiFixture
{
    public RegistrationRollbackTests(IdentityWebApplicationFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Register_ShouldNotPersistUser_WhenRoleAssignmentFails()
    {
        // Arrange
        using (var scope = Factory.Services.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var studentRole = await roleManager.FindByNameAsync(RoleConstants.Student);
            studentRole.Should().NotBeNull();
            await roleManager.DeleteAsync(studentRole!);
        }

        var email = $"rollback-{Guid.CreateVersion7():N}@kursora.dev";
        var request = new RegisterRequest
        {
            Email = email,
            Password = "Passw0rd!",
            FullName = "Rollback User",
            Role = RegisterableRole.Student
        };

        // Act
        var httpResponse = await Client.PostAsJsonAsync("/api/v1/auth/registration", request);

        // Assert
        httpResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using (var scope = Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var persistedUser = await userManager.FindByEmailAsync(email);
            persistedUser.Should().BeNull();

            var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            await roleManager.CreateAsync(new IdentityRole<Guid>
            {
                Id = Guid.CreateVersion7(),
                Name = RoleConstants.Student,
                NormalizedName = RoleConstants.Student.ToUpperInvariant()
            });
            await dbContext.SaveChangesAsync();
        }
    }
}
