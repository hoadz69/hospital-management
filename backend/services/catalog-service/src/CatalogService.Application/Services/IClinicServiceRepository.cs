using CatalogService.Domain.Entities;

namespace CatalogService.Application.Services;

/// <summary>
/// Repository cho quan ly dich vu phong kham theo tenant.
/// </summary>
public interface IClinicServiceRepository
{
    /// <summary>
    /// Lay danh sach dich vu cua mot tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu dich vu.</param>
    /// <returns>Danh sach dich vu thuoc tenant.</returns>
    Task<IReadOnlyList<ClinicServiceEntity>> ListByTenantAsync(Guid tenantId);

    /// <summary>
    /// Lay chi tiet mot dich vu theo ID va tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu.</param>
    /// <param name="serviceId">ID dich vu can lay.</param>
    /// <returns>Entity dich vu hoac null neu khong tim thay.</returns>
    Task<ClinicServiceEntity?> GetByIdAsync(Guid tenantId, Guid serviceId);

    /// <summary>
    /// Them moi mot dich vu vao tenant.
    /// </summary>
    /// <param name="entity">Entity dich vu can luu.</param>
    /// <returns>Task hoan thanh khi insert xong.</returns>
    Task InsertAsync(ClinicServiceEntity entity);

    /// <summary>
    /// Cap nhat thong tin dich vu da ton tai.
    /// </summary>
    /// <param name="entity">Entity dich vu voi du lieu moi.</param>
    /// <returns>Task hoan thanh khi update xong.</returns>
    Task UpdateAsync(ClinicServiceEntity entity);
}
