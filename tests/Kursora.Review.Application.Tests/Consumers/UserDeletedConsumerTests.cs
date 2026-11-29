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

public class UserDeletedConsumerTests
{
    [Fact]
    public async Task Consume_ShouldCallAnonymizeAuthorAsync_WhenUserDeletedReceived()
    {
        // Arrange
        var message = new UserDeleted(Guid.CreateVersion7());
        var reviewService = new Mock<IReviewService>();
        reviewService
            .Setup(service => service.AnonymizeAuthorAsync(message.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(ResponseCode.Success, "Review authors anonymized."));

        await using var provider = new ServiceCollection()
            .AddSingleton(reviewService.Object)
            .AddMassTransitTestHarness(configurator =>
            {
                configurator.AddConsumer<UserDeletedConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.Consumed.Any<UserDeleted>()).Should().BeTrue();
        reviewService.Verify(
            service => service.AnonymizeAuthorAsync(message.UserId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(ResponseCode.Fail)]
    [InlineData(ResponseCode.ServiceUnavailable)]
    public async Task Consume_ShouldThrowMessageProcessingException_WhenServiceFails(ResponseCode failureCode)
    {
        // Arrange
        var message = new UserDeleted(Guid.CreateVersion7());
        var reviewService = new Mock<IReviewService>();
        reviewService
            .Setup(service => service.AnonymizeAuthorAsync(message.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kursora.Core.Responses.Response(failureCode, "Temporary failure."));

        var consumer = new UserDeletedConsumer(reviewService.Object);
        var consumeContext = new Mock<ConsumeContext<UserDeleted>>();
        consumeContext.SetupGet(context => context.Message).Returns(message);
        consumeContext.SetupGet(context => context.CancellationToken).Returns(CancellationToken.None);

        // Act
        var consumeAction = async () => await consumer.Consume(consumeContext.Object);

        // Assert
        await consumeAction.Should().ThrowAsync<MessageProcessingException>();
    }
}
