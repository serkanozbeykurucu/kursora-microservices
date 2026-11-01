using System.Net.Http.Json;
using Kursora.Core.Responses;
using Kursora.Ordering.Application.Constants;
using Kursora.Ordering.Application.Dtos.CatalogDtos;
using Kursora.Ordering.Application.Interfaces.Infrastructure;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Kursora.Ordering.Infrastructure.Clients;

public class CatalogClient : ICatalogClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogClient> _logger;

    public CatalogClient(HttpClient httpClient, ILogger<CatalogClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IServiceResponse> LookupCoursesAsync(List<Guid> courseIds, CancellationToken cancellationToken = default)
    {
        try
        {
            using var httpResponse = await _httpClient.PostAsJsonAsync(CatalogRoutes.CourseLookup, new { courseIds }, cancellationToken);

            if ((int)httpResponse.StatusCode >= 500 || httpResponse.StatusCode == System.Net.HttpStatusCode.RequestTimeout)
            {
                _logger.LogWarning("Catalog lookup returned {StatusCode} for {CourseCount} courses", (int)httpResponse.StatusCode, courseIds.Count);
                return new Response(ResponseCode.ServiceUnavailable, "Course catalog is temporarily unavailable.");
            }

            var body = await httpResponse.Content.ReadFromJsonAsync<Response<List<CourseLookupDto>>>(cancellationToken);
            if (body is null)
            {
                return new Response(ResponseCode.ServiceUnavailable, "Course catalog returned no data.");
            }

            return body;
        }
        catch (Exception ex) when (ex is HttpRequestException or BrokenCircuitException or TimeoutRejectedException)
        {
            _logger.LogWarning(ex, "Catalog lookup failed for {CourseCount} courses", courseIds.Count);
            return new Response(ResponseCode.ServiceUnavailable, "Course catalog is temporarily unavailable.");
        }
    }
}
