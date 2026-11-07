using Kursora.Catalog.Application.Interfaces.Services;
using Kursora.Core.Exceptions;
using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using MassTransit;

namespace Kursora.Catalog.Infrastructure.Messaging.Consumers;

public class CourseRatingUpdatedConsumer : IConsumer<CourseRatingUpdated>
{
    private readonly ICourseStatisticsService _courseStatisticsService;

    public CourseRatingUpdatedConsumer(ICourseStatisticsService courseStatisticsService)
    {
        _courseStatisticsService = courseStatisticsService;
    }

    public async Task Consume(ConsumeContext<CourseRatingUpdated> context)
    {
        var response = await _courseStatisticsService.ApplyRatingAsync(context.Message, context.CancellationToken);
        if (response.ResponseCode is ResponseCode.Fail or ResponseCode.ServiceUnavailable)
        {
            throw new MessageProcessingException(response.Message);
        }
    }
}
