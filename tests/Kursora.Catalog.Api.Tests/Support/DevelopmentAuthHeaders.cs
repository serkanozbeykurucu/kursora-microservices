using Kursora.Catalog.Api.Authentication;
using Kursora.Catalog.Infrastructure.Persistence.Seed;
using Kursora.Core.Constants;

namespace Kursora.Catalog.Api.Tests.Support;

public static class DevelopmentAuthHeaders
{
    public static void AsInstructor(HttpClient client, Guid? instructorId = null)
    {
        SetHeaders(
            client,
            instructorId ?? CatalogSeedConstants.AyseInstructorId,
            "ayse.instructor@kursora.dev",
            CatalogSeedConstants.AyseInstructorName,
            RoleConstants.Instructor);
    }

    public static void AsAdmin(HttpClient client)
    {
        SetHeaders(
            client,
            CatalogSeedConstants.AdminUserId,
            "admin@kursora.dev",
            "Admin User",
            RoleConstants.Admin);
    }

    public static void Clear(HttpClient client)
    {
        client.DefaultRequestHeaders.Remove(DevelopmentAuthenticationDefaults.UserIdHeaderName);
        client.DefaultRequestHeaders.Remove(DevelopmentAuthenticationDefaults.UserEmailHeaderName);
        client.DefaultRequestHeaders.Remove(DevelopmentAuthenticationDefaults.UserNameHeaderName);
        client.DefaultRequestHeaders.Remove(DevelopmentAuthenticationDefaults.UserRoleHeaderName);
    }

    private static void SetHeaders(HttpClient client, Guid userId, string email, string userName, string role)
    {
        Clear(client);

        client.DefaultRequestHeaders.Add(DevelopmentAuthenticationDefaults.UserIdHeaderName, userId.ToString());
        client.DefaultRequestHeaders.Add(DevelopmentAuthenticationDefaults.UserEmailHeaderName, email);
        client.DefaultRequestHeaders.Add(DevelopmentAuthenticationDefaults.UserNameHeaderName, userName);
        client.DefaultRequestHeaders.Add(DevelopmentAuthenticationDefaults.UserRoleHeaderName, role);
    }
}
