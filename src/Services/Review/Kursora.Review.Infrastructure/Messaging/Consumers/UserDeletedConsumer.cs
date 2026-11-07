using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Interfaces.Services;
using MassTransit;

namespace Kursora.Review.Infrastructure.Messaging.Consumers;

public class UserDeletedConsumer : IConsumer<UserDeleted>
{
    private readonly IReviewService _reviewService;

    public UserDeletedConsumer(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    public async Task Consume(ConsumeContext<UserDeleted> context)
    {
        var response = await _reviewService.AnonymizeAuthorAsync(context.Message.UserId, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
