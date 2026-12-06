using System.Data;
using System.Globalization;
using ClinicSaaS.Contracts.Reports;
using Dapper;
using Npgsql;
using ReportService.Application.Reports;

namespace ReportService.Infrastructure.Persistence;

/// <summary>
/// Dapper/Npgsql repository đọc KPI tổng quan, timeline lịch hẹn hôm nay và bệnh nhân mới từ PostgreSQL.
/// </summary>
public sealed class DapperClinicDashboardRepository : IClinicDashboardRepository
{
    private const string LiveSourceTag = "postgresql-live";
    private readonly string _connectionString;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khởi tạo repository dashboard với connection string ReportDb đã validate ở DI.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Report Service.</param>
    public DapperClinicDashboardRepository(string connectionString)
        : this(connectionString, TimeProvider.System)
    {
    }

    /// <summary>
    /// Khởi tạo repository dashboard với <see cref="TimeProvider"/> tùy chọn.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Report Service.</param>
    /// <param name="timeProvider">Clock UTC dùng để gắn dấu thời gian tổng hợp snapshot.</param>
    public DapperClinicDashboardRepository(string connectionString, TimeProvider timeProvider)
    {
        _connectionString = connectionString;
        _timeProvider = timeProvider;
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <inheritdoc />
    public async Task<DashboardOverviewResponse> GetOverviewAsync(
        Guid tenantId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var appointmentDate = date.ToDateTime(TimeOnly.MinValue);
        var dayStartUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEndUtc = dayStartUtc.AddDays(1);
        var weekStartUtc = dayStartUtc.AddDays(-7);

        await using var db = CreateConnection();
        await db.OpenAsync(cancellationToken);

        var appointmentMetrics = await QueryAppointmentMetricsAsync(db, tenantId, appointmentDate, cancellationToken);
        var timelineSlots = await QueryTimelineSlotsAsync(db, tenantId, appointmentDate, cancellationToken);
        var (newPatientsThisWeek, recentPatients) = await QueryPatientSummaryAsync(db, tenantId, weekStartUtc, cancellationToken);
        var doctorCounts = await QueryDoctorCountsAsync(db, tenantId, cancellationToken);
        var revenueTodayVnd = await QueryRevenueTodayVndAsync(db, tenantId, dayStartUtc, dayEndUtc, cancellationToken);

        var noShowRatePercent = appointmentMetrics.TotalAppointments > 0
            ? Math.Round(appointmentMetrics.NoShowAppointments * 100.0 / appointmentMetrics.TotalAppointments, 1)
            : 0.0;

        var kpis = new DashboardKpiSummaryDto(
            appointmentMetrics.TodayAppointments,
            appointmentMetrics.PendingAppointments,
            revenueTodayVnd,
            noShowRatePercent,
            newPatientsThisWeek,
            doctorCounts.ActiveDoctors,
            doctorCounts.TotalDoctors);

        return new DashboardOverviewResponse(
            tenantId,
            date,
            kpis,
            timelineSlots,
            recentPatients,
            LiveSourceTag,
            _timeProvider.GetUtcNow());
    }

    private static async Task<AppointmentMetricsRow> QueryAppointmentMetricsAsync(
        NpgsqlConnection db,
        Guid tenantId,
        DateTime appointmentDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId, DbType.Guid);
            parameters.Add("Date", appointmentDate, DbType.Date);

            var row = await db.QuerySingleOrDefaultAsync<AppointmentMetricsRow>(new CommandDefinition(
                """
                SELECT
                    COUNT(*) FILTER (WHERE date = @Date::date)::int AS today_appointments,
                    COUNT(*) FILTER (WHERE status IN ('confirmed', 'waiting'))::int AS pending_appointments,
                    COUNT(*)::int AS total_appointments,
                    COUNT(*) FILTER (WHERE status = 'no_show')::int AS no_show_appointments
                FROM booking.appointments
                WHERE tenant_id = @TenantId;
                """,
                parameters,
                cancellationToken: cancellationToken));

            return row ?? new AppointmentMetricsRow(0, 0, 0, 0);
        }
        catch (PostgresException ex) when (IsMissingRelation(ex))
        {
            return new AppointmentMetricsRow(0, 0, 0, 0);
        }
    }

    private static async Task<IReadOnlyList<DashboardTimelineSlotDto>> QueryTimelineSlotsAsync(
        NpgsqlConnection db,
        Guid tenantId,
        DateTime appointmentDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId, DbType.Guid);
            parameters.Add("Date", appointmentDate, DbType.Date);

            var rows = await db.QueryAsync<TimelineRow>(new CommandDefinition(
                """
                SELECT
                    id,
                    to_char(start_time, 'HH24:MI') AS start_time_text,
                    to_char(end_time, 'HH24:MI') AS end_time_text,
                    patient_name,
                    staff_name,
                    service_name,
                    status
                FROM booking.appointments
                WHERE tenant_id = @TenantId
                  AND date = @Date::date
                ORDER BY start_time ASC, created_at ASC;
                """,
                parameters,
                cancellationToken: cancellationToken));

            return rows.Select(MapTimelineSlot).ToArray();
        }
        catch (PostgresException ex) when (IsMissingRelation(ex))
        {
            return [];
        }
    }

    private static async Task<(int NewPatientsThisWeek, IReadOnlyList<DashboardRecentPatientDto> RecentPatients)> QueryPatientSummaryAsync(
        NpgsqlConnection db,
        Guid tenantId,
        DateTime weekStartUtc,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CommandDefinition(
                """
                SELECT COUNT(*)::int
                FROM customer.patients
                WHERE tenant_id = @TenantId
                  AND created_at >= @WeekStartUtc;

                SELECT
                    id,
                    full_name,
                    phone,
                    created_at
                FROM customer.patients
                WHERE tenant_id = @TenantId
                ORDER BY created_at DESC
                LIMIT 6;
                """,
                new { TenantId = tenantId, WeekStartUtc = weekStartUtc },
                cancellationToken: cancellationToken);

            using var grid = await db.QueryMultipleAsync(command);
            var newPatientsThisWeek = await grid.ReadSingleAsync<int>();
            var recentRows = await grid.ReadAsync<RecentPatientRow>();
            var recentPatients = recentRows.Select(MapRecentPatient).ToArray();
            return (newPatientsThisWeek, recentPatients);
        }
        catch (PostgresException ex) when (IsMissingRelation(ex))
        {
            return (0, []);
        }
    }

    private static async Task<DoctorCountsRow> QueryDoctorCountsAsync(
        NpgsqlConnection db,
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        try
        {
            var row = await db.QuerySingleOrDefaultAsync<DoctorCountsRow>(new CommandDefinition(
                """
                SELECT
                    COUNT(*) FILTER (WHERE role = 'doctor' AND status = 'active')::int AS active_doctors,
                    COUNT(*) FILTER (WHERE role = 'doctor')::int AS total_doctors
                FROM catalog.staff_members
                WHERE tenant_id = @TenantId;
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

            return row ?? new DoctorCountsRow(0, 0);
        }
        catch (PostgresException ex) when (IsMissingRelation(ex))
        {
            return new DoctorCountsRow(0, 0);
        }
    }

    private static async Task<long> QueryRevenueTodayVndAsync(
        NpgsqlConnection db,
        Guid tenantId,
        DateTime dayStartUtc,
        DateTime dayEndUtc,
        CancellationToken cancellationToken)
    {
        try
        {
            return await db.QuerySingleOrDefaultAsync<long>(new CommandDefinition(
                """
                SELECT COALESCE(SUM(amount_vnd), 0)::bigint
                FROM billing.clinic_patient_payments
                WHERE tenant_id = @TenantId
                  AND status IN ('matched', 'pending')
                  AND collected_at_utc >= @DayStartUtc
                  AND collected_at_utc < @DayEndUtc;
                """,
                new
                {
                    TenantId = tenantId,
                    DayStartUtc = dayStartUtc,
                    DayEndUtc = dayEndUtc
                },
                cancellationToken: cancellationToken));
        }
        catch (PostgresException ex) when (IsMissingRelation(ex))
        {
            return 0L;
        }
    }

    private static bool IsMissingRelation(PostgresException ex)
    {
        return ex.SqlState is PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.InvalidSchemaName;
    }

    private static DashboardTimelineSlotDto MapTimelineSlot(TimelineRow row)
    {
        var doctor = string.IsNullOrWhiteSpace(row.StaffName) ? "Bác sĩ" : row.StaffName.Trim();
        var service = string.IsNullOrWhiteSpace(row.ServiceName) ? "Khám bệnh" : row.ServiceName.Trim();
        var patient = string.IsNullOrWhiteSpace(row.PatientName) ? "Bệnh nhân" : row.PatientName.Trim();
        var status = string.IsNullOrWhiteSpace(row.Status) ? "confirmed" : row.Status.Trim();

        return new DashboardTimelineSlotDto(
            row.Id,
            row.StartTimeText ?? "08:00",
            row.EndTimeText,
            patient,
            doctor,
            service,
            status,
            MapStatusTone(status),
            $"{doctor} · {service} · {patient} ({status})");
    }

    private static string MapStatusTone(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "in_progress" or "completed" => "checkedIn",
            "waiting" => "pending",
            "no_show" or "cancelled" => "noShow",
            _ => "confirmed"
        };
    }

    private static DashboardRecentPatientDto MapRecentPatient(RecentPatientRow row)
    {
        var createdUtc = new DateTimeOffset(DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc));
        return new DashboardRecentPatientDto(
            row.Id,
            row.FullName,
            string.IsNullOrWhiteSpace(row.Phone) ? null : row.Phone.Trim(),
            createdUtc.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            createdUtc);
    }

    private NpgsqlConnection CreateConnection() => new(_connectionString);

    private sealed record AppointmentMetricsRow(
        int TodayAppointments,
        int PendingAppointments,
        int TotalAppointments,
        int NoShowAppointments);

    private sealed record TimelineRow(
        Guid Id,
        string? StartTimeText,
        string? EndTimeText,
        string? PatientName,
        string? StaffName,
        string? ServiceName,
        string? Status);

    private sealed record RecentPatientRow(
        Guid Id,
        string FullName,
        string? Phone,
        DateTime CreatedAt);

    private sealed record DoctorCountsRow(
        int ActiveDoctors,
        int TotalDoctors);
}
