using System.Text;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho bridge issuer material sang certificate store an toan.
/// </summary>
public sealed class StoredSslCertificateIssuerTests
{
    [Fact]
    public async Task IssueAsync_IssuedMaterial_StoresMaterialAndReturnsOnlyReferenceMetadata()
    {
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        var notBefore = new DateTimeOffset(2026, 5, 21, 0, 0, 0, TimeSpan.Zero);
        var expiresAt = notBefore.AddDays(90);
        var renewalDueAt = expiresAt.AddDays(-14);
        var materialIssuer = new FakeSslCertificateMaterialIssuer(new SslCertificateMaterialIssuanceResult(
            "issued",
            "test-acme",
            expiresAt,
            "SSL material issued by provider.",
            Encoding.UTF8.GetBytes("certificate bytes"),
            Encoding.UTF8.GetBytes("key bytes"),
            Encoding.UTF8.GetBytes("chain bytes"),
            "FFEEDDCCBBAA00112233445566778899FFEEDDCCBBAA00112233445566778899",
            notBefore,
            renewalDueAt));
        var store = new FakeSslCertificateStore("tenant-domains/ssl/ref");
        var issuer = new StoredSslCertificateIssuer(materialIssuer, store);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                tenantId,
                domainId,
                "demo.clinicos.local",
                []),
            CancellationToken.None);

        Assert.Equal("issued", result.SslStatus);
        Assert.Equal("test-acme", result.SslIssuer);
        Assert.Equal(expiresAt, result.ExpiresAt);
        Assert.Equal("tenant-domains/ssl/ref", result.CertificateReference);
        Assert.Equal("FFEEDDCCBBAA00112233445566778899FFEEDDCCBBAA00112233445566778899", result.FingerprintSha256);
        Assert.Equal(notBefore, result.NotBefore);
        Assert.Equal(renewalDueAt, result.RenewalDueAt);
        Assert.Equal("SSL material issued by provider.", result.StatusMessage);
        Assert.Equal(tenantId, store.LastRequest!.TenantId);
        Assert.Equal(domainId, store.LastRequest.DomainId);
        Assert.Equal("demo.clinicos.local", store.LastRequest.DomainName);
        Assert.Equal("certificate bytes", Encoding.UTF8.GetString(store.LastRequest.CertificateBytes));
        Assert.Equal("key bytes", Encoding.UTF8.GetString(store.LastRequest.KeyBytes));
        Assert.Equal("chain bytes", Encoding.UTF8.GetString(store.LastRequest.ChainBytes!));
    }

    [Fact]
    public async Task IssueAsync_FailedMaterial_DoesNotCallStoreAndReturnsSafeFailedMetadata()
    {
        var materialIssuer = new FakeSslCertificateMaterialIssuer(new SslCertificateMaterialIssuanceResult(
            "failed",
            null,
            null,
            "ACME account is not configured.",
            [],
            [],
            null));
        var store = new FakeSslCertificateStore("tenant-domains/ssl/ref");
        var issuer = new StoredSslCertificateIssuer(materialIssuer, store);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "demo.clinicos.local",
                []),
            CancellationToken.None);

        Assert.Equal("failed", result.SslStatus);
        Assert.Null(result.SslIssuer);
        Assert.Null(result.ExpiresAt);
        Assert.Null(result.CertificateReference);
        Assert.Equal("ACME account is not configured.", result.StatusMessage);
        Assert.Null(store.LastRequest);
    }

    [Fact]
    public async Task IssueAsync_IssuedWithoutMaterial_ReturnsSafeFailedMetadata()
    {
        var materialIssuer = new FakeSslCertificateMaterialIssuer(new SslCertificateMaterialIssuanceResult(
            "issued",
            "test-acme",
            DateTimeOffset.UtcNow.AddDays(90),
            "Provider returned issued status without material.",
            [],
            [],
            null));
        var store = new FakeSslCertificateStore("tenant-domains/ssl/ref");
        var issuer = new StoredSslCertificateIssuer(materialIssuer, store);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "demo.clinicos.local",
                []),
            CancellationToken.None);

        Assert.Equal("failed", result.SslStatus);
        Assert.Null(result.CertificateReference);
        Assert.Equal("SSL issuer returned issued status without certificate material.", result.StatusMessage);
        Assert.Null(store.LastRequest);
    }

    private sealed class FakeSslCertificateMaterialIssuer : ISslCertificateMaterialIssuer
    {
        private readonly SslCertificateMaterialIssuanceResult _result;

        public FakeSslCertificateMaterialIssuer(SslCertificateMaterialIssuanceResult result)
        {
            _result = result;
        }

        public Task<SslCertificateMaterialIssuanceResult> IssueAsync(
            SslCertificateIssuanceRequest request,
            CancellationToken cancellationToken)
            => Task.FromResult(_result);
    }

    private sealed class FakeSslCertificateStore : ISslCertificateStore
    {
        private readonly string _reference;

        public FakeSslCertificateStore(string reference)
        {
            _reference = reference;
        }

        public SslCertificateStoreWriteRequest? LastRequest { get; private set; }

        public Task<SslCertificateStoreWriteResult> StoreAsync(
            SslCertificateStoreWriteRequest request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new SslCertificateStoreWriteResult(_reference));
        }
    }
}
