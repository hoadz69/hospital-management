using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;

namespace TenantService.Application.Domains;

/// <summary>
/// Use case doc va cap nhat DNS/SSL state cua tenant domain tu PostgreSQL.
/// </summary>
public sealed class TenantDomainOperationsHandler
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(2);

    private readonly ITenantDomainOperationsRepository _repository;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khoi tao handler voi repository domain operations.
    /// </summary>
    /// <param name="repository">Repository Dapper/Npgsql cho bang tenant_domains.</param>
    public TenantDomainOperationsHandler(ITenantDomainOperationsRepository repository)
        : this(repository, TimeProvider.System)
    {
    }

    /// <summary>
    /// Khoi tao handler voi clock cau hinh duoc de DNS retry co timestamp kiem thu duoc.
    /// </summary>
    /// <param name="repository">Repository Dapper/Npgsql cho bang tenant_domains.</param>
    /// <param name="timeProvider">Clock UTC dung de ghi moc retry/next retry.</param>
    public TenantDomainOperationsHandler(
        ITenantDomainOperationsRepository repository,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Liet ke domain state cua tenant sau khi validate tenant id.
    /// </summary>
    /// <param name="tenantId">Tenant can doc domain state.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Danh sach DNS/SSL state hoac loi validation/not found.</returns>
    public async Task<Result<DomainDnsSslListResponse>> ListDomainsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTenantId(tenantId);
        if (validation is not null)
        {
            return Result<DomainDnsSslListResponse>.Failure(validation);
        }

        if (!await _repository.TenantExistsAsync(tenantId, cancellationToken))
        {
            return Result<DomainDnsSslListResponse>.Failure(
                TenantDomainOperationErrors.TenantNotFound(tenantId));
        }

        var items = await _repository.ListDomainsAsync(tenantId, cancellationToken);
        return Result<DomainDnsSslListResponse>.Success(new DomainDnsSslListResponse(items));
    }

    /// <summary>
    /// Tang retry count va tra lai DNS/SSL state moi cua domain.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can retry DNS.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Domain state moi hoac loi validation/not found.</returns>
    public async Task<Result<DomainDnsSslStateResponse>> RetryDnsAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTenantAndDomainId(tenantId, domainId);
        if (validation is not null)
        {
            return Result<DomainDnsSslStateResponse>.Failure(validation);
        }

        var now = _timeProvider.GetUtcNow();
        var response = await _repository.RetryDnsAsync(
            tenantId,
            domainId,
            now,
            now.Add(RetryDelay),
            cancellationToken);

        return response is not null
            ? Result<DomainDnsSslStateResponse>.Success(response)
            : await NotFoundAsync<DomainDnsSslStateResponse>(tenantId, domainId, cancellationToken);
    }

    /// <summary>
    /// Dang ky domain moi cua tenant vao registry persisted.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="request">Payload domain can dang ky.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Domain vua tao hoac loi validation/not found/conflict.</returns>
    public async Task<Result<DomainResponse>> RegisterDomainAsync(
        Guid tenantId,
        RegisterDomainRequest request,
        CancellationToken cancellationToken)
    {
        var validation = ValidateRegisterDomain(tenantId, request);
        if (validation is not null)
        {
            return Result<DomainResponse>.Failure(validation);
        }

        if (!await _repository.TenantExistsAsync(tenantId, cancellationToken))
        {
            return Result<DomainResponse>.Failure(
                TenantDomainOperationErrors.TenantNotFound(tenantId));
        }

        var normalizedRequest = request with
        {
            DomainName = request.DomainName.Trim(),
            DomainType = NormalizeDomainType(request.DomainType)
        };

        return await _repository.RegisterDomainAsync(
            tenantId,
            normalizedRequest,
            DateTimeOffset.UtcNow,
            cancellationToken);
    }

    /// <summary>
    /// Publish website tenant bang primary domain persisted.
    /// </summary>
    /// <param name="tenantId">Tenant can publish website.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Trang thai publish hoac loi tenant/domain not found.</returns>
    public async Task<Result<DomainPublishResponse>> PublishAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTenantId(tenantId);
        if (validation is not null)
        {
            return Result<DomainPublishResponse>.Failure(validation);
        }

        var response = await _repository.PublishAsync(tenantId, DateTimeOffset.UtcNow, cancellationToken);
        return response is not null
            ? Result<DomainPublishResponse>.Success(response)
            : await NotFoundAsync<DomainPublishResponse>(tenantId, Guid.Empty, cancellationToken);
    }

    /// <summary>
    /// Doc SSL state cua domain theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can doc SSL state.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Domain DNS/SSL state hoac loi validation/not found.</returns>
    public async Task<Result<DomainDnsSslStateResponse>> GetSslStatusAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTenantAndDomainId(tenantId, domainId);
        if (validation is not null)
        {
            return Result<DomainDnsSslStateResponse>.Failure(validation);
        }

        var response = await _repository.GetDomainAsync(tenantId, domainId, cancellationToken);
        return response is not null
            ? Result<DomainDnsSslStateResponse>.Success(response)
            : await NotFoundAsync<DomainDnsSslStateResponse>(tenantId, domainId, cancellationToken);
    }

    /// <summary>
    /// Resolve domain public sang tenant neu tenant/domain dang du dieu kien phuc vu website cong khai.
    /// </summary>
    /// <param name="domainName">Domain hoac host public caller truyen vao.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Tenant duoc resolve hoac loi validation/not found/forbidden.</returns>
    public async Task<Result<ResolveDomainResponse>> ResolvePublicDomainAsync(
        string? domainName,
        CancellationToken cancellationToken)
    {
        var normalized = NormalizePublicDomain(domainName);
        if (normalized is null)
        {
            return Result<ResolveDomainResponse>.Failure(
                TenantDomainOperationErrors.Validation(new Dictionary<string, string[]>
                {
                    ["domain"] = ["Domain must be a valid host name."]
                }));
        }

        var resolution = await _repository.ResolvePublicDomainAsync(normalized, cancellationToken);
        if (resolution is null)
        {
            return Result<ResolveDomainResponse>.Failure(TenantDomainOperationErrors.PublicDomainNotFound());
        }

        if (!IsPubliclyResolvable(resolution))
        {
            return Result<ResolveDomainResponse>.Failure(TenantDomainOperationErrors.PublicDomainForbidden());
        }

        return Result<ResolveDomainResponse>.Success(new ResolveDomainResponse(
            resolution.TenantId,
            resolution.DomainName,
            resolution.NormalizedDomainName,
            GetPublicResolveStatus(resolution),
            resolution.IsPrimary));
    }

    private async Task<Result<T>> NotFoundAsync<T>(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        var error = await _repository.TenantExistsAsync(tenantId, cancellationToken)
            ? TenantDomainOperationErrors.DomainNotFound(domainId)
            : TenantDomainOperationErrors.TenantNotFound(tenantId);

        return Result<T>.Failure(error);
    }

    private static Error? ValidateTenantId(Guid tenantId)
    {
        return tenantId == Guid.Empty
            ? TenantDomainOperationErrors.Validation(new Dictionary<string, string[]>
            {
                ["tenantId"] = ["Tenant id must be a non-empty UUID."]
            })
            : null;
    }

    private static Error? ValidateTenantAndDomainId(Guid tenantId, Guid domainId)
    {
        var details = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id must be a non-empty UUID."];
        }

        if (domainId == Guid.Empty)
        {
            details["domainId"] = ["Domain id must be a non-empty UUID."];
        }

        return details.Count == 0 ? null : TenantDomainOperationErrors.Validation(details);
    }

    private static Error? ValidateRegisterDomain(Guid tenantId, RegisterDomainRequest request)
    {
        var details = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id must be a non-empty UUID."];
        }

        var normalized = NormalizePublicDomain(request.DomainName);
        if (normalized is null)
        {
            details["domainName"] = ["Domain name must be a valid host name."];
        }

        if (NormalizeDomainType(request.DomainType) is null)
        {
            details["domainType"] = ["Domain type must be DefaultSubdomain, Custom, or CustomDomain."];
        }

        return details.Count == 0 ? null : TenantDomainOperationErrors.Validation(details);
    }

    private static string? NormalizeDomainType(string? domainType)
    {
        if (string.IsNullOrWhiteSpace(domainType))
        {
            return "Custom";
        }

        var trimmed = domainType.Trim();
        if (string.Equals(trimmed, "DefaultSubdomain", StringComparison.Ordinal))
        {
            return "DefaultSubdomain";
        }

        return string.Equals(trimmed, "Custom", StringComparison.Ordinal)
            || string.Equals(trimmed, "CustomDomain", StringComparison.Ordinal)
                ? "Custom"
                : null;
    }

    private static string? NormalizePublicDomain(string? domainName)
    {
        if (string.IsNullOrWhiteSpace(domainName))
        {
            return null;
        }

        var normalized = domainName.Trim().TrimEnd('.').ToLowerInvariant();
        return normalized.Length == 0
            || normalized.Contains('/', StringComparison.Ordinal)
            || normalized.Contains('\\', StringComparison.Ordinal)
            || normalized.Contains(':', StringComparison.Ordinal)
            || normalized.Any(char.IsWhiteSpace)
                ? null
                : normalized;
    }

    private static bool IsPubliclyResolvable(PublicDomainResolution resolution)
    {
        return string.Equals(resolution.TenantStatus, "Active", StringComparison.Ordinal)
            && (string.Equals(resolution.DomainStatus, "Active", StringComparison.Ordinal)
                || string.Equals(resolution.DnsStatus, "verified", StringComparison.OrdinalIgnoreCase));
    }

    private static string GetPublicResolveStatus(PublicDomainResolution resolution)
    {
        return string.Equals(resolution.DomainStatus, "Active", StringComparison.Ordinal)
            ? "Active"
            : "Verified";
    }
}
