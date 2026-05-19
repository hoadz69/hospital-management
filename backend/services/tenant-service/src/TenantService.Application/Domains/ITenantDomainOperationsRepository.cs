using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;

namespace TenantService.Application.Domains;

/// <summary>
/// Port persistence cho Domain DNS/SSL state trong Tenant Service.
/// </summary>
public interface ITenantDomainOperationsRepository
{
    /// <summary>
    /// Kiem tra tenant co ton tai truoc khi tra domain list rong hoac loi 404.
    /// </summary>
    /// <param name="tenantId">Tenant can kiem tra.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>True neu tenant ton tai trong PostgreSQL.</returns>
    Task<bool> TenantExistsAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// Liet ke domain DNS/SSL state cua tenant.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>Danh sach domain state theo tenant.</returns>
    Task<IReadOnlyList<DomainDnsSslStateResponse>> ListDomainsAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc mot domain DNS/SSL state theo tenant va domain id.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can doc.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>Domain state neu tim thay; null neu tenant/domain khong khop.</returns>
    Task<DomainDnsSslStateResponse?> GetDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tang retry count va cap nhat moc DNS retry cho domain.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can retry DNS.</param>
    /// <param name="now">Thoi diem retry theo UTC.</param>
    /// <param name="nextRetryAt">Thoi diem he thong du kien check lai.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>Domain state moi neu cap nhat thanh cong; null neu tenant/domain khong khop.</returns>
    Task<DomainDnsSslStateResponse?> RetryDnsAsync(
        Guid tenantId,
        Guid domainId,
        DateTimeOffset now,
        DateTimeOffset nextRetryAt,
        CancellationToken cancellationToken);

    /// <summary>
    /// Dang ky domain moi vao registry cua tenant.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain moi.</param>
    /// <param name="request">Payload domain da duoc Application validate va chuan hoa type.</param>
    /// <param name="now">Thoi diem tao domain theo UTC.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>Domain moi neu tao thanh cong, hoac loi conflict neu domain trung.</returns>
    Task<Result<DomainResponse>> RegisterDomainAsync(
        Guid tenantId,
        RegisterDomainRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>
    /// Doc primary domain persisted de publish website tenant.
    /// </summary>
    /// <param name="tenantId">Tenant can publish website.</param>
    /// <param name="now">Thoi diem publish theo UTC.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>Publish response neu co domain, null neu tenant/domain khong ton tai.</returns>
    Task<DomainPublishResponse?> PublishAsync(
        Guid tenantId,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>
    /// Resolve domain public da chuan hoa sang tenant va trang thai domain/tenant hien tai.
    /// </summary>
    /// <param name="normalizedDomainName">Domain lookup da trim, bo dau cham cuoi va lower-case.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O.</param>
    /// <returns>Thong tin domain neu tim thay; null neu domain chua dang ky.</returns>
    Task<PublicDomainResolution?> ResolvePublicDomainAsync(
        string normalizedDomainName,
        CancellationToken cancellationToken);
}

/// <summary>
/// Snapshot persistence toi thieu de Tenant Service quyet dinh public domain co duoc resolve hay khong.
/// </summary>
/// <param name="TenantId">Tenant dang so huu domain.</param>
/// <param name="TenantStatus">Trang thai lifecycle cua tenant trong platform.</param>
/// <param name="DomainStatus">Trang thai domain trong `platform.tenant_domains`.</param>
/// <param name="DnsStatus">Trang thai DNS persisted neu da co cot DNS/SSL operational state.</param>
/// <param name="DomainName">Domain hien thi da luu trong registry.</param>
/// <param name="NormalizedDomainName">Domain lookup da chuan hoa.</param>
/// <param name="IsPrimary">Cho biet domain nay co la public domain chinh cua tenant khong.</param>
public sealed record PublicDomainResolution(
    Guid TenantId,
    string TenantStatus,
    string DomainStatus,
    string? DnsStatus,
    string DomainName,
    string NormalizedDomainName,
    bool IsPrimary);
