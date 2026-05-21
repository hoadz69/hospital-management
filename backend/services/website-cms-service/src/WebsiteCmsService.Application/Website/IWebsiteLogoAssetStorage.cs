using ClinicSaaS.Contracts.WebsiteCms;

namespace WebsiteCmsService.Application.Website;

/// <summary>
/// Port lưu và đọc file logo public thuộc Website CMS theo tenant.
/// </summary>
public interface IWebsiteLogoAssetStorage
{
    /// <summary>
    /// Lưu logo đã validate vào storage tenant-scoped.
    /// </summary>
    /// <param name="upload">Thông tin file logo và stream nội dung cần lưu.</param>
    /// <param name="cancellationToken">Token hủy thao tác ghi file.</param>
    /// <returns>Metadata an toàn của logo đã lưu.</returns>
    Task<WebsiteLogoAssetResponse> StoreLogoAsync(
        WebsiteLogoAssetUpload upload,
        CancellationToken cancellationToken);

    /// <summary>
    /// Mở logo public đã lưu để API/edge trả bytes cho client.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu logo.</param>
    /// <param name="storedFileName">Tên file logo đã lưu.</param>
    /// <param name="cancellationToken">Token hủy thao tác đọc file.</param>
    /// <returns>Stream đọc logo hoặc null nếu file/path không hợp lệ hoặc không tồn tại.</returns>
    Task<WebsiteLogoAssetReadResult?> OpenLogoAsync(
        Guid tenantId,
        string storedFileName,
        CancellationToken cancellationToken);
}

/// <summary>
/// Payload nội bộ Application đại diện cho file logo cần lưu.
/// </summary>
/// <param name="TenantId">Tenant sở hữu logo.</param>
/// <param name="OriginalFileName">Tên file gốc từ form upload, chỉ dùng để validate extension.</param>
/// <param name="ContentType">Content-Type client gửi kèm file.</param>
/// <param name="SizeBytes">Kích thước file theo byte.</param>
/// <param name="Content">Stream nội dung logo, caller sở hữu vòng đời stream.</param>
public sealed record WebsiteLogoAssetUpload(
    Guid TenantId,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    Stream Content);

/// <summary>
/// Kết quả mở file logo public từ storage.
/// </summary>
/// <param name="ContentType">Content-Type dùng cho HTTP response.</param>
/// <param name="Content">Stream file logo đã mở; caller chịu trách nhiệm dispose.</param>
public sealed record WebsiteLogoAssetReadResult(
    string ContentType,
    Stream Content);
