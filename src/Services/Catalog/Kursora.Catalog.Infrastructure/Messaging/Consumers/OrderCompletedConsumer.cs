using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using MassTransit;

namespace Kursora.Catalog.Infrastructure.Messaging.Consumers;

public class OrderCompletedConsumer : IConsumer<OrderCompleted>
{
    private readonly ICourseStatisticsService _courseStatisticsService;

    public OrderCompletedConsumer(ICourseStatisticsService courseStatisticsService)
    {
        _courseStatisticsService = courseStatisticsService;
    }

    public async Task Consume(ConsumeContext<OrderCompleted> context)
    {
        var response = await _courseStatisticsService.IncrementEnrollmentsAsync(context.Message, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
