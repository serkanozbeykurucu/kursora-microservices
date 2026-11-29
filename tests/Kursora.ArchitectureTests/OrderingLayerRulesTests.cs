using System.Reflection;
using FluentAssertions;
using Kursora.Ordering.Api.Controllers;
using Kursora.Ordering.Application.Extensions;
using Kursora.Ordering.Domain.Abstract;
using Kursora.Ordering.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class OrderingLayerRulesTests
{
    private static readonly List<Assembly> ServiceAssemblies = new()
    {
        typeof(IEntity).Assembly,
        typeof(ApplicationServiceRegistration).Assembly,
        typeof(OrderingDbContext).Assembly,
        typeof(CartController).Assembly
    };
    [Fact]
    public void OrderingDomain_ShouldNotDependOn_AnyKursoraAssembly()
    {
        var architectureCheck = Types.InAssembly(typeof(IEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Ordering.Application",
                "Kursora.Ordering.Infrastructure",
                "Kursora.Ordering.Api",
                "Kursora.Core",
                "Kursora.EventBus.Messages",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingApplication_ShouldNotDependOn_InfrastructureApiOrForbiddenPackages()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Ordering.Infrastructure",
                "Kursora.Ordering.Api",
                "Kursora.Api.Common",
                "MassTransit",
                "Npgsql",
                "System.Net.Http")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingInfrastructure_ShouldNotDependOn_Api()
    {
        var architectureCheck = Types.InAssembly(typeof(OrderingDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Kursora.Ordering.Api")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingApplicationServices_ShouldNotDependOn_DbContext()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Ordering.Application.Services")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore.DbContext")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingControllers_ShouldEndWithController_AndInheritControllerBase()
    {
        var architectureCheck = Types.InAssembly(typeof(CartController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Ordering.Api.Controllers")
            .Should()
            .HaveNameEndingWith("Controller")
            .And()
            .Inherit(typeof(ControllerBase))
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingControllers_ShouldNotDependOn_InfrastructureOrDomain()
    {
        var architectureCheck = Types.InAssembly(typeof(CartController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Ordering.Api.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Ordering.Infrastructure",
                "Kursora.Ordering.Domain")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingApplicationServices_ShouldEndWithService()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Ordering.Application.Services")
            .Should()
            .HaveNameEndingWith("Service")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingRepositories_ShouldEndWithRepository()
    {
        var architectureCheck = Types.InAssembly(typeof(OrderingDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Ordering.Infrastructure.Repositories")
            .Should()
            .HaveNameMatching(@"Repository(`\d+)?$")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingConsumers_ShouldEndWithConsumer()
    {
        var architectureCheck = Types.InAssembly(typeof(OrderingDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Ordering.Infrastructure.Messaging.Consumers")
            .Should()
            .HaveNameEndingWith("Consumer")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingEntityImplementations_ShouldResideIn_DomainEntitiesNamespace()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .That()
            .ImplementInterface(typeof(IEntity))
            .Should()
            .ResideInNamespace("Kursora.Ordering.Domain.Entities")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void OrderingAssemblies_ShouldNotDependOn_OtherServiceAssemblies()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog",
                "Kursora.Identity",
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
