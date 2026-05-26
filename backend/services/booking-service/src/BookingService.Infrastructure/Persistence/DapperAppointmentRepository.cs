using System.Data;
using Dapper;
using Npgsql;
using BookingService.Application.Appointments;
using BookingService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace BookingService.Infrastructure.Persistence;

/// <summary>
/// Repository PostgreSQL/Dapper cho lich hen kham benh.
/// Truy van theo tenant_id dam bao tenant isolation.
/// </summary>
public sealed class DapperAppointmentRepository : IAppointmentRepository
{
    private readonly Func<IDbConnection> _connectionFactory;
    private const string AppointmentSelectColumns = """
        id,
        tenant_id AS TenantId,
        patient_name AS PatientName,
        patient_phone AS PatientPhone,
        service_id AS ServiceId,
        service_name AS ServiceName,
        staff_id AS StaffId,
        staff_name AS StaffName,
        date,
        start_time AS StartTime,
        end_time AS EndTime,
        status,
        source,
        notes,
        created_at AS CreatedAt,
        updated_at AS UpdatedAt
        """;
    private const string PatientAppointmentHistorySelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        patient_id AS PatientId,
        appointment_date AS AppointmentDate,
        start_time AS StartTime,
        end_time AS EndTime,
        doctor_name AS DoctorName,
        doctor_initials AS DoctorInitials,
        service_name AS ServiceName,
        status AS Status,
        status_group AS StatusGroup,
        actions_json::text AS ActionsJson,
        notes AS Notes,
        created_at_utc AS CreatedAtUtc,
        updated_at_utc AS UpdatedAtUtc
        """;
    private const string PatientAppointmentActionSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        patient_id AS PatientId,
        appointment_id AS AppointmentId,
        action_type AS ActionType,
        rating_score AS RatingScore,
        detail AS Detail,
        audit_reason AS AuditReason,
        created_at_utc AS CreatedAtUtc
        """;
    private const string PatientAppointmentRebookRequestSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        patient_id AS PatientId,
        source_appointment_id AS SourceAppointmentId,
        requested_date AS RequestedDate,
        preferred_start_time AS PreferredStartTime,
        preferred_end_time AS PreferredEndTime,
        preferred_doctor_name AS PreferredDoctorName,
        preferred_service_name AS PreferredServiceName,
        note AS Note,
        status AS Status,
        slot_hold_expires_at_utc AS SlotHoldExpiresAtUtc,
        audit_reason AS AuditReason,
        created_at_utc AS CreatedAtUtc,
        updated_at_utc AS UpdatedAtUtc
        """;
    private const string AppointmentStatusAuditSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        appointment_id AS AppointmentId,
        previous_status AS PreviousStatus,
        new_status AS NewStatus,
        requested_by AS RequestedBy,
        audit_reason AS AuditReason,
        created_at_utc AS CreatedAtUtc
        """;

    public DapperAppointmentRepository(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("BookingDb")
            ?? throw new InvalidOperationException("Thieu connection string BookingDb.");
        _connectionFactory = () => new NpgsqlConnection(connectionString);
    }

    private DapperAppointmentRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    private IDbConnection CreateConnection() => _connectionFactory();

    public async Task<IReadOnlyList<AppointmentEntity>> ListByDateAsync(Guid tenantId, DateOnly date, AppointmentListFilter? filter = null)
    {
        var safeFilter = filter ?? new AppointmentListFilter(null, null, null);
        using var db = CreateConnection();
        var result = await db.QueryAsync<AppointmentEntity>(
            $"""
            SELECT {AppointmentSelectColumns}
            FROM booking.appointments
            WHERE tenant_id = @TenantId
              AND date = @Date
              AND (@StaffId IS NULL OR staff_id = @StaffId)
              AND (@ServiceId IS NULL OR service_id = @ServiceId)
              AND (@Status IS NULL OR status = @Status)
            ORDER BY start_time
            """,
            new
            {
                TenantId = tenantId,
                Date = ToDbDateParameter(date),
                safeFilter.StaffId,
                safeFilter.ServiceId,
                safeFilter.Status
            });
        return result.AsList();
    }

