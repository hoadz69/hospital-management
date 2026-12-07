using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Domains;

namespace DomainService.Application.Domains;

/// <summary>
/// Handler Application trả contract/stub cho Domain Service Wave A, chưa ghi PostgreSQL/Redis.
/// </summary>
public sealed class DomainContractStubHandler
{
    private readonly ITenantContextAccessor _tenantContextAccessor;
    private readonly ITenantDomainResolverClient _tenantDomainResolverClient;
    private readonly ITenantDomainManagementClient _tenantDomainManagementClient;

    /// <summary>
    /// Khoi tao handler voi tenant context va client resolve domain persisted.
    /// </summary>
    /// <param name="tenantContextAccessor">Accessor chua tenant context cho route tenant-scoped.</param>
    /// <param name="tenantDomainResolverClient">Client goi Tenant Service de resolve public domain.</param>
    public DomainContractStubHandler(
        ITenantContextAccessor tenantContextAccessor,
        ITenantDomainResolverClient tenantDomainResolverClient,
        ITenantDomainManagementClient tenantDomainManagementClient)
    {
        _tenantContextAccessor = tenantContextAccessor;
        _tenantDomainResolverClient = tenantDomainResolverClient;
        _tenantDomainManagementClient = tenantDomainManagementClient;
    }

    /// <summary>
    /// Khoi tao handler khi cung mot client thuc hien ca resolver public va domain management.
    /// </summary>
    /// <param name="tenantContextAccessor">Accessor chua tenant context cho route tenant-scoped.</param>
    /// <param name="tenantDomainClient">Client goi Tenant Service domain registry.</param>
    public DomainContractStubHandler(
        ITenantContextAccessor tenantContextAccessor,
        ITenantDomainManagementClient tenantDomainClient)
        : this(tenantContextAccessor, (ITenantDomainResolverClient)tenantDomainClient, tenantDomainClient)
    {
    }

    /// <summary>
    /// Trả danh sách domain dummy của tenant sau khi kiểm tra tenant context.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <returns>Kết quả chứa danh sách domain stub hoặc lỗi tenant mismatch.</returns>
    public async Task<Result<DomainListResponse>> ListDomainsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        return scopeError is not null
            ? Result<DomainListResponse>.Failure(scopeError)
            : await _tenantDomainManagementClient.ListDomainsAsync(tenantId, cancellationToken);
    }

    /// <summary>
    /// Resolve public domain/subdomain sang tenant bang Tenant Service domain registry.
    /// </summary>
    /// <param name="domainName">Domain hoac host public can resolve.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Tenant duoc resolve tu registry hoac loi validation/not found/forbidden.</returns>
    public async Task<Result<ResolveDomainResponse>> ResolveDomainAsync(
        string? domainName,
        CancellationToken cancellationToken)
    {
        var normalized = NormalizePublicDomain(domainName);
        if (normalized is null)
        {
            return Result<ResolveDomainResponse>.Failure(DomainContractErrors.Validation("domain", "Domain must be a valid host name."));
        }

        return await _tenantDomainResolverClient.ResolveDomainAsync(normalized, cancellationToken);
    }

    /// <summary>
    /// Trả chi tiết domain dummy để FE ghép màn hình domain detail.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="domainId">Domain cần lấy chi tiết.</param>
    /// <returns>Kết quả chứa domain stub hoặc lỗi validation/not found.</returns>
    public async Task<Result<DomainResponse>> GetDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<DomainResponse>.Failure(scopeError);
        }

        if (domainId == Guid.Empty)
        {
            return Result<DomainResponse>.Failure(DomainContractErrors.NotFound);
        }

        return await _tenantDomainManagementClient.GetDomainAsync(tenantId, domainId, cancellationToken);
    }

    /// <summary>
    /// Tạo response đăng ký domain dummy, bao gồm conflict path cho domain đã bị chiếm.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="request">Payload đăng ký domain từ API.</param>
    /// <returns>Kết quả chứa domain vừa đăng ký dummy hoặc lỗi validation/conflict.</returns>
    public async Task<Result<DomainResponse>> RegisterDomainAsync(
        Guid tenantId,
        RegisterDomainRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<DomainResponse>.Failure(scopeError);
        }

        if (string.IsNullOrWhiteSpace(request.DomainName))
        {
            return Result<DomainResponse>.Failure(DomainContractErrors.Validation("domainName", "Domain name is required."));
        }

        return await _tenantDomainManagementClient.RegisterDomainAsync(tenantId, request, cancellationToken);
    }

    /// <summary>
    /// Trả trạng thái verify DNS dummy, chưa chạy background worker hoặc ACME.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="domainId">Domain cần verify.</param>
    /// <returns>Kết quả chứa trạng thái verify dummy.</returns>
    public async Task<Result<DomainVerificationResponse>> VerifyDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<DomainVerificationResponse>.Failure(scopeError);
        }

        if (domainId == Guid.Empty)
        {
            return Result<DomainVerificationResponse>.Failure(DomainContractErrors.NotFound);
        }

        return await _tenantDomainManagementClient.VerifyDomainAsync(tenantId, domainId, cancellationToken);
    }

    /// <summary>
    /// Trả trạng thái publish dummy cho website tenant.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <returns>Kết quả chứa publish status dummy.</returns>
    public async Task<Result<DomainPublishResponse>> PublishAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        return scopeError is not null
            ? Result<DomainPublishResponse>.Failure(scopeError)
            : await _tenantDomainManagementClient.PublishAsync(tenantId, cancellationToken);
    }

    private Error? ValidateTenantScope(Guid tenantId)
    {
        return string.Equals(
            _tenantContextAccessor.Current.TenantId,
            tenantId.ToString(),
            StringComparison.OrdinalIgnoreCase)
            ? null
            : DomainContractErrors.TenantMismatch;
    }

    private static string? NormalizePublicDomain(string? domainName)
    {
        if (string.IsNullOrWhiteSpace(domainName))
        {
            return null;
        }

        var normalized = domainName.Trim().ToLowerInvariant();
        if (normalized.Length == 0
            || normalized.Contains('/', StringComparison.Ordinal)
            || normalized.Contains('\\', StringComparison.Ordinal)
            || normalized.Any(char.IsWhiteSpace))
        {
            return null;
        }

        // Hỗ trợ `window.location.host` có kèm port (ví dụ `thucphamthuytrang.site:39173`) nhưng vẫn chặn scheme/port sai.
        var colonIndex = normalized.IndexOf(':');
        if (colonIndex >= 0)
        {
            if (normalized.IndexOf(':', colonIndex + 1) >= 0)
            {
                return null;
            }

            var portPart = normalized[(colonIndex + 1)..];
            if (portPart.Length == 0
                || !portPart.All(char.IsAsciiDigit)
                || !int.TryParse(portPart, out var port)
                || port is < 1 or > 65535)
            {
                return null;
            }

            normalized = normalized[..colonIndex];
        }

        normalized = normalized.TrimEnd('.');
        return normalized.Length == 0 ? null : normalized;
    }
}
