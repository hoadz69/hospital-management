namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Cấu hình provider tạo certificate material trước khi ghi vào certificate store.
/// </summary>
public sealed class SslCertificateIssuerOptions
{
    /// <summary>
    /// Tên section cấu hình trong appsettings/env binding của Tenant Service.
    /// </summary>
    public const string SectionName = "SslCertificateIssuer";

    /// <summary>
    /// Provider mặc định an toàn khi chưa cấu hình issuer material thật.
    /// </summary>
    public const string DisabledProvider = "Disabled";

    /// <summary>
    /// Provider đọc certificate/key PEM từ filesystem runtime đã được operator/provisioner chuẩn bị.
    /// </summary>
    public const string FileSystemPemProvider = "FileSystemPem";

    /// <summary>
    /// Provider dùng ACME HTTP-01 để cấp certificate thật qua challenge webroot runtime.
    /// </summary>
    public const string AcmeHttp01Provider = "AcmeHttp01";

    /// <summary>
    /// Provider material được runtime dùng.
    /// </summary>
    public string Provider { get; init; } = DisabledProvider;

    /// <summary>
    /// Issuer name an toàn để persist khi provider đọc material thành công.
    /// </summary>
    public string IssuerName { get; init; } = "filesystem-pem";

    /// <summary>
    /// Absolute path template tới certificate PEM; hỗ trợ `{tenantId:N}` và `{domainId:N}`.
    /// </summary>
    public string? CertificatePathTemplate { get; init; }

    /// <summary>
    /// Absolute path template tới private key PEM; hỗ trợ `{tenantId:N}` và `{domainId:N}`.
    /// </summary>
    public string? KeyPathTemplate { get; init; }

    /// <summary>
    /// Absolute path template tới chain/intermediate PEM nếu runtime có.
    /// </summary>
    public string? ChainPathTemplate { get; init; }

    /// <summary>
    /// ACME directory URL, ví dụ staging/production Let's Encrypt; chỉ cấu hình qua runtime env.
    /// </summary>
    public string? AcmeDirectoryUrl { get; init; }

    /// <summary>
    /// Email tài khoản ACME dùng cho đăng ký/cấp certificate.
    /// </summary>
    public string? AcmeAccountEmail { get; init; }

    /// <summary>
    /// Absolute path tới ACME account key PEM nằm ngoài repo/config đã commit.
    /// </summary>
    public string? AcmeAccountKeyPath { get; init; }

    /// <summary>
    /// Webroot absolute path để publish `/.well-known/acme-challenge/*` cho HTTP-01.
    /// </summary>
    public string? AcmeHttpChallengeRootPath { get; init; }

    /// <summary>
    /// Thời gian renew trước khi certificate hết hạn nếu provider không đưa lịch riêng.
    /// </summary>
    public TimeSpan RenewalLeadTime { get; init; } = TimeSpan.FromDays(14);

    /// <summary>
    /// Cho biết issuer đang disabled an toàn.
    /// </summary>
    public bool IsDisabledProvider =>
        string.Equals(Provider, DisabledProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Cho biết issuer đọc PEM từ filesystem runtime.
    /// </summary>
    public bool IsFileSystemPemProvider =>
        string.Equals(Provider, FileSystemPemProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Cho biết issuer dùng ACME HTTP-01 provider.
    /// </summary>
    public bool IsAcmeHttp01Provider =>
        string.Equals(Provider, AcmeHttp01Provider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Cho biết provider nằm trong allow-list đã có runtime adapter.
    /// </summary>
    public bool IsSupportedProvider => IsDisabledProvider || IsFileSystemPemProvider || IsAcmeHttp01Provider;

    /// <summary>
    /// Cho biết template certificate/key PEM hợp lệ để runtime đọc file.
    /// </summary>
    public bool HasValidFileSystemPemTemplates =>
        IsRootedTemplate(CertificatePathTemplate) && IsRootedTemplate(KeyPathTemplate);

    /// <summary>
    /// Cho biết ACME HTTP-01 runtime config đã đủ an toàn để provider chạy.
    /// </summary>
    public bool HasValidAcmeHttp01Config =>
        Uri.TryCreate(AcmeDirectoryUrl, UriKind.Absolute, out var directoryUri)
        && (directoryUri.Scheme == Uri.UriSchemeHttp || directoryUri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrWhiteSpace(AcmeAccountEmail)
        && IsRootedTemplate(AcmeAccountKeyPath)
        && IsRootedTemplate(AcmeHttpChallengeRootPath);

    private static bool IsRootedTemplate(string? pathTemplate)
    {
        return !string.IsNullOrWhiteSpace(pathTemplate) && Path.IsPathRooted(pathTemplate);
    }
}
