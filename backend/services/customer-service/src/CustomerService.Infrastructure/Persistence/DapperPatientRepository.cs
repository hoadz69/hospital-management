using System.Data;
using Dapper;
using Npgsql;
using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace CustomerService.Infrastructure.Persistence;

public sealed class DapperPatientRepository : IPatientRepository
{
    private readonly Func<IDbConnection> _connectionFactory;
    private readonly IPatientFieldProtector _fieldProtector;
    private const string PatientSelectColumns = """
        id,
        tenant_id AS TenantId,
        full_name AS FullName,
        gender,
        date_of_birth AS DateOfBirth,
        phone,
        email,
        address,
        status,
        insurance_provider AS InsuranceProvider,
        insurance_policy_code AS InsurancePolicyCode,
        insurance_expires_at AS InsuranceExpiresAt,
        insurance_plan AS InsurancePlan,
        insurance_verify_status AS InsuranceVerifyStatus,
        emergency_contact_name AS EmergencyContactName,
        emergency_contact_relationship AS EmergencyContactRelationship,
        emergency_contact_phone AS EmergencyContactPhone,
        medical_history_chronic AS MedicalHistoryChronic,
        medical_history_surgeries AS MedicalHistorySurgeries,
        medical_history_family AS MedicalHistoryFamily,
        allergy_drug AS AllergyDrug,
        allergy_food AS AllergyFood,
        allergy_environmental AS AllergyEnvironmental,
        last_visit AS LastVisit,
        total_visits AS TotalVisits,
        created_at AS CreatedAt,
        updated_at AS UpdatedAt
        """;
    private const string PatientLabResultSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        patient_id AS PatientId,
        name AS Name,
        result_date AS ResultDate,
        ordering_doctor AS OrderingDoctor,
        status AS Status,
        unread AS Unread,
        values_json::text AS ValuesJson,
        notes AS Notes,
        released_at_utc AS ReleasedAtUtc,
        created_at_utc AS CreatedAtUtc,
        updated_at_utc AS UpdatedAtUtc
        """;
    private const string PatientMessageThreadSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        patient_id AS PatientId,
        doctor_name AS DoctorName,
        specialty AS Specialty,
        last_message AS LastMessage,
        last_message_at_utc AS LastMessageAtUtc,
        unread_count AS UnreadCount,
        messages_json::text AS MessagesJson,
        created_at_utc AS CreatedAtUtc,
        updated_at_utc AS UpdatedAtUtc
        """;

    public DapperPatientRepository(IConfiguration configuration, IPatientFieldProtector fieldProtector)
    {
        var connectionString = configuration.GetConnectionString("CustomerDb")
            ?? throw new InvalidOperationException("Thieu connection string CustomerDb.");
        _connectionFactory = () => new NpgsqlConnection(connectionString);
        _fieldProtector = fieldProtector;
    }

    private DapperPatientRepository(Func<IDbConnection> connectionFactory, IPatientFieldProtector fieldProtector)
    {
        _connectionFactory = connectionFactory;
        _fieldProtector = fieldProtector;
    }

    private IDbConnection CreateConnection() => _connectionFactory();

    public async Task<IReadOnlyList<PatientEntity>> ListByTenantAsync(Guid tenantId, string? query = null, string? status = null, string? lastVisit = null)
    {
        using var db = CreateConnection();
        var conditions = new List<string>
        {
            "tenant_id = @TenantId"
        };
        var parameters = new DynamicParameters();
        parameters.Add("TenantId", tenantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            conditions.Add("status = @Status");
            parameters.Add("Status", status.Trim());
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            conditions.Add("""
                (
                    full_name ILIKE @SearchPattern
                    OR phone ILIKE @SearchPattern
                    OR email ILIKE @SearchPattern
                    OR id::text ILIKE @SearchPattern
                )
                """);
            parameters.Add("SearchPattern", $"%{query.Trim()}%");
        }

        if (!string.IsNullOrWhiteSpace(lastVisit))
        {
            var cutoff = DateTime.UtcNow.Date.AddDays(-30);
            switch (lastVisit.Trim())
            {
                case "recent":
                    conditions.Add("last_visit IS NOT NULL AND last_visit >= @LastVisitCutoff");
                    parameters.Add("LastVisitCutoff", cutoff);
                    break;
                case "stale":
                    conditions.Add("last_visit IS NOT NULL AND last_visit < @LastVisitCutoff");
                    parameters.Add("LastVisitCutoff", cutoff);
                    break;
                case "none":
                    conditions.Add("last_visit IS NULL");
                    break;
            }
        }

        var result = await db.QueryAsync<PatientEntity>(
            $"""
            SELECT {PatientSelectColumns}
            FROM customer.patients
            WHERE {string.Join(" AND ", conditions)}
            ORDER BY full_name
            """,
            parameters);
        var items = result.AsList();
        foreach (var item in items)
        {
            UnprotectSensitiveFields(item);
        }

        return items;
    }

