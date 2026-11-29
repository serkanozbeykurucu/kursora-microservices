using System.Reflection;
using FluentAssertions;
using Kursora.Notification.Api.Controllers;
using Kursora.Notification.Application.Extensions;
using Kursora.Notification.Domain.Abstract;
using Kursora.Notification.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class NotificationLayerRulesTests
{
    private static readonly List<Assembly> ServiceAssemblies = new()
    {
        typeof(IEntity).Assembly,
        typeof(ApplicationServiceRegistration).Assembly,
        typeof(NotificationDbContext).Assembly,
        typeof(NotificationsController).Assembly
    };
    [Fact]
    public void NotificationDomain_ShouldNotDependOn_AnyKursoraAssembly()
    {
        var architectureCheck = Types.InAssembly(typeof(IEntity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Notification.Application",
                "Kursora.Notification.Infrastructure",
                "Kursora.Notification.Api",
                "Kursora.Core",
                "Kursora.EventBus.Messages",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationApplication_ShouldNotDependOn_InfrastructureApiOrForbiddenPackages()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Notification.Infrastructure",
                "Kursora.Notification.Api",
                "Kursora.Api.Common",
                "MassTransit",
                "Npgsql",
                "System.Net.Http")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationInfrastructure_ShouldNotDependOn_Api()
    {
        var architectureCheck = Types.InAssembly(typeof(NotificationDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("Kursora.Notification.Api")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationApplicationServices_ShouldNotDependOn_DbContext()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Notification.Application.Services")
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore.DbContext")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationControllers_ShouldEndWithController_AndInheritControllerBase()
    {
        var architectureCheck = Types.InAssembly(typeof(NotificationsController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Notification.Api.Controllers")
            .Should()
            .HaveNameEndingWith("Controller")
            .And()
            .Inherit(typeof(ControllerBase))
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationControllers_ShouldNotDependOn_InfrastructureOrDomain()
    {
        var architectureCheck = Types.InAssembly(typeof(NotificationsController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Notification.Api.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Notification.Infrastructure",
                "Kursora.Notification.Domain")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationApplicationServices_ShouldEndWithService()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Notification.Application.Services")
            .Should()
            .HaveNameEndingWith("Service")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationRepositories_ShouldEndWithRepository()
    {
        var architectureCheck = Types.InAssembly(typeof(NotificationDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Notification.Infrastructure.Repositories")
            .Should()
            .HaveNameMatching(@"Repository(`\d+)?$")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationConsumers_ShouldEndWithConsumer()
    {
        var architectureCheck = Types.InAssembly(typeof(NotificationDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Notification.Infrastructure.Messaging.Consumers")
            .Should()
            .HaveNameEndingWith("Consumer")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationEntityImplementations_ShouldResideIn_DomainEntitiesNamespace()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .That()
            .ImplementInterface(typeof(IEntity))
            .Should()
            .ResideInNamespace("Kursora.Notification.Domain.Entities")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void NotificationAssemblies_ShouldNotDependOn_OtherServiceAssemblies()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog",
                "Kursora.Identity",
                "Kursora.Ordering",
                "Kursora.Review",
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
