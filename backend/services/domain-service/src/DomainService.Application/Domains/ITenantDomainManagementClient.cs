using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;

namespace DomainService.Application.Domains;

/// <summary>
/// Port de Domain Service uy quyen thao tac domain tenant-scoped sang Tenant Service.
/// </summary>
public interface ITenantDomainManagementClient
{
    /// <summary>
    /// Doc danh sach domain da persist cua tenant.
    /// </summary>
    /// <param name="tenantId">Tenant so huu danh sach domain.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach domain persisted hoac loi upstream/domain.</returns>
    Task<Result<DomainListResponse>> ListDomainsAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// Doc mot domain persisted theo tenant va id.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can doc.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Domain persisted hoac loi not found/upstream.</returns>
    Task<Result<DomainResponse>> GetDomainAsync(Guid tenantId, Guid domainId, CancellationToken cancellationToken);

    /// <summary>
    /// Dang ky domain moi vao registry do Tenant Service so huu.
    /// </summary>
    /// <param name="tenantId">Tenant dang dang ky domain.</param>
    /// <param name="request">Payload domain tu API Domain Service.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Domain persisted vua tao hoac loi validation/conflict/upstream.</returns>
    Task<Result<DomainResponse>> RegisterDomainAsync(
        Guid tenantId,
        RegisterDomainRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Yeu cau Tenant Service cap nhat/truy van state verify DNS cho domain.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can verify.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Trang thai verify persisted hoac loi domain.</returns>
    Task<Result<DomainVerificationResponse>> VerifyDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Publish website tenant theo primary domain persisted.
    /// </summary>
    /// <param name="tenantId">Tenant can publish website.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Trang thai publish dua tren domain persisted.</returns>
    Task<Result<DomainPublishResponse>> PublishAsync(Guid tenantId, CancellationToken cancellationToken);
}
