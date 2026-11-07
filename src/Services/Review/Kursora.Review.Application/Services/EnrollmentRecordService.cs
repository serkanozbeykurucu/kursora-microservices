using Kursora.Core.Responses;
using Kursora.EventBus.Messages.Events;
using Kursora.Review.Application.Interfaces.Repositories;
using Kursora.Review.Application.Interfaces.Services;
using Kursora.Review.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kursora.Review.Application.Services;

public class EnrollmentRecordService : IEnrollmentRecordService
{
    private readonly IEnrollmentRecordRepository _enrollmentRecordRepository;
    private readonly ILogger<EnrollmentRecordService> _logger;

    public EnrollmentRecordService(IEnrollmentRecordRepository enrollmentRecordRepository, ILogger<EnrollmentRecordService> logger)
    {
        _enrollmentRecordRepository = enrollmentRecordRepository;
        _logger = logger;
    }

    public async Task<IServiceResponse> AddFromOrderAsync(OrderCompleted message, CancellationToken cancellationToken = default)
    {
        var courseIds = message.Items
            .Select(item => item.CourseId)
            .Distinct()
            .ToList();

        if (courseIds.Count == 0)
        {
            return new Response(ResponseCode.Success, "No enrollment records to add.");
        }

        var existingRecords = await _enrollmentRecordRepository.GetListAsync(record => record.UserId == message.UserId && courseIds.Contains(record.CourseId), cancellationToken);

        var existingCourseIds = existingRecords.Select(record => record.CourseId).ToHashSet();

        var recordsToAdd = courseIds
            .Where(courseId => !existingCourseIds.Contains(courseId))
            .Select(courseId => new EnrollmentRecord
            {
                UserId = message.UserId,
                CourseId = courseId
            })
            .ToList();

        if (recordsToAdd.Count == 0)
        {
            return new Response(ResponseCode.Success, "Enrollment records already present.");
        }

        try
        {
            await _enrollmentRecordRepository.AddRangeAsync(recordsToAdd, cancellationToken);
        }
        catch (DbUpdateException)
        {
            _logger.LogInformation("Enrollment records already existed for order. OrderId: {OrderId} UserId: {UserId}", message.OrderId, message.UserId);

            return new Response(ResponseCode.Success, "Enrollment records already present.");
        }

        _logger.LogInformation("Enrollment records added from order. OrderId: {OrderId} UserId: {UserId} RecordCount: {RecordCount}", message.OrderId, message.UserId, recordsToAdd.Count);

        return new Response(ResponseCode.Success, "Enrollment records added.");
    }
}
