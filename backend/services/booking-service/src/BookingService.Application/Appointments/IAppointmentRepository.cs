using BookingService.Domain.Entities;

namespace BookingService.Application.Appointments;

/// <summary>
/// Repository cho quan ly lich hen kham benh theo tenant.
/// </summary>
public interface IAppointmentRepository
{
    /// <summary>
    /// Lay danh sach lich hen cua tenant theo ngay.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu lich hen.</param>
    /// <param name="date">Ngay can lay lich hen.</param>
    /// <returns>Danh sach lich hen trong ngay.</returns>
    Task<IReadOnlyList<AppointmentEntity>> ListByDateAsync(Guid tenantId, DateOnly date, AppointmentListFilter? filter = null);

    /// <summary>
    /// Lay danh sach lich hen cua tenant trong khoang ngay inclusive.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu lich hen.</param>
    /// <param name="from">Ngay bat dau khoang loc.</param>
    /// <param name="to">Ngay ket thuc khoang loc.</param>
    /// <returns>Danh sach lich hen trong khoang ngay.</returns>
    Task<IReadOnlyList<AppointmentEntity>> ListByDateRangeAsync(Guid tenantId, DateOnly from, DateOnly to, AppointmentListFilter? filter = null);

    /// <summary>
    /// Đọc lịch sử lịch hẹn patient portal của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc lịch sử lịch hẹn.</param>
    /// <param name="limit">Số lịch hẹn tối đa cần trả về sau khi Application clamp.</param>
    /// <returns>Danh sách lịch hẹn mới nhất hoặc sắp tới trước theo read-model portal.</returns>
    Task<IReadOnlyList<PatientAppointmentHistoryEntry>> ListPatientAppointmentHistoryAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Đọc chi tiết một lịch hẹn patient portal trong đúng tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc chi tiết lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc.</param>
    /// <returns>Read-model lịch hẹn nếu tồn tại trong đúng scope; ngược lại trả null.</returns>
    Task<PatientAppointmentHistoryEntry?> GetPatientAppointmentHistoryAsync(Guid tenantId, Guid patientId, Guid appointmentId);

    /// <summary>
    /// Lưu một action của bệnh nhân trên lịch hẹn patient portal.
    /// </summary>
    /// <param name="entry">Action đã được Application validate tenant/patient/appointment scope.</param>
    /// <returns>Task hoàn thành khi action được lưu.</returns>
    Task InsertPatientAppointmentActionAsync(PatientAppointmentActionEntry entry);

    /// <summary>
    /// Đọc action gần nhất của một bệnh nhân trên lịch hẹn patient portal.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc action.</param>
    /// <param name="limit">Số action tối đa cần lấy.</param>
    /// <returns>Danh sách action mới nhất trong đúng tenant/bệnh nhân.</returns>
    Task<IReadOnlyList<PatientAppointmentActionEntry>> ListPatientAppointmentActionsAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Lưu yêu cầu rebook/giữ slot provider-free của bệnh nhân cho một lịch hẹn patient portal.
    /// </summary>
    /// <param name="entry">Yêu cầu đã được Application validate tenant/patient/appointment scope.</param>
    /// <returns>Task hoàn thành khi yêu cầu được lưu.</returns>
    Task InsertPatientAppointmentRebookRequestAsync(PatientAppointmentRebookRequestEntry entry);

    /// <summary>
    /// Đọc yêu cầu rebook/giữ slot gần nhất của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc yêu cầu rebook.</param>
    /// <param name="limit">Số yêu cầu tối đa cần lấy.</param>
    /// <returns>Danh sách yêu cầu rebook mới nhất trong đúng tenant/bệnh nhân.</returns>
    Task<IReadOnlyList<PatientAppointmentRebookRequestEntry>> ListPatientAppointmentRebookRequestsAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Lay chi tiet mot lich hen theo ID va tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu.</param>
    /// <param name="appointmentId">ID lich hen can lay.</param>
    /// <returns>Entity lich hen hoac null neu khong tim thay.</returns>
    Task<AppointmentEntity?> GetByIdAsync(Guid tenantId, Guid appointmentId);