    public async Task<PatientEntity?> GetByIdAsync(Guid tenantId, Guid patientId)
    {
        using var db = CreateConnection();
        var entity = await db.QuerySingleOrDefaultAsync<PatientEntity>(
            $"SELECT {PatientSelectColumns} FROM customer.patients WHERE tenant_id = @TenantId AND id = @Id",
            new { TenantId = tenantId, Id = patientId });
        if (entity is not null)
        {
            UnprotectSensitiveFields(entity);
        }

        return entity;
    }

    public async Task<PatientEntity?> FindByEmailAsync(Guid tenantId, string email)
    {
        using var db = CreateConnection();
        var entity = await db.QuerySingleOrDefaultAsync<PatientEntity>(
            $"SELECT {PatientSelectColumns} FROM customer.patients WHERE tenant_id = @TenantId AND lower(email) = lower(@Email) ORDER BY created_at ASC LIMIT 1",
            new { TenantId = tenantId, Email = email.Trim() });
        if (entity is not null)
        {
            UnprotectSensitiveFields(entity);
        }

        return entity;
    }

    public async Task InsertAsync(PatientEntity entity)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """INSERT INTO customer.patients (id, tenant_id, full_name, gender, date_of_birth, phone, email, address, status, last_visit, total_visits, created_at, updated_at) VALUES (@Id, @TenantId, @FullName, @Gender, @DateOfBirth, @Phone, @Email, @Address, @Status, @LastVisit, @TotalVisits, @CreatedAt, @UpdatedAt)""",
            ToDbWriteParameters(entity));
    }

    public async Task UpdateInsuranceAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        db.Open();
        using var transaction = db.BeginTransaction();
        await db.ExecuteAsync(
            """
            UPDATE customer.patients
            SET insurance_provider = @InsuranceProvider,
                insurance_policy_code = @InsurancePolicyCode,
                insurance_expires_at = @InsuranceExpiresAt,
                insurance_plan = @InsurancePlan,
                insurance_verify_status = @InsuranceVerifyStatus,
                updated_at = @UpdatedAt
            WHERE tenant_id = @TenantId AND id = @Id
            """,
            ToDbWriteParameters(CreateProtectedWriteEntity(entity)),
            transaction);
        await InsertSensitiveAuditLogAsync(db, transaction, entity, writeContext);
        transaction.Commit();
    }

    public async Task UpdateEmergencyContactAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        db.Open();
        using var transaction = db.BeginTransaction();
        await db.ExecuteAsync(
            """
            UPDATE customer.patients
            SET emergency_contact_name = @EmergencyContactName,
                emergency_contact_relationship = @EmergencyContactRelationship,
                emergency_contact_phone = @EmergencyContactPhone,
                updated_at = @UpdatedAt
            WHERE tenant_id = @TenantId AND id = @Id
            """,
            ToDbWriteParameters(CreateProtectedWriteEntity(entity)),
            transaction);
        await InsertSensitiveAuditLogAsync(db, transaction, entity, writeContext);
        transaction.Commit();
    }

    public async Task UpdateMedicalBackgroundAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        db.Open();
        using var transaction = db.BeginTransaction();
        await db.ExecuteAsync(
            """
            UPDATE customer.patients
            SET medical_history_chronic = @MedicalHistoryChronic,
                medical_history_surgeries = @MedicalHistorySurgeries,
                medical_history_family = @MedicalHistoryFamily,
                allergy_drug = @AllergyDrug,
                allergy_food = @AllergyFood,
                allergy_environmental = @AllergyEnvironmental,
                updated_at = @UpdatedAt
            WHERE tenant_id = @TenantId AND id = @Id
            """,
            ToDbWriteParameters(CreateProtectedWriteEntity(entity)),
            transaction);
        await InsertSensitiveAuditLogAsync(db, transaction, entity, writeContext);
        transaction.Commit();
    }

    public async Task UpdateAsync(PatientEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE customer.patients SET full_name = @FullName, gender = @Gender, date_of_birth = @DateOfBirth, phone = @Phone, email = @Email, address = @Address, status = @Status, last_visit = @LastVisit, total_visits = @TotalVisits, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            ToDbWriteParameters(entity));
    }

    /// <summary>
    /// Lưu audit đọc hồ sơ PII của bệnh nhân vào bảng tenant-scoped.
    /// </summary>
    /// <param name="entry">Audit entry đã validate ở Application layer.</param>
    /// <returns>Task hoàn tất khi câu lệnh INSERT đã chạy xong.</returns>
    public async Task InsertPatientProfileAccessAuditAsync(PatientProfileAccessAuditEntry entry)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """
            INSERT INTO customer.patient_profile_access_audit_logs
                (id, tenant_id, patient_id, section, detail, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, @PatientId, @Section, @Detail, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            entry);
    }

    /// <summary>
    /// Đọc các audit mở hồ sơ PII mới nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu audit rows.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit.</param>
    /// <param name="limit">Số dòng tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách audit rows mới nhất trước.</returns>
    public async Task<IReadOnlyList<PatientProfileAccessAuditEntry>> ListPatientProfileAccessAuditsAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientProfileAccessAuditEntry>(
            """
            SELECT
                id AS Id,
                tenant_id AS TenantId,
                patient_id AS PatientId,
                section AS Section,
                detail AS Detail,
                audit_reason AS AuditReason,
                actor_id AS ActorId,
                correlation_id AS CorrelationId,
                created_at_utc AS CreatedAtUtc
            FROM customer.patient_profile_access_audit_logs
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY created_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    /// <summary>
    /// Lưu audit hành động patient portal vào bảng tenant-scoped của Customer Service.
    /// </summary>
    /// <param name="entry">Audit entry đã validate ở Application layer.</param>
    /// <returns>Task hoàn tất khi câu lệnh INSERT đã chạy xong.</returns>
    public async Task InsertPatientPortalActionAuditAsync(PatientPortalActionAuditEntry entry)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """
            INSERT INTO customer.patient_portal_action_audit_logs
                (id, tenant_id, patient_id, action_type, surface, target_id, target_label, detail, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, @PatientId, @ActionType, @Surface, @TargetId, @TargetLabel, @Detail, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            entry);
    }

    /// <summary>
    /// Đọc các audit hành động patient portal mới nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu audit rows.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit.</param>
    /// <param name="limit">Số dòng tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách audit rows mới nhất trước.</returns>
    public async Task<IReadOnlyList<PatientPortalActionAuditEntry>> ListPatientPortalActionAuditsAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientPortalActionAuditEntry>(
            """
            SELECT
                id AS Id,
                tenant_id AS TenantId,
                patient_id AS PatientId,
                action_type AS ActionType,
                surface AS Surface,
                target_id AS TargetId,
                target_label AS TargetLabel,
                detail AS Detail,
                audit_reason AS AuditReason,
                actor_id AS ActorId,
                correlation_id AS CorrelationId,
                created_at_utc AS CreatedAtUtc
            FROM customer.patient_portal_action_audit_logs
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY created_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    /// <summary>
    /// Đọc các kết quả xét nghiệm mới nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu kết quả xét nghiệm.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="limit">Số dòng tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách kết quả xét nghiệm mới nhất trước.</returns>
    public async Task<IReadOnlyList<PatientLabResultEntry>> ListPatientLabResultsAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientLabResultEntry>(
            $"""
            SELECT {PatientLabResultSelectColumns}
            FROM customer.patient_lab_results
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY result_date DESC, released_at_utc DESC NULLS LAST, created_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    /// <summary>
    /// Đọc chi tiết một kết quả xét nghiệm theo tenant, bệnh nhân và ID kết quả.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu kết quả xét nghiệm.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đọc.</param>
    /// <returns>Kết quả xét nghiệm nếu tìm thấy trong đúng scope; ngược lại trả null.</returns>
    public async Task<PatientLabResultEntry?> GetPatientLabResultAsync(Guid tenantId, Guid patientId, Guid labResultId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<PatientLabResultEntry>(
            $"""
            SELECT {PatientLabResultSelectColumns}
            FROM customer.patient_lab_results
            WHERE tenant_id = @TenantId AND patient_id = @PatientId AND id = @LabResultId
            """,
            new { TenantId = tenantId, PatientId = patientId, LabResultId = labResultId });
    }

    /// <summary>
    /// Đánh dấu kết quả xét nghiệm đã đọc và ghi audit portal trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu kết quả xét nghiệm.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đánh dấu đã đọc.</param>
    /// <param name="auditEntry">Audit entry đã chuẩn hóa ở Application layer.</param>
    /// <returns>Kết quả xét nghiệm sau cập nhật nếu tìm thấy trong đúng scope; ngược lại trả null.</returns>
    public async Task<PatientLabResultEntry?> MarkPatientLabResultReadAsync(Guid tenantId, Guid patientId, Guid labResultId, PatientPortalActionAuditEntry auditEntry)
    {
        using var db = CreateConnection();
        db.Open();
        using var transaction = db.BeginTransaction();

        var updated = await db.QuerySingleOrDefaultAsync<PatientLabResultEntry>(
            $"""
            UPDATE customer.patient_lab_results
            SET unread = false,
                updated_at_utc = now()
            WHERE tenant_id = @TenantId AND patient_id = @PatientId AND id = @LabResultId
            RETURNING {PatientLabResultSelectColumns}
            """,
            new { TenantId = tenantId, PatientId = patientId, LabResultId = labResultId },
            transaction);

        if (updated is not null)
        {
            await InsertPatientPortalActionAuditAsync(db, transaction, auditEntry);
        }

        transaction.Commit();
        return updated;
    }

    /// <summary>
    /// Đọc các thread tin nhắn mới nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="limit">Số thread tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách thread tin nhắn mới nhất trước.</returns>
    public async Task<IReadOnlyList<PatientMessageThreadEntry>> ListPatientMessageThreadsAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientMessageThreadEntry>(
            $"""
            SELECT {PatientMessageThreadSelectColumns}
            FROM customer.patient_message_threads
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY last_message_at_utc DESC, updated_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    /// <summary>
    /// Đọc chi tiết một thread tin nhắn theo tenant, bệnh nhân và ID thread.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn cần đọc.</param>
    /// <returns>Thread tin nhắn nếu tìm thấy trong đúng scope; ngược lại trả null.</returns>
    public async Task<PatientMessageThreadEntry?> GetPatientMessageThreadAsync(Guid tenantId, Guid patientId, Guid threadId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<PatientMessageThreadEntry>(
            $"""
            SELECT {PatientMessageThreadSelectColumns}
            FROM customer.patient_message_threads
            WHERE tenant_id = @TenantId AND patient_id = @PatientId AND id = @ThreadId
            """,
            new { TenantId = tenantId, PatientId = patientId, ThreadId = threadId });
    }

    /// <summary>
    /// Đặt unread_count của thread tin nhắn về 0 và ghi audit portal trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="threadId">ID thread tin nhắn cần đánh dấu đã đọc.</param>
    /// <param name="auditEntry">Audit entry đã chuẩn hóa ở Application layer.</param>
    /// <returns>Thread tin nhắn sau cập nhật nếu tìm thấy trong đúng scope; ngược lại trả null.</returns>
    public async Task<PatientMessageThreadEntry?> MarkPatientMessageThreadReadAsync(Guid tenantId, Guid patientId, Guid threadId, PatientPortalActionAuditEntry auditEntry)
    {
        using var db = CreateConnection();
        db.Open();
        using var transaction = db.BeginTransaction();

        var updated = await db.QuerySingleOrDefaultAsync<PatientMessageThreadEntry>(
            $"""
            UPDATE customer.patient_message_threads
            SET unread_count = 0,
                updated_at_utc = now()
            WHERE tenant_id = @TenantId AND patient_id = @PatientId AND id = @ThreadId
            RETURNING {PatientMessageThreadSelectColumns}
            """,
            new { TenantId = tenantId, PatientId = patientId, ThreadId = threadId },
            transaction);

        if (updated is not null)
        {
            await InsertPatientPortalActionAuditAsync(db, transaction, auditEntry);
        }

        transaction.Commit();
        return updated;
    }

    /// <summary>
    /// Append tin nhắn patient vào messages_json, cập nhật preview/read-state và ghi audit portal cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu thread tin nhắn.</param>
    /// <param name="patientId">Bệnh nhân gửi tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn cần append.</param>
    /// <param name="message">Tin nhắn đã validate ở Application layer.</param>
    /// <param name="auditEntry">Audit entry đã chuẩn hóa ở Application layer.</param>
    /// <returns>Thread tin nhắn sau cập nhật nếu tìm thấy trong đúng scope; ngược lại trả null.</returns>
    public async Task<PatientMessageThreadEntry?> AppendPatientMessageAsync(
        Guid tenantId,
        Guid patientId,
        Guid threadId,
        PatientMessageAppendEntry message,
        PatientPortalActionAuditEntry auditEntry)
    {
        using var db = CreateConnection();
        db.Open();
        using var transaction = db.BeginTransaction();

        var updated = await db.QuerySingleOrDefaultAsync<PatientMessageThreadEntry>(
            $"""
            UPDATE customer.patient_message_threads
            SET last_message = @Body,
                last_message_at_utc = @SentAtUtc,
                unread_count = 0,
                messages_json = messages_json || jsonb_build_array(jsonb_build_object(
                    'id', @MessageId,
                    'sender', 'patient',
                    'body', @Body,
                    'sentAtUtc', @SentAtUtcIso,
                    'attachmentName', @AttachmentName
                )),
                updated_at_utc = now()
            WHERE tenant_id = @TenantId AND patient_id = @PatientId AND id = @ThreadId
            RETURNING {PatientMessageThreadSelectColumns}
            """,
            new
            {
                TenantId = tenantId,
                PatientId = patientId,
                ThreadId = threadId,
                MessageId = message.Id.ToString("D"),
                message.Body,
                message.AttachmentName,
                message.SentAtUtc,
                SentAtUtcIso = message.SentAtUtc.ToString("O")
            },
            transaction);

        if (updated is not null)
        {
            await InsertPatientPortalActionAuditAsync(db, transaction, auditEntry);
        }

        transaction.Commit();
        return updated;
    }

    private static DateTime ToDbDateParameter(DateOnly value) => value.ToDateTime(TimeOnly.MinValue);

    private static DateTime? ToDbDateParameter(DateOnly? value) => value?.ToDateTime(TimeOnly.MinValue);

    private Task InsertSensitiveAuditLogAsync(
        IDbConnection db,
        IDbTransaction transaction,
        PatientEntity entity,
        PatientSensitiveWriteContext writeContext)
    {
        return db.ExecuteAsync(
            """
            INSERT INTO customer.patient_sensitive_field_audit_logs
                (id, tenant_id, patient_id, operation, field_keys, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@AuditId, @TenantId, @PatientId, @AuditOperation, @AuditFieldKeys, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            new
            {
                AuditId = Guid.NewGuid(),
                entity.TenantId,
                PatientId = entity.Id,
                AuditOperation = writeContext.Operation.Trim(),
                AuditFieldKeys = string.Join(',', writeContext.FieldKeys),
                AuditReason = writeContext.AuditReason.Trim(),
                writeContext.ActorId,
                writeContext.CorrelationId,
                CreatedAtUtc = DateTime.UtcNow
            },
            transaction);
    }

    private Task InsertPatientPortalActionAuditAsync(
        IDbConnection db,
        IDbTransaction transaction,
        PatientPortalActionAuditEntry entry)
    {
        return db.ExecuteAsync(
            """
            INSERT INTO customer.patient_portal_action_audit_logs
                (id, tenant_id, patient_id, action_type, surface, target_id, target_label, detail, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, @PatientId, @ActionType, @Surface, @TargetId, @TargetLabel, @Detail, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            entry,
            transaction);
    }

    private PatientEntity CreateProtectedWriteEntity(PatientEntity entity) => new()
    {
        Id = entity.Id,
        TenantId = entity.TenantId,
        FullName = entity.FullName,
        Gender = entity.Gender,
        DateOfBirth = entity.DateOfBirth,
        Phone = entity.Phone,
        Email = entity.Email,
        Address = entity.Address,
        Status = entity.Status,
        InsuranceProvider = Protect(entity.InsuranceProvider),
        InsurancePolicyCode = Protect(entity.InsurancePolicyCode),
        InsuranceExpiresAt = entity.InsuranceExpiresAt,
        InsurancePlan = Protect(entity.InsurancePlan),
        InsuranceVerifyStatus = Protect(entity.InsuranceVerifyStatus),
        EmergencyContactName = Protect(entity.EmergencyContactName),
        EmergencyContactRelationship = Protect(entity.EmergencyContactRelationship),
        EmergencyContactPhone = Protect(entity.EmergencyContactPhone),
        MedicalHistoryChronic = Protect(entity.MedicalHistoryChronic),
        MedicalHistorySurgeries = Protect(entity.MedicalHistorySurgeries),
        MedicalHistoryFamily = Protect(entity.MedicalHistoryFamily),
        AllergyDrug = Protect(entity.AllergyDrug),
        AllergyFood = Protect(entity.AllergyFood),
        AllergyEnvironmental = Protect(entity.AllergyEnvironmental),
        LastVisit = entity.LastVisit,
        TotalVisits = entity.TotalVisits,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

    private string Protect(string value) => _fieldProtector.Protect(value);

    private void UnprotectSensitiveFields(PatientEntity entity)
    {
        entity.InsuranceProvider = _fieldProtector.Unprotect(entity.InsuranceProvider);
        entity.InsurancePolicyCode = _fieldProtector.Unprotect(entity.InsurancePolicyCode);
        entity.InsurancePlan = _fieldProtector.Unprotect(entity.InsurancePlan);
        entity.InsuranceVerifyStatus = _fieldProtector.Unprotect(entity.InsuranceVerifyStatus);
        entity.EmergencyContactName = _fieldProtector.Unprotect(entity.EmergencyContactName);
        entity.EmergencyContactRelationship = _fieldProtector.Unprotect(entity.EmergencyContactRelationship);
        entity.EmergencyContactPhone = _fieldProtector.Unprotect(entity.EmergencyContactPhone);
        entity.MedicalHistoryChronic = _fieldProtector.Unprotect(entity.MedicalHistoryChronic);
        entity.MedicalHistorySurgeries = _fieldProtector.Unprotect(entity.MedicalHistorySurgeries);
        entity.MedicalHistoryFamily = _fieldProtector.Unprotect(entity.MedicalHistoryFamily);
        entity.AllergyDrug = _fieldProtector.Unprotect(entity.AllergyDrug);
        entity.AllergyFood = _fieldProtector.Unprotect(entity.AllergyFood);
        entity.AllergyEnvironmental = _fieldProtector.Unprotect(entity.AllergyEnvironmental);
    }

    private static object ToDbWriteParameters(PatientEntity entity) => new
    {
        entity.Id,
        entity.TenantId,
        entity.FullName,
        entity.Gender,
        DateOfBirth = ToDbDateParameter(entity.DateOfBirth),
        entity.Phone,
        entity.Email,
        entity.Address,
        entity.Status,
        entity.InsuranceProvider,
        entity.InsurancePolicyCode,
        InsuranceExpiresAt = ToDbDateParameter(entity.InsuranceExpiresAt),
        entity.InsurancePlan,
        entity.InsuranceVerifyStatus,
        entity.EmergencyContactName,
        entity.EmergencyContactRelationship,
        entity.EmergencyContactPhone,
        entity.MedicalHistoryChronic,
        entity.MedicalHistorySurgeries,
        entity.MedicalHistoryFamily,
        entity.AllergyDrug,
        entity.AllergyFood,
        entity.AllergyEnvironmental,
        entity.LastVisit,
        entity.TotalVisits,
        entity.CreatedAt,
        entity.UpdatedAt
    };
}
