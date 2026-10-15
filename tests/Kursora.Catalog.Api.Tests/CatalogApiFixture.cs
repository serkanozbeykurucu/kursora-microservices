namespace Kursora.Catalog.Api.Tests;

[CollectionDefinition(Name)]
public sealed class CatalogApiCollection : ICollectionFixture<CatalogWebApplicationFactory>
{
    public const string Name = "CatalogApi";
}

[Collection(CatalogApiCollection.Name)]
public abstract class CatalogApiFixture
{
    protected CatalogApiFixture(CatalogWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected CatalogWebApplicationFactory Factory { get; }

    protected HttpClient Client { get; }
}
