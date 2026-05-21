using CustomerService.Domain.Entities;

namespace CustomerService.Application.Patients;

/// <summary>
/// Repository cho quan ly ho so benh nhan theo tenant.
/// </summary>
public interface IPatientRepository
{
    Task<IReadOnlyList<PatientEntity>> ListByTenantAsync(Guid tenantId);
    Task<PatientEntity?> GetByIdAsync(Guid tenantId, Guid patientId);
    Task InsertAsync(PatientEntity entity);
    Task UpdateAsync(PatientEntity entity);
    Task UpdateInsuranceAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext);
    Task UpdateEmergencyContactAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext);
    Task UpdateMedicalBackgroundAsync(PatientEntity entity, PatientSensitiveWriteContext writeContext);
}
