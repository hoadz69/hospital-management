using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.SystemSettings;

/// <summary>
/// Repository đọc và cập nhật cấu hình hệ thống phòng khám theo từng tenant.
/// </summary>
public interface ITenantSystemSettingsRepository
{
    /// <summary>
    /// Đọc cấu hình hệ thống của tenant (hoặc hydrate mặc định từ hồ sơ tenant nếu chưa có dòng settings).
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu cấu hình.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Cấu hình hệ thống hoặc <c>null</c> nếu tenant không tồn tại.</returns>
    Task<TenantSystemSettingsResponse?> GetAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// Lưu cấu hình hệ thống của tenant và ghi audit log đã làm sạch trong transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu cấu hình.</param>
    /// <param name="request">Payload cấu hình đã chuẩn hóa và validate.</param>
    /// <param name="actor">Định danh người thực hiện cập nhật.</param>
    /// <param name="correlationId">Mã truy vết request nếu có.</param>
    /// <param name="now">Thời điểm cập nhật theo UTC.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Cấu hình đã lưu hoặc <c>null</c> nếu tenant không tồn tại.</returns>
    Task<TenantSystemSettingsResponse?> UpsertAsync(
        Guid tenantId,
        UpsertTenantSystemSettingsRequest request,
        string actor,
        string? correlationId,
        DateTimeOffset now,
        CancellationToken cancellationToken);
}
