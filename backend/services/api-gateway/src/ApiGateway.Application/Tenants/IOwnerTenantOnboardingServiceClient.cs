using ClinicSaaS.Contracts.Tenancy;

namespace ApiGateway.Application.Tenants;

/// <summary>
/// Port HTTP client để API Gateway forward Owner onboarding operation-intent requests sang Tenant Service.
/// </summary>
public interface IOwnerTenantOnboardingServiceClient
{
    /// <summary>
    /// Forward POST onboarding operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin tao operation.</param>
    /// <param name="operationType">Loai operation: template-apply, logo-upload, custom-domain, admin-invite.</param>
    /// <param name="request">Payload operation-intent.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu Tenant Service.</returns>
    Task<HttpResponseMessage> CreateOnboardingOperationAsync(
        Guid tenantId,
        string operationType,
        TenantOnboardingOperationRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sach onboarding operation-intent cua mot tenant.
    /// </summary>
    /// <param name="tenantId">Tenant ma Owner Admin dang xem operation.</param>
    /// <param name="ownerRole">Role Owner tu request header.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu Tenant Service.</returns>
    Task<HttpResponseMessage> ListOnboardingOperationsAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);
}
