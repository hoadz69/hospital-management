using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Customer;

namespace CustomerService.Application.ClinicalRecords;

/// <summary>
/// Handler xử lý nghiệp vụ hồ sơ khám bệnh APSO, đơn thuốc điện tử và tệp đính kèm theo tenant.
/// </summary>
public sealed class ClinicalRecordHandler
{
    private const string PostgresSource = "postgresql-live";
    private const int DefaultListLimit = 50;
    private const int MaxListLimit = 100;

    private readonly IClinicalRecordRepository _repository;

    /// <summary>
    /// Khởi tạo handler với repository hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="repository">Repository lưu trữ hồ sơ khám bệnh, đơn thuốc và tệp đính kèm.</param>
    public ClinicalRecordHandler(IClinicalRecordRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Liệt kê hồ sơ khám bệnh APSO của tenant (tùy chọn lọc theo bệnh nhân).
    /// </summary>
    public async Task<Result<ClinicalRecordListResponse>> ListRecordsAsync(
        Guid tenantId,
        Guid? patientId,
        int? limit,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordListResponse>("tenantId", "Tenant id is required.");
        }

        if (patientId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordListResponse>("patientId", "Patient id must be a valid non-empty GUID.");
        }

        var safeLimit = Math.Clamp(limit ?? DefaultListLimit, 1, MaxListLimit);
        var items = await _repository.ListRecordsAsync(tenantId, patientId, safeLimit, cancellationToken);
        return Result<ClinicalRecordListResponse>.Success(new ClinicalRecordListResponse(
            items,
            items.Count,
            PostgresSource));
    }

    /// <summary>
    /// Lấy chi tiết hồ sơ khám bệnh APSO kèm đơn thuốc và tệp đính kèm.
    /// </summary>
    public async Task<Result<ClinicalRecordDetailResponse>> GetRecordAsync(
        Guid tenantId,
        Guid recordId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("tenantId", "Tenant id is required.");
        }

        if (recordId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("recordId", "Clinical record id is required.");
        }

