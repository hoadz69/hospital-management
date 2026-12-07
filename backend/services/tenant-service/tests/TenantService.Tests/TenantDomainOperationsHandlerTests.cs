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
    /// Xac nhan DNS retry ghi lai ket qua tu provider port thay vi request handler tu doc DNS truc tiep.
    /// </summary>
    [Fact]
    public async Task RetryDnsAsync_ProviderVerifiedDomain_PersistsProviderSnapshot()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 20, 9, 15, 0, TimeSpan.Zero);
        var repository = new FakeTenantDomainOperationsRepository(tenantId);
        var provider = new FakeDnsVerificationProvider(
            "verified",
            "DNS verified by provider.",
            [new DomainDnsRecordResponse(
                "CNAME",
                "demo.clinicos.local",
                "cname.clinicos.local",
                "cname.clinicos.local",
                "verified",
                "CNAME matched provider lookup.")]);
        var handler = new TenantDomainOperationsHandler(
            repository,
            provider,
            new FixedTimeProvider(now));

        var result = await handler.RetryDnsAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("verified", result.Value!.DnsStatus);
        Assert.Equal("verified", Assert.Single(result.Value.DnsRecords).Status);
        Assert.Equal("DNS verified by provider.", result.Value.Message);
        Assert.Equal(repository.DomainId, provider.LastRequest!.DomainId);
        Assert.Equal("demo.clinicos.local", provider.LastRequest.DomainName);
        Assert.Equal("verified", repository.LastRetryDnsStatus);
        Assert.Equal("DNS verified by provider.", repository.LastRetryStatusMessage);
        Assert.Equal("verified", Assert.Single(repository.LastRetryDnsRecords!).Status);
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
    /// Xac nhan request SSL chi chuyen state sang pending an toan, khong ghi certificate/private key vao persistence.
    /// </summary>
    [Fact]
    public async Task RequestSslIssuanceAsync_VerifiedDnsDomain_MarksSslPendingWithoutCertificateMaterial()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 20, 11, 0, 0, TimeSpan.Zero);
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            CurrentDnsStatus = "verified"
        };
        var handler = new TenantDomainOperationsHandler(repository, new FixedTimeProvider(now));

        var result = await handler.RequestSslIssuanceAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("pending", result.Value!.SslStatus);
        Assert.Equal("SSL issuance queued after DNS verification.", result.Value.Message);
        Assert.Equal(now, repository.LastSslRequestedAt);
        Assert.Equal("pending", repository.LastSslStatus);
        Assert.Equal("SSL issuance queued after DNS verification.", repository.LastSslStatusMessage);
        Assert.Null(repository.LastCertificateMaterial);
        Assert.Null(repository.LastPrivateKeyMaterial);
    }

    /// <summary>
    /// Xac nhan SSL khong duoc queue khi DNS chua verified, tranh ACME/worker chay sai domain.
    /// </summary>
    [Fact]
    public async Task RequestSslIssuanceAsync_DnsNotVerified_ReturnsValidationAndDoesNotPersist()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            CurrentDnsStatus = "propagating"
        };
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.RequestSslIssuanceAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Contains("dnsStatus", result.Error.Details!.Keys);
        Assert.Null(repository.LastSslRequestedAt);
    }

    /// <summary>
    /// Xac nhan HTTP request SSL chi queue pending va khong goi issuer provider trong request lifecycle.
    /// </summary>
    [Fact]
    public async Task RequestSslIssuanceAsync_VerifiedDnsDomain_DoesNotCallIssuerProvider()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 20, 11, 30, 0, TimeSpan.Zero);
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            CurrentDnsStatus = "verified"
        };
        var issuer = new FakeSslCertificateIssuer(
            "issued",
            "test-acme",
            now.AddDays(90),
            "SSL certificate issued by provider.");
        var handler = new TenantDomainOperationsHandler(
            repository,
            PendingDnsVerificationProvider.Instance,
            issuer,
            new FixedTimeProvider(now));

        var result = await handler.RequestSslIssuanceAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("pending", result.Value!.SslStatus);
        Assert.Equal(0, issuer.CallCount);
        Assert.Equal("pending", repository.LastSslStatus);
        Assert.Null(repository.LastIssuedStatus);
    }

    /// <summary>
    /// Xac nhan worker boundary rieng moi duoc goi issuer provider va chi persist metadata SSL an toan.
    /// </summary>
    [Fact]
    public async Task ProcessPendingSslIssuanceAsync_PendingVerifiedDomain_CallsIssuerAndPersistsSafeMetadata()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 20, 12, 0, 0, TimeSpan.Zero);
        var notBefore = now.AddMinutes(-5);
        var expiresAt = now.AddDays(90);
        var renewalDueAt = expiresAt.AddDays(-14);
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            CurrentDnsStatus = "verified",
            CurrentSslStatus = "pending"
        };
        var issuer = new FakeSslCertificateIssuer(
            "issued",
            "test-acme",
            expiresAt,
            "SSL certificate issued and stored by provider boundary.",
            "vault://tenant-domain-certificates/demo",
            "AABBCCDDEEFF00112233445566778899AABBCCDDEEFF00112233445566778899",
            notBefore,
            renewalDueAt);
        var handler = new TenantDomainOperationsHandler(
            repository,
            PendingDnsVerificationProvider.Instance,
            issuer,
            new FixedTimeProvider(now));

        var result = await handler.ProcessPendingSslIssuanceAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, issuer.CallCount);
        Assert.Equal(tenantId, issuer.LastRequest!.TenantId);
        Assert.Equal(repository.DomainId, issuer.LastRequest.DomainId);
        Assert.Equal("demo.clinicos.local", issuer.LastRequest.DomainName);
        Assert.Equal("issued", result.Value!.SslStatus);
        Assert.Equal("test-acme", result.Value.SslIssuer);
        Assert.Equal(expiresAt, result.Value.ExpiresAt);
        Assert.Equal("issued", repository.LastIssuedStatus);
        Assert.Equal("test-acme", repository.LastIssuedIssuer);
        Assert.Equal(expiresAt, repository.LastIssuedExpiresAt);
        Assert.Equal("vault://tenant-domain-certificates/demo", repository.LastIssuedCertificateReference);
        Assert.Equal("AABBCCDDEEFF00112233445566778899AABBCCDDEEFF00112233445566778899", repository.LastIssuedFingerprintSha256);
        Assert.Equal(notBefore, repository.LastIssuedNotBefore);
        Assert.Equal(renewalDueAt, repository.LastIssuedRenewalDueAt);
        Assert.Equal("SSL certificate issued and stored by provider boundary.", repository.LastIssuedStatusMessage);
        Assert.Null(repository.LastCertificateMaterial);
        Assert.Null(repository.LastPrivateKeyMaterial);
    }

    /// <summary>
    /// Xac nhan worker tu tinh renewal due an toan khi issuer issued certificate nhung chua tra lich renew.
    /// </summary>
    [Fact]
    public async Task ProcessPendingSslIssuanceAsync_IssuedWithoutRenewalDueAt_PersistsDefaultRenewalPolicy()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 20, 12, 15, 0, TimeSpan.Zero);
        var expiresAt = now.AddDays(90);
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            CurrentDnsStatus = "verified",
            CurrentSslStatus = "pending"
        };
        var issuer = new FakeSslCertificateIssuer(
            "issued",
            "test-acme",
            expiresAt,
            "SSL certificate issued and stored by provider boundary.",
            "vault://tenant-domain-certificates/default-renewal",
            "BBCCDDEEFF00112233445566778899AABBCCDDEEFF00112233445566778899AA",
            now.AddMinutes(-5));
        var handler = new TenantDomainOperationsHandler(
            repository,
            PendingDnsVerificationProvider.Instance,
            issuer,
            new FixedTimeProvider(now));

        var result = await handler.ProcessPendingSslIssuanceAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("issued", result.Value!.SslStatus);
        Assert.Equal(expiresAt.AddDays(-14), repository.LastIssuedRenewalDueAt);
        Assert.Null(repository.LastCertificateMaterial);
        Assert.Null(repository.LastPrivateKeyMaterial);
    }

    /// <summary>
    /// Xac nhan worker boundary khong goi issuer khi SSL khong con o trang thai pending.
    /// </summary>
    [Fact]
    public async Task ProcessPendingSslIssuanceAsync_IssuedDomain_ReturnsValidationAndDoesNotCallIssuer()
    {
        var tenantId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 20, 12, 30, 0, TimeSpan.Zero);
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            CurrentDnsStatus = "verified",
            CurrentSslStatus = "issued"
        };
        var issuer = new FakeSslCertificateIssuer(
            "issued",
            "test-acme",
            now.AddDays(90),
            "SSL certificate issued and stored by provider boundary.");
        var handler = new TenantDomainOperationsHandler(
            repository,
            PendingDnsVerificationProvider.Instance,
            issuer,
            new FixedTimeProvider(now));

        var result = await handler.ProcessPendingSslIssuanceAsync(tenantId, repository.DomainId, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Contains("sslStatus", result.Error.Details!.Keys);
        Assert.Equal(0, issuer.CallCount);
        Assert.Null(repository.LastIssuedStatus);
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
    /// Xac nhan default subdomain cua tenant active duoc resolve public du domain registry van pending.
    /// </summary>
    [Fact]
    public async Task ResolvePublicDomainAsync_PendingDefaultSubdomain_ReturnsTenant()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantDomainOperationsRepository(tenantId)
        {
            ResolveResult = FakeResolveDomainResult.PendingDefaultSubdomain
        };
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync("demo.clinicos.local", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("Active", result.Value.Status);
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

    /// <summary>
    /// Xác nhận public resolver tách port hợp lệ từ host <c>thucphamthuytrang.site:39173</c> và resolve đúng tenant Active.
    /// </summary>
    /// <param name="rawHost">Host public trình duyệt gửi lên có thể kèm port.</param>
    /// <returns>Task hoàn tất sau khi xác minh domain lookup và kết quả resolve.</returns>
    [Theory]
    [InlineData("thucphamthuytrang.site")]
    [InlineData("thucphamthuytrang.site:39173")]
    [InlineData(" THUCPHAMTHUYTRANG.SITE:443 ")]
    public async Task ResolvePublicDomainAsync_HostWithOptionalPort_StripsPortAndResolvesTenant(string rawHost)
    {
        var eyeClinicTenantId = Guid.Parse("e1e00001-2026-4000-8000-000000000001");
        var repository = new FakeTenantDomainOperationsRepository(eyeClinicTenantId);
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync(rawHost, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(eyeClinicTenantId, result.Value!.TenantId);
        Assert.Equal("thucphamthuytrang.site", repository.LastResolvedDomain);
    }

    /// <summary>
    /// Xác nhận public resolver từ chối host có port sai hoặc không có hostname.
    /// </summary>
    /// <param name="invalidHost">Host sai định dạng cần bị chặn.</param>
    /// <returns>Task hoàn tất sau khi xác minh trả lỗi validation.</returns>
    [Theory]
    [InlineData("thucphamthuytrang.site:abc")]
    [InlineData("thucphamthuytrang.site:0")]
    [InlineData("thucphamthuytrang.site:99999")]
    [InlineData(":39173")]
    public async Task ResolvePublicDomainAsync_InvalidPort_ReturnsValidation(string invalidHost)
    {
        var repository = new FakeTenantDomainOperationsRepository(Guid.NewGuid());
        var handler = new TenantDomainOperationsHandler(repository);

        var result = await handler.ResolvePublicDomainAsync(invalidHost, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Null(repository.LastResolvedDomain);
    }

    private enum FakeResolveDomainResult
    {
        Active,
        VerifiedDns,
        PendingDefaultSubdomain,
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

        public string? LastRetryDnsStatus { get; private set; }

        public IReadOnlyList<DomainDnsRecordResponse>? LastRetryDnsRecords { get; private set; }

        public string? LastRetryStatusMessage { get; private set; }

        public DateTimeOffset? LastSslRequestedAt { get; private set; }

        public string? LastSslStatus { get; private set; }

        public string? LastSslStatusMessage { get; private set; }

        public string? LastIssuedStatus { get; private set; }

        public string? LastIssuedIssuer { get; private set; }

        public DateTimeOffset? LastIssuedExpiresAt { get; private set; }

        public string? LastIssuedCertificateReference { get; private set; }

        public string? LastIssuedFingerprintSha256 { get; private set; }

        public DateTimeOffset? LastIssuedNotBefore { get; private set; }

        public DateTimeOffset? LastIssuedRenewalDueAt { get; private set; }

        public string? LastIssuedStatusMessage { get; private set; }

        public string? LastCertificateMaterial { get; private set; }

        public string? LastPrivateKeyMaterial { get; private set; }

        public string CurrentDnsStatus { get; init; } = "pending";

        public string CurrentSslStatus { get; init; } = "pending";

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
                tenantId == _tenantId && domainId == DomainId
                    ? BuildResponse(0, CurrentDnsStatus, sslStatus: CurrentSslStatus)
                    : null);

        public Task<DomainDnsSslStateResponse?> RetryDnsAsync(
            Guid tenantId,
            Guid domainId,
            DateTimeOffset now,
            DateTimeOffset nextRetryAt,
            string dnsStatus,
            IReadOnlyList<DomainDnsRecordResponse> dnsRecords,
            string statusMessage,
            CancellationToken cancellationToken)
        {
            LastRetryNow = now;
            LastRetryNextRetryAt = nextRetryAt;
            LastRetryDnsStatus = dnsStatus;
            LastRetryDnsRecords = dnsRecords;
            LastRetryStatusMessage = statusMessage;

            return Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == DomainId
                    ? BuildResponse(1, dnsStatus, now, nextRetryAt, dnsRecords, message: statusMessage)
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

        public Task<DomainDnsSslStateResponse?> RequestSslIssuanceAsync(
            Guid tenantId,
            Guid domainId,
            DateTimeOffset requestedAt,
            string sslStatus,
            string statusMessage,
            CancellationToken cancellationToken)
        {
            LastSslRequestedAt = requestedAt;
            LastSslStatus = sslStatus;
            LastSslStatusMessage = statusMessage;

            return Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == DomainId
                    ? BuildResponse(0, "verified", sslStatus: sslStatus, message: statusMessage)
                    : null);
        }

        public Task<DomainDnsSslStateResponse?> CompleteSslIssuanceAsync(
            Guid tenantId,
            Guid domainId,
            string sslStatus,
            string? sslIssuer,
            DateTimeOffset? expiresAt,
            string? certificateReference,
            string? fingerprintSha256,
            DateTimeOffset? notBefore,
            DateTimeOffset? renewalDueAt,
            string statusMessage,
            CancellationToken cancellationToken)
        {
            LastIssuedStatus = sslStatus;
            LastIssuedIssuer = sslIssuer;
            LastIssuedExpiresAt = expiresAt;
            LastIssuedCertificateReference = certificateReference;
            LastIssuedFingerprintSha256 = fingerprintSha256;
            LastIssuedNotBefore = notBefore;
            LastIssuedRenewalDueAt = renewalDueAt;
            LastIssuedStatusMessage = statusMessage;

            return Task.FromResult<DomainDnsSslStateResponse?>(
                tenantId == _tenantId && domainId == DomainId
                    ? BuildResponse(
                        0,
                        CurrentDnsStatus,
                        sslStatus: sslStatus,
                        sslIssuer: sslIssuer,
                        expiresAt: expiresAt,
                        message: statusMessage)
                    : null);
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
                    "Custom",
                    "Active",
                    "pending",
                    "demo.clinicos.local",
                    normalizedDomainName,
                    true),
                FakeResolveDomainResult.VerifiedDns => new PublicDomainResolution(
                    _tenantId,
                    "Active",
                    "Custom",
                    "Pending",
                    "verified",
                    "demo.clinicos.local",
                    normalizedDomainName,
                    true),
                FakeResolveDomainResult.PendingDefaultSubdomain => new PublicDomainResolution(
                    _tenantId,
                    "Active",
                    "DefaultSubdomain",
                    "Pending",
                    "pending",
                    "demo.clinicos.local",
                    normalizedDomainName,
                    true),
                FakeResolveDomainResult.SuspendedDomain => new PublicDomainResolution(
                    _tenantId,
                    "Active",
                    "Custom",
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
            DateTimeOffset? nextRetryAt = null,
            IReadOnlyList<DomainDnsRecordResponse>? dnsRecords = null,
            string sslStatus = "pending",
            string? sslIssuer = null,
            DateTimeOffset? expiresAt = null,
            string? message = null)
            => new(
                DomainId,
                "demo.clinicos.local",
                dnsStatus,
                dnsRecords ?? [new DomainDnsRecordResponse(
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
                sslStatus,
                sslIssuer,
                expiresAt,
                message ?? "Domain is waiting for DNS propagation and SSL provisioning.");
    }

    private sealed class FakeDnsVerificationProvider : IDnsVerificationProvider
    {
        private readonly DnsVerificationResult _result;

        public FakeDnsVerificationProvider(
            string dnsStatus,
            string statusMessage,
            IReadOnlyList<DomainDnsRecordResponse> dnsRecords)
        {
            _result = new DnsVerificationResult(dnsStatus, dnsRecords, statusMessage);
        }

        public DnsVerificationRequest? LastRequest { get; private set; }

        public Task<DnsVerificationResult> VerifyAsync(
            DnsVerificationRequest request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_result);
        }
    }

    private sealed class FakeSslCertificateIssuer : ISslCertificateIssuer
    {
        private readonly SslCertificateIssuanceResult _result;

        public FakeSslCertificateIssuer(
            string sslStatus,
            string? sslIssuer,
            DateTimeOffset? expiresAt,
            string statusMessage,
            string? certificateReference = null,
            string? fingerprintSha256 = null,
            DateTimeOffset? notBefore = null,
            DateTimeOffset? renewalDueAt = null)
        {
            _result = new SslCertificateIssuanceResult(
                sslStatus,
                sslIssuer,
                expiresAt,
                statusMessage,
                certificateReference,
                fingerprintSha256,
                notBefore,
                renewalDueAt);
        }

        public int CallCount { get; private set; }

        public SslCertificateIssuanceRequest? LastRequest { get; private set; }

        public Task<SslCertificateIssuanceResult> IssueAsync(
            SslCertificateIssuanceRequest request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastRequest = request;
            return Task.FromResult(_result);
        }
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
