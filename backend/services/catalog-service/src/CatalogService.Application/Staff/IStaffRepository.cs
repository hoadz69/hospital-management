using CatalogService.Domain.Entities;

namespace CatalogService.Application.Staff;

/// <summary>
/// Repository cho quan ly nhan su phong kham theo tenant.
/// </summary>
public interface IStaffRepository
{
    /// <summary>
    /// Lay danh sach nhan su cua mot tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu nhan su.</param>
    /// <returns>Danh sach nhan su thuoc tenant.</returns>
    Task<IReadOnlyList<StaffMemberEntity>> ListByTenantAsync(Guid tenantId);

    /// <summary>
    /// Lay chi tiet mot nhan su theo ID va tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu.</param>
    /// <param name="staffId">ID nhan su can lay.</param>
    /// <returns>Entity nhan su hoac null neu khong tim thay.</returns>
    Task<StaffMemberEntity?> GetByIdAsync(Guid tenantId, Guid staffId);

    /// <summary>
    /// Them moi mot nhan su vao tenant.
    /// </summary>
    /// <param name="entity">Entity nhan su can luu.</param>
    /// <returns>Task hoan thanh khi insert xong.</returns>
    Task InsertAsync(StaffMemberEntity entity);

    /// <summary>
    /// Cap nhat thong tin nhan su da ton tai.
    /// </summary>
    /// <param name="entity">Entity nhan su voi du lieu moi.</param>
    /// <returns>Task hoan thanh khi update xong.</returns>
    Task UpdateAsync(StaffMemberEntity entity);

    /// <summary>
    /// Thay the lich lam viec va danh sach dich vu duoc gan cho mot nhan su trong tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu nhan su.</param>
    /// <param name="staffId">ID nhan su can cap nhat lich va dich vu.</param>
    /// <param name="schedule">Danh sach lich theo ngay trong tuan da validate.</param>
    /// <param name="assignedServiceIds">Danh sach ID dich vu duoc gan trong cung tenant.</param>
    /// <param name="auditEntry">Audit row ghi lai thao tac thay lich neu caller can persist audit.</param>
    /// <returns>Task hoan thanh khi thay the du lieu xong.</returns>
    Task ReplaceScheduleAsync(
        Guid tenantId,
        Guid staffId,
        IReadOnlyList<StaffWorkScheduleEntity> schedule,
        IReadOnlyList<Guid> assignedServiceIds,
        StaffScheduleAuditEntry? auditEntry = null);
}

/// <summary>
/// Audit row ghi nhận thay đổi lịch làm việc hoặc danh sách dịch vụ được gán cho nhân sự.
/// </summary>
/// <param name="Id">ID audit row.</param>
/// <param name="TenantId">Tenant sở hữu nhân sự và audit row.</param>
/// <param name="StaffId">Nhân sự bị thay đổi lịch hoặc dịch vụ được gán.</param>
/// <param name="ActionType">Loại thao tác audit, ví dụ replace-schedule.</param>
/// <param name="ScheduleDayCount">Số dòng lịch sau khi Application normalize.</param>
/// <param name="AssignedServiceCount">Số dịch vụ được gán sau khi Application normalize.</param>
/// <param name="RequestedBy">Actor yêu cầu thay đổi.</param>
/// <param name="AuditReason">Lý do audit của thao tác.</param>
/// <param name="CorrelationId">Correlation id nối audit với request/log nếu có.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi audit theo UTC.</param>
public sealed record StaffScheduleAuditEntry(
    Guid Id,
    Guid TenantId,
    Guid StaffId,
    string ActionType,
    int ScheduleDayCount,
    int AssignedServiceCount,
    string RequestedBy,
    string AuditReason,
    string? CorrelationId,
    DateTime CreatedAtUtc);
