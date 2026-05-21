using System.Net.Http.Headers;
using ApiGateway.Application.Customer;

namespace ApiGateway.Infrastructure.Customer;

/// <summary>
/// HTTP client forward-only tu API Gateway sang CustomerService.
/// Gateway khong xu ly business logic, chi relay request/response.
/// </summary>
public sealed class CustomerServiceClient : ICustomerServiceClient
{
    private readonly HttpClient _httpClient;

    public CustomerServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> ListPatientsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetPatientAsync(Guid tenantId, Guid patientId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreatePatientAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientInsuranceAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/insurance");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientEmergencyContactAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/emergency-contact");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientMedicalBackgroundAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/medical-background");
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
