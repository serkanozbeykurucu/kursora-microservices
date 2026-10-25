using System.Security.Claims;
using Kursora.Core.Constants;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kursora.Identity.Infrastructure.Persistence.Seed;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, ILogger logger)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureRoleAsync(roleManager, IdentitySeedConstants.StudentRoleId, RoleConstants.Student);
        await EnsureRoleAsync(roleManager, IdentitySeedConstants.InstructorRoleId, RoleConstants.Instructor);
        await EnsureRoleAsync(roleManager, IdentitySeedConstants.AdminRoleId, RoleConstants.Admin);

        await EnsureUserAsync(
            userManager,
            IdentitySeedConstants.AdminUserId,
            "admin@kursora.dev",
            "Kursora Admin",
            RoleConstants.Admin);

        await EnsureUserAsync(
            userManager,
            IdentitySeedConstants.AyseInstructorId,
            "ayse.instructor@kursora.dev",
            "Ayse Instructor",
            RoleConstants.Instructor);

        await EnsureUserAsync(
            userManager,
            IdentitySeedConstants.JohnInstructorId,
            "john.instructor@kursora.dev",
            "John Instructor",
            RoleConstants.Instructor);

        await EnsureUserAsync(
            userManager,
            IdentitySeedConstants.Student1UserId,
            "student1@kursora.dev",
            "Student One",
            RoleConstants.Student);

        await EnsureUserAsync(
            userManager,
            IdentitySeedConstants.Student2UserId,
            "student2@kursora.dev",
            "Student Two",
            RoleConstants.Student);

        await EnsureUserAsync(
            userManager,
            IdentitySeedConstants.Student3UserId,
            "student3@kursora.dev",
            "Student Three",
            RoleConstants.Student);

        logger.LogInformation("Identity seed completed.");
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole<Guid>> roleManager, Guid roleId, string roleName)
    {
        var existingRole = await roleManager.FindByNameAsync(roleName);
        if (existingRole is not null)
        {
            return;
        }

        var role = new IdentityRole<Guid>
        {
            Id = roleId,
            Name = roleName,
            NormalizedName = roleName.ToUpperInvariant()
        };

        var createResult = await roleManager.CreateAsync(role);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException($"Failed to seed role {roleName}: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        Guid userId,
        string email,
        string fullName,
        string roleName)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName
        };

        var createResult = await userManager.CreateAsync(user, IdentitySeedConstants.SeedPassword);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException($"Failed to seed user {email}: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }

        var addRoleResult = await userManager.AddToRoleAsync(user, roleName);
        if (!addRoleResult.Succeeded)
        {
            throw new InvalidOperationException($"Failed to assign role {roleName} to {email}: {string.Join("; ", addRoleResult.Errors.Select(error => error.Description))}");
        }

        var addClaimResult = await userManager.AddClaimAsync(user, new Claim(KursoraClaimTypes.FullName, fullName));
        if (!addClaimResult.Succeeded)
        {
            throw new InvalidOperationException($"Failed to add full_name claim for {email}: {string.Join("; ", addClaimResult.Errors.Select(error => error.Description))}");
        }
    }
}
