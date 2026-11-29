using Kursora.Api.Common.Authentication;
using Kursora.Core.Constants;

namespace Kursora.Notification.Api.Tests;

[CollectionDefinition(Name)]
public sealed class NotificationApiCollection : ICollectionFixture<NotificationWebApplicationFactory>
{
    public const string Name = "NotificationApi";
}

[Collection(NotificationApiCollection.Name)]
public abstract class NotificationApiFixture
{
    protected NotificationApiFixture(NotificationWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected NotificationWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; }

    protected void AuthenticateAsStudent(Guid userId)
    {
        var headerValue = TestAuthenticationHandler.BuildHeaderValue(userId, "student@kursora.dev", RoleConstants.Student, "Test Student");
        Client.DefaultRequestHeaders.Remove("Authorization");
        Client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", headerValue);
    }
}