    /// <summary>
    /// Them moi mot lich hen vao tenant.
    /// </summary>
    /// <param name="entity">Entity lich hen can luu.</param>
    /// <returns>Task hoan thanh khi insert xong.</returns>
    Task InsertAsync(AppointmentEntity entity);

    /// <summary>
    /// Kiểm tra một nhân sự đã có lịch hẹn active chồng lấn trong cùng tenant/ngày hay chưa.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="staffId">ID nhân sự cần kiểm tra lịch.</param>
    /// <param name="date">Ngày hẹn cần kiểm tra.</param>
    /// <param name="startTime">Giờ bắt đầu slot mới.</param>
    /// <param name="endTime">Giờ kết thúc slot mới.</param>
    /// <returns>True nếu có lịch active overlap; false nếu slot còn trống.</returns>
    Task<bool> HasStaffTimeConflictAsync(Guid tenantId, Guid staffId, DateOnly date, TimeOnly startTime, TimeOnly endTime);

    /// <summary>
    /// Cap nhat trang thai lich hen.
    /// </summary>
    /// <param name="entity">Entity lich hen voi du lieu moi.</param>
    /// <returns>Task hoan thanh khi update xong.</returns>
    Task UpdateAsync(AppointmentEntity entity);

    /// <summary>
    /// Cập nhật trạng thái lịch hẹn và ghi audit trong cùng transaction.
    /// </summary>
    /// <param name="entity">Lịch hẹn đã được Application kiểm tra tenant và gán trạng thái mới.</param>
    /// <param name="auditEntry">Dòng audit bắt buộc mô tả trạng thái cũ/mới và lý do thao tác.</param>
    /// <returns>Task hoàn thành khi update và audit đều được lưu.</returns>
    Task UpdateStatusAsync(AppointmentEntity entity, AppointmentStatusAuditEntry auditEntry);

    /// <summary>
    /// Đọc audit timeline đổi trạng thái của một lịch hẹn trong tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc audit.</param>
    /// <param name="limit">Số dòng audit tối đa cần trả về sau khi Application clamp.</param>
    /// <returns>Danh sách audit mới nhất trước.</returns>
    Task<IReadOnlyList<AppointmentStatusAuditEntry>> ListAppointmentStatusAuditAsync(Guid tenantId, Guid appointmentId, int limit);
}

/// <summary>
/// Read-model lịch hẹn patient portal do Booking Service sở hữu để bệnh nhân đọc lịch sử/chi tiết.
/// </summary>
/// <param name="Id">ID lịch hẹn hiển thị trong patient portal.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
/// <param name="PatientId">Bệnh nhân mà lịch hẹn thuộc về.</param>
/// <param name="AppointmentDate">Ngày hẹn theo lịch phòng khám.</param>
/// <param name="StartTime">Giờ bắt đầu lịch hẹn.</param>
/// <param name="EndTime">Giờ kết thúc lịch hẹn.</param>
/// <param name="DoctorName">Tên bác sĩ hoặc nhân sự phụ trách.</param>
/// <param name="DoctorInitials">Tên viết tắt an toàn để UI hiển thị avatar chữ.</param>
/// <param name="ServiceName">Tên dịch vụ khám/điều trị.</param>
/// <param name="Status">Nhãn trạng thái hiển thị cho bệnh nhân.</param>
/// <param name="StatusGroup">Nhóm trạng thái dùng cho filter patient portal.</param>
/// <param name="ActionsJson">Mảng JSON action UI được phép hiển thị, ví dụ detail, rebook, rate.</param>
/// <param name="Notes">Ghi chú an toàn để hiển thị cho bệnh nhân.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo read-model theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật read-model theo UTC.</param>
public sealed record PatientAppointmentHistoryEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    DateOnly AppointmentDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string DoctorName,
    string DoctorInitials,
    string ServiceName,
    string Status,
    string StatusGroup,
    string ActionsJson,
    string Notes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

