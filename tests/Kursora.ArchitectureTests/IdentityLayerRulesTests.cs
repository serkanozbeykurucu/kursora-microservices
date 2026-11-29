using System.Reflection;
using FluentAssertions;
using Kursora.Identity.Api.Controllers;
using Kursora.Identity.Application.Extensions;
using Kursora.Identity.Domain.Abstract;
using Kursora.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class IdentityLayerRulesTests
{
    private static readonly List<Assembly> ServiceAssemblies = new()
    {
        typeof(IEntity).Assembly,
        typeof(ApplicationServiceRegistration).Assembly,
        typeof(IdentityDbContext).Assembly,
        typeof(AuthController).Assembly
    };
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

    [Fact]
    public void IdentityApplicationServices_ShouldNotDependOn_DbContext()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Identity.Application.Services")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore.DbContext")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }
    [Fact]
    public void IdentityControllers_ShouldEndWithController_AndInheritControllerBase()
    {
        var architectureCheck = Types.InAssembly(typeof(AuthController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Identity.Api.Controllers")
            .Should()
            .HaveNameEndingWith("Controller")
            .And()
            .Inherit(typeof(ControllerBase))
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityControllers_ShouldNotDependOn_InfrastructureOrDomain()
    {
        var architectureCheck = Types.InAssembly(typeof(AuthController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Identity.Api.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Identity.Infrastructure",
                "Kursora.Identity.Domain")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityApplicationServices_ShouldEndWithService()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Identity.Application.Services")
            .Should()
            .HaveNameEndingWith("Service")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityRepositories_ShouldEndWithRepository()
    {
        var architectureCheck = Types.InAssembly(typeof(IdentityDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Identity.Infrastructure.Repositories")
            .Should()
            .HaveNameMatching(@"Repository(`\d+)?$")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityConsumers_ShouldEndWithConsumer()
    {
        var architectureCheck = Types.InAssembly(typeof(IdentityDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Identity.Infrastructure.Messaging.Consumers")
            .Should()
            .HaveNameEndingWith("Consumer")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityEntityImplementations_ShouldResideIn_DomainEntitiesNamespace()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .That()
            .ImplementInterface(typeof(IEntity))
            .Should()
            .ResideInNamespace("Kursora.Identity.Domain.Entities")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void IdentityAssemblies_ShouldNotDependOn_OtherServiceAssemblies()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog",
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
