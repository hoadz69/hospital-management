using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.Operations;

/// <summary>
/// Bộ lọc và phân trang đã chuẩn hóa để truy vấn nhật ký kiểm toán platform và cross-tenant.
/// </summary>
/// <param name="Severity">Mức độ nghiêm trọng cần lọc (<c>info</c>, <c>warning</c>, <c>critical</c>) hoặc <c>null</c> nếu lấy tất cả.</param>
/// <param name="Action">Mã hành động chuẩn hóa cần lọc hoặc <c>null</c> nếu lấy tất cả.</param>
/// <param name="Tenant">Từ khóa lọc theo tenant id, slug hoặc tên phòng khám nếu có.</param>
/// <param name="Search">Từ khóa tìm kiếm trên tóm tắt, nhãn hành động, actor hoặc correlation id.</param>
/// <param name="Limit">Số lượng bản ghi tối đa trả về trong trang (1..200).</param>
/// <param name="Offset">Vị trí bắt đầu phân trang (>= 0).</param>
public sealed record OwnerAuditLogQuery(
    string? Severity,
    string? Action,
    string? Tenant,
    string? Search,
    int Limit,
    int Offset);

/// <summary>
/// Dữ liệu đầu vào để ghi một bản ghi nhật ký kiểm toán mới vào <c>platform.platform_audit_logs</c>.
/// </summary>
/// <param name="Action">Mã hành động chuẩn hóa của sự kiện.</param>
/// <param name="ActionLabel">Nhãn hành động tiếng Việt hiển thị trên Owner Admin.</param>
/// <param name="Severity">Mức độ nghiêm trọng: <c>info</c>, <c>warning</c> hoặc <c>critical</c>.</param>
/// <param name="TenantId">Định danh tenant liên quan nếu có; <c>null</c> nếu sự kiện phạm vi platform.</param>
/// <param name="TenantSlug">Slug tenant hoặc <c>platform</c>.</param>
/// <param name="TenantName">Tên hiển thị tenant hoặc <c>Platform</c>.</param>
/// <param name="Actor">Người thực hiện thao tác (email, user id hoặc actor mặc định).</param>
/// <param name="ActorRole">Vai trò của người thực hiện.</param>
/// <param name="CorrelationId">Mã truy vết liên service nếu có.</param>
/// <param name="RetentionPolicy">Chính sách lưu trữ: <c>90d-linear</c> hoặc <c>6y-hipaa</c>.</param>
/// <param name="Summary">Mô tả ngắn gọn nội dung sự kiện.</param>
/// <param name="Payload">Payload chi tiết nguồn sẽ được làm sạch qua <see cref="AuditPayloadSanitizer"/> trước khi lưu.</param>
public sealed record OwnerAuditLogWriteModel(
    string Action,
    string ActionLabel,
    string Severity,
    Guid? TenantId,
    string TenantSlug,
    string TenantName,
    string Actor,
    string ActorRole,
    string? CorrelationId,
    string RetentionPolicy,
    string Summary,
    IReadOnlyDictionary<string, object?>? Payload);

/// <summary>
/// Port persistence cho truy vấn và ghi nhận nhật ký kiểm toán của Owner Super Admin.
/// </summary>
public interface IOwnerAuditLogRepository
{
    /// <summary>
    /// Truy vấn danh sách audit log có lọc, phân trang và thống kê tổng số theo đúng bộ lọc đang áp dụng.
    /// </summary>
    /// <param name="query">Tham số lọc và phân trang đã được Application layer validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Danh sách bản ghi audit log đã làm sạch ở thời điểm đọc kèm số liệu tổng hợp.</returns>
    Task<OwnerAuditLogListResponse> ListAsync(OwnerAuditLogQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Làm sạch payload và ghi nhận một bản ghi audit log mới vào PostgreSQL.
    /// </summary>
    /// <param name="entry">Thông tin sự kiện kiểm toán cần ghi.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Task hoàn tất sau khi bản ghi đã được lưu.</returns>
    Task RecordAsync(OwnerAuditLogWriteModel entry, CancellationToken cancellationToken);
}
