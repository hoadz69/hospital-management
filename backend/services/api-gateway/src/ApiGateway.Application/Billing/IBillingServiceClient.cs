namespace ApiGateway.Application.Billing;

/// <summary>
/// Port HTTP client de API Gateway forward Owner billing requests sang BillingService.
/// </summary>
public interface IBillingServiceClient
{
    /// <summary>
    /// Forward GET billing detail read-only cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem billing.</param>
    /// <param name="ownerRole">Role Owner tu request header de Billing Service enforce cross-tenant scope.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu BillingService.</returns>
    Task<HttpResponseMessage> GetTenantBillingAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);
}
