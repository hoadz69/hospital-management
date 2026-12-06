namespace ClinicSaaS.Contracts.Customer;

/// <summary>
/// Mã trạng thái chuẩn hóa của hồ sơ khám bệnh APSO.
/// </summary>
public static class ClinicalRecordStatusCodes
{
    /// <summary>
    /// Hồ sơ đang ở trạng thái bản nháp, cho phép chỉnh sửa tự do.
    /// </summary>
    public const string Draft = "draft";

    /// <summary>
    /// Hồ sơ đang chờ bác sĩ rà soát trước khi ký số.
    /// </summary>
    public const string InReview = "in_review";

    /// <summary>
    /// Hồ sơ đã được ký xác nhận, không cho sửa trực tiếp trừ khi tạo bản hiệu chỉnh.
    /// </summary>
    public const string Signed = "signed";

    /// <summary>
    /// Hồ sơ đã được bổ sung/hiệu chỉnh sau khi ký.
    /// </summary>
    public const string Amended = "amended";

    /// <summary>
    /// Danh sách đầy đủ các trạng thái hợp lệ của hồ sơ khám bệnh.
    /// </summary>
    public static readonly string[] All =
    [
        Draft,
        InReview,
        Signed,
        Amended
    ];
}

/// <summary>
/// Mã trạng thái chuẩn hóa của đơn thuốc điện tử gắn với hồ sơ khám.
/// </summary>
public static class ClinicalPrescriptionStatusCodes
{
    /// <summary>
    /// Đơn thuốc đang soạn nháp.
    /// </summary>
    public const string Draft = "draft";

    /// <summary>
    /// Đơn thuốc đang có hiệu lực cho bệnh nhân.
    /// </summary>
    public const string Active = "active";

    /// <summary>
    /// Đơn thuốc đã cấp phát xong.
    /// </summary>
    public const string Dispensed = "dispensed";

    /// <summary>
    /// Đơn thuốc đã bị hủy.
    /// </summary>
    public const string Cancelled = "cancelled";

    /// <summary>
    /// Danh sách đầy đủ các trạng thái hợp lệ của đơn thuốc điện tử.
    /// </summary>
    public static readonly string[] All =
    [
        Draft,
        Active,
        Dispensed,
        Cancelled
    ];
}

/// <summary>
/// Một dòng thuốc trong đơn thuốc điện tử (e-Prescribe) thuộc hồ sơ khám bệnh.
/// </summary>
/// <param name="MedicationName">Tên thuốc hoặc hoạt chất cần kê đơn.</param>
/// <param name="Dosage">Hàm lượng hoặc liều dùng mỗi lần, ví dụ 5mg.</param>
/// <param name="Frequency">Tần suất sử dụng trong ngày, ví dụ 1 lần/ngày sáng.</param>
/// <param name="DurationDays">Số ngày dùng thuốc theo liệu trình.</param>
/// <param name="Instructions">Hướng dẫn sử dụng chi tiết cho bệnh nhân.</param>
public sealed record ClinicalPrescriptionItemDto(
    string MedicationName,
    string Dosage,
    string Frequency,
    int DurationDays,
    string Instructions);

