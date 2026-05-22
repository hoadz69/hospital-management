using BookingService.Domain.Entities;

namespace BookingService.Application.Appointments;

/// <summary>
/// Repository cho quan ly lich hen kham benh theo tenant.
/// </summary>
public interface IAppointmentRepository
{
    /// <summary>
    /// Lay danh sach lich hen cua tenant theo ngay.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu lich hen.</param>
    /// <param name="date">Ngay can lay lich hen.</param>
    /// <returns>Danh sach lich hen trong ngay.</returns>
    Task<IReadOnlyList<AppointmentEntity>> ListByDateAsync(Guid tenantId, DateOnly date);

    /// <summary>
    /// Lay danh sach lich hen cua tenant trong khoang ngay inclusive.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu lich hen.</param>
    /// <param name="from">Ngay bat dau khoang loc.</param>
    /// <param name="to">Ngay ket thuc khoang loc.</param>
    /// <returns>Danh sach lich hen trong khoang ngay.</returns>
    Task<IReadOnlyList<AppointmentEntity>> ListByDateRangeAsync(Guid tenantId, DateOnly from, DateOnly to);

    /// <summary>
    /// Lay chi tiet mot lich hen theo ID va tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant so huu.</param>
    /// <param name="appointmentId">ID lich hen can lay.</param>
    /// <returns>Entity lich hen hoac null neu khong tim thay.</returns>
    Task<AppointmentEntity?> GetByIdAsync(Guid tenantId, Guid appointmentId);

    /// <summary>
    /// Them moi mot lich hen vao tenant.
    /// </summary>
    /// <param name="entity">Entity lich hen can luu.</param>
    /// <returns>Task hoan thanh khi insert xong.</returns>
    Task InsertAsync(AppointmentEntity entity);

    /// <summary>
    /// Cap nhat trang thai lich hen.
    /// </summary>
    /// <param name="entity">Entity lich hen voi du lieu moi.</param>
    /// <returns>Task hoan thanh khi update xong.</returns>
    Task UpdateAsync(AppointmentEntity entity);
}
