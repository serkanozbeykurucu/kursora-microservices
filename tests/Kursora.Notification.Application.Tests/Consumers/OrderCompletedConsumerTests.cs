using FluentAssertions;
using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Notification.Application.Interfaces.Services;
using Kursora.Notification.Infrastructure.Messaging.Consumers;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kursora.Notification.Application.Tests.Consumers;

public class OrderCompletedConsumerTests
{
    [Fact]
    public async Task Consume_ShouldCallDispatch_WhenOrderCompletedReceived()
    {
        // Arrange
        var message = CreateMessage();
        var dispatchService = new Mock<INotificationDispatchService>();
        dispatchService
            .Setup(service => service.DispatchOrderCompletedAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.Success, "Notification dispatched."));

        await using var provider = new ServiceCollection()
            .AddSingleton(dispatchService.Object)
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
        dispatchService.Verify(
            service => service.DispatchOrderCompletedAsync(It.IsAny<OrderCompleted>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consume_ShouldThrowMessageProcessingException_WhenServiceUnavailable()
    {
        // Arrange
        var message = CreateMessage();
        var dispatchService = new Mock<INotificationDispatchService>();
        dispatchService
            .Setup(service => service.DispatchOrderCompletedAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.ServiceUnavailable, "Email delivery is temporarily unavailable."));

        var consumer = new OrderCompletedConsumer(dispatchService.Object);
        var consumeContext = new Mock<ConsumeContext<OrderCompleted>>();
        consumeContext.SetupGet(context => context.Message).Returns(message);
        consumeContext.SetupGet(context => context.CancellationToken).Returns(CancellationToken.None);

        // Act
        var consumeAction = async () => await consumer.Consume(consumeContext.Object);

        // Assert
        await consumeAction.Should().ThrowAsync<MessageProcessingException>();
    }

    private static OrderCompleted CreateMessage()
    {
        return new OrderCompleted(
            Guid.CreateVersion7(),
            "KRS-2026-000001",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Student",
            new List<OrderCompletedItem>
            {
                new(Guid.CreateVersion7(), "C# Basics", 99m, Guid.CreateVersion7())
            },
            99m);
    }
}
