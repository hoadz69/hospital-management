using System.Data;
using System.Text.Json;
using ClinicSaaS.Contracts.Customer;
using CustomerService.Application.ClinicalRecords;
using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CustomerService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql quản lý hồ sơ khám bệnh APSO, đơn thuốc điện tử và tệp đính kèm.
/// </summary>
public sealed class DapperClinicalRecordRepository : IClinicalRecordRepository
{
    private const string PostgresSource = "postgresql-live";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Func<IDbConnection> _connectionFactory;

    public DapperClinicalRecordRepository(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CustomerDb")
            ?? throw new InvalidOperationException("Thieu connection string CustomerDb.");
        _connectionFactory = () => new NpgsqlConnection(connectionString);
    }

    internal DapperClinicalRecordRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ClinicalRecordSummaryResponse>> ListRecordsAsync(
        Guid tenantId,
        Guid? patientId,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var rows = await db.QueryAsync<ClinicalRecordRow>(
            new CommandDefinition(
                """
                SELECT
                    r.id AS Id,
                    r.tenant_id AS TenantId,
                    r.patient_id AS PatientId,
                    COALESCE(p.full_name, '') AS PatientName,
                    r.visit_code AS VisitCode,
                    r.visit_summary AS VisitSummary,
                    r.doctor_name AS DoctorName,
                    r.visit_date AS VisitDate,
                    r.status AS Status,
                    r.assessment_text AS AssessmentText,
                    r.plan_text AS PlanText,
                    r.subjective_text AS SubjectiveText,
                    r.objective_text AS ObjectiveText,
                    r.signed_by AS SignedBy,
                    r.signed_at_utc AS SignedAtUtc,
                    r.created_at_utc AS CreatedAtUtc,
                    r.updated_at_utc AS UpdatedAtUtc
                FROM customer.patient_clinical_records r
                LEFT JOIN customer.patients p
                    ON p.id = r.patient_id
                    AND p.tenant_id = r.tenant_id
                WHERE r.tenant_id = @TenantId
                    AND (@PatientId IS NULL OR r.patient_id = @PatientId)
                ORDER BY r.visit_date DESC, r.created_at_utc DESC
                LIMIT @Limit
                """,
                new
                {
                    TenantId = tenantId,
                    PatientId = patientId,
                    Limit = limit
                },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToSummary()).ToArray();
    }

    /// <inheritdoc />
    public async Task<ClinicalRecordDetailResponse?> GetRecordDetailAsync(
        Guid tenantId,
        Guid recordId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        return await LoadRecordDetailAsync(db, transaction: null, tenantId, recordId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ClinicalRecordDetailResponse?> CreateRecordAsync(
        CreateClinicalRecordModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        var patientExists = await db.ExecuteScalarAsync<int?>(
            new CommandDefinition(
                """
                SELECT 1
                FROM customer.patients
                WHERE tenant_id = @TenantId AND id = @PatientId
                LIMIT 1
                """,
                new { model.TenantId, model.PatientId },
                transaction,
                cancellationToken: cancellationToken));

        if (patientExists != 1)
        {
            transaction.Rollback();
            return null;
        }

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                INSERT INTO customer.patient_clinical_records (
                    id,
                    tenant_id,
                    patient_id,
                    visit_code,
                    visit_summary,
                    doctor_name,
                    visit_date,
                    status,
                    assessment_text,
                    plan_text,
                    subjective_text,
                    objective_text,
                    signed_by,
                    signed_at_utc,
                    created_at_utc,
                    updated_at_utc
                )
                VALUES (
                    @Id,
                    @TenantId,
                    @PatientId,
                    @VisitCode,
                    @VisitSummary,
                    @DoctorName,
                    @VisitDate,
                    @Status,
                    @AssessmentText,
                    @PlanText,
                    @SubjectiveText,
                    @ObjectiveText,
                    NULL,
                    NULL,
                    @NowUtc,
                    @NowUtc
                )
                """,
                new
                {
                    model.Id,
                    model.TenantId,
                    model.PatientId,
                    model.VisitCode,
                    model.VisitSummary,
                    model.DoctorName,
                    VisitDate = model.VisitDate.UtcDateTime,
                    model.Status,
                    model.AssessmentText,
                    model.PlanText,
                    model.SubjectiveText,
                    model.ObjectiveText,
                    NowUtc = model.NowUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));

        var detail = await LoadRecordDetailAsync(db, transaction, model.TenantId, model.Id, cancellationToken);
        transaction.Commit();
        return detail;
    }

    /// <inheritdoc />
    public async Task<ClinicalRecordDetailResponse?> UpdateRecordAsync(
        UpdateClinicalRecordModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        var affected = await db.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE customer.patient_clinical_records
                SET visit_summary = @VisitSummary,
                    doctor_name = @DoctorName,
                    visit_date = COALESCE(@VisitDate, visit_date),
                    assessment_text = @AssessmentText,
                    plan_text = @PlanText,
                    subjective_text = @SubjectiveText,
                    objective_text = @ObjectiveText,
                    status = @NextStatus,
                    updated_at_utc = @NowUtc
                WHERE tenant_id = @TenantId
                    AND id = @RecordId
                """,
                new
                {
                    model.TenantId,
                    model.RecordId,
                    model.VisitSummary,
                    model.DoctorName,
                    VisitDate = model.VisitDate?.UtcDateTime,
                    model.AssessmentText,
                    model.PlanText,
                    model.SubjectiveText,
                    model.ObjectiveText,
                    model.NextStatus,
                    NowUtc = model.NowUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));

        if (affected == 0)
        {
            transaction.Rollback();
            return null;
        }

        var detail = await LoadRecordDetailAsync(db, transaction, model.TenantId, model.RecordId, cancellationToken);
        transaction.Commit();
        return detail;
    }

    /// <inheritdoc />
    public async Task<ClinicalRecordDetailResponse?> SignRecordAsync(
        SignClinicalRecordModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        var affected = await db.ExecuteAsync(
            new CommandDefinition(
                """
                UPDATE customer.patient_clinical_records
                SET status = 'signed',
                    signed_by = @SignedBy,
                    signed_at_utc = @SignedAtUtc,
                    updated_at_utc = @SignedAtUtc
                WHERE tenant_id = @TenantId
                    AND id = @RecordId
                    AND status IN ('draft', 'in_review')
                """,
                new
                {
                    model.TenantId,
                    model.RecordId,
                    model.SignedBy,
                    SignedAtUtc = model.SignedAtUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));

        if (affected == 0)
        {
            transaction.Rollback();
            return null;
        }

        var detail = await LoadRecordDetailAsync(db, transaction, model.TenantId, model.RecordId, cancellationToken);
        transaction.Commit();
        return detail;
    }

    /// <inheritdoc />
    public async Task<ClinicalPrescriptionResponse?> CreatePrescriptionAsync(
        CreateClinicalPrescriptionModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        var patientId = await db.QuerySingleOrDefaultAsync<Guid?>(
            new CommandDefinition(
                """
                SELECT patient_id
                FROM customer.patient_clinical_records
                WHERE tenant_id = @TenantId AND id = @ClinicalRecordId
                LIMIT 1
                """,
                new { model.TenantId, model.ClinicalRecordId },
                transaction,
                cancellationToken: cancellationToken));

        if (patientId is null)
        {
            transaction.Rollback();
            return null;
        }

        var itemsJson = JsonSerializer.Serialize(model.Items, JsonOptions);
        var row = await db.QuerySingleAsync<ClinicalPrescriptionRow>(
            new CommandDefinition(
                """
                INSERT INTO customer.patient_prescriptions (
                    id,
                    tenant_id,
                    clinical_record_id,
                    patient_id,
                    prescribed_by,
                    diagnosis,
                    items_json,
                    notes,
                    status,
                    created_at_utc,
                    updated_at_utc
                )
                VALUES (
                    @Id,
                    @TenantId,
                    @ClinicalRecordId,
                    @PatientId,
                    @PrescribedBy,
                    @Diagnosis,
                    CAST(@ItemsJson AS jsonb),
                    @Notes,
                    @Status,
                    @NowUtc,
                    @NowUtc
                )
                RETURNING
                    id AS Id,
                    tenant_id AS TenantId,
                    clinical_record_id AS ClinicalRecordId,
                    patient_id AS PatientId,
                    prescribed_by AS PrescribedBy,
                    diagnosis AS Diagnosis,
                    items_json::text AS ItemsJson,
                    notes AS Notes,
                    status AS Status,
                    created_at_utc AS CreatedAtUtc,
                    updated_at_utc AS UpdatedAtUtc
                """,
                new
                {
                    model.Id,
                    model.TenantId,
                    model.ClinicalRecordId,
                    PatientId = patientId.Value,
                    model.PrescribedBy,
                    model.Diagnosis,
                    ItemsJson = itemsJson,
                    model.Notes,
                    model.Status,
                    NowUtc = model.NowUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<ClinicalRecordAttachmentResponse?> CreateAttachmentAsync(
        CreateClinicalRecordAttachmentModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        var recordExists = await db.ExecuteScalarAsync<int?>(
            new CommandDefinition(
                """
                SELECT 1
                FROM customer.patient_clinical_records
                WHERE tenant_id = @TenantId AND id = @ClinicalRecordId
                LIMIT 1
                """,
                new { model.TenantId, model.ClinicalRecordId },
                transaction,
                cancellationToken: cancellationToken));

        if (recordExists != 1)
        {
            transaction.Rollback();
            return null;
        }

        var row = await db.QuerySingleAsync<ClinicalRecordAttachmentRow>(
            new CommandDefinition(
                """
                INSERT INTO customer.patient_record_attachments (
                    id,
                    tenant_id,
                    clinical_record_id,
                    file_name,
                    content_type,
                    file_size_bytes,
                    storage_key,
                    category,
                    uploaded_by,
                    created_at_utc
                )
                VALUES (
                    @Id,
                    @TenantId,
                    @ClinicalRecordId,
                    @FileName,
                    @ContentType,
                    @FileSizeBytes,
                    @StorageKey,
                    @Category,
                    @UploadedBy,
                    @CreatedAtUtc
                )
                RETURNING
                    id AS Id,
                    tenant_id AS TenantId,
                    clinical_record_id AS ClinicalRecordId,
                    file_name AS FileName,
                    content_type AS ContentType,
                    file_size_bytes AS FileSizeBytes,
                    storage_key AS StorageKey,
                    category AS Category,
                    uploaded_by AS UploadedBy,
                    created_at_utc AS CreatedAtUtc
                """,
                new
                {
                    model.Id,
                    model.TenantId,
                    model.ClinicalRecordId,
                    model.FileName,
                    model.ContentType,
                    model.FileSizeBytes,
                    model.StorageKey,
                    model.Category,
                    model.UploadedBy,
                    CreatedAtUtc = model.CreatedAtUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
        return row.ToResponse();
    }

    private static async Task<ClinicalRecordDetailResponse?> LoadRecordDetailAsync(
        IDbConnection db,
        IDbTransaction? transaction,
        Guid tenantId,
        Guid recordId,
        CancellationToken cancellationToken)
    {
        var record = await db.QuerySingleOrDefaultAsync<ClinicalRecordRow>(
            new CommandDefinition(
                """
                SELECT
                    r.id AS Id,
                    r.tenant_id AS TenantId,
                    r.patient_id AS PatientId,
                    COALESCE(p.full_name, '') AS PatientName,
                    r.visit_code AS VisitCode,
                    r.visit_summary AS VisitSummary,
                    r.doctor_name AS DoctorName,
                    r.visit_date AS VisitDate,
                    r.status AS Status,
                    r.assessment_text AS AssessmentText,
                    r.plan_text AS PlanText,
                    r.subjective_text AS SubjectiveText,
                    r.objective_text AS ObjectiveText,
                    r.signed_by AS SignedBy,
                    r.signed_at_utc AS SignedAtUtc,
                    r.created_at_utc AS CreatedAtUtc,
                    r.updated_at_utc AS UpdatedAtUtc
                FROM customer.patient_clinical_records r
                LEFT JOIN customer.patients p
                    ON p.id = r.patient_id
                    AND p.tenant_id = r.tenant_id
                WHERE r.tenant_id = @TenantId AND r.id = @RecordId
                LIMIT 1
                """,
                new { TenantId = tenantId, RecordId = recordId },
                transaction,
                cancellationToken: cancellationToken));

        if (record is null)
        {
            return null;
        }

        var prescriptionRows = await db.QueryAsync<ClinicalPrescriptionRow>(
            new CommandDefinition(
                """
                SELECT
                    id AS Id,
                    tenant_id AS TenantId,
                    clinical_record_id AS ClinicalRecordId,
                    patient_id AS PatientId,
                    prescribed_by AS PrescribedBy,
                    diagnosis AS Diagnosis,
                    items_json::text AS ItemsJson,
                    notes AS Notes,
                    status AS Status,
                    created_at_utc AS CreatedAtUtc,
                    updated_at_utc AS UpdatedAtUtc
                FROM customer.patient_prescriptions
                WHERE tenant_id = @TenantId AND clinical_record_id = @RecordId
                ORDER BY created_at_utc DESC
                """,
                new { TenantId = tenantId, RecordId = recordId },
                transaction,
                cancellationToken: cancellationToken));

        var attachmentRows = await db.QueryAsync<ClinicalRecordAttachmentRow>(
            new CommandDefinition(
                """
                SELECT
                    id AS Id,
                    tenant_id AS TenantId,
                    clinical_record_id AS ClinicalRecordId,
                    file_name AS FileName,
                    content_type AS ContentType,
                    file_size_bytes AS FileSizeBytes,
                    storage_key AS StorageKey,
                    category AS Category,
                    uploaded_by AS UploadedBy,
                    created_at_utc AS CreatedAtUtc
                FROM customer.patient_record_attachments
                WHERE tenant_id = @TenantId AND clinical_record_id = @RecordId
                ORDER BY created_at_utc DESC
                """,
                new { TenantId = tenantId, RecordId = recordId },
                transaction,
                cancellationToken: cancellationToken));

        return new ClinicalRecordDetailResponse(
            record.Id,
            record.TenantId,
            record.PatientId,
            record.PatientName,
            record.VisitCode,
            record.VisitSummary,
            record.DoctorName,
            ToUtcOffset(record.VisitDate),
            record.Status,
            record.AssessmentText,
            record.PlanText,
            record.SubjectiveText,
            record.ObjectiveText,
            record.SignedBy,
            ToUtcOffset(record.SignedAtUtc),
            ToUtcOffset(record.CreatedAtUtc),
            ToUtcOffset(record.UpdatedAtUtc),
            prescriptionRows.Select(item => item.ToResponse()).ToArray(),
            attachmentRows.Select(item => item.ToResponse()).ToArray(),
            PostgresSource);
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTimeOffset(utcValue);
    }

    private static DateTimeOffset? ToUtcOffset(DateTime? value) =>
        value is null ? null : ToUtcOffset(value.Value);

    private sealed record ClinicalRecordRow(
        Guid Id,
        Guid TenantId,
        Guid PatientId,
        string PatientName,
        string VisitCode,
        string VisitSummary,
        string DoctorName,
        DateTime VisitDate,
        string Status,
        string AssessmentText,
        string PlanText,
        string SubjectiveText,
        string ObjectiveText,
        string? SignedBy,
        DateTime? SignedAtUtc,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc)
    {
        public ClinicalRecordSummaryResponse ToSummary() => new(
            Id,
            TenantId,
            PatientId,
            PatientName,
            VisitCode,
            VisitSummary,
            DoctorName,
            ToUtcOffset(VisitDate),
            Status,
            AssessmentText,
            PlanText,
            SubjectiveText,
            ObjectiveText,
            SignedBy,
            ToUtcOffset(SignedAtUtc),
            ToUtcOffset(CreatedAtUtc),
            ToUtcOffset(UpdatedAtUtc));
    }

    private sealed record ClinicalPrescriptionRow(
        Guid Id,
        Guid TenantId,
        Guid ClinicalRecordId,
        Guid PatientId,
        string PrescribedBy,
        string Diagnosis,
        string ItemsJson,
        string Notes,
        string Status,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc)
    {
        public ClinicalPrescriptionResponse ToResponse() => new(
            Id,
            TenantId,
            ClinicalRecordId,
            PatientId,
            PrescribedBy,
            Diagnosis,
            ParseItems(ItemsJson),
            Notes,
            Status,
            ToUtcOffset(CreatedAtUtc),
            ToUtcOffset(UpdatedAtUtc));

        private static IReadOnlyList<ClinicalPrescriptionItemDto> ParseItems(string itemsJson)
        {
            if (string.IsNullOrWhiteSpace(itemsJson))
            {
                return [];
            }

            return JsonSerializer.Deserialize<ClinicalPrescriptionItemDto[]>(itemsJson, JsonOptions) ?? [];
        }
    }

    private sealed record ClinicalRecordAttachmentRow(
        Guid Id,
        Guid TenantId,
        Guid ClinicalRecordId,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string StorageKey,
        string Category,
        string UploadedBy,
        DateTime CreatedAtUtc)
    {
        public ClinicalRecordAttachmentResponse ToResponse() => new(
            Id,
            TenantId,
            ClinicalRecordId,
            FileName,
            ContentType,
            FileSizeBytes,
            StorageKey,
            Category,
            UploadedBy,
            ToUtcOffset(CreatedAtUtc));
    }
}
