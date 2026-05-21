using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Certes;
using Certes.Acme;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Provider tạo certificate material bằng ACME HTTP-01 và chỉ trả material trong memory cho store bridge.
/// </summary>
public sealed class AcmeHttp01SslCertificateMaterialIssuer : ISslCertificateMaterialIssuer
{
    private readonly SslCertificateIssuerOptions _options;
    private readonly IAcmeHttp01Client _client;

    /// <summary>
    /// Khởi tạo provider ACME HTTP-01 từ runtime config đã validate.
    /// </summary>
    /// <param name="options">Cấu hình ACME directory, account key và challenge webroot.</param>
    /// <param name="client">Client thực thi ACME protocol hoặc fake client trong test.</param>
    public AcmeHttp01SslCertificateMaterialIssuer(
        SslCertificateIssuerOptions options,
        IAcmeHttp01Client client)
    {
        if (!options.IsAcmeHttp01Provider)
        {
            throw new InvalidOperationException("SslCertificateIssuer Provider must be AcmeHttp01 for this adapter.");
        }

        if (!options.HasValidAcmeHttp01Config)
        {
            throw new InvalidOperationException("SslCertificateIssuer ACME HTTP-01 config must use absolute runtime paths and a valid directory URL.");
        }

        if (options.RenewalLeadTime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("SslCertificateIssuer RenewalLeadTime must be greater than 0.");
        }

        _options = options;
        _client = client;
    }

    /// <inheritdoc />
    public async Task<SslCertificateMaterialIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _client.IssueAsync(
                new AcmeHttp01CertificateRequest(
                    new Uri(_options.AcmeDirectoryUrl!),
                    _options.AcmeAccountEmail!,
                    _options.AcmeAccountKeyPath!,
                    _options.AcmeHttpChallengeRootPath!,
                    request.DomainName),
                cancellationToken);

            if (!string.Equals(result.SslStatus, "issued", StringComparison.OrdinalIgnoreCase))
            {
                return Failed("SSL ACME HTTP-01 issuance failed.");
            }

            return new SslCertificateMaterialIssuanceResult(
                "issued",
                string.IsNullOrWhiteSpace(_options.IssuerName) ? "acme-http-01" : _options.IssuerName,
                result.ExpiresAt,
                "SSL certificate material issued by ACME HTTP-01 provider.",
                result.CertificateBytes,
                result.KeyBytes,
                result.ChainBytes,
                result.FingerprintSha256,
                result.NotBefore,
                result.ExpiresAt.Subtract(_options.RenewalLeadTime));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return Failed("SSL ACME HTTP-01 issuance failed.");
        }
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

