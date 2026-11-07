using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Interfaces.Services;
using MassTransit;

namespace Kursora.Review.Infrastructure.Messaging.Consumers;

public class OrderCompletedConsumer : IConsumer<OrderCompleted>
{
    private readonly IEnrollmentRecordService _enrollmentRecordService;

    public OrderCompletedConsumer(IEnrollmentRecordService enrollmentRecordService)
    {
        _enrollmentRecordService = enrollmentRecordService;
    }

    public async Task Consume(ConsumeContext<OrderCompleted> context)
    {
        var response = await _enrollmentRecordService.AddFromOrderAsync(context.Message, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