        var detail = await _repository.GetRecordDetailAsync(tenantId, recordId, cancellationToken);
        return detail is null
            ? NotFoundError("clinical_records.not_found", "Clinical record was not found in this tenant.")
            : Result<ClinicalRecordDetailResponse>.Success(detail);
    }

    /// <summary>
    /// Tạo mới hồ sơ khám bệnh APSO cho bệnh nhân thuộc tenant.
    /// </summary>
    public async Task<Result<ClinicalRecordDetailResponse>> CreateRecordAsync(
        Guid tenantId,
        CreateClinicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("tenantId", "Tenant id is required.");
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request.PatientId == Guid.Empty)
        {
            errors["patientId"] = ["Patient id is required."];
        }

        if (string.IsNullOrWhiteSpace(request.VisitSummary))
        {
            errors["visitSummary"] = ["Visit summary is required."];
        }

        if (string.IsNullOrWhiteSpace(request.DoctorName))
        {
            errors["doctorName"] = ["Doctor name is required."];
        }

        var status = string.IsNullOrWhiteSpace(request.Status)
            ? ClinicalRecordStatusCodes.Draft
            : request.Status.Trim().ToLowerInvariant();

        if (status is not (ClinicalRecordStatusCodes.Draft or ClinicalRecordStatusCodes.InReview))
        {
            errors["status"] = ["Initial clinical record status must be 'draft' or 'in_review'."];
        }

        if (errors.Count > 0)
        {
            return Result<ClinicalRecordDetailResponse>.Failure(new Error(
                "clinical_records.validation",
                "Invalid clinical record request.",
                errors));
        }

        var now = DateTimeOffset.UtcNow;
        var visitCode = string.IsNullOrWhiteSpace(request.VisitCode)
            ? $"VIS-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"
            : request.VisitCode.Trim();

        var created = await _repository.CreateRecordAsync(
            new CreateClinicalRecordModel(
                Guid.NewGuid(),
                tenantId,
                request.PatientId,
                visitCode,
                request.VisitSummary.Trim(),
                request.DoctorName.Trim(),
                request.VisitDate ?? now,
                status,
                request.AssessmentText?.Trim() ?? string.Empty,
                request.PlanText?.Trim() ?? string.Empty,
                request.SubjectiveText?.Trim() ?? string.Empty,
                request.ObjectiveText?.Trim() ?? string.Empty,
                now),
            cancellationToken);

        return created is null
            ? NotFoundError("clinical_records.patient_not_found", "Patient was not found in this tenant.")
            : Result<ClinicalRecordDetailResponse>.Success(created);
    }

    /// <summary>
    /// Cập nhật nội dung APSO của hồ sơ khám bệnh; từ chối sửa hồ sơ đã ký nếu không phải hiệu chỉnh tường minh có lý do audit.
    /// </summary>
    public async Task<Result<ClinicalRecordDetailResponse>> UpdateRecordAsync(
        Guid tenantId,
        Guid recordId,
        UpdateClinicalRecordRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("tenantId", "Tenant id is required.");
        }

        if (recordId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("recordId", "Clinical record id is required.");
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(request.VisitSummary))
        {
            errors["visitSummary"] = ["Visit summary is required."];
        }

        if (string.IsNullOrWhiteSpace(request.DoctorName))
        {
            errors["doctorName"] = ["Doctor name is required."];
        }

        if (errors.Count > 0)
        {
            return Result<ClinicalRecordDetailResponse>.Failure(new Error(
                "clinical_records.validation",
                "Invalid clinical record update request.",
                errors));
        }

        var existing = await _repository.GetRecordDetailAsync(tenantId, recordId, cancellationToken);
        if (existing is null)
        {
            return NotFoundError("clinical_records.not_found", "Clinical record was not found in this tenant.");
        }

        string nextStatus;
        if (existing.Status is ClinicalRecordStatusCodes.Signed or ClinicalRecordStatusCodes.Amended)
        {
            if (!request.IsAmendment)
            {
                return Result<ClinicalRecordDetailResponse>.Failure(new Error(
                    "clinical_records.signed_locked",
                    "Signed clinical record cannot be modified unless isAmendment is true with an auditReason."));
            }

            if (string.IsNullOrWhiteSpace(request.AuditReason))
            {
                return ValidationError<ClinicalRecordDetailResponse>("auditReason", "Audit reason is required when amending a signed clinical record.");
            }

            nextStatus = ClinicalRecordStatusCodes.Amended;
        }
        else
        {
            nextStatus = existing.Status;
        }

        var updated = await _repository.UpdateRecordAsync(
            new UpdateClinicalRecordModel(
                tenantId,
                recordId,
                request.VisitSummary.Trim(),
                request.DoctorName.Trim(),
                request.VisitDate,
                request.AssessmentText?.Trim() ?? string.Empty,
                request.PlanText?.Trim() ?? string.Empty,
                request.SubjectiveText?.Trim() ?? string.Empty,
                request.ObjectiveText?.Trim() ?? string.Empty,
                nextStatus,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return updated is null
            ? NotFoundError("clinical_records.not_found", "Clinical record was not found in this tenant.")
            : Result<ClinicalRecordDetailResponse>.Success(updated);
    }

    /// <summary>
    /// Ký xác nhận hoàn tất hồ sơ khám bệnh APSO (<c>draft</c>/<c>in_review</c> -&gt; <c>signed</c>).
    /// </summary>
    public async Task<Result<ClinicalRecordDetailResponse>> SignRecordAsync(
        Guid tenantId,
        Guid recordId,
        SignClinicalRecordRequest request,
        string? actorId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("tenantId", "Tenant id is required.");
        }

        if (recordId == Guid.Empty)
        {
            return ValidationError<ClinicalRecordDetailResponse>("recordId", "Clinical record id is required.");
        }

        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return ValidationError<ClinicalRecordDetailResponse>("auditReason", "Audit reason is required to sign a clinical record.");
        }

        var existing = await _repository.GetRecordDetailAsync(tenantId, recordId, cancellationToken);
        if (existing is null)
        {
            return NotFoundError("clinical_records.not_found", "Clinical record was not found in this tenant.");
        }

        if (existing.Status is not (ClinicalRecordStatusCodes.Draft or ClinicalRecordStatusCodes.InReview))
        {
            return Result<ClinicalRecordDetailResponse>.Failure(new Error(
                "clinical_records.already_signed",
                $"Clinical record in status '{existing.Status}' cannot be signed again."));
        }

        var signedBy = !string.IsNullOrWhiteSpace(request.SignedBy)
            ? request.SignedBy.Trim()
            : !string.IsNullOrWhiteSpace(actorId)
                ? actorId.Trim()
                : existing.DoctorName;

        var signed = await _repository.SignRecordAsync(
            new SignClinicalRecordModel(
                tenantId,
                recordId,
                signedBy,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return signed is null
            ? NotFoundError("clinical_records.not_found", "Clinical record was not found in this tenant.")
            : Result<ClinicalRecordDetailResponse>.Success(signed);
    }

    /// <summary>
    /// Tạo đơn thuốc điện tử (e-Prescribe) gắn với hồ sơ khám bệnh APSO.
    /// </summary>
    public async Task<Result<ClinicalPrescriptionResponse>> CreatePrescriptionAsync(
        Guid tenantId,
        Guid recordId,
        CreateClinicalPrescriptionRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<ClinicalPrescriptionResponse>.Failure(new Error(
                "clinical_records.validation",
                "Tenant id is required.",
                new Dictionary<string, string[]> { ["tenantId"] = ["Tenant id is required."] }));
        }

        if (recordId == Guid.Empty)
        {
            return Result<ClinicalPrescriptionResponse>.Failure(new Error(
                "clinical_records.validation",
                "Clinical record id is required.",
                new Dictionary<string, string[]> { ["recordId"] = ["Clinical record id is required."] }));
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(request.PrescribedBy))
        {
            errors["prescribedBy"] = ["PrescribedBy is required."];
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            errors["items"] = ["At least one medication item is required."];
        }
        else
        {
            for (var i = 0; i < request.Items.Count; i++)
            {
                var item = request.Items[i];
                if (string.IsNullOrWhiteSpace(item.MedicationName)
                    || string.IsNullOrWhiteSpace(item.Dosage)
                    || string.IsNullOrWhiteSpace(item.Frequency)
                    || item.DurationDays <= 0)
                {
                    errors["items"] = [$"Prescription item at index {i} must include medicationName, dosage, frequency, and durationDays > 0."];
                    break;
                }
            }
        }

        var status = string.IsNullOrWhiteSpace(request.Status)
            ? ClinicalPrescriptionStatusCodes.Active
            : request.Status.Trim().ToLowerInvariant();

        if (!ClinicalPrescriptionStatusCodes.All.Contains(status, StringComparer.Ordinal))
        {
            errors["status"] = ["Prescription status must be draft, active, dispensed, or cancelled."];
        }

        if (errors.Count > 0)
        {
            return Result<ClinicalPrescriptionResponse>.Failure(new Error(
                "clinical_records.validation",
                "Invalid prescription request.",
                errors));
        }

        var normalizedItems = request.Items!
            .Select(item => new ClinicalPrescriptionItemDto(
                item.MedicationName.Trim(),
                item.Dosage.Trim(),
                item.Frequency.Trim(),
                item.DurationDays,
                item.Instructions?.Trim() ?? string.Empty))
            .ToArray();

        var created = await _repository.CreatePrescriptionAsync(
            new CreateClinicalPrescriptionModel(
                Guid.NewGuid(),
                tenantId,
                recordId,
                request.PrescribedBy.Trim(),
                request.Diagnosis?.Trim() ?? string.Empty,
                normalizedItems,
                request.Notes?.Trim() ?? string.Empty,
                status,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return created is null
            ? Result<ClinicalPrescriptionResponse>.Failure(new Error(
                "clinical_records.not_found",
                "Clinical record was not found in this tenant."))
            : Result<ClinicalPrescriptionResponse>.Success(created);
    }

    /// <summary>
    /// Lưu metadata tệp đính kèm cận lâm sàng cho hồ sơ khám bệnh APSO.
    /// </summary>
    public async Task<Result<ClinicalRecordAttachmentResponse>> CreateAttachmentAsync(
        Guid tenantId,
        Guid recordId,
        CreateClinicalRecordAttachmentRequest request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<ClinicalRecordAttachmentResponse>.Failure(new Error(
                "clinical_records.validation",
                "Tenant id is required.",
                new Dictionary<string, string[]> { ["tenantId"] = ["Tenant id is required."] }));
        }

        if (recordId == Guid.Empty)
        {
            return Result<ClinicalRecordAttachmentResponse>.Failure(new Error(
                "clinical_records.validation",
                "Clinical record id is required.",
                new Dictionary<string, string[]> { ["recordId"] = ["Clinical record id is required."] }));
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            errors["fileName"] = ["File name is required."];
        }

        if (string.IsNullOrWhiteSpace(request.ContentType))
        {
            errors["contentType"] = ["Content type is required."];
        }

        if (request.FileSizeBytes < 0)
        {
            errors["fileSizeBytes"] = ["File size must be greater than or equal to 0."];
        }

        if (string.IsNullOrWhiteSpace(request.StorageKey))
        {
            errors["storageKey"] = ["Storage key is required."];
        }

        if (string.IsNullOrWhiteSpace(request.UploadedBy))
        {
            errors["uploadedBy"] = ["UploadedBy is required."];
        }

        if (errors.Count > 0)
        {
            return Result<ClinicalRecordAttachmentResponse>.Failure(new Error(
                "clinical_records.validation",
                "Invalid clinical attachment request.",
                errors));
        }

        var category = string.IsNullOrWhiteSpace(request.Category)
            ? "diagnostic"
            : request.Category.Trim().ToLowerInvariant();

        var created = await _repository.CreateAttachmentAsync(
            new CreateClinicalRecordAttachmentModel(
                Guid.NewGuid(),
                tenantId,
                recordId,
                request.FileName.Trim(),
                request.ContentType.Trim(),
                request.FileSizeBytes,
                request.StorageKey.Trim(),
                category,
                request.UploadedBy.Trim(),
                DateTimeOffset.UtcNow),
            cancellationToken);

        return created is null
            ? Result<ClinicalRecordAttachmentResponse>.Failure(new Error(
                "clinical_records.not_found",
                "Clinical record was not found in this tenant."))
            : Result<ClinicalRecordAttachmentResponse>.Success(created);
    }

    private static Result<T> ValidationError<T>(string field, string message) =>
        Result<T>.Failure(new Error(
            "clinical_records.validation",
            message,
            new Dictionary<string, string[]> { [field] = [message] }));

    private static Result<ClinicalRecordDetailResponse> NotFoundError(string code, string message) =>
        Result<ClinicalRecordDetailResponse>.Failure(new Error(code, message));
}
