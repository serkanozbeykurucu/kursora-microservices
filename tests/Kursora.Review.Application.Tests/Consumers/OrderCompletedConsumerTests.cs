using FluentAssertions;
using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Interfaces.Services;
using Kursora.Review.Infrastructure.Messaging.Consumers;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kursora.Review.Application.Tests.Consumers;

public class OrderCompletedConsumerTests
{
    [Fact]
    public async Task Consume_ShouldCallAddFromOrderAsync_WhenOrderCompletedReceived()
    {
        // Arrange
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000200",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>
            {
                new(Guid.CreateVersion7(), "Course", 49m, Guid.CreateVersion7())
            },
            49m);

        var enrollmentRecordService = new Mock<IEnrollmentRecordService>();
        enrollmentRecordService
            .Setup(service => service.AddFromOrderAsync(It.IsAny<OrderCompleted>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.Success, "Enrollment records added."));

        await using var provider = new ServiceCollection()
            .AddSingleton(enrollmentRecordService.Object)
            .AddMassTransitTestHarness(configurator =>
            {
                configurator.AddConsumer<OrderCompletedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.Consumed.Any<OrderCompleted>()).Should().BeTrue();
        enrollmentRecordService.Verify(
            service => service.AddFromOrderAsync(It.IsAny<OrderCompleted>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consume_ShouldThrowMessageProcessingException_WhenServiceUnavailable()
    {
        // Arrange
        var message = new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000201",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>(),
            0m);

        var enrollmentRecordService = new Mock<IEnrollmentRecordService>();
        enrollmentRecordService
            .Setup(service => service.AddFromOrderAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.ServiceUnavailable, "Temporary failure."));

        var consumer = new OrderCompletedConsumer(enrollmentRecordService.Object);
        var consumeContext = new Mock<ConsumeContext<OrderCompleted>>();
        consumeContext.SetupGet(context => context.Message).Returns(message);
        consumeContext.SetupGet(context => context.CancellationToken).Returns(CancellationToken.None);

        // Act
        var consumeAction = async () => await consumer.Consume(consumeContext.Object);

        // Assert
        await consumeAction.Should().ThrowAsync<MessageProcessingException>();
    }
}
