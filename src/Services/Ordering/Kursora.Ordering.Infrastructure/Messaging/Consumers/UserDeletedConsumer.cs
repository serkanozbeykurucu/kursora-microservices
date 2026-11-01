using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Ordering.Application.Interfaces.Services;
using MassTransit;

namespace Kursora.Ordering.Infrastructure.Messaging.Consumers;

public class UserDeletedConsumer : IConsumer<UserDeleted>
{
    private readonly ICartService _cartService;

    public UserDeletedConsumer(ICartService cartService)
    {
        _cartService = cartService;
    }

    public async Task Consume(ConsumeContext<UserDeleted> context)
    {
        var response = await _cartService.RemoveForUserAsync(context.Message.UserId, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
