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

public class OrderPaymentFailedConsumerTests
{
    [Fact]
    public async Task Consume_ShouldCallDispatch_WhenOrderPaymentFailedReceived()
    {
        // Arrange
        var message = CreateMessage();
        var dispatchService = new Mock<INotificationDispatchService>();
        dispatchService
            .Setup(service => service.DispatchOrderPaymentFailedAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.Success, "Notification dispatched."));

        await using var provider = new ServiceCollection()
            .AddSingleton(dispatchService.Object)
            .AddMassTransitTestHarness(configurator =>
            {
                configurator.AddConsumer<OrderPaymentFailedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.Consumed.Any<OrderPaymentFailed>()).Should().BeTrue();
        dispatchService.Verify(
            service => service.DispatchOrderPaymentFailedAsync(It.IsAny<OrderPaymentFailed>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consume_ShouldThrowMessageProcessingException_WhenServiceUnavailable()
    {
        // Arrange
        var message = CreateMessage();
        var dispatchService = new Mock<INotificationDispatchService>();
        dispatchService
            .Setup(service => service.DispatchOrderPaymentFailedAsync(message, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.ServiceUnavailable, "Email delivery is temporarily unavailable."));

        var consumer = new OrderPaymentFailedConsumer(dispatchService.Object);
        var consumeContext = new Mock<ConsumeContext<OrderPaymentFailed>>();
        consumeContext.SetupGet(context => context.Message).Returns(message);
        consumeContext.SetupGet(context => context.CancellationToken).Returns(CancellationToken.None);

        // Act
        var consumeAction = async () => await consumer.Consume(consumeContext.Object);

        // Assert
        await consumeAction.Should().ThrowAsync<MessageProcessingException>();
    }

    private static OrderPaymentFailed CreateMessage()
    {
        return new OrderPaymentFailed(
            Guid.CreateVersion7(),
            "KRS-2026-000002",
            Guid.CreateVersion7(),
            "student@kursora.dev",
            "Card was declined.");
    }
}
