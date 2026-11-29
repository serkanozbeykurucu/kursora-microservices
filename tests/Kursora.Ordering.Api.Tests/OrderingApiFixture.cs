using Kursora.Api.Common.Authentication;
using Kursora.Core.Constants;

namespace Kursora.Ordering.Api.Tests;

[CollectionDefinition(Name)]
public sealed class OrderingApiCollection : ICollectionFixture<OrderingWebApplicationFactory>
{
    public const string Name = "OrderingApi";
}

[Collection(OrderingApiCollection.Name)]
public abstract class OrderingApiFixture
{
    protected OrderingApiFixture(OrderingWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected OrderingWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; }

    protected void AuthenticateAsStudent(Guid userId)
    {
        var headerValue = TestAuthenticationHandler.BuildHeaderValue(userId, "student@kursora.dev", RoleConstants.Student, "Test Student");
        Client.DefaultRequestHeaders.Remove("Authorization");
        Client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", headerValue);
    }
}