/// <summary>
/// Response thông tin một đơn thuốc điện tử gắn với hồ sơ khám bệnh.
/// </summary>
/// <param name="Id">Định danh đơn thuốc.</param>
/// <param name="TenantId">Tenant sở hữu hồ sơ và đơn thuốc.</param>
/// <param name="ClinicalRecordId">Định danh hồ sơ khám bệnh APSO cha.</param>
/// <param name="PatientId">Định danh bệnh nhân được kê đơn.</param>
/// <param name="PrescribedBy">Tên bác sĩ hoặc nhân viên y tế kê đơn.</param>
/// <param name="Diagnosis">Chẩn đoán lâm sàng gắn với đơn thuốc.</param>
/// <param name="Items">Danh sách thuốc trong đơn.</param>
/// <param name="Notes">Ghi chú bổ sung cho bệnh nhân hoặc nhà thuốc.</param>
/// <param name="Status">Trạng thái đơn thuốc: draft, active, dispensed hoặc cancelled.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo đơn thuốc theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật đơn thuốc gần nhất theo UTC.</param>
public sealed record ClinicalPrescriptionResponse(
    Guid Id,
    Guid TenantId,
    Guid ClinicalRecordId,
    Guid PatientId,
    string PrescribedBy,
    string Diagnosis,
    IReadOnlyList<ClinicalPrescriptionItemDto> Items,
    string Notes,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Request tạo đơn thuốc điện tử mới cho một hồ sơ khám bệnh.
/// </summary>
/// <param name="PrescribedBy">Tên bác sĩ kê đơn.</param>
/// <param name="Diagnosis">Chẩn đoán đi kèm đơn thuốc.</param>
/// <param name="Items">Danh sách thuốc cần kê trong đơn.</param>
/// <param name="Notes">Ghi chú bổ sung nếu có.</param>
/// <param name="Status">Trạng thái khởi tạo mong muốn (mặc định active).</param>
/// <param name="AuditReason">Lý do audit khi phát hành đơn thuốc.</param>
public sealed record CreateClinicalPrescriptionRequest(
    string PrescribedBy,
    string Diagnosis,
    IReadOnlyList<ClinicalPrescriptionItemDto> Items,
    string? Notes,
    string? Status,
    string? AuditReason);

/// <summary>
/// Metadata của tệp đính kèm cận lâm sàng gắn với hồ sơ khám bệnh.
/// </summary>
/// <param name="Id">Định danh tệp đính kèm.</param>
/// <param name="TenantId">Tenant sở hữu tệp đính kèm.</param>
/// <param name="ClinicalRecordId">Định danh hồ sơ khám bệnh cha.</param>
/// <param name="FileName">Tên tệp hiển thị cho bác sĩ và điều dưỡng.</param>
/// <param name="ContentType">MIME content type của tệp, ví dụ application/pdf.</param>
/// <param name="FileSizeBytes">Kích thước tệp tính theo byte.</param>
/// <param name="StorageKey">Khóa lưu trữ an toàn dùng để tra cứu hoặc tải tệp.</param>
/// <param name="Category">Nhóm tài liệu, ví dụ diagnostic, imaging hoặc lab.</param>
/// <param name="UploadedBy">Người tải tệp lên hồ sơ.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi nhận metadata tệp theo UTC.</param>
public sealed record ClinicalRecordAttachmentResponse(
    Guid Id,
    Guid TenantId,
    Guid ClinicalRecordId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string StorageKey,
    string Category,
    string UploadedBy,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Request lưu metadata tệp đính kèm cho hồ sơ khám bệnh.
/// </summary>
/// <param name="FileName">Tên tệp đính kèm.</param>
/// <param name="ContentType">MIME content type của tệp.</param>
/// <param name="FileSizeBytes">Kích thước tệp theo byte.</param>
/// <param name="StorageKey">Khóa lưu trữ của tệp.</param>
/// <param name="Category">Nhóm tài liệu đính kèm (mặc định diagnostic).</param>
/// <param name="UploadedBy">Người thực hiện đính kèm.</param>
/// <param name="AuditReason">Lý do audit khi gắn tệp vào hồ sơ y tế.</param>
public sealed record CreateClinicalRecordAttachmentRequest(
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string StorageKey,
    string? Category,
    string UploadedBy,
    string? AuditReason);

/// <summary>
/// Thông tin tóm tắt một hồ sơ khám bệnh APSO trong danh sách theo tenant/bệnh nhân.
/// </summary>
/// <param name="Id">Định danh hồ sơ khám bệnh.</param>
/// <param name="TenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
/// <param name="PatientId">Định danh bệnh nhân của lần khám.</param>
/// <param name="PatientName">Tên bệnh nhân hiển thị trên ngữ cảnh lần khám.</param>
/// <param name="VisitCode">Mã lần khám duy nhất trong ngữ cảnh vận hành.</param>
/// <param name="VisitSummary">Tóm tắt ngắn gọn lần khám (chuyên khoa, giờ khám, bác sĩ).</param>
/// <param name="DoctorName">Bác sĩ phụ trách khám.</param>
/// <param name="VisitDate">Thời điểm khám theo UTC.</param>
/// <param name="Status">Trạng thái hồ sơ: draft, in_review, signed hoặc amended.</param>
/// <param name="AssessmentText">Nội dung mục A — Assessment (đánh giá và chẩn đoán).</param>
/// <param name="PlanText">Nội dung mục P — Plan (kế hoạch điều trị và theo dõi).</param>
/// <param name="SubjectiveText">Nội dung mục S — Subjective (triệu chứng chủ quan).</param>
/// <param name="ObjectiveText">Nội dung mục O — Objective (kết quả khám khách quan).</param>
/// <param name="SignedBy">Bác sĩ đã ký xác nhận hồ sơ, null nếu chưa ký.</param>
/// <param name="SignedAtUtc">Thời điểm ký hồ sơ theo UTC, null nếu chưa ký.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo hồ sơ theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật hồ sơ gần nhất theo UTC.</param>
public sealed record ClinicalRecordSummaryResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string PatientName,
    string VisitCode,
    string VisitSummary,
    string DoctorName,
    DateTimeOffset VisitDate,
    string Status,
    string AssessmentText,
    string PlanText,
    string SubjectiveText,
    string ObjectiveText,
    string? SignedBy,
    DateTimeOffset? SignedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Danh sách hồ sơ khám bệnh APSO thuộc phạm vi tenant.
/// </summary>
/// <param name="Items">Danh sách hồ sơ khám bệnh khớp bộ lọc.</param>
/// <param name="Total">Tổng số hồ sơ trả về.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicalRecordListResponse(
    IReadOnlyList<ClinicalRecordSummaryResponse> Items,
    int Total,
    string Source);

/// <summary>
/// Chi tiết đầy đủ hồ sơ khám bệnh APSO kèm đơn thuốc điện tử và tệp đính kèm.
/// </summary>
/// <param name="Id">Định danh hồ sơ khám bệnh.</param>
/// <param name="TenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
/// <param name="PatientId">Định danh bệnh nhân của lần khám.</param>
/// <param name="PatientName">Tên bệnh nhân hiển thị trên ngữ cảnh lần khám.</param>
/// <param name="VisitCode">Mã lần khám.</param>
/// <param name="VisitSummary">Tóm tắt lần khám.</param>
/// <param name="DoctorName">Bác sĩ phụ trách khám.</param>
/// <param name="VisitDate">Thời điểm khám theo UTC.</param>
/// <param name="Status">Trạng thái hồ sơ: draft, in_review, signed hoặc amended.</param>
/// <param name="AssessmentText">Nội dung mục A — Assessment.</param>
/// <param name="PlanText">Nội dung mục P — Plan.</param>
/// <param name="SubjectiveText">Nội dung mục S — Subjective.</param>
/// <param name="ObjectiveText">Nội dung mục O — Objective.</param>
/// <param name="SignedBy">Bác sĩ đã ký xác nhận hồ sơ nếu có.</param>
/// <param name="SignedAtUtc">Thời điểm ký xác nhận hồ sơ theo UTC nếu có.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo hồ sơ theo UTC.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật gần nhất theo UTC.</param>
/// <param name="Prescriptions">Danh sách đơn thuốc điện tử thuộc hồ sơ này.</param>
/// <param name="Attachments">Danh sách metadata tệp đính kèm thuộc hồ sơ này.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live.</param>
public sealed record ClinicalRecordDetailResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string PatientName,
    string VisitCode,
    string VisitSummary,
    string DoctorName,
    DateTimeOffset VisitDate,
    string Status,
    string AssessmentText,
    string PlanText,
    string SubjectiveText,
    string ObjectiveText,
    string? SignedBy,
    DateTimeOffset? SignedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<ClinicalPrescriptionResponse> Prescriptions,
    IReadOnlyList<ClinicalRecordAttachmentResponse> Attachments,
    string Source);

