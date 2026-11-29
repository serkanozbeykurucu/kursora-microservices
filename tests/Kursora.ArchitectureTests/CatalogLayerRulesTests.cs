using System.Reflection;
using FluentAssertions;
using Kursora.Catalog.Api.Controllers;
using Kursora.Catalog.Application.Extensions;
using Kursora.Catalog.Domain.Abstract;
using Kursora.Catalog.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class CatalogLayerRulesTests
{
    private static readonly List<Assembly> ServiceAssemblies = new()
    {
        typeof(IEntity).Assembly,
        typeof(ApplicationServiceRegistration).Assembly,
        typeof(CatalogDbContext).Assembly,
        typeof(CoursesController).Assembly
    };
    [Fact]
    public void CatalogDomain_ShouldNotDependOn_AnyKursoraAssembly()
    {
        var architectureCheck = Types.InAssembly(typeof(IEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog.Application",
                "Kursora.Catalog.Infrastructure",
                "Kursora.Catalog.Api",
                "Kursora.Core",
                "Kursora.EventBus.Messages",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogApplication_ShouldNotDependOn_InfrastructureApiOrForbiddenPackages()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog.Infrastructure",
                "Kursora.Catalog.Api",
                "Kursora.Api.Common",
                "MassTransit",
                "Npgsql",
                "System.Net.Http")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogInfrastructure_ShouldNotDependOn_Api()
    {
        var architectureCheck = Types.InAssembly(typeof(CatalogDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Kursora.Catalog.Api")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogApplicationServices_ShouldNotDependOn_DbContext()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Catalog.Application.Services")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore.DbContext")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogControllers_ShouldEndWithController_AndInheritControllerBase()
    {
        var architectureCheck = Types.InAssembly(typeof(CoursesController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Catalog.Api.Controllers")
            .Should()
            .HaveNameEndingWith("Controller")
            .And()
            .Inherit(typeof(ControllerBase))
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogControllers_ShouldNotDependOn_InfrastructureOrDomain()
    {
        var architectureCheck = Types.InAssembly(typeof(CoursesController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Catalog.Api.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog.Infrastructure",
                "Kursora.Catalog.Domain")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogApplicationServices_ShouldEndWithService()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Catalog.Application.Services")
            .Should()
            .HaveNameEndingWith("Service")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogRepositories_ShouldEndWithRepository()
    {
        var architectureCheck = Types.InAssembly(typeof(CatalogDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Catalog.Infrastructure.Repositories")
            .Should()
            .HaveNameMatching(@"Repository(`\d+)?$")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogConsumers_ShouldEndWithConsumer()
    {
        var architectureCheck = Types.InAssembly(typeof(CatalogDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Catalog.Infrastructure.Messaging.Consumers")
            .Should()
            .HaveNameEndingWith("Consumer")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogEntityImplementations_ShouldResideIn_DomainEntitiesNamespace()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .That()
            .ImplementInterface(typeof(IEntity))
            .Should()
            .ResideInNamespace("Kursora.Catalog.Domain.Entities")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void CatalogAssemblies_ShouldNotDependOn_OtherServiceAssemblies()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Identity",
                "Kursora.Ordering",
                "Kursora.Review",
                "Kursora.Notification",
                "Kursora.Gateway")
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