    public async Task<IReadOnlyList<AppointmentEntity>> ListByDateRangeAsync(Guid tenantId, DateOnly from, DateOnly to, AppointmentListFilter? filter = null)
    {
        var safeFilter = filter ?? new AppointmentListFilter(null, null, null);
        using var db = CreateConnection();
        var result = await db.QueryAsync<AppointmentEntity>(
            $"""
            SELECT {AppointmentSelectColumns}
            FROM booking.appointments
            WHERE tenant_id = @TenantId
              AND date >= @From
              AND date <= @To
              AND (@StaffId IS NULL OR staff_id = @StaffId)
              AND (@ServiceId IS NULL OR service_id = @ServiceId)
              AND (@Status IS NULL OR status = @Status)
            ORDER BY date, start_time
            """,
            new
            {
                TenantId = tenantId,
                From = ToDbDateParameter(from),
                To = ToDbDateParameter(to),
                safeFilter.StaffId,
                safeFilter.ServiceId,
                safeFilter.Status
            });
        return result.AsList();
    }

    /// <summary>
    /// Đọc danh sách lịch hẹn patient portal mới nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc lịch sử lịch hẹn.</param>
    /// <param name="limit">Số dòng tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách lịch hẹn patient portal theo thứ tự gần nhất/sắp tới trước.</returns>
    public async Task<IReadOnlyList<PatientAppointmentHistoryEntry>> ListPatientAppointmentHistoryAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientAppointmentHistoryEntry>(
            $"""
            SELECT {PatientAppointmentHistorySelectColumns}
            FROM booking.patient_appointment_history
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY appointment_date DESC, start_time DESC, updated_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    /// <summary>
    /// Đọc chi tiết một lịch hẹn patient portal theo tenant, bệnh nhân và ID lịch hẹn.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc chi tiết lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc.</param>
    /// <returns>Read-model lịch hẹn nếu tìm thấy trong đúng scope; ngược lại trả null.</returns>
    public async Task<PatientAppointmentHistoryEntry?> GetPatientAppointmentHistoryAsync(Guid tenantId, Guid patientId, Guid appointmentId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<PatientAppointmentHistoryEntry>(
            $"""
            SELECT {PatientAppointmentHistorySelectColumns}
            FROM booking.patient_appointment_history
            WHERE tenant_id = @TenantId AND patient_id = @PatientId AND id = @AppointmentId
            """,
            new { TenantId = tenantId, PatientId = patientId, AppointmentId = appointmentId });
    }

    /// <summary>
    /// Lưu action rating/rebook intent của bệnh nhân trên lịch hẹn patient portal.
    /// </summary>
    /// <param name="entry">Action đã được Application validate tenant/patient/appointment scope.</param>
    /// <returns>Task hoàn thành khi insert xong.</returns>
    public async Task InsertPatientAppointmentActionAsync(PatientAppointmentActionEntry entry)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """
            INSERT INTO booking.patient_appointment_actions (
                id,
                tenant_id,
                patient_id,
                appointment_id,
                action_type,
                rating_score,
                detail,
                audit_reason,
                created_at_utc
            )
            VALUES (
                @Id,
                @TenantId,
                @PatientId,
                @AppointmentId,
                @ActionType,
                @RatingScore,
                @Detail,
                @AuditReason,
                @CreatedAtUtc
            )
            """,
            entry);
    }

    /// <summary>
    /// Đọc action rating/rebook intent gần nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc action.</param>
    /// <param name="limit">Số action tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách action mới nhất.</returns>
    public async Task<IReadOnlyList<PatientAppointmentActionEntry>> ListPatientAppointmentActionsAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientAppointmentActionEntry>(
            $"""
            SELECT {PatientAppointmentActionSelectColumns}
            FROM booking.patient_appointment_actions
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY created_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    /// <summary>
    /// Lưu yêu cầu rebook/giữ slot provider-free của bệnh nhân trên lịch hẹn patient portal.
    /// </summary>
    /// <param name="entry">Yêu cầu đã được Application validate tenant/patient/appointment scope.</param>
    /// <returns>Task hoàn thành khi insert xong.</returns>
    public async Task InsertPatientAppointmentRebookRequestAsync(PatientAppointmentRebookRequestEntry entry)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """
            INSERT INTO booking.patient_appointment_rebook_requests (
                id,
                tenant_id,
                patient_id,
                source_appointment_id,
                requested_date,
                preferred_start_time,
                preferred_end_time,
                preferred_doctor_name,
                preferred_service_name,
                note,
                status,
                slot_hold_expires_at_utc,
                audit_reason,
                created_at_utc,
                updated_at_utc
            )
            VALUES (
                @Id,
                @TenantId,
                @PatientId,
                @SourceAppointmentId,
                @RequestedDate,
                @PreferredStartTime,
                @PreferredEndTime,
                @PreferredDoctorName,
                @PreferredServiceName,
                @Note,
                @Status,
                @SlotHoldExpiresAtUtc,
                @AuditReason,
                @CreatedAtUtc,
                @UpdatedAtUtc
            )
            """,
            new
            {
                entry.Id,
                entry.TenantId,
                entry.PatientId,
                entry.SourceAppointmentId,
                RequestedDate = entry.RequestedDate.HasValue ? ToDbDateParameter(entry.RequestedDate.Value) : (DateTime?)null,
                PreferredStartTime = entry.PreferredStartTime.HasValue ? ToDbTimeParameter(entry.PreferredStartTime.Value) : (TimeSpan?)null,
                PreferredEndTime = entry.PreferredEndTime.HasValue ? ToDbTimeParameter(entry.PreferredEndTime.Value) : (TimeSpan?)null,
                entry.PreferredDoctorName,
                entry.PreferredServiceName,
                entry.Note,
                entry.Status,
                entry.SlotHoldExpiresAtUtc,
                entry.AuditReason,
                entry.CreatedAtUtc,
                entry.UpdatedAtUtc
            });
    }

    /// <summary>
    /// Đọc yêu cầu rebook/giữ slot gần nhất theo tenant và bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc yêu cầu rebook.</param>
    /// <param name="limit">Số yêu cầu tối đa cần lấy từ PostgreSQL.</param>
    /// <returns>Danh sách yêu cầu rebook mới nhất.</returns>
    public async Task<IReadOnlyList<PatientAppointmentRebookRequestEntry>> ListPatientAppointmentRebookRequestsAsync(Guid tenantId, Guid patientId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientAppointmentRebookRequestEntry>(
            $"""
            SELECT {PatientAppointmentRebookRequestSelectColumns}
            FROM booking.patient_appointment_rebook_requests
            WHERE tenant_id = @TenantId AND patient_id = @PatientId
            ORDER BY created_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, PatientId = patientId, Limit = limit });
        return result.AsList();
    }

    public async Task<AppointmentEntity?> GetByIdAsync(Guid tenantId, Guid appointmentId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<AppointmentEntity>(
            $"SELECT {AppointmentSelectColumns} FROM booking.appointments WHERE tenant_id = @TenantId AND id = @Id",
            new { TenantId = tenantId, Id = appointmentId });
    }

    public async Task InsertAsync(AppointmentEntity entity)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """INSERT INTO booking.appointments (id, tenant_id, patient_name, patient_phone, service_id, service_name, staff_id, staff_name, date, start_time, end_time, status, source, notes, created_at, updated_at) VALUES (@Id, @TenantId, @PatientName, @PatientPhone, @ServiceId, @ServiceName, @StaffId, @StaffName, @Date, @StartTime, @EndTime, @Status, @Source, @Notes, @CreatedAt, @UpdatedAt)""",
            new
            {
                entity.Id,
                entity.TenantId,
                entity.PatientName,
                entity.PatientPhone,
                entity.ServiceId,
                entity.ServiceName,
                entity.StaffId,
                entity.StaffName,
                Date = ToDbDateParameter(entity.Date),
                StartTime = ToDbTimeParameter(entity.StartTime),
                EndTime = ToDbTimeParameter(entity.EndTime),
                entity.Status,
                entity.Source,
                entity.Notes,
                entity.CreatedAt,
                entity.UpdatedAt
            });
    }

    /// <summary>
    /// Kiểm tra overlap lịch active của một nhân sự trong cùng tenant/ngày.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="staffId">Nhân sự cần kiểm tra slot.</param>
    /// <param name="date">Ngày hẹn cần kiểm tra.</param>
    /// <param name="startTime">Giờ bắt đầu slot mới.</param>
    /// <param name="endTime">Giờ kết thúc slot mới.</param>
    /// <returns>True nếu đã có lịch active overlap.</returns>
    public async Task<bool> HasStaffTimeConflictAsync(Guid tenantId, Guid staffId, DateOnly date, TimeOnly startTime, TimeOnly endTime)
    {
        using var db = CreateConnection();
        return await db.ExecuteScalarAsync<bool>(
            """
            SELECT EXISTS (
                SELECT 1
                FROM booking.appointments
                WHERE tenant_id = @TenantId
                  AND staff_id = @StaffId
                  AND date = @Date
                  AND status NOT IN ('cancelled', 'no_show')
                  AND start_time < @EndTime
                  AND end_time > @StartTime
            )
            """,
            new
            {
                TenantId = tenantId,
                StaffId = staffId,
                Date = ToDbDateParameter(date),
                StartTime = ToDbTimeParameter(startTime),
                EndTime = ToDbTimeParameter(endTime)
            });
    }

    public async Task UpdateAsync(AppointmentEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE booking.appointments SET status = @Status, notes = @Notes, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            entity);
    }

    public async Task UpdateStatusAsync(AppointmentEntity entity, AppointmentStatusAuditEntry auditEntry)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        if (db.State != ConnectionState.Open)
        {
            db.Open();
        }

        using var tx = db.BeginTransaction();
        await db.ExecuteAsync(
            """UPDATE booking.appointments SET status = @Status, notes = @Notes, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            entity,
            tx);
        await db.ExecuteAsync(
            """
            INSERT INTO booking.appointment_status_audit_logs
                (id, tenant_id, appointment_id, previous_status, new_status, requested_by, audit_reason, created_at_utc)
            VALUES
                (@Id, @TenantId, @AppointmentId, @PreviousStatus, @NewStatus, @RequestedBy, @AuditReason, @CreatedAtUtc)
            """,
            auditEntry,
            tx);
        tx.Commit();
    }

    /// <summary>
    /// Đọc audit đổi trạng thái mới nhất của một lịch hẹn trong đúng tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="appointmentId">Lịch hẹn cần đọc audit.</param>
    /// <param name="limit">Số dòng tối đa đã được Application clamp.</param>
    /// <returns>Danh sách audit mới nhất trước.</returns>
    public async Task<IReadOnlyList<AppointmentStatusAuditEntry>> ListAppointmentStatusAuditAsync(Guid tenantId, Guid appointmentId, int limit)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<AppointmentStatusAuditEntry>(
            $"""
            SELECT {AppointmentStatusAuditSelectColumns}
            FROM booking.appointment_status_audit_logs
            WHERE tenant_id = @TenantId AND appointment_id = @AppointmentId
            ORDER BY created_at_utc DESC
            LIMIT @Limit
            """,
            new { TenantId = tenantId, AppointmentId = appointmentId, Limit = limit });
        return result.AsList();
    }

    private static DateTime ToDbDateParameter(DateOnly value) => value.ToDateTime(TimeOnly.MinValue);

    private static TimeSpan ToDbTimeParameter(TimeOnly value) => value.ToTimeSpan();
}
