using System.Text;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho ACME HTTP-01 issuer boundary, khong goi ACME network that.
/// </summary>
public sealed class AcmeHttp01SslCertificateMaterialIssuerTests
{
    [Fact]
    public async Task IssueAsync_DelegatesToAcmeClientAndReturnsSafeMaterialMetadata()
    {
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        var notBefore = DateTimeOffset.UtcNow.AddMinutes(-5);
        var expiresAt = DateTimeOffset.UtcNow.AddDays(90);
        var client = new FakeAcmeHttp01Client(new AcmeHttp01CertificateResult(
            "issued",
            Encoding.UTF8.GetBytes("cert-bytes"),
            Encoding.UTF8.GetBytes("key-bytes"),
            Encoding.UTF8.GetBytes("chain-bytes"),
            "ABC123",
            notBefore,
            expiresAt));
        var issuer = new AcmeHttp01SslCertificateMaterialIssuer(
            CreateOptions(),
            client);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                tenantId,
                domainId,
                "clinic.example.test",
                Array.Empty<ClinicSaaS.Contracts.Domains.DomainDnsRecordResponse>()),
            CancellationToken.None);

        Assert.Equal("issued", result.SslStatus);
        Assert.Equal("acme-http-01", result.SslIssuer);
        Assert.Equal(expiresAt, result.ExpiresAt);
        Assert.Equal("SSL certificate material issued by ACME HTTP-01 provider.", result.StatusMessage);
        Assert.Equal("cert-bytes", Encoding.UTF8.GetString(result.CertificateBytes));
        Assert.Equal("key-bytes", Encoding.UTF8.GetString(result.KeyBytes));
        Assert.Equal("chain-bytes", Encoding.UTF8.GetString(result.ChainBytes!));
        Assert.Equal("ABC123", result.FingerprintSha256);
        Assert.Equal(notBefore, result.NotBefore);
        Assert.Equal(expiresAt.Subtract(TimeSpan.FromDays(14)), result.RenewalDueAt);
        Assert.NotNull(client.LastRequest);
        Assert.Equal("clinic.example.test", client.LastRequest!.DomainName);
        Assert.Equal(new Uri("https://acme-staging-v02.api.letsencrypt.org/directory"), client.LastRequest.DirectoryUri);
        Assert.Equal("ops@example.test", client.LastRequest.AccountEmail);
        Assert.True(Path.IsPathRooted(client.LastRequest.AccountKeyPath));
        Assert.True(Path.IsPathRooted(client.LastRequest.HttpChallengeRootPath));
    }

    [Fact]
    public async Task IssueAsync_WhenAcmeClientFails_ReturnsGenericSafeFailure()
    {
        var client = new FakeAcmeHttp01Client(
            new InvalidOperationException(@"ACME failed while reading C:\runtime\acme\account-key.pem"));
        var issuer = new AcmeHttp01SslCertificateMaterialIssuer(
            CreateOptions(),
            client);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "clinic.example.test",
                Array.Empty<ClinicSaaS.Contracts.Domains.DomainDnsRecordResponse>()),
            CancellationToken.None);

        Assert.Equal("failed", result.SslStatus);
        Assert.Null(result.SslIssuer);
        Assert.Equal("SSL ACME HTTP-01 issuance failed.", result.StatusMessage);
        Assert.Empty(result.CertificateBytes);
        Assert.Empty(result.KeyBytes);
        Assert.DoesNotContain("account-key", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("runtime", result.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    private static SslCertificateIssuerOptions CreateOptions()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        return new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.AcmeHttp01Provider,
            IssuerName = "acme-http-01",
            AcmeDirectoryUrl = "https://acme-staging-v02.api.letsencrypt.org/directory",
            AcmeAccountEmail = "ops@example.test",
            AcmeAccountKeyPath = Path.Combine(root, "runtime", "acme", "account-key.pem"),
            AcmeHttpChallengeRootPath = Path.Combine(root, "runtime", "acme-challenges"),
            RenewalLeadTime = TimeSpan.FromDays(14)
        };
    }

    private sealed class FakeAcmeHttp01Client : IAcmeHttp01Client
    {
        private readonly AcmeHttp01CertificateResult? _result;
        private readonly Exception? _exception;

        public FakeAcmeHttp01Client(AcmeHttp01CertificateResult result)
        {
            _result = result;
        }

        public FakeAcmeHttp01Client(Exception exception)
        {
            _exception = exception;
        }

        public AcmeHttp01CertificateRequest? LastRequest { get; private set; }

        public Task<AcmeHttp01CertificateResult> IssueAsync(
            AcmeHttp01CertificateRequest request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            return _exception is null
                ? Task.FromResult(_result!)
                : Task.FromException<AcmeHttp01CertificateResult>(_exception);
        }
    }
}
