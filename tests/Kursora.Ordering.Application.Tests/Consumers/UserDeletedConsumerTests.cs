using FluentAssertions;
using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Ordering.Application.Interfaces.Services;
using Kursora.Ordering.Infrastructure.Messaging.Consumers;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kursora.Ordering.Application.Tests.Consumers;

public class UserDeletedConsumerTests
{
    [Fact]
    public async Task Consume_ShouldCallRemoveForUserAsync_WhenUserDeletedReceived()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var cartService = new Mock<ICartService>();
        cartService
            .Setup(service => service.RemoveForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.Success, "Cart removed for user."));

        await using var provider = new ServiceCollection()
            .AddSingleton(cartService.Object)
            .AddMassTransitTestHarness(configurator =>
            {
                configurator.AddConsumer<UserDeletedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        // Act
        await harness.Bus.Publish(new UserDeleted(userId));

        // Assert
        (await harness.Consumed.Any<UserDeleted>()).Should().BeTrue();
        cartService.Verify(service => service.RemoveForUserAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Consume_ShouldThrowMessageProcessingException_WhenServiceUnavailable()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var cartService = new Mock<ICartService>();
        cartService
            .Setup(service => service.RemoveForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.ServiceUnavailable, "Temporary failure."));

        var consumer = new UserDeletedConsumer(cartService.Object);
        var consumeContext = new Mock<ConsumeContext<UserDeleted>>();
        consumeContext.SetupGet(context => context.Message).Returns(new UserDeleted(userId));
        consumeContext.SetupGet(context => context.CancellationToken).Returns(CancellationToken.None);

        // Act
        var consumeAction = async () => await consumer.Consume(consumeContext.Object);

        // Assert
        await consumeAction.Should().ThrowAsync<MessageProcessingException>();
    }
}
