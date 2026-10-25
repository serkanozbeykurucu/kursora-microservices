namespace Kursora.Identity.Api.Tests;

[CollectionDefinition(Name)]
public class IdentityApiCollection : ICollectionFixture<IdentityWebApplicationFactory>
{
    public const string Name = "IdentityApi";
}

[Collection(IdentityApiCollection.Name)]
public abstract class IdentityApiFixture
{
    protected IdentityApiFixture(IdentityWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected IdentityWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; }
}