/// <summary>
/// Request tạo mới một hồ sơ khám bệnh APSO cho bệnh nhân trong tenant.
/// </summary>
/// <param name="PatientId">Định danh bệnh nhân được lập hồ sơ khám.</param>
/// <param name="VisitCode">Mã lần khám (nếu bỏ trống service có thể tự sinh).</param>
/// <param name="VisitSummary">Tóm tắt ngắn gọn lần khám.</param>
/// <param name="DoctorName">Tên bác sĩ phụ trách khám.</param>
/// <param name="VisitDate">Thời điểm khám; mặc định UTC hiện tại nếu null.</param>
/// <param name="Status">Trạng thái khởi tạo (mặc định draft).</param>
/// <param name="AssessmentText">Nội dung mục Assessment.</param>
/// <param name="PlanText">Nội dung mục Plan.</param>
/// <param name="SubjectiveText">Nội dung mục Subjective.</param>
/// <param name="ObjectiveText">Nội dung mục Objective.</param>
/// <param name="AuditReason">Lý do audit khi lập hồ sơ khám bệnh.</param>
public sealed record CreateClinicalRecordRequest(
    Guid PatientId,
    string? VisitCode,
    string VisitSummary,
    string DoctorName,
    DateTimeOffset? VisitDate,
    string? Status,
    string? AssessmentText,
    string? PlanText,
    string? SubjectiveText,
    string? ObjectiveText,
    string? AuditReason);

/// <summary>
/// Request cập nhật nội dung APSO của hồ sơ khám bệnh.
/// </summary>
/// <param name="VisitSummary">Tóm tắt lần khám cập nhật.</param>
/// <param name="DoctorName">Tên bác sĩ phụ trách cập nhật.</param>
/// <param name="VisitDate">Thời điểm khám nếu cần điều chỉnh.</param>
/// <param name="AssessmentText">Nội dung mục A — Assessment.</param>
/// <param name="PlanText">Nội dung mục P — Plan.</param>
/// <param name="SubjectiveText">Nội dung mục S — Subjective.</param>
/// <param name="ObjectiveText">Nội dung mục O — Objective.</param>
/// <param name="IsAmendment">Cho biết thao tác này là hiệu chỉnh tường minh cho hồ sơ đã ký hay không.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi hiệu chỉnh hồ sơ đã ký hoặc ghi nhận thay đổi y khoa.</param>
public sealed record UpdateClinicalRecordRequest(
    string VisitSummary,
    string DoctorName,
    DateTimeOffset? VisitDate,
    string AssessmentText,
    string PlanText,
    string SubjectiveText,
    string ObjectiveText,
    bool IsAmendment,
    string? AuditReason);

/// <summary>
/// Request ký xác nhận hoàn tất hồ sơ khám bệnh APSO.
/// </summary>
/// <param name="SignedBy">Tên hoặc mã định danh bác sĩ thực hiện ký hồ sơ.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ký xác nhận hồ sơ y khoa.</param>
public sealed record SignClinicalRecordRequest(
    string? SignedBy,
    string AuditReason);
