namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Cau hinh certificate store runtime; section nay chi chua provider va opaque reference policy, khong chua certificate material.
/// </summary>
public sealed class SslCertificateStoreOptions
{
    /// <summary>
    /// Ten section cau hinh trong appsettings/env binding cua Tenant Service.
    /// </summary>
    public const string SectionName = "SslCertificateStore";

    /// <summary>
    /// Provider an toan duy nhat hien tai khi Tenant Service chua co adapter luu certificate that.
    /// </summary>
    public const string DisabledProvider = "Disabled";

    /// <summary>
    /// Provider luu certificate vao mounted volume hoac filesystem runtime ben ngoai repo/database.
    /// </summary>
    public const string FileSystemProvider = "FileSystem";

    /// <summary>
    /// Ten provider certificate store duoc runtime dung; mac dinh giu disabled cho den khi co provider that.
    /// </summary>
    public string Provider { get; init; } = DisabledProvider;

    /// <summary>
    /// Prefix an toan de tao opaque certificate reference; khong phai path chua file/key material.
    /// </summary>
    public string ReferencePrefix { get; init; } = "tenant-domains/ssl";

    /// <summary>
    /// Thu muc goc absolute cua mounted certificate store khi Provider=FileSystem; khong cau hinh trong appsettings mac dinh.
    /// </summary>
    public string? RootPath { get; init; }

    /// <summary>
    /// Cho biet cau hinh hien tai co giu store o che do disabled an toan hay khong.
    /// </summary>
    public bool IsDisabledProvider =>
        string.Equals(Provider, DisabledProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Cho biet runtime co dung adapter filesystem/mounted-volume hay khong.
    /// </summary>
    public bool IsFileSystemProvider =>
        string.Equals(Provider, FileSystemProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Cho biet provider hien tai nam trong allow-list da co adapter runtime.
    /// </summary>
    public bool IsSupportedProvider => IsDisabledProvider || IsFileSystemProvider;

    /// <summary>
    /// Cho biet filesystem root co the dung lam boundary ngoai repo/database hay khong.
    /// </summary>
    public bool HasValidFileSystemRoot =>
        !string.IsNullOrWhiteSpace(RootPath) && Path.IsPathRooted(RootPath);
}
