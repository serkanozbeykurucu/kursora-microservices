using FluentAssertions;
using Kursora.Catalog.Application.Slugs;

namespace Kursora.Catalog.Application.Tests.Slugs;

public class SlugGeneratorTests
{
    [Theory]
    [InlineData("Hello World", "hello-world")]
    [InlineData("  C# & .NET  ", "c-net")]
    [InlineData("", "")]
    public void Generate_ShouldReturnExpectedSlug_WhenTitleIsProvided(string title, string expectedSlug)
    {
        // Act
        var generatedSlug = SlugGenerator.Generate(title);

        // Assert
        generatedSlug.Should().Be(expectedSlug);
    }
}
