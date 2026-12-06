using CustomerService.Domain.Entities;

namespace CustomerService.Application.Patients;

/// <summary>
/// Repository cho quan ly ho so benh nhan theo tenant.
/// </summary>
public interface IPatientRepository
{
    Task<IReadOnlyList<PatientEntity>> ListByTenantAsync(Guid tenantId, string? query = null, string? status = null, string? lastVisit = null);
    Task<PatientEntity?> GetByIdAsync(Guid tenantId, Guid patientId);
    Task<PatientEntity?> FindByEmailAsync(Guid tenantId, string email);
    Task InsertAsync(PatientEntity entity);
    Task UpdateAsync(PatientEntity entity);
    Task UpdateInsuranceAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext);
    Task UpdateEmergencyContactAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext);
    Task UpdateMedicalBackgroundAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext);

    /// <summary>
    /// Lưu audit đọc hồ sơ PII của bệnh nhân theo tenant.
    /// </summary>
    /// <param name="entry">Audit entry đã được Application validate và chuẩn hóa.</param>
    /// <returns>Task hoàn tất khi audit row đã được ghi.</returns>
    Task InsertPatientProfileAccessAuditAsync(PatientProfileAccessAuditEntry entry);

    /// <summary>
    /// Đọc các audit đọc hồ sơ PII mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và audit rows.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit profile-access.</param>
    /// <param name="limit">Số dòng tối đa cần trả về sau khi Application clamp.</param>
    /// <returns>Danh sách audit rows theo thứ tự mới nhất trước.</returns>
    Task<IReadOnlyList<PatientProfileAccessAuditEntry>> ListPatientProfileAccessAuditsAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Lưu một dòng audit hành động patient portal vào persistence tenant-scoped.
    /// </summary>
    /// <param name="entry">Audit entry đã được Application validate và chuẩn hóa.</param>
    /// <returns>Task hoàn tất khi audit row đã được ghi.</returns>
    Task InsertPatientPortalActionAuditAsync(PatientPortalActionAuditEntry entry);

    /// <summary>
    /// Đọc các audit action mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và audit rows.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit portal.</param>
    /// <param name="limit">Số dòng tối đa cần trả về sau khi đã được Application clamp.</param>
    /// <returns>Danh sách audit rows theo thứ tự mới nhất trước.</returns>
    Task<IReadOnlyList<PatientPortalActionAuditEntry>> ListPatientPortalActionAuditsAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Đọc các kết quả xét nghiệm mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và kết quả xét nghiệm.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="limit">Số dòng tối đa cần trả về sau khi Application clamp.</param>
    /// <returns>Danh sách kết quả xét nghiệm mới nhất trước.</returns>
    Task<IReadOnlyList<PatientLabResultEntry>> ListPatientLabResultsAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Đọc chi tiết một kết quả xét nghiệm của bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và kết quả xét nghiệm.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đọc.</param>
    /// <returns>Kết quả xét nghiệm nếu tồn tại trong đúng tenant/bệnh nhân; ngược lại trả null.</returns>
    Task<PatientLabResultEntry?> GetPatientLabResultAsync(Guid tenantId, Guid patientId, Guid labResultId);

    /// <summary>
    /// Đánh dấu một kết quả xét nghiệm đã đọc và ghi audit portal trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và kết quả xét nghiệm.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đã đọc.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đánh dấu đã đọc.</param>
    /// <param name="auditEntry">Audit entry ghi lại hành động mark-read của patient portal.</param>
    /// <returns>Kết quả xét nghiệm sau cập nhật nếu tồn tại trong đúng scope; ngược lại trả null.</returns>
    Task<PatientLabResultEntry?> MarkPatientLabResultReadAsync(Guid tenantId, Guid patientId, Guid labResultId, PatientPortalActionAuditEntry auditEntry);

    /// <summary>
    /// Đọc các cuộc trò chuyện patient portal mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="limit">Số thread tối đa cần trả về sau khi Application clamp.</param>
    /// <returns>Danh sách thread tin nhắn mới nhất trước.</returns>
    Task<IReadOnlyList<PatientMessageThreadEntry>> ListPatientMessageThreadsAsync(Guid tenantId, Guid patientId, int limit);

    /// <summary>
    /// Đọc chi tiết một thread tin nhắn của bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn cần đọc.</param>
    /// <returns>Thread tin nhắn nếu tồn tại trong đúng tenant/bệnh nhân; ngược lại trả null.</returns>
    Task<PatientMessageThreadEntry?> GetPatientMessageThreadAsync(Guid tenantId, Guid patientId, Guid threadId);

    /// <summary>
    /// Đánh dấu một thread tin nhắn đã đọc và ghi audit portal trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="threadId">ID thread tin nhắn cần đánh dấu đã đọc.</param>
    /// <param name="auditEntry">Audit entry ghi lại hành động mark-read của patient portal.</param>
    /// <returns>Thread tin nhắn sau cập nhật nếu tồn tại trong đúng scope; ngược lại trả null.</returns>
    Task<PatientMessageThreadEntry?> MarkPatientMessageThreadReadAsync(Guid tenantId, Guid patientId, Guid threadId, PatientPortalActionAuditEntry auditEntry);

    /// <summary>
    /// Thêm tin nhắn bệnh nhân vào thread patient portal và ghi audit trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân gửi tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn nhận nội dung mới.</param>
    /// <param name="message">Tin nhắn đã chuẩn hóa để append vào read-model JSON.</param>
    /// <param name="auditEntry">Audit entry ghi lại hành động gửi tin nhắn.</param>
    /// <returns>Thread tin nhắn sau cập nhật nếu tồn tại trong đúng scope; ngược lại trả null.</returns>
    Task<PatientMessageThreadEntry?> AppendPatientMessageAsync(
        Guid tenantId,
        Guid patientId,
        Guid threadId,
        PatientMessageAppendEntry message,
        PatientPortalActionAuditEntry auditEntry);
}

