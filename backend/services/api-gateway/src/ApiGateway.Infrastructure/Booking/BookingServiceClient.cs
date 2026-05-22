using System.Net.Http.Headers;
using ApiGateway.Application.Booking;

namespace ApiGateway.Infrastructure.Booking;

/// <summary>
/// HTTP client forward-only tu API Gateway sang BookingService.
/// </summary>
public sealed class BookingServiceClient : IBookingServiceClient
{
    private readonly HttpClient _httpClient;

    public BookingServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> ListAppointmentsAsync(Guid tenantId, string? date, string? from, string? to, string? correlationId, CancellationToken cancellationToken)
    {
        var query = BuildListAppointmentsQuery(date, from, to);
        var url = $"/api/tenants/{tenantId}/appointments{query}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetAppointmentAsync(Guid tenantId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/{appointmentId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreateAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/appointments");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdateAppointmentStatusAsync(Guid tenantId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/tenants/{tenantId}/appointments/{appointmentId}/status");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static void AddHeaders(HttpRequestMessage request, Guid tenantId, string? correlationId)
    {
        request.Headers.TryAddWithoutValidation("X-Tenant-Id", tenantId.ToString());
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
    }

    private static string BuildListAppointmentsQuery(string? date, string? from, string? to)
    {
        var values = new List<string>();
        AddQueryValue(values, "date", date);
        AddQueryValue(values, "from", from);
        AddQueryValue(values, "to", to);
        return values.Count == 0 ? string.Empty : $"?{string.Join("&", values)}";
    }

    private static void AddQueryValue(ICollection<string> values, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values.Add($"{name}={Uri.EscapeDataString(value)}");
        }
    }
}
