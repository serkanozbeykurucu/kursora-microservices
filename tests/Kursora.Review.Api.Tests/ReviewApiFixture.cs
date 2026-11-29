using Kursora.Api.Common.Authentication;
using Kursora.Core.Constants;

namespace Kursora.Review.Api.Tests;

[CollectionDefinition(Name)]
public sealed class ReviewApiCollection : ICollectionFixture<ReviewWebApplicationFactory>
{
    public const string Name = "ReviewApi";
}

[Collection(ReviewApiCollection.Name)]
public abstract class ReviewApiFixture
{
    protected ReviewApiFixture(ReviewWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected ReviewWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; }

    protected void AuthenticateAsStudent(Guid userId)
    {
        var headerValue = TestAuthenticationHandler.BuildHeaderValue(userId, "student@kursora.dev", RoleConstants.Student, "Test Student");
        Client.DefaultRequestHeaders.Remove("Authorization");
        Client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", headerValue);
    }
}
