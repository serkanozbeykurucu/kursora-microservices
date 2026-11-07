using FluentAssertions;
using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Catalog.Infrastructure.Messaging.Consumers;
using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kursora.Catalog.Application.Tests.Consumers;

public class CourseRatingUpdatedConsumerTests
{
    [Fact]
    public async Task Consume_ShouldCallApplyRatingAsync_WhenCourseRatingUpdatedReceived()
    {
        // Arrange
        var message = new CourseRatingUpdated(Guid.CreateVersion7(), 4.5m, 2);
        var statisticsService = new Mock<ICourseStatisticsService>();
        statisticsService
            .Setup(service => service.ApplyRatingAsync(It.IsAny<CourseRatingUpdated>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.Success, "Course rating applied."));

        await using var provider = new ServiceCollection()
            .AddSingleton(statisticsService.Object)
            .AddMassTransitTestHarness(configurator =>
            {
                configurator.AddConsumer<CourseRatingUpdatedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.Consumed.Any<CourseRatingUpdated>()).Should().BeTrue();
        statisticsService.Verify(
            service => service.ApplyRatingAsync(It.IsAny<CourseRatingUpdated>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consume_ShouldThrowMessageProcessingException_WhenServiceUnavailable()
    {
        // Arrange
        var message = new CourseRatingUpdated(Guid.CreateVersion7(), 4.5m, 2);
        var statisticsService = new Mock<ICourseStatisticsService>();
        statisticsService
            .Setup(service => service.ApplyRatingAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.ServiceUnavailable, "Temporary failure."));

        var consumer = new CourseRatingUpdatedConsumer(statisticsService.Object);
        var consumeContext = new Mock<ConsumeContext<CourseRatingUpdated>>();
        consumeContext.SetupGet(context => context.Message).Returns(message);
        consumeContext.SetupGet(context => context.CancellationToken).Returns(CancellationToken.None);

        // Act
        var consumeAction = async () => await consumer.Consume(consumeContext.Object);

        // Assert
        await consumeAction.Should().ThrowAsync<MessageProcessingException>();
    }
}
