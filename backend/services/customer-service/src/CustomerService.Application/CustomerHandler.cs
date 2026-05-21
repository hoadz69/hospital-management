using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;

namespace CustomerService.Application;

/// <summary>
/// Handler xu ly cac use case CRUD cho ho so benh nhan.
/// Nhan tenant context tu API layer, dam bao tenant isolation.
/// </summary>
public sealed class CustomerHandler
{
    private readonly IPatientRepository _repo;

    public CustomerHandler(IPatientRepository repo)
    {
        _repo = repo;
    }

    public Task<IReadOnlyList<PatientEntity>> ListPatientsAsync(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _repo.ListByTenantAsync(tenantId);
    }

    public Task<PatientEntity?> GetPatientAsync(Guid tenantId, Guid patientId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _repo.GetByIdAsync(tenantId, patientId);
    }

    public async Task<PatientEntity> CreatePatientAsync(
        Guid tenantId, string fullName, string gender, DateOnly dateOfBirth,
        string phone, string email, string address)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Ho ten bat buoc.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("So dien thoai bat buoc.", nameof(phone));

        var entity = new PatientEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = fullName.Trim(),
            Gender = string.IsNullOrWhiteSpace(gender) ? "other" : gender,
            DateOfBirth = dateOfBirth,
            Phone = phone.Trim(),
            Email = email ?? string.Empty,
            Address = address ?? string.Empty,
            Status = "active",
            TotalVisits = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _repo.InsertAsync(entity);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientAsync(
        Guid tenantId, Guid patientId, string fullName, string gender, DateOnly dateOfBirth,
        string phone, string email, string address, string status)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Ho ten bat buoc.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("So dien thoai bat buoc.", nameof(phone));
        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Trang thai bat buoc.", nameof(status));

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.FullName = fullName.Trim();
        entity.Gender = string.IsNullOrWhiteSpace(gender) ? "other" : gender.Trim();
        entity.DateOfBirth = dateOfBirth;
        entity.Phone = phone.Trim();
        entity.Email = email ?? string.Empty;
        entity.Address = address ?? string.Empty;
        entity.Status = status.Trim();
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateAsync(entity);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientInsuranceAsync(
        Guid tenantId,
        Guid patientId,
        string provider,
        string policyCode,
        DateOnly? expiresAt,
        string plan,
        string verifyStatus,
        PatientSensitiveWriteContext writeContext)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        EnsureSensitiveWriteContext(writeContext);

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.InsuranceProvider = provider?.Trim() ?? string.Empty;
        entity.InsurancePolicyCode = policyCode?.Trim() ?? string.Empty;
        entity.InsuranceExpiresAt = expiresAt;
        entity.InsurancePlan = plan?.Trim() ?? string.Empty;
        entity.InsuranceVerifyStatus = verifyStatus?.Trim() ?? string.Empty;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateInsuranceAsync(entity, writeContext);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientEmergencyContactAsync(
        Guid tenantId,
        Guid patientId,
        string name,
        string relationship,
        string phone,
        PatientSensitiveWriteContext writeContext)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        EnsureSensitiveWriteContext(writeContext);

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.EmergencyContactName = name?.Trim() ?? string.Empty;
        entity.EmergencyContactRelationship = relationship?.Trim() ?? string.Empty;
        entity.EmergencyContactPhone = phone?.Trim() ?? string.Empty;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateEmergencyContactAsync(entity, writeContext);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientMedicalBackgroundAsync(
        Guid tenantId,
        Guid patientId,
        string medicalHistoryChronic,
        string medicalHistorySurgeries,
        string medicalHistoryFamily,
        string allergyDrug,
        string allergyFood,
        string allergyEnvironmental,
        PatientSensitiveWriteContext writeContext)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        EnsureSensitiveWriteContext(writeContext);

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.MedicalHistoryChronic = medicalHistoryChronic?.Trim() ?? string.Empty;
        entity.MedicalHistorySurgeries = medicalHistorySurgeries?.Trim() ?? string.Empty;
        entity.MedicalHistoryFamily = medicalHistoryFamily?.Trim() ?? string.Empty;
        entity.AllergyDrug = allergyDrug?.Trim() ?? string.Empty;
        entity.AllergyFood = allergyFood?.Trim() ?? string.Empty;
        entity.AllergyEnvironmental = allergyEnvironmental?.Trim() ?? string.Empty;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateMedicalBackgroundAsync(entity, writeContext);
        return entity;
    }

    private static void EnsureSensitiveWriteContext(PatientSensitiveWriteContext writeContext)
    {
        if (string.IsNullOrWhiteSpace(writeContext.Operation))
            throw new ArgumentException("Sensitive write operation bat buoc.", nameof(writeContext));
        if (writeContext.FieldKeys.Count == 0)
            throw new ArgumentException("Danh sach field PII bat buoc.", nameof(writeContext));
        if (string.IsNullOrWhiteSpace(writeContext.AuditReason))
            throw new ArgumentException("Audit reason bat buoc khi ghi PII benh nhan.", nameof(writeContext));
    }
}
