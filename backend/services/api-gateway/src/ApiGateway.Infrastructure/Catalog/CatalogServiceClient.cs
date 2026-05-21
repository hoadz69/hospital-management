using System.Net.Http.Headers;
using ApiGateway.Application.Catalog;

namespace ApiGateway.Infrastructure.Catalog;

/// <summary>
/// HTTP client forward-only tu API Gateway sang CatalogService.
/// Khong xu ly business logic, chi relay request/response.
/// </summary>
public sealed class CatalogServiceClient : ICatalogServiceClient
{
    private readonly HttpClient _httpClient;

    public CatalogServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> ListServicesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetServiceAsync(Guid tenantId, Guid serviceId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/services/{serviceId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreateServiceAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/catalog/services");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdateServiceAsync(Guid tenantId, Guid serviceId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/services/{serviceId}");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> ListStaffAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/staff");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetStaffAsync(Guid tenantId, Guid staffId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/catalog/staff/{staffId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreateStaffAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/catalog/staff");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdateStaffAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdateStaffScheduleAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/catalog/staff/{staffId}/schedule");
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
}
