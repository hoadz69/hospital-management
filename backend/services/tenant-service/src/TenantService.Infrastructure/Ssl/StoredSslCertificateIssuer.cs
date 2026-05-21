using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Port tầng Infrastructure cho provider tạo certificate material trước khi ghi vào store an toàn.
/// </summary>
public interface ISslCertificateMaterialIssuer
{
    /// <summary>
    /// Tạo certificate material cho domain đã được Application validate DNS/pending.
    /// </summary>
    /// <param name="request">Ngữ cảnh tenant/domain cần cấp SSL.</param>
    /// <param name="cancellationToken">Token hủy thao tác provider I/O.</param>
    /// <returns>Kết quả provider gồm material chỉ được chuyển ngay sang store, không persist/log.</returns>
    Task<SslCertificateMaterialIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Kết quả provider có material tạm thời trong memory để ghi store.
/// </summary>
/// <param name="SslStatus">Trạng thái provider trả về: `issued` hoặc `failed`.</param>
/// <param name="SslIssuer">Tên issuer an toàn để persist khi issued.</param>
/// <param name="ExpiresAt">Thời điểm certificate hết hạn khi issued.</param>
/// <param name="StatusMessage">Thông điệp an toàn cho audit/UI, không chứa secret/material.</param>
/// <param name="CertificateBytes">Certificate bytes tạm thời để ghi store.</param>
/// <param name="KeyBytes">Key bytes tạm thời để ghi store.</param>
/// <param name="ChainBytes">Chain/intermediate bytes tạm thời nếu provider trả về.</param>
/// <param name="FingerprintSha256">Fingerprint SHA-256 an toàn cho audit.</param>
/// <param name="NotBefore">Thời điểm certificate bắt đầu hợp lệ.</param>
/// <param name="RenewalDueAt">Thời điểm renew do provider đề xuất.</param>
public sealed record SslCertificateMaterialIssuanceResult(
    string SslStatus,
    string? SslIssuer,
    DateTimeOffset? ExpiresAt,
    string StatusMessage,
    byte[] CertificateBytes,
    byte[] KeyBytes,
    byte[]? ChainBytes = null,
    string? FingerprintSha256 = null,
    DateTimeOffset? NotBefore = null,
    DateTimeOffset? RenewalDueAt = null);

/// <summary>
/// Provider material mặc định khi ACME/provider thật chưa được cấu hình.
/// </summary>
public sealed class DisabledSslCertificateMaterialIssuer : ISslCertificateMaterialIssuer
{
    /// <summary>
    /// Instance stateless dùng cho DI mặc định.
    /// </summary>
    public static readonly DisabledSslCertificateMaterialIssuer Instance = new();

    private DisabledSslCertificateMaterialIssuer()
    {
    }

    /// <inheritdoc />
    public Task<SslCertificateMaterialIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(new SslCertificateMaterialIssuanceResult(
            "failed",
            null,
            null,
            "SSL issuer provider is not configured.",
            [],
            []));
    }
}

/// <summary>
/// Bridge runtime: gọi provider tạo material, ghi ngay vào certificate store, rồi chỉ trả metadata an toàn cho Application.
/// </summary>
public sealed class StoredSslCertificateIssuer : ISslCertificateIssuer
{
    private readonly ISslCertificateMaterialIssuer _materialIssuer;
    private readonly ISslCertificateStore _certificateStore;

    /// <summary>
    /// Khởi tạo bridge issuer/store.
    /// </summary>
    /// <param name="materialIssuer">Provider tạo certificate material tạm thời.</param>
    /// <param name="certificateStore">Store an toàn trả về opaque reference.</param>
    public StoredSslCertificateIssuer(
        ISslCertificateMaterialIssuer materialIssuer,
        ISslCertificateStore certificateStore)
    {
        _materialIssuer = materialIssuer;
        _certificateStore = certificateStore;
    }

    /// <inheritdoc />
    public async Task<SslCertificateIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken)
    {
        var material = await _materialIssuer.IssueAsync(request, cancellationToken);
        if (!string.Equals(material.SslStatus, "issued", StringComparison.OrdinalIgnoreCase))
        {
            return new SslCertificateIssuanceResult(
                "failed",
                null,
                null,
                GetSafeMessage(material.StatusMessage, "SSL issuer provider failed without a safe message."));
        }

        if (material.CertificateBytes.Length == 0 || material.KeyBytes.Length == 0)
        {
            return new SslCertificateIssuanceResult(
                "failed",
                null,
                null,
                "SSL issuer returned issued status without certificate material.");
        }

        var storeResult = await _certificateStore.StoreAsync(
            new SslCertificateStoreWriteRequest(
                request.TenantId,
                request.DomainId,
                request.DomainName,
                material.CertificateBytes,
                material.KeyBytes,
                material.ChainBytes),
            cancellationToken);

        return new SslCertificateIssuanceResult(
            "issued",
            material.SslIssuer,
            material.ExpiresAt,
            GetSafeMessage(material.StatusMessage, "SSL certificate issued and stored."),
            storeResult.CertificateReference,
            material.FingerprintSha256,
            material.NotBefore,
            material.RenewalDueAt);
    }

    private static string GetSafeMessage(string? statusMessage, string fallback)
    {
        return string.IsNullOrWhiteSpace(statusMessage)
            ? fallback
            : statusMessage;
    }
}
