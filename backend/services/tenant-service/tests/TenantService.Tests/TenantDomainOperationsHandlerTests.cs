using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;
using TenantService.Application.Domains;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho handler Domain DNS/SSL state dung repository persistence port.
/// </summary>
public sealed class TenantDomainOperationsHandlerTests
{
    /// <summary>
    /// Xac nhan list domains can tenant ton tai va tra dung response FE can de bo mock.
    /// </summary>
    [Fact]
    public async Task ListDomainsAsync_ExistingTenant_ReturnsDnsSslFields()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ListDomainsAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(repository.DomainId, item.DomainId);
        Assert.Equal("pending", item.DnsStatus);
        Assert.Equal("pending", item.SslStatus);
        Assert.True(item.IsPrimary);
        Assert.Single(item.DnsRecords);
    }

    /// <summary>
    /// Xac nhan tenant id rong tra validation 400 thay vi query DB mo ho.
    /// </summary>
    [Fact]
    public async Task ListDomainsAsync_EmptyTenantId_ReturnsValidation()
    {
        var handler = new TenantDomainOperationsHandler(new FakeTenantDomainOperationsRepository(Guid.NewGuid()));

        var result = await handler.ListDomainsAsync(Guid.Empty, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xac nhan retry DNS tang retry count va tra state moi tu repository.
    /// </summary>
    [Fact]
    public async Task RetryDnsAsync_ExistingDomain_ReturnsUpdatedState()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.RetryDnsAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value!.RetryCount);
        Assert.Equal("propagating", result.Value.DnsStatus);
        Assert.NotNull(result.Value.LastCheckedAt);
        Assert.NotNull(result.Value.NextRetryAt);
    }

    /// <summary>
    /// Xac nhan DNS retry dung clock cau hinh duoc de test va audit khong phu thuoc thoi gian he thong.
    /// </summary>
    [Fact]
    public async Task RetryDnsAsync_ExistingDomain_UsesConfiguredClock()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 19, 8, 30, 0, TimeSpan.Zero);
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var handler = new TenantDomainOperationsHandler(repository, new FixedTimeProvider(now));

        var result = await handler.RetryDnsAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(now, result.Value!.LastCheckedAt);
        Assert.Equal(now.AddMinutes(2), result.Value.NextRetryAt);
        Assert.Equal(now, repository.LastRetryNow);
        Assert.Equal(now.AddMinutes(2), repository.LastRetryNextRetryAt);
    }

    /// <summary>
    /// Xac nhan dang ky domain moi ghi vao registry persisted va tra response Domain Service can.
    /// </summary>
    [Fact]
    public async Task RegisterDomainAsync_ExistingTenant_ReturnsPersistedDomain()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.RegisterDomainAsync(
            tenantId,
            new RegisterDomainRequest(" New.Clinicos.Local. ", "CustomDomain", true),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("New.Clinicos.Local.", result.Value.DomainName);
        Assert.Equal("new.clinicos.local", result.Value.NormalizedDomainName);
        Assert.Equal("Custom", result.Value.DomainType);
        Assert.Equal("Pending", result.Value.Status);
        Assert.True(result.Value.IsPrimary);
        Assert.Equal("new.clinicos.local", repository.LastRegisteredDomain);
    }

    /// <summary>
    /// Xac nhan publish lay primary domain persisted thay vi tao domain dummy theo tenant id.
    /// </summary>
    [Fact]
    public async Task PublishAsync_ExistingTenant_ReturnsPersistedPrimaryDomain()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.PublishAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("queued", result.Value.PublishStatus);
        Assert.Equal("demo.clinicos.local", result.Value.PrimaryDomainName);
    }

    /// <summary>
    /// Xac nhan domain khong thuoc tenant tra 404 ro rang.
    /// </summary>
    [Fact]
    public async Task GetSslStatusAsync_MissingDomain_ReturnsNotFound()
    {
        var tenantId = Guid.NewGuid();
        var handler = new TenantDomainOperationsHandler(new FakeTenantDomainOperationsRepository(tenantId));

        var result = await handler.GetSslStatusAsync(tenantId, Guid.NewGuid(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.not_found", result.Error.Code);
        Assert.Contains("Domain", result.Error.Message);
    }

    /// <summary>
    /// Xac nhan public resolver tra tenant cho domain active va lookup khong lech hoa/thua dau cham.
    /// </summary>
    [Fact]
    public async Task ResolvePublicDomainAsync_ActiveDomain_ReturnsTenant()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync(" Demo.Clinicos.Local. ", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("demo.clinicos.local", result.Value.NormalizedDomainName);
        Assert.Equal("Active", result.Value.Status);
        Assert.True(result.Value.IsPrimary);
        Assert.Equal("demo.clinicos.local", repository.LastResolvedDomain);
    }

    /// <summary>
    /// Xac nhan domain ton tai nhung tenant/domain chua public thi tra 403 thay vi fallback tenant.
    /// </summary>
    [Fact]
    public async Task ResolvePublicDomainAsync_SuspendedDomain_ReturnsForbidden()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            ResolveResult = FakeResolveDomainResult.SuspendedDomain
        };
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync("demo.clinicos.local", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.forbidden", result.Error.Code);
    }

    /// <summary>
    /// Xac nhan domain co DNS verified duoc resolve public du status registry chua chuyen Active.
    /// </summary>
    [Fact]
    public async Task ResolvePublicDomainAsync_VerifiedDnsDomain_ReturnsTenant()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            ResolveResult = FakeResolveDomainResult.VerifiedDns
        };
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync("demo.clinicos.local", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("Verified", result.Value.Status);
    }

    /// <summary>
    /// Xac nhan domain khong co trong registry tra 404 ro rang.
    /// </summary>
    [Fact]
    public async Task ResolvePublicDomainAsync_UnknownDomain_ReturnsNotFound()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            ResolveResult = FakeResolveDomainResult.Unknown
        };
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync("unknown.example.test", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.not_found", result.Error.Code);
    }

    /// <summary>
    /// Xac nhan domain thieu hoac khong hop le tra validation va khong query repository.
    /// </summary>
    [Fact]
    public async Task ResolvePublicDomainAsync_InvalidDomain_ReturnsValidation()
    {
        var repository = new FakeTenantDomainOperationsRepository(Guid.NewGuid());
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync("https://bad.example.test/path", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Contains("domain", result.Error.Details!.Keys);
        Assert.Null(repository.LastResolvedDomain);
    }

    private enum FakeResolveDomainResult
    {
        Active,
        VerifiedDns,
        SuspendedDomain,
        Unknown
    }

    private sealed class FakeTenantDomainOperationsRepository : ITenantDomainOperationsRepository
    {
        private readonly Guid _tenantId;

        public FakeTenantDomainOperationsRepository(Guid tenantId)
        {
            _tenantId = tenantId;
            DomainId = Guid.NewGuid();
        }

        public Guid DomainId { get; }

        public string? LastResolvedDomain { get; private set; }

        public string? LastRegisteredDomain { get; private set; }

        public DateTimeOffset? LastRetryNow { get; private set; }

        public DateTimeOffset? LastRetryNextRetryAt { get; private set; }

        public FakeResolveDomainResult ResolveResult { get; init; } = FakeResolveDomainResult.Active;

        public Task<bool> TenantExistsAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(tenantId == _tenantId);

        public Task<IReadOnlyList<DomainDnsSslStateResponse>> ListDomainsAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<DomainDnsSslStateResponse>>(
                tenantId == _tenantId ? [BuildResponse(0, "pending")] : []);

        public Task<DomainDnsSslStateResponse?> GetDomainAsync(
            Guid tenantId,
            Guid domainId,
            CancellationToken cancellationToken)
            => Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == DomainId ? BuildResponse(0, "pending") : null);

        public Task<DomainDnsSslStateResponse?> RetryDnsAsync(
            Guid tenantId,
            Guid domainId,
            DateTimeOffset now,
            DateTimeOffset nextRetryAt,
            CancellationToken cancellationToken)
        {
            LastRetryNow = now;
            LastRetryNextRetryAt = nextRetryAt;

            return Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == DomainId
                    ? BuildResponse(1, "propagating", now, nextRetryAt)
                    : null);
        }

        public Task<Result<DomainResponse>> RegisterDomainAsync(
            Guid tenantId,
            RegisterDomainRequest request,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            LastRegisteredDomain = request.DomainName.Trim().TrimEnd('.').ToLowerInvariant();
            return Task.FromResult(tenantId == _tenantId
                ? Result<DomainResponse>.Success(new DomainResponse(
                    DomainId,
                    tenantId,
                    request.DomainName.Trim(),
                    LastRegisteredDomain,
                    "Custom",
                    "Pending",
                    request.IsPrimary,
                    "pending",
                    "cname.clinicos.local",
                    null,
                    now,
                    "Domain is waiting for DNS propagation and SSL provisioning."))
                : Result<DomainResponse>.Failure(TenantDomainOperationErrors.TenantNotFound(tenantId)));
        }

        public Task<DomainPublishResponse?> PublishAsync(
            Guid tenantId,
            DateTimeOffset now,
            CancellationToken cancellationToken)
            => Task.FromResult<DomainPublishResponse?>(tenantId == _tenantId
                ? new DomainPublishResponse(
                    tenantId,
                    "queued",
                    "demo.clinicos.local",
                    now)
                : null);

        public Task<PublicDomainResolution?> ResolvePublicDomainAsync(
            string normalizedDomainName,
            CancellationToken cancellationToken)
        {
            LastResolvedDomain = normalizedDomainName;
            return Task.FromResult(ResolveResult switch
            {
                FakeResolveDomainResult.Active => new PublicDomainResolution(
                    _tenantId,
                    "Active",
                    "Active",
                    "pending",
                    "demo.clinicos.local",
                    normalizedDomainName,
                    true),
                FakeResolveDomainResult.VerifiedDns => new PublicDomainResolution(
                    _tenantId,
                    "Active",
                    "Pending",
                    "verified",
                    "demo.clinicos.local",
                    normalizedDomainName,
                    true),
                FakeResolveDomainResult.SuspendedDomain => new PublicDomainResolution(
                    _tenantId,
                    "Active",
                    "Suspended",
                    "pending",
                    "demo.clinicos.local",
                    normalizedDomainName,
                    true),
                _ => null
            });
        }

        private DomainDnsSslStateResponse BuildResponse(
            int retryCount,
            string dnsStatus,
            DateTimeOffset? lastCheckedAt = null,
            DateTimeOffset? nextRetryAt = null)
            => new(
                DomainId,
                "demo.clinicos.local",
                dnsStatus,
                [new DomainDnsRecordResponse(
                    "CNAME",
                    "demo.clinicos.local",
                    "cname.clinicos.local",
                    null,
                    dnsStatus,
                    "CNAME should point to the Clinic SaaS gateway.")],
                lastCheckedAt,
                retryCount,
                nextRetryAt,
                true,
                "pending",
                null,
                null,
                "Domain is waiting for DNS propagation and SSL provisioning.");
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }
}
