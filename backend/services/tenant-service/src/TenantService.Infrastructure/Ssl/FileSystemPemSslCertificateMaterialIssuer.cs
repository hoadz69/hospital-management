using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Provider đọc certificate/key PEM từ filesystem runtime và trả material tạm thời cho store bridge.
/// </summary>
public sealed class FileSystemPemSslCertificateMaterialIssuer : ISslCertificateMaterialIssuer
{
    private readonly SslCertificateIssuerOptions _options;

    /// <summary>
    /// Khởi tạo provider đọc PEM từ cấu hình đã validate.
    /// </summary>
    /// <param name="options">Cấu hình issuer provider và template đường dẫn PEM.</param>
    public FileSystemPemSslCertificateMaterialIssuer(SslCertificateIssuerOptions options)
    {
        if (!options.IsFileSystemPemProvider)
        {
            throw new InvalidOperationException("SslCertificateIssuer Provider must be FileSystemPem for this adapter.");
        }

        if (!options.HasValidFileSystemPemTemplates)
        {
            throw new InvalidOperationException("SslCertificateIssuer certificate and key templates must be absolute paths for FileSystemPem provider.");
        }

        if (options.RenewalLeadTime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("SslCertificateIssuer RenewalLeadTime must be greater than 0.");
        }

        _options = options;
    }

    /// <inheritdoc />
    public async Task<SslCertificateMaterialIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken)
    {
        var certificatePath = ResolveTemplate(_options.CertificatePathTemplate!, request);
        var keyPath = ResolveTemplate(_options.KeyPathTemplate!, request);
        var chainPath = string.IsNullOrWhiteSpace(_options.ChainPathTemplate)
            ? null
            : ResolveTemplate(_options.ChainPathTemplate, request);

        if (!File.Exists(certificatePath) || !File.Exists(keyPath))
        {
            return Failed("SSL certificate material file is not available.");
        }

        byte[] certificateBytes;
        byte[] keyBytes;
        byte[]? chainBytes = null;
        try
        {
            certificateBytes = await File.ReadAllBytesAsync(certificatePath, cancellationToken);
            keyBytes = await File.ReadAllBytesAsync(keyPath, cancellationToken);
            if (!string.IsNullOrWhiteSpace(chainPath) && File.Exists(chainPath))
            {
                chainBytes = await File.ReadAllBytesAsync(chainPath, cancellationToken);
            }
        }
        catch (IOException)
        {
            return Failed("SSL certificate material file is not available.");
        }
        catch (UnauthorizedAccessException)
        {
            return Failed("SSL certificate material file is not available.");
        }

        if (certificateBytes.Length == 0 || keyBytes.Length == 0)
        {
            return Failed("SSL certificate material file is empty.");
        }

        var certificate = TryLoadCertificate(certificatePath);
        if (certificate is null)
        {
            return Failed("SSL certificate material could not be parsed.");
        }

        using (certificate)
        {
            var notBefore = new DateTimeOffset(certificate.NotBefore.ToUniversalTime(), TimeSpan.Zero);
            var expiresAt = new DateTimeOffset(certificate.NotAfter.ToUniversalTime(), TimeSpan.Zero);
            return new SslCertificateMaterialIssuanceResult(
                "issued",
                string.IsNullOrWhiteSpace(_options.IssuerName) ? "filesystem-pem" : _options.IssuerName,
                expiresAt,
                "SSL certificate material loaded from configured filesystem provider.",
                certificateBytes,
                keyBytes,
                chainBytes,
                Convert.ToHexString(certificate.GetCertHash(HashAlgorithmName.SHA256)),
                notBefore,
                expiresAt.Subtract(_options.RenewalLeadTime));
        }
    }

    private static X509Certificate2? TryLoadCertificate(string certificatePath)
    {
        try
        {
            var certificatePem = File.ReadAllText(certificatePath, Encoding.UTF8).TrimStart('\uFEFF');
            return X509Certificate2.CreateFromPem(certificatePem);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static string ResolveTemplate(
        string pathTemplate,
        SslCertificateIssuanceRequest request)
    {
        return pathTemplate
            .Replace("{tenantId:N}", request.TenantId.ToString("N"), StringComparison.Ordinal)
            .Replace("{tenantId}", request.TenantId.ToString(), StringComparison.Ordinal)
            .Replace("{domainId:N}", request.DomainId.ToString("N"), StringComparison.Ordinal)
            .Replace("{domainId}", request.DomainId.ToString(), StringComparison.Ordinal);
    }

    private static SslCertificateMaterialIssuanceResult Failed(string statusMessage)
    {
        return new SslCertificateMaterialIssuanceResult(
            "failed",
            null,
            null,
            statusMessage,
            [],
            []);
    }
}
