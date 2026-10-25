using FluentAssertions;
using Kursora.Identity.Application.Extensions;
using Kursora.Identity.Domain.Abstract;
using Kursora.Identity.Infrastructure.Persistence;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class IdentityLayerRulesTests
{
    [Fact]
    public void IdentityDomain_ShouldNotDependOn_OtherKursoraAssemblies()
    {
        var architectureCheck = Types.InAssembly(typeof(IEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Identity.Application",
                "Kursora.Identity.Infrastructure",
                "Kursora.Identity.Api",
                "Kursora.Core",
                "Kursora.EventBus.Messages",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityApplication_ShouldNotDependOn_InfrastructureApiOrForbiddenPackages()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Identity.Infrastructure",
                "Kursora.Identity.Api",
                "Kursora.Api.Common",
                "MassTransit",
                "Npgsql",
                "System.Net.Http")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityInfrastructure_ShouldNotDependOn_Api()
    {
        var architectureCheck = Types.InAssembly(typeof(IdentityDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Kursora.Identity.Api")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    private static string FormatFailures(TestResult architectureCheck)
    {
        if (architectureCheck.FailingTypeNames is null || !architectureCheck.FailingTypeNames.Any())
        {
            return "Architecture rule failed.";
        }

        return string.Join(", ", architectureCheck.FailingTypeNames);
    }
}
