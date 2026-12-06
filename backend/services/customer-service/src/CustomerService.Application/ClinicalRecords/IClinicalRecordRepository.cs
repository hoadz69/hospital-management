using ClinicSaaS.Contracts.Customer;

namespace CustomerService.Application.ClinicalRecords;

/// <summary>
/// Repository quản lý hồ sơ khám bệnh APSO, đơn thuốc điện tử và tệp đính kèm theo tenant.
/// </summary>
public interface IClinicalRecordRepository
{
    /// <summary>
    /// Liệt kê danh sách hồ sơ khám bệnh APSO của tenant (có thể lọc theo bệnh nhân).
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu dữ liệu.</param>
    /// <param name="patientId">Định danh bệnh nhân nếu muốn lọc theo một bệnh nhân.</param>
    /// <param name="limit">Số bản ghi tối đa trả về.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Danh sách tóm tắt hồ sơ khám bệnh sắp theo thời gian khám mới nhất.</returns>
    Task<IReadOnlyList<ClinicalRecordSummaryResponse>> ListRecordsAsync(
        Guid tenantId,
        Guid? patientId,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lấy chi tiết hồ sơ khám bệnh APSO kèm đơn thuốc điện tử và tệp đính kèm.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ.</param>
    /// <param name="recordId">Định danh hồ sơ khám bệnh.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Chi tiết hồ sơ nếu tồn tại trong đúng tenant; null nếu không tìm thấy.</returns>
    Task<ClinicalRecordDetailResponse?> GetRecordDetailAsync(
        Guid tenantId,
        Guid recordId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tạo mới một hồ sơ khám bệnh APSO trong tenant.
    /// </summary>
    /// <param name="model">Dữ liệu hồ sơ đã được Application validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Chi tiết hồ sơ vừa tạo; null nếu bệnh nhân không tồn tại trong tenant.</returns>
    Task<ClinicalRecordDetailResponse?> CreateRecordAsync(
        CreateClinicalRecordModel model,
        CancellationToken cancellationToken);

    /// <summary>
    /// Cập nhật nội dung APSO hoặc hiệu chỉnh hồ sơ khám bệnh.
    /// </summary>
    /// <param name="model">Dữ liệu cập nhật đã được Application validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Chi tiết hồ sơ sau cập nhật; null nếu không tìm thấy hồ sơ trong tenant.</returns>
    Task<ClinicalRecordDetailResponse?> UpdateRecordAsync(
        UpdateClinicalRecordModel model,
        CancellationToken cancellationToken);

    /// <summary>
    /// Ký xác nhận hồ sơ khám bệnh APSO, chuyển trạng thái sang <c>signed</c>.
    /// </summary>
    /// <param name="model">Thông tin ký xác nhận đã validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Chi tiết hồ sơ sau khi ký; null nếu không tìm thấy hồ sơ trong tenant.</returns>
    Task<ClinicalRecordDetailResponse?> SignRecordAsync(
        SignClinicalRecordModel model,
        CancellationToken cancellationToken);

    /// <summary>
    /// Tạo đơn thuốc điện tử gắn với một hồ sơ khám bệnh APSO trong tenant.
    /// </summary>
    /// <param name="model">Thông tin đơn thuốc đã validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Đơn thuốc vừa tạo; null nếu hồ sơ khám bệnh không tồn tại trong tenant.</returns>
    Task<ClinicalPrescriptionResponse?> CreatePrescriptionAsync(
        CreateClinicalPrescriptionModel model,
        CancellationToken cancellationToken);

    /// <summary>
    /// Lưu metadata tệp đính kèm cận lâm sàng cho hồ sơ khám bệnh APSO trong tenant.
    /// </summary>
    /// <param name="model">Metadata tệp đính kèm đã validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác.</param>
    /// <returns>Metadata tệp vừa lưu; null nếu hồ sơ khám bệnh không tồn tại trong tenant.</returns>
    Task<ClinicalRecordAttachmentResponse?> CreateAttachmentAsync(
        CreateClinicalRecordAttachmentModel model,
        CancellationToken cancellationToken);
}

/// <summary>
/// Model nội bộ để tạo hồ sơ khám bệnh APSO mới.
/// </summary>
public sealed record CreateClinicalRecordModel(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string VisitCode,
    string VisitSummary,
    string DoctorName,
    DateTimeOffset VisitDate,
    string Status,
    string AssessmentText,
    string PlanText,
    string SubjectiveText,
    string ObjectiveText,
    DateTimeOffset NowUtc);

/// <summary>
/// Model nội bộ để cập nhật hoặc hiệu chỉnh hồ sơ khám bệnh APSO.
/// </summary>
public sealed record UpdateClinicalRecordModel(
    Guid TenantId,
    Guid RecordId,
    string VisitSummary,
    string DoctorName,
    DateTimeOffset? VisitDate,
    string AssessmentText,
    string PlanText,
    string SubjectiveText,
    string ObjectiveText,
    string NextStatus,
    DateTimeOffset NowUtc);

/// <summary>
/// Model nội bộ để ký xác nhận hồ sơ khám bệnh APSO.
/// </summary>
public sealed record SignClinicalRecordModel(
    Guid TenantId,
    Guid RecordId,
    string SignedBy,
    DateTimeOffset SignedAtUtc);

/// <summary>
/// Model nội bộ để tạo đơn thuốc điện tử cho hồ sơ khám bệnh.
/// </summary>
public sealed record CreateClinicalPrescriptionModel(
    Guid Id,
    Guid TenantId,
    Guid ClinicalRecordId,
    string PrescribedBy,
    string Diagnosis,
    IReadOnlyList<ClinicalPrescriptionItemDto> Items,
    string Notes,
    string Status,
    DateTimeOffset NowUtc);

/// <summary>
/// Model nội bộ để lưu metadata tệp đính kèm cho hồ sơ khám bệnh.
/// </summary>
public sealed record CreateClinicalRecordAttachmentModel(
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
