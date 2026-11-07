using FluentAssertions;
using Kursora.Review.Application.Extensions;
using Kursora.Review.Domain.Abstract;
using Kursora.Review.Infrastructure.Persistence;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class ReviewLayerRulesTests
{
    [Fact]
    public void ReviewDomain_ShouldNotDependOn_AnyKursoraAssembly()
    {
        var architectureCheck = Types.InAssembly(typeof(IEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Review.Application",
                "Kursora.Review.Infrastructure",
                "Kursora.Review.Api",
                "Kursora.Core",
                "Kursora.EventBus.Messages",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewApplication_ShouldNotDependOn_InfrastructureApiOrForbiddenPackages()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Review.Infrastructure",
                "Kursora.Review.Api",
                "Kursora.Api.Common",
                "MassTransit",
                "Npgsql",
                "System.Net.Http")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewInfrastructure_ShouldNotDependOn_Api()
    {
        var architectureCheck = Types.InAssembly(typeof(ReviewDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Kursora.Review.Api")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewApplicationServices_ShouldNotDependOn_DbContext()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Review.Application.Services")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore.DbContext")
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
