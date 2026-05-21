using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Ssl;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho provider doc certificate PEM tu filesystem runtime.
/// </summary>
public sealed class FileSystemPemSslCertificateMaterialIssuerTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(
        Path.GetTempPath(),
        "clinic-saas-pem-issuer-tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task IssueAsync_ConfiguredPemFiles_ReturnsMaterialAndSafeMetadata()
    {
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var domainId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var directory = Path.Combine(_rootPath, tenantId.ToString("N"), domainId.ToString("N"));
        Directory.CreateDirectory(directory);
        var notBefore = new DateTimeOffset(2026, 5, 21, 0, 0, 0, TimeSpan.Zero);
        var expiresAt = notBefore.AddDays(90);
        var certificate = WriteSelfSignedCertificate(
            Path.Combine(directory, "cert.pem"),
            Path.Combine(directory, "key.pem"),
            "demo.clinicos.local",
            notBefore,
            expiresAt);
        await File.WriteAllTextAsync(
            Path.Combine(directory, "chain.pem"),
            "chain bytes",
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        var options = new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.FileSystemPemProvider,
            IssuerName = "filesystem-pem",
            CertificatePathTemplate = Path.Combine(_rootPath, "{tenantId:N}", "{domainId:N}", "cert.pem"),
            KeyPathTemplate = Path.Combine(_rootPath, "{tenantId:N}", "{domainId:N}", "key.pem"),
            ChainPathTemplate = Path.Combine(_rootPath, "{tenantId:N}", "{domainId:N}", "chain.pem"),
            RenewalLeadTime = TimeSpan.FromDays(14)
        };
        var issuer = new FileSystemPemSslCertificateMaterialIssuer(options);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                tenantId,
                domainId,
                "demo.clinicos.local",
                []),
            CancellationToken.None);

        Assert.True(string.Equals("issued", result.SslStatus, StringComparison.Ordinal), result.StatusMessage);
        Assert.Equal("filesystem-pem", result.SslIssuer);
        Assert.Equal(expiresAt, result.ExpiresAt);
        Assert.Equal(notBefore, result.NotBefore);
        Assert.Equal(expiresAt.Subtract(TimeSpan.FromDays(14)), result.RenewalDueAt);
        Assert.Equal(Convert.ToHexString(certificate.GetCertHash(HashAlgorithmName.SHA256)), result.FingerprintSha256);
        Assert.Contains("BEGIN CERTIFICATE", Encoding.UTF8.GetString(result.CertificateBytes), StringComparison.Ordinal);
        Assert.Contains("BEGIN PRIVATE KEY", Encoding.UTF8.GetString(result.KeyBytes), StringComparison.Ordinal);
        Assert.Equal("chain bytes", Encoding.UTF8.GetString(result.ChainBytes!));
        Assert.DoesNotContain(_rootPath, result.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task IssueAsync_MissingPemFiles_ReturnsSafeFailureWithoutPath()
    {
        var options = new SslCertificateIssuerOptions
        {
            Provider = SslCertificateIssuerOptions.FileSystemPemProvider,
            CertificatePathTemplate = Path.Combine(_rootPath, "{tenantId:N}", "{domainId:N}", "cert.pem"),
            KeyPathTemplate = Path.Combine(_rootPath, "{tenantId:N}", "{domainId:N}", "key.pem")
        };
        var issuer = new FileSystemPemSslCertificateMaterialIssuer(options);

        var result = await issuer.IssueAsync(
            new SslCertificateIssuanceRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "demo.clinicos.local",
                []),
            CancellationToken.None);

        Assert.Equal("failed", result.SslStatus);
        Assert.Equal("SSL certificate material file is not available.", result.StatusMessage);
        Assert.Empty(result.CertificateBytes);
        Assert.Empty(result.KeyBytes);
        Assert.DoesNotContain(_rootPath, result.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    private static X509Certificate2 WriteSelfSignedCertificate(
        string certificatePath,
        string keyPath,
        string domainName,
        DateTimeOffset notBefore,
        DateTimeOffset expiresAt)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            $"CN={domainName}",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(notBefore, expiresAt);
        var certificatePem = PemEncoding.WriteString("CERTIFICATE", certificate.RawData);
        var keyPem = rsa.ExportPkcs8PrivateKeyPem();

        var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        File.WriteAllText(certificatePath, certificatePem, utf8NoBom);
        File.WriteAllText(keyPath, keyPem, utf8NoBom);

        return X509CertificateLoader.LoadCertificate(certificate.RawData);
    }
}
