using CatalogService.Application.Services;
using CatalogService.Application.Staff;
using CatalogService.Domain.Entities;

namespace CatalogService.Application;

/// <summary>
/// Handler xu ly cac use case CRUD cho dich vu va nhan su phong kham.
/// Nhan tenant context tu API layer, dam bao tenant isolation.
/// </summary>
public sealed class CatalogHandler
{
    private readonly IClinicServiceRepository _serviceRepo;
    private readonly IStaffRepository _staffRepo;

    public CatalogHandler(IClinicServiceRepository serviceRepo, IStaffRepository staffRepo)
    {
        _serviceRepo = serviceRepo;
        _staffRepo = staffRepo;
    }

    /// <summary>
    /// Lay danh sach dich vu cua tenant.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <returns>Danh sach dich vu thuoc tenant.</returns>
    public Task<IReadOnlyList<ClinicServiceEntity>> ListServicesAsync(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _serviceRepo.ListByTenantAsync(tenantId);
    }

    /// <summary>
    /// Lay chi tiet mot dich vu.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="serviceId">ID dich vu can lay.</param>
    /// <returns>Entity dich vu hoac null.</returns>
    public Task<ClinicServiceEntity?> GetServiceAsync(Guid tenantId, Guid serviceId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _serviceRepo.GetByIdAsync(tenantId, serviceId);
    }

    /// <summary>
    /// Tao moi mot dich vu trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="name">Ten dich vu.</param>
    /// <param name="category">Danh muc dich vu.</param>
    /// <param name="description">Mo ta dich vu.</param>
    /// <param name="durationMinutes">Thoi luong kham (phut).</param>
    /// <param name="price">Gia dich vu.</param>
    /// <param name="currency">Don vi tien te.</param>
    /// <returns>Entity dich vu vua tao.</returns>
    public async Task<ClinicServiceEntity> CreateServiceAsync(
        Guid tenantId, string name, string category, string description,
        int durationMinutes, decimal price, string currency)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ten dich vu bat buoc.", nameof(name));

        var entity = new ClinicServiceEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Category = category,
            Description = description,
            DurationMinutes = durationMinutes,
            Price = price,
            Currency = string.IsNullOrWhiteSpace(currency) ? "VND" : currency,
            Status = "active",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _serviceRepo.InsertAsync(entity);
        return entity;
    }

    /// <summary>
    /// Cap nhat thong tin mot dich vu trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="serviceId">ID dich vu can cap nhat.</param>
    /// <param name="name">Ten dich vu moi.</param>
    /// <param name="category">Danh muc dich vu moi.</param>
    /// <param name="description">Mo ta dich vu moi.</param>
    /// <param name="durationMinutes">Thoi luong kham moi tinh bang phut.</param>
    /// <param name="price">Gia dich vu moi.</param>
    /// <param name="currency">Don vi tien te moi.</param>
    /// <param name="status">Trang thai dich vu moi.</param>
    /// <returns>Entity da cap nhat, hoac null neu dich vu khong thuoc tenant.</returns>
    public async Task<ClinicServiceEntity?> UpdateServiceAsync(
        Guid tenantId,
        Guid serviceId,
        string name,
        string category,
        string description,
        int durationMinutes,
        decimal price,
        string currency,
        string status)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (serviceId == Guid.Empty)
            throw new ArgumentException("ID dich vu bat buoc.", nameof(serviceId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ten dich vu bat buoc.", nameof(name));

        var entity = await _serviceRepo.GetByIdAsync(tenantId, serviceId);
        if (entity is null)
        {
            return null;
        }

        entity.Name = name.Trim();
        entity.Category = category;
        entity.Description = description;
        entity.DurationMinutes = durationMinutes;
        entity.Price = price;
        entity.Currency = string.IsNullOrWhiteSpace(currency) ? "VND" : currency;
        entity.Status = string.IsNullOrWhiteSpace(status) ? entity.Status : status;
        entity.UpdatedAt = DateTime.UtcNow;

        await _serviceRepo.UpdateAsync(entity);
        return entity;
    }

    /// <summary>
    /// Lay danh sach nhan su cua tenant.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <returns>Danh sach nhan su thuoc tenant.</returns>
    public Task<IReadOnlyList<StaffMemberEntity>> ListStaffAsync(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _staffRepo.ListByTenantAsync(tenantId);
    }

    /// <summary>
    /// Lay chi tiet mot nhan su.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="staffId">ID nhan su can lay.</param>
    /// <returns>Entity nhan su hoac null.</returns>
    public Task<StaffMemberEntity?> GetStaffAsync(Guid tenantId, Guid staffId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _staffRepo.GetByIdAsync(tenantId, staffId);
    }

    /// <summary>
    /// Tao moi mot nhan su trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="fullName">Ho ten nhan su.</param>
    /// <param name="role">Vai tro (doctor, nurse, technician...).</param>
    /// <param name="specialization">Chuyen mon.</param>
    /// <param name="phone">So dien thoai.</param>
    /// <param name="email">Email lien he.</param>
    /// <returns>Entity nhan su vua tao.</returns>
    public async Task<StaffMemberEntity> CreateStaffAsync(
        Guid tenantId, string fullName, string role, string specialization,
        string phone, string email)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Ho ten bat buoc.", nameof(fullName));

        var entity = new StaffMemberEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = fullName.Trim(),
            Role = role,
            Specialization = specialization,
            Phone = phone,
            Email = email,
            Status = "active",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _staffRepo.InsertAsync(entity);
        return entity;
    }
}
