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
}