/// <summary>
/// Action provider-free của bệnh nhân trên một lịch hẹn patient portal, ví dụ rating hoặc rebook intent.
/// </summary>
/// <param name="Id">ID action dùng để truy vết.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
/// <param name="PatientId">Bệnh nhân phát sinh action.</param>
/// <param name="AppointmentId">Lịch hẹn mà action gắn vào.</param>
/// <param name="ActionType">Loại action, hiện hỗ trợ rating và rebook.</param>
/// <param name="RatingScore">Điểm đánh giá nếu action là rating.</param>
/// <param name="Detail">Bối cảnh ngắn hoặc ghi chú UI của action.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi action patient portal.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo action theo UTC.</param>
public sealed record PatientAppointmentActionEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    Guid AppointmentId,
    string ActionType,
    int? RatingScore,
    string Detail,
    string AuditReason,
    DateTime CreatedAtUtc);

/// <summary>
/// Yêu cầu rebook/giữ slot provider-free của bệnh nhân, chưa tạo lịch hẹn mới hoặc khóa lịch vận hành.
/// </summary>
/// <param name="Id">ID yêu cầu dùng để truy vết workflow rebook.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và lịch hẹn gốc.</param>
/// <param name="PatientId">Bệnh nhân tạo yêu cầu rebook.</param>
/// <param name="SourceAppointmentId">Lịch hẹn gốc mà bệnh nhân muốn đặt lại.</param>
/// <param name="RequestedDate">Ngày mong muốn nếu bệnh nhân đã chọn.</param>
/// <param name="PreferredStartTime">Giờ bắt đầu mong muốn nếu bệnh nhân đã chọn slot.</param>
/// <param name="PreferredEndTime">Giờ kết thúc mong muốn nếu bệnh nhân đã chọn slot.</param>
/// <param name="PreferredDoctorName">Tên bác sĩ mong muốn do UI gửi, nếu có.</param>
/// <param name="PreferredServiceName">Tên dịch vụ mong muốn do UI gửi, nếu có.</param>
/// <param name="Note">Ghi chú ngắn của bệnh nhân/CSKH cho yêu cầu rebook.</param>
/// <param name="Status">Trạng thái workflow provider-free của yêu cầu rebook.</param>
/// <param name="SlotHoldExpiresAtUtc">Thời điểm hết hạn giữ slot tạm nếu request có đủ ngày/giờ.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi yêu cầu gắn với dữ liệu bệnh nhân.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo yêu cầu theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật yêu cầu theo UTC.</param>
public sealed record PatientAppointmentRebookRequestEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    Guid SourceAppointmentId,
    DateOnly? RequestedDate,
    TimeOnly? PreferredStartTime,
    TimeOnly? PreferredEndTime,
    string PreferredDoctorName,
    string PreferredServiceName,
    string Note,
    string Status,
    DateTime? SlotHoldExpiresAtUtc,
    string AuditReason,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

/// <summary>
/// Bộ lọc server-side cho danh sách lịch hẹn Clinic Admin.
/// </summary>
/// <param name="StaffId">ID nhân sự cần lọc, hoặc null nếu lấy mọi nhân sự.</param>
/// <param name="ServiceId">ID dịch vụ cần lọc, hoặc null nếu lấy mọi dịch vụ.</param>
/// <param name="Status">Trạng thái lịch hẹn đã normalize, hoặc null nếu lấy mọi trạng thái.</param>
public sealed record AppointmentListFilter(Guid? StaffId, Guid? ServiceId, string? Status);

/// <summary>
/// Dòng audit cho thao tác đổi trạng thái lịch hẹn Clinic Admin.
/// </summary>
/// <param name="Id">ID audit log duy nhất.</param>
/// <param name="TenantId">Tenant sở hữu lịch hẹn.</param>
/// <param name="AppointmentId">ID lịch hẹn được đổi trạng thái.</param>
/// <param name="PreviousStatus">Trạng thái trước khi cập nhật.</param>
/// <param name="NewStatus">Trạng thái mới sau khi cập nhật.</param>
/// <param name="RequestedBy">Actor nghiệp vụ gửi yêu cầu, dùng cho audit an toàn.</param>
/// <param name="AuditReason">Lý do audit bắt buộc do caller cung cấp.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi audit theo UTC.</param>
public sealed record AppointmentStatusAuditEntry(
    Guid Id,
    Guid TenantId,
    Guid AppointmentId,
    string PreviousStatus,
    string NewStatus,
    string RequestedBy,
    string AuditReason,
    DateTime CreatedAtUtc);