/// <summary>
/// Audit row ghi nhận hành động bệnh nhân thực hiện trong patient portal.
/// </summary>
/// <param name="Id">ID audit row.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và hành động portal.</param>
/// <param name="PatientId">Bệnh nhân mà hành động portal gắn với.</param>
/// <param name="ActionType">Loại hành động, ví dụ mark-read, download-pdf, request-support.</param>
/// <param name="Surface">Màn hình patient portal phát sinh hành động.</param>
/// <param name="TargetId">Đối tượng đích nếu có, ví dụ lab result id hoặc appointment id.</param>
/// <param name="TargetLabel">Nhãn hiển thị của đối tượng đích nếu có.</param>
/// <param name="Detail">Mô tả ngắn bối cảnh UI của hành động.</param>
/// <param name="AuditReason">Lý do audit bắt buộc để truy vết PII/patient action.</param>
/// <param name="ActorId">Actor thực hiện nếu có session/user context.</param>
/// <param name="CorrelationId">Correlation id nối request với Gateway/log.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi audit theo UTC.</param>
public sealed record PatientPortalActionAuditEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string ActionType,
    string Surface,
    string TargetId,
    string TargetLabel,
    string Detail,
    string AuditReason,
    string? ActorId,
    string? CorrelationId,
    DateTime CreatedAtUtc);

/// <summary>
/// Audit row ghi nhận Clinic Admin đọc hồ sơ PII của bệnh nhân.
/// </summary>
/// <param name="Id">ID audit row.</param>
/// <param name="TenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
/// <param name="PatientId">Bệnh nhân có hồ sơ được đọc.</param>
/// <param name="Section">Phần hồ sơ được mở, ví dụ profile-summary hoặc medical-background.</param>
/// <param name="Detail">Bối cảnh ngắn của thao tác đọc hồ sơ.</param>
/// <param name="AuditReason">Lý do audit bắt buộc để truy vết PII access.</param>
/// <param name="ActorId">Actor Clinic Admin nếu request có user context.</param>
/// <param name="CorrelationId">Correlation id nối request với Gateway/log.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi audit theo UTC.</param>
public sealed record PatientProfileAccessAuditEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string Section,
    string Detail,
    string AuditReason,
    string? ActorId,
    string? CorrelationId,
    DateTime CreatedAtUtc);

