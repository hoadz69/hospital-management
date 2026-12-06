using System.Net.Http.Json;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.PatientAuth;
using Microsoft.Extensions.Logging;

namespace IdentityService.Infrastructure.PatientAuth;

/// <summary>
/// HTTP client gọi Customer Service `POST /api/tenants/{tenantId}/patients/resolve-for-account` để liên kết `patient_id`.
/// </summary>
public sealed class HttpCustomerPatientLinker : ICustomerPatientLinker
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpCustomerPatientLinker> _logger;

    public HttpCustomerPatientLinker(
        HttpClient httpClient,
        ILogger<HttpCustomerPatientLinker> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Guid?> ResolvePatientIdAsync(
        Guid tenantId,
        string fullName,
        string email,
        string? phone,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"/api/tenants/{tenantId:D}/patients/resolve-for-account")
            {
                Content = JsonContent.Create(new ResolvePatientForAccountRequest(fullName, email, phone))
            };
            request.Headers.TryAddWithoutValidation("X-Tenant-Id", tenantId.ToString("D"));

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Customer Service resolve-for-account returned status {StatusCode} for tenant {TenantId}.",
                    (int)response.StatusCode,
                    tenantId);
                return null;
            }

            var payload = await response.Content.ReadFromJsonAsync<ResolvePatientForAccountResponse>(cancellationToken);
            return payload is { PatientId: var id } && id != Guid.Empty ? id : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(
                ex,
                "Customer Service resolve-for-account request failed for tenant {TenantId}.",
                tenantId);
            return null;
        }
    }
}
