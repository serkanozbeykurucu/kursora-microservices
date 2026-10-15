using FluentAssertions;
using Kursora.Api.Common.Filters;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using NetArchTest.Rules;

namespace Kursora.ArchitectureTests;

public class BuildingBlockRulesTests
{
    [Fact]
    public void KursoraCore_ShouldNotDependOn_AnyKursoraAssembly()
    {
        var architectureCheck = Types.InAssembly(typeof(IServiceResponse).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.EventBus.Messages",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void KursoraEventBusMessages_ShouldNotDependOn_AnyKursoraAssembly()
    {
        var architectureCheck = Types.InAssembly(typeof(IntegrationBaseEvent).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.Core",
                "Kursora.Api.Common")
            .GetResult();

        architectureCheck.IsSuccessful.Should().BeTrue(FormatFailures(architectureCheck));
    }

    [Fact]
    public void KursoraApiCommon_ShouldOnlyDependOn_KursoraCore_AmongKursoraAssemblies()
    {
        var architectureCheck = Types.InAssembly(typeof(ResponseCodeStatusFilter).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Kursora.EventBus.Messages",
                "Kursora.Identity",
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
