using BookingService.Application.Appointments;
using BookingService.Domain.Entities;

namespace BookingService.Application;

/// <summary>
/// Handler xu ly cac use case CRUD cho lich hen kham benh.
/// Nhan tenant context tu API layer, dam bao tenant isolation.
/// </summary>
public sealed class BookingHandler
{
    private readonly IAppointmentRepository _repo;

    public BookingHandler(IAppointmentRepository repo)
    {
        _repo = repo;
    }

    /// <summary>
    /// Lay danh sach lich hen cua tenant theo ngay.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="date">Ngay can lay lich hen.</param>
    /// <returns>Danh sach lich hen trong ngay.</returns>
    public Task<IReadOnlyList<AppointmentEntity>> ListAppointmentsAsync(Guid tenantId, DateOnly date)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _repo.ListByDateAsync(tenantId, date);
    }

    /// <summary>
    /// Lay danh sach lich hen cua tenant trong khoang ngay inclusive.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="from">Ngay bat dau khoang loc.</param>
    /// <param name="to">Ngay ket thuc khoang loc.</param>
    /// <returns>Danh sach lich hen trong khoang ngay.</returns>
    public Task<IReadOnlyList<AppointmentEntity>> ListAppointmentsAsync(Guid tenantId, DateOnly from, DateOnly to)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (from > to)
            throw new ArgumentException("Khoang ngay lich hen khong hop le.", nameof(from));

        return _repo.ListByDateRangeAsync(tenantId, from, to);
    }

    /// <summary>
    /// Lay chi tiet mot lich hen.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="appointmentId">ID lich hen can lay.</param>
    /// <returns>Entity lich hen hoac null.</returns>
    public Task<AppointmentEntity?> GetAppointmentAsync(Guid tenantId, Guid appointmentId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _repo.GetByIdAsync(tenantId, appointmentId);
    }

    /// <summary>
    /// Tao moi mot lich hen trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="patientName">Ten benh nhan.</param>
    /// <param name="patientPhone">So dien thoai benh nhan.</param>
    /// <param name="serviceId">ID dich vu tu Catalog.</param>
    /// <param name="serviceName">Ten dich vu (denormalized).</param>
    /// <param name="staffId">ID nhan su tu Catalog.</param>
    /// <param name="staffName">Ten nhan su (denormalized).</param>
    /// <param name="date">Ngay hen.</param>
    /// <param name="startTime">Gio bat dau.</param>
    /// <param name="endTime">Gio ket thuc.</param>
    /// <param name="source">Nguon dat lich (online, phone, walk_in, referral).</param>
    /// <param name="notes">Ghi chu cua benh nhan.</param>
    /// <returns>Entity lich hen vua tao.</returns>
    public async Task<AppointmentEntity> CreateAppointmentAsync(
        Guid tenantId, string patientName, string patientPhone,
        Guid serviceId, string serviceName, Guid staffId, string staffName,
        DateOnly date, TimeOnly startTime, TimeOnly endTime,
        string source, string notes)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(patientName))
            throw new ArgumentException("Ten benh nhan bat buoc.", nameof(patientName));
        if (string.IsNullOrWhiteSpace(patientPhone))
            throw new ArgumentException("So dien thoai bat buoc.", nameof(patientPhone));
        if (serviceId == Guid.Empty)
            throw new ArgumentException("Dich vu bat buoc.", nameof(serviceId));
        if (staffId == Guid.Empty)
            throw new ArgumentException("Nhan su bat buoc.", nameof(staffId));

        var entity = new AppointmentEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PatientName = patientName.Trim(),
            PatientPhone = patientPhone.Trim(),
            ServiceId = serviceId,
            ServiceName = serviceName,
            StaffId = staffId,
            StaffName = staffName,
            Date = date,
            StartTime = startTime,
            EndTime = endTime,
            Status = "confirmed",
            Source = string.IsNullOrWhiteSpace(source) ? "online" : source,
            Notes = notes ?? string.Empty,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _repo.InsertAsync(entity);
        return entity;
    }

    /// <summary>
    /// Cap nhat trang thai lich hen.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="appointmentId">ID lich hen can cap nhat.</param>
    /// <param name="newStatus">Trang thai moi (confirmed, waiting, in_progress, completed, cancelled, no_show).</param>
    /// <returns>Entity lich hen da cap nhat hoac null neu khong tim thay.</returns>
    public async Task<AppointmentEntity?> UpdateStatusAsync(Guid tenantId, Guid appointmentId, string newStatus)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(newStatus))
            throw new ArgumentException("Trang thai moi bat buoc.", nameof(newStatus));

        var entity = await _repo.GetByIdAsync(tenantId, appointmentId);
        if (entity is null) return null;

        entity.Status = newStatus;
        entity.UpdatedAt = DateTime.UtcNow;
        await _repo.UpdateAsync(entity);
        return entity;
    }
}