/// <summary>
/// Port client ACME HTTP-01 để provider có thể test bằng fake client không gọi network.
/// </summary>
public interface IAcmeHttp01Client
{
    /// <summary>
    /// Cấp certificate qua ACME HTTP-01 cho domain đã được Tenant Service validate.
    /// </summary>
    /// <param name="request">Runtime config và domain cần cấp certificate.</param>
    /// <param name="cancellationToken">Token hủy thao tác ACME/network/filesystem.</param>
    /// <returns>Certificate/key material tạm thời để store bridge ghi ngay vào store an toàn.</returns>
    Task<AcmeHttp01CertificateResult> IssueAsync(
        AcmeHttp01CertificateRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Request cấp certificate bằng ACME HTTP-01, không được persist vào DB/log.
/// </summary>
/// <param name="DirectoryUri">ACME directory URI runtime.</param>
/// <param name="AccountEmail">Email tài khoản ACME.</param>
/// <param name="AccountKeyPath">Absolute path tới account key PEM ngoài repo.</param>
/// <param name="HttpChallengeRootPath">Webroot absolute path để publish challenge file.</param>
/// <param name="DomainName">Domain cần cấp certificate.</param>
public sealed record AcmeHttp01CertificateRequest(
    Uri DirectoryUri,
    string AccountEmail,
    string AccountKeyPath,
    string HttpChallengeRootPath,
    string DomainName);

/// <summary>
/// Kết quả ACME HTTP-01 gồm material tạm thời trong memory và metadata an toàn.
/// </summary>
/// <param name="SslStatus">Trạng thái ACME đã chuẩn hóa.</param>
/// <param name="CertificateBytes">Certificate PEM bytes.</param>
/// <param name="KeyBytes">Private key PEM bytes.</param>
/// <param name="ChainBytes">Chain PEM bytes nếu provider trả về.</param>
/// <param name="FingerprintSha256">Fingerprint SHA-256 an toàn cho audit.</param>
/// <param name="NotBefore">Thời điểm certificate bắt đầu hợp lệ.</param>
/// <param name="ExpiresAt">Thời điểm certificate hết hạn.</param>
public sealed record AcmeHttp01CertificateResult(
    string SslStatus,
    byte[] CertificateBytes,
    byte[] KeyBytes,
    byte[]? ChainBytes,
    string? FingerprintSha256,
    DateTimeOffset NotBefore,
    DateTimeOffset ExpiresAt);

/// <summary>
/// Certes-backed ACME HTTP-01 client dùng runtime account key và challenge webroot.
/// </summary>
public sealed class CertesAcmeHttp01Client : IAcmeHttp01Client
{
    /// <inheritdoc />
    public async Task<AcmeHttp01CertificateResult> IssueAsync(
        AcmeHttp01CertificateRequest request,
        CancellationToken cancellationToken)
    {
        var accountKeyPem = await File.ReadAllTextAsync(request.AccountKeyPath, cancellationToken);
        var accountKey = KeyFactory.FromPem(accountKeyPem);
        var context = new AcmeContext(request.DirectoryUri, accountKey);

        await context.NewAccount(request.AccountEmail, termsOfServiceAgreed: true);
        var order = await context.NewOrder([request.DomainName]);
        var authorization = (await order.Authorizations()).First();
        var challenge = await authorization.Http();
        var challengePath = GetChallengePath(request.HttpChallengeRootPath, challenge.Token);

        Directory.CreateDirectory(Path.GetDirectoryName(challengePath)!);
        await File.WriteAllTextAsync(challengePath, challenge.KeyAuthz, Encoding.ASCII, cancellationToken);

        try
        {
            await challenge.Validate();
            var domainKey = KeyFactory.NewKey(KeyAlgorithm.ES256);
            var certificateChain = await order.Generate(new CsrInfo
            {
                CommonName = request.DomainName
            }, domainKey);
            var certificatePem = certificateChain.ToPem();
            var keyPem = domainKey.ToPem();
            using var certificate = LoadLeafCertificate(certificatePem);
            var notBefore = new DateTimeOffset(certificate.NotBefore.ToUniversalTime(), TimeSpan.Zero);
            var expiresAt = new DateTimeOffset(certificate.NotAfter.ToUniversalTime(), TimeSpan.Zero);

            return new AcmeHttp01CertificateResult(
                "issued",
                Encoding.UTF8.GetBytes(certificatePem),
                Encoding.UTF8.GetBytes(keyPem),
                null,
                Convert.ToHexString(certificate.GetCertHash(HashAlgorithmName.SHA256)),
                notBefore,
                expiresAt);
        }
        finally
        {
            TryDeleteChallenge(challengePath);
        }
    }

    private static string GetChallengePath(string webRootPath, string token)
    {
        if (string.IsNullOrWhiteSpace(token) || Path.GetFileName(token) != token)
        {
            throw new InvalidOperationException("ACME HTTP-01 challenge token is invalid.");
        }

        return Path.Combine(webRootPath, ".well-known", "acme-challenge", token);
    }

    private static X509Certificate2 LoadLeafCertificate(string certificatePem)
    {
        var pem = certificatePem.AsSpan();
        var fields = PemEncoding.Find(pem);
        var leafPem = pem[fields.Location].ToString();
        return X509Certificate2.CreateFromPem(leafPem);
    }

    private static void TryDeleteChallenge(string challengePath)
    {
        try
        {
            if (File.Exists(challengePath))
            {
                File.Delete(challengePath);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
