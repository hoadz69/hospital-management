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

    public async Task<IReadOnlyList<PatientEntity>> ListByTenantAsync(Guid tenantId)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientEntity>(
            $"SELECT {PatientSelectColumns} FROM customer.patients WHERE tenant_id = @TenantId ORDER BY full_name",
            new { TenantId = tenantId });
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
