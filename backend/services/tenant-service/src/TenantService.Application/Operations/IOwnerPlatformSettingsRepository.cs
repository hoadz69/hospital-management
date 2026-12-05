using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.Operations;

/// <summary>
/// Port persistence đọc và cập nhật cấu hình vận hành nền tảng cho Owner Super Admin.
/// </summary>
public interface IOwnerPlatformSettingsRepository
{
    /// <summary>
    /// Đọc cấu hình nền tảng hiện tại từ <c>platform.platform_settings</c> hoặc fallback mặc định an toàn nếu chưa seed.
    /// </summary>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>DTO cấu hình nền tảng hiện tại ở chế độ provider-free, không chứa secret.</returns>
    Task<OwnerPlatformSettingsResponse> GetAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lưu cấu hình nền tảng mới và ghi nhận bản ghi kiểm toán tương ứng trong cùng một PostgreSQL transaction.
    /// </summary>
    /// <param name="request">Payload cấu hình đã được Application layer validate và chuẩn hóa.</param>
    /// <param name="actor">Định danh người cập nhật (không rỗng).</param>
    /// <param name="now">Thời điểm cập nhật theo chuẩn UTC.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>DTO cấu hình nền tảng sau khi commit transaction thành công.</returns>
    Task<OwnerPlatformSettingsResponse> UpdateAsync(
        UpdateOwnerPlatformSettingsRequest request,
        string actor,
        DateTimeOffset now,
        CancellationToken cancellationToken);
}
