using BookingService.Application.Appointments;
using BookingService.Domain.Entities;
using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.Contracts.Realtime;

namespace BookingService.Application;

/// <summary>
/// Handler xu ly cac use case CRUD cho lich hen kham benh.
/// Nhan tenant context tu API layer, dam bao tenant isolation.
/// </summary>
public sealed class BookingHandler
{
    private const int DefaultAuditLimit = 20;
    private const int MaxAuditLimit = 50;

    private static readonly HashSet<string> AllowedAppointmentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "confirmed",
        "waiting",
        "in_progress",
        "completed",
        "cancelled",
        "no_show"
    };

    private readonly IAppointmentRepository _repo;
    private readonly IRealtimeEventDispatcher _realtimeDispatcher;

    /// <summary>
    /// Khởi tạo handler quản lý lịch hẹn với repository và dispatcher realtime tùy chọn.
    /// </summary>
    /// <param name="repo">Repository lưu trữ lịch hẹn của Booking Service.</param>
    /// <param name="realtimeDispatcher">Dispatcher gửi sự kiện realtime sang Realtime Gateway (mặc định no-op nếu null).</param>
    public BookingHandler(IAppointmentRepository repo, IRealtimeEventDispatcher? realtimeDispatcher = null)
    {
        _repo = repo;
        _realtimeDispatcher = realtimeDispatcher ?? NoOpRealtimeEventDispatcher.Instance;
    }

    /// <summary>
    /// Lay danh sach lich hen cua tenant theo ngay.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="date">Ngay can lay lich hen.</param>
    /// <returns>Danh sach lich hen trong ngay.</returns>
    public Task<IReadOnlyList<AppointmentEntity>> ListAppointmentsAsync(
        Guid tenantId,
        DateOnly date,
        AppointmentListFilter? filter = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _repo.ListByDateAsync(tenantId, date, NormalizeAppointmentListFilter(filter));
    }

    /// <summary>
    /// Lay danh sach lich hen cua tenant trong khoang ngay inclusive.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="from">Ngay bat dau khoang loc.</param>
    /// <param name="to">Ngay ket thuc khoang loc.</param>
    /// <returns>Danh sach lich hen trong khoang ngay.</returns>
    public Task<IReadOnlyList<AppointmentEntity>> ListAppointmentsAsync(
        Guid tenantId,
        DateOnly from,
        DateOnly to,
        AppointmentListFilter? filter = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (from > to)
            throw new ArgumentException("Khoang ngay lich hen khong hop le.", nameof(from));

        return _repo.ListByDateRangeAsync(tenantId, from, to, NormalizeAppointmentListFilter(filter));
    }

    private static AppointmentListFilter? NormalizeAppointmentListFilter(AppointmentListFilter? filter)
    {
        if (filter is null)
        {
            return null;
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(filter.Status)
            ? null
            : filter.Status.Trim().ToLowerInvariant();
        if (normalizedStatus is not null && !AllowedAppointmentStatuses.Contains(normalizedStatus))
        {
            throw new ArgumentException("Trang thai lich hen khong hop le.", nameof(filter));
        }

        if (filter.StaffId is null && filter.ServiceId is null && normalizedStatus is null)
        {
            return null;
        }

        return filter with { Status = normalizedStatus };
    }

    /// <summary>
    /// Đọc lịch sử lịch hẹn patient portal của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="patientId">Bệnh nhân cần đọc lịch sử lịch hẹn.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách lịch hẹn patient portal đã tenant/patient-scope.</returns>
    public Task<IReadOnlyList<PatientAppointmentHistoryEntry>> ListPatientAppointmentHistoryAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var safeLimit = Math.Clamp(limit, 1, 50);
        return _repo.ListPatientAppointmentHistoryAsync(tenantId, patientId, safeLimit);
    }

    /// <summary>
    /// Đọc chi tiết một lịch hẹn patient portal của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="patientId">Bệnh nhân cần đọc chi tiết lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc.</param>
    /// <returns>Read-model lịch hẹn nếu thuộc đúng tenant/bệnh nhân; ngược lại trả null.</returns>
    public Task<PatientAppointmentHistoryEntry?> GetPatientAppointmentHistoryAsync(
        Guid tenantId,
        Guid patientId,
        Guid appointmentId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (appointmentId == Guid.Empty)
            throw new ArgumentException("Appointment id bat buoc.", nameof(appointmentId));

        return _repo.GetPatientAppointmentHistoryAsync(tenantId, patientId, appointmentId);
    }

    /// <summary>
    /// Ghi action rating/rebook intent của bệnh nhân trên lịch hẹn patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="patientId">Bệnh nhân phát sinh action.</param>
    /// <param name="appointmentId">Lịch hẹn mà action gắn vào.</param>
    /// <param name="actionType">Loại action: rating hoặc rebook.</param>
    /// <param name="ratingScore">Điểm đánh giá 1..5 khi action là rating.</param>
    /// <param name="detail">Bối cảnh ngắn của action từ UI.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho action patient portal.</param>
    /// <returns>Action đã lưu, hoặc null nếu lịch hẹn không thuộc đúng tenant/bệnh nhân.</returns>
    public async Task<PatientAppointmentActionEntry?> RegisterPatientAppointmentActionAsync(
        Guid tenantId,
        Guid patientId,
        Guid appointmentId,
        string actionType,
        int? ratingScore,
        string? detail,
        string auditReason)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (appointmentId == Guid.Empty)
            throw new ArgumentException("Appointment id bat buoc.", nameof(appointmentId));

        var normalizedActionType = (actionType ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedActionType is not ("rating" or "rebook"))
            throw new ArgumentException("Action lich hen patient portal khong hop le.", nameof(actionType));
        if (normalizedActionType == "rating" && (ratingScore is null or < 1 or > 5))
            throw new ArgumentException("Diem danh gia phai tu 1 den 5.", nameof(ratingScore));
        if (normalizedActionType == "rebook" && ratingScore is not null)
            throw new ArgumentException("Rebook action khong nhan diem danh gia.", nameof(ratingScore));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi ghi appointment action.", nameof(auditReason));

        var appointment = await _repo.GetPatientAppointmentHistoryAsync(tenantId, patientId, appointmentId);
        if (appointment is null)
            return null;

        var entry = new PatientAppointmentActionEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            appointmentId,
            normalizedActionType,
            ratingScore,
            detail?.Trim() ?? string.Empty,
            auditReason.Trim(),
            DateTime.UtcNow);

        await _repo.InsertPatientAppointmentActionAsync(entry);
        return entry;
    }

    /// <summary>
    /// Đọc action rating/rebook intent gần nhất của bệnh nhân trên patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="patientId">Bệnh nhân cần đọc action.</param>
    /// <param name="limit">Số action tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách action trong đúng tenant/bệnh nhân.</returns>
    public Task<IReadOnlyList<PatientAppointmentActionEntry>> ListPatientAppointmentActionsAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var safeLimit = Math.Clamp(limit, 1, 50);
        return _repo.ListPatientAppointmentActionsAsync(tenantId, patientId, safeLimit);
    }

    /// <summary>
    /// Ghi yêu cầu rebook/giữ slot provider-free cho lịch hẹn patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="patientId">Bệnh nhân tạo yêu cầu rebook.</param>
    /// <param name="appointmentId">Lịch hẹn gốc cần đặt lại.</param>
    /// <param name="requestedDate">Ngày mong muốn nếu bệnh nhân đã chọn.</param>
    /// <param name="preferredStartTime">Giờ bắt đầu mong muốn nếu bệnh nhân đã chọn slot.</param>
    /// <param name="preferredEndTime">Giờ kết thúc mong muốn nếu bệnh nhân đã chọn slot.</param>
    /// <param name="preferredDoctorName">Tên bác sĩ mong muốn do UI gửi, nếu có.</param>
    /// <param name="preferredServiceName">Tên dịch vụ mong muốn do UI gửi, nếu có.</param>
    /// <param name="note">Ghi chú ngắn của bệnh nhân/CSKH.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho workflow rebook.</param>
    /// <returns>Yêu cầu rebook đã lưu, hoặc null nếu lịch hẹn không thuộc đúng tenant/bệnh nhân.</returns>
    public async Task<PatientAppointmentRebookRequestEntry?> RegisterPatientAppointmentRebookRequestAsync(
        Guid tenantId,
        Guid patientId,
        Guid appointmentId,
        DateOnly? requestedDate,
        TimeOnly? preferredStartTime,
        TimeOnly? preferredEndTime,
        string? preferredDoctorName,
        string? preferredServiceName,
        string? note,
        string auditReason)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (appointmentId == Guid.Empty)
            throw new ArgumentException("Appointment id bat buoc.", nameof(appointmentId));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi ghi rebook request.", nameof(auditReason));
        if (preferredStartTime.HasValue != preferredEndTime.HasValue)
            throw new ArgumentException("Preferred start/end time phai duoc truyen cung nhau.", nameof(preferredStartTime));
        if (preferredStartTime.HasValue && preferredStartTime.Value >= preferredEndTime!.Value)
            throw new ArgumentException("Preferred start time phai nho hon end time.", nameof(preferredStartTime));
        if (preferredStartTime.HasValue && requestedDate is null)
            throw new ArgumentException("Requested date bat buoc khi chon preferred time.", nameof(requestedDate));

        var appointment = await _repo.GetPatientAppointmentHistoryAsync(tenantId, patientId, appointmentId);
        if (appointment is null)
            return null;

        var now = DateTime.UtcNow;
        var hasSlotPreference = requestedDate.HasValue && preferredStartTime.HasValue && preferredEndTime.HasValue;
        var entry = new PatientAppointmentRebookRequestEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            appointmentId,
            requestedDate,
            preferredStartTime,
            preferredEndTime,
            preferredDoctorName?.Trim() ?? string.Empty,
            preferredServiceName?.Trim() ?? string.Empty,
            note?.Trim() ?? string.Empty,
            "requested",
            hasSlotPreference ? now.AddMinutes(15) : null,
            auditReason.Trim(),
            now,
            now);

        await _repo.InsertPatientAppointmentRebookRequestAsync(entry);
        return entry;
    }

    /// <summary>
    /// Đọc yêu cầu rebook/giữ slot gần nhất của bệnh nhân trên patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="patientId">Bệnh nhân cần đọc yêu cầu rebook.</param>
    /// <param name="limit">Số yêu cầu tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách yêu cầu rebook trong đúng tenant/bệnh nhân.</returns>
    public Task<IReadOnlyList<PatientAppointmentRebookRequestEntry>> ListPatientAppointmentRebookRequestsAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var safeLimit = Math.Clamp(limit, 1, 50);
        return _repo.ListPatientAppointmentRebookRequestsAsync(tenantId, patientId, safeLimit);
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
        if (startTime >= endTime)
            throw new ArgumentException("Gio bat dau phai nho hon gio ket thuc.", nameof(startTime));

        var hasConflict = await _repo.HasStaffTimeConflictAsync(tenantId, staffId, date, startTime, endTime);
        if (hasConflict)
            throw new ArgumentException("Nhan su da co lich hen trung lich trong khung gio nay.", nameof(staffId));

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
        await DispatchAppointmentRealtimeAsync(entity, "created", previousStatus: null);
        return entity;
    }

    /// <summary>
    /// Cap nhat trang thai lich hen.
    /// </summary>
    /// <param name="tenantId">Tenant context bat buoc.</param>
    /// <param name="appointmentId">ID lich hen can cap nhat.</param>
    /// <param name="newStatus">Trang thai moi (confirmed, waiting, in_progress, completed, cancelled, no_show).</param>
    /// <returns>Entity lich hen da cap nhat hoac null neu khong tim thay.</returns>
    public async Task<AppointmentEntity?> UpdateStatusAsync(
        Guid tenantId,
        Guid appointmentId,
        string newStatus,
        string auditReason,
        string? requestedBy = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        var normalizedStatus = string.IsNullOrWhiteSpace(newStatus)
            ? null
            : newStatus.Trim().ToLowerInvariant();
        if (normalizedStatus is null)
            throw new ArgumentException("Trang thai moi bat buoc.", nameof(newStatus));
        if (!AllowedAppointmentStatuses.Contains(normalizedStatus))
            throw new ArgumentException("Trang thai lich hen khong hop le.", nameof(newStatus));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi cap nhat trang thai lich hen.", nameof(auditReason));

        var entity = await _repo.GetByIdAsync(tenantId, appointmentId);
        if (entity is null) return null;

        var previousStatus = entity.Status;
        var now = DateTime.UtcNow;
        entity.Status = normalizedStatus;
        entity.UpdatedAt = now;
        var auditEntry = new AppointmentStatusAuditEntry(
            Guid.NewGuid(),
            tenantId,
            appointmentId,
            previousStatus,
            normalizedStatus,
            string.IsNullOrWhiteSpace(requestedBy) ? "clinic-admin" : requestedBy.Trim(),
            auditReason.Trim(),
            now);
        await _repo.UpdateStatusAsync(entity, auditEntry);
        await DispatchAppointmentRealtimeAsync(entity, "status_updated", previousStatus);
        return entity;
    }

    /// <summary>
    /// Đọc audit timeline đổi trạng thái của một lịch hẹn Clinic Admin.
    /// </summary>
    /// <param name="tenantId">Tenant context bắt buộc.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc audit.</param>
    /// <param name="limit">Số dòng tối đa caller yêu cầu; Application sẽ clamp để bảo vệ query.</param>
    /// <returns>Danh sách audit đổi trạng thái mới nhất trước.</returns>
    public Task<IReadOnlyList<AppointmentStatusAuditEntry>> ListAppointmentStatusAuditAsync(
        Guid tenantId,
        Guid appointmentId,
        int? limit = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (appointmentId == Guid.Empty)
            throw new ArgumentException("Lich hen bat buoc.", nameof(appointmentId));

        var safeLimit = Math.Clamp(limit ?? DefaultAuditLimit, 1, MaxAuditLimit);
        return _repo.ListAppointmentStatusAuditAsync(tenantId, appointmentId, safeLimit);
    }

    private async Task DispatchAppointmentRealtimeAsync(
        AppointmentEntity entity,
        string action,
        string? previousStatus)
    {
        await _realtimeDispatcher.DispatchAsync(
            entity.TenantId,
            ClinicRealtimeEventNames.AppointmentUpdated,
            new
            {
                appointmentId = entity.Id,
                action,
                previousStatus,
                status = entity.Status,
                date = entity.Date,
                startTime = entity.StartTime,
                endTime = entity.EndTime,
                staffId = entity.StaffId,
                staffName = entity.StaffName,
                serviceId = entity.ServiceId,
                serviceName = entity.ServiceName,
                patientName = entity.PatientName,
                source = entity.Source
            });

        await _realtimeDispatcher.DispatchAsync(
            entity.TenantId,
            ClinicRealtimeEventNames.DashboardKpiRefreshed,
            new
            {
                reason = $"appointment.{action}",
                appointmentId = entity.Id,
                date = entity.Date,
                previousStatus,
                status = entity.Status
            });
    }
}