/// <summary>
/// Read-model kết quả xét nghiệm của bệnh nhân để patient portal hiển thị danh sách/chi tiết.
/// </summary>
/// <param name="Id">ID kết quả xét nghiệm.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và kết quả xét nghiệm.</param>
/// <param name="PatientId">Bệnh nhân mà kết quả xét nghiệm thuộc về.</param>
/// <param name="Name">Tên xét nghiệm hoặc gói xét nghiệm.</param>
/// <param name="ResultDate">Ngày kết quả được ghi nhận.</param>
/// <param name="OrderingDoctor">Bác sĩ chỉ định hoặc phụ trách đọc kết quả.</param>
/// <param name="Status">Trạng thái lâm sàng của kết quả: normal, abnormal hoặc pending.</param>
/// <param name="Unread">Cho biết bệnh nhân còn chưa đọc kết quả trên portal hay không.</param>
/// <param name="ValuesJson">Danh sách chỉ số xét nghiệm dạng JSON đã chuẩn hóa cho client.</param>
/// <param name="Notes">Ghi chú an toàn để hiển thị cho bệnh nhân.</param>
/// <param name="ReleasedAtUtc">Thời điểm kết quả được phát hành lên portal theo UTC.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo read-model theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật read-model theo UTC.</param>
public sealed record PatientLabResultEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string Name,
    DateOnly ResultDate,
    string OrderingDoctor,
    string Status,
    bool Unread,
    string ValuesJson,
    string Notes,
    DateTime? ReleasedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

/// <summary>
/// Read-model thread tin nhắn patient portal để hiển thị hội thoại giữa bệnh nhân và nhân viên y tế.
/// </summary>
/// <param name="Id">ID thread tin nhắn.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và thread.</param>
/// <param name="PatientId">Bệnh nhân mà thread tin nhắn thuộc về.</param>
/// <param name="DoctorName">Tên bác sĩ hoặc nhân viên y tế hiển thị trong thread.</param>
/// <param name="Specialty">Chuyên khoa hoặc nhóm chăm sóc hiển thị cho bệnh nhân.</param>
/// <param name="LastMessage">Nội dung preview tin nhắn cuối cùng.</param>
/// <param name="LastMessageAtUtc">Thời điểm tin nhắn cuối cùng theo UTC.</param>
/// <param name="UnreadCount">Số tin nhắn bệnh nhân chưa đọc.</param>
/// <param name="MessagesJson">Danh sách tin nhắn dạng JSON đã chuẩn hóa cho client.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo thread theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật thread theo UTC.</param>
public sealed record PatientMessageThreadEntry(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string DoctorName,
    string Specialty,
    string LastMessage,
    DateTime LastMessageAtUtc,
    int UnreadCount,
    string MessagesJson,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

/// <summary>
/// Tin nhắn bệnh nhân gửi từ patient portal để append vào read-model thread hiện tại.
/// </summary>
/// <param name="Id">ID tin nhắn sinh ở Application layer để trace ổn định.</param>
/// <param name="Body">Nội dung tin nhắn đã trim và validate.</param>
/// <param name="AttachmentName">Tên file đính kèm an toàn nếu FE gửi metadata cục bộ.</param>
/// <param name="SentAtUtc">Thời điểm gửi tin nhắn theo UTC.</param>
public sealed record PatientMessageAppendEntry(
    Guid Id,
    string Body,
    string? AttachmentName,
    DateTime SentAtUtc);
