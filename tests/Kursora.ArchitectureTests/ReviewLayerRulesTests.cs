using System.Reflection;
using FluentAssertions;
using Kursora.Review.Api.Controllers;
using Kursora.Review.Application.Extensions;
using Kursora.Review.Domain.Abstract;
using Kursora.Review.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class ReviewLayerRulesTests
{
    private static readonly List<Assembly> ServiceAssemblies = new()
    {
        typeof(IEntity).Assembly,
        typeof(ApplicationServiceRegistration).Assembly,
        typeof(ReviewDbContext).Assembly,
        typeof(ReviewsController).Assembly
    };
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

    [Fact]
    public void ReviewControllers_ShouldEndWithController_AndInheritControllerBase()
    {
        var architectureCheck = Types.InAssembly(typeof(ReviewsController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Review.Api.Controllers")
            .Should()
            .HaveNameEndingWith("Controller")
            .And()
            .Inherit(typeof(ControllerBase))
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewControllers_ShouldNotDependOn_InfrastructureOrDomain()
    {
        var architectureCheck = Types.InAssembly(typeof(ReviewsController).Assembly)
            .That()
            .ResideInNamespace("Kursora.Review.Api.Controllers")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Review.Infrastructure",
                "Kursora.Review.Domain")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewApplicationServices_ShouldEndWithService()
    {
        var architectureCheck = Types.InAssembly(typeof(ApplicationServiceRegistration).Assembly)
            .That()
            .ResideInNamespace("Kursora.Review.Application.Services")
            .Should()
            .HaveNameEndingWith("Service")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewRepositories_ShouldEndWithRepository()
    {
        var architectureCheck = Types.InAssembly(typeof(ReviewDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Review.Infrastructure.Repositories")
            .Should()
            .HaveNameMatching(@"Repository(`\d+)?$")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewConsumers_ShouldEndWithConsumer()
    {
        var architectureCheck = Types.InAssembly(typeof(ReviewDbContext).Assembly)
            .That()
            .ResideInNamespace("Kursora.Review.Infrastructure.Messaging.Consumers")
            .Should()
            .HaveNameEndingWith("Consumer")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewEntityImplementations_ShouldResideIn_DomainEntitiesNamespace()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .That()
            .ImplementInterface(typeof(IEntity))
            .Should()
            .ResideInNamespace("Kursora.Review.Domain.Entities")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void ReviewAssemblies_ShouldNotDependOn_OtherServiceAssemblies()
    {
        var architectureCheck = Types.InAssemblies(ServiceAssemblies)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Catalog",
                "Kursora.Identity",
                "Kursora.Ordering",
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
