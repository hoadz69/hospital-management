using ApiGateway.Application.Billing;

namespace ApiGateway.Infrastructure.Billing;

/// <summary>
/// HTTP client forward-only tu API Gateway sang BillingService.
/// </summary>
public sealed class BillingServiceClient : IBillingServiceClient
{
    private readonly HttpClient _httpClient;

    public BillingServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> GetTenantBillingAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/owner/tenants/{tenantId}/billing");
        if (!string.IsNullOrWhiteSpace(ownerRole))
            request.Headers.TryAddWithoutValidation("X-Owner-Role", ownerRole);
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }
}
