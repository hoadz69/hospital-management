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

    public async Task<IReadOnlyList<AppointmentEntity>> ListByDateAsync(Guid tenantId, DateOnly date)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<AppointmentEntity>(
            """SELECT id, tenant_id AS TenantId, patient_name AS PatientName, patient_phone AS PatientPhone, service_id AS ServiceId, service_name AS ServiceName, staff_id AS StaffId, staff_name AS StaffName, date, start_time AS StartTime, end_time AS EndTime, status, source, notes, created_at AS CreatedAt, updated_at AS UpdatedAt FROM booking.appointments WHERE tenant_id = @TenantId AND date = @Date ORDER BY start_time""",
            new { TenantId = tenantId, Date = ToDbDateParameter(date) });
        return result.AsList();
    }

    public async Task<IReadOnlyList<AppointmentEntity>> ListByDateRangeAsync(Guid tenantId, DateOnly from, DateOnly to)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<AppointmentEntity>(
            """SELECT id, tenant_id AS TenantId, patient_name AS PatientName, patient_phone AS PatientPhone, service_id AS ServiceId, service_name AS ServiceName, staff_id AS StaffId, staff_name AS StaffName, date, start_time AS StartTime, end_time AS EndTime, status, source, notes, created_at AS CreatedAt, updated_at AS UpdatedAt FROM booking.appointments WHERE tenant_id = @TenantId AND date >= @From AND date <= @To ORDER BY date, start_time""",
            new { TenantId = tenantId, From = ToDbDateParameter(from), To = ToDbDateParameter(to) });
        return result.AsList();
    }

    public async Task<AppointmentEntity?> GetByIdAsync(Guid tenantId, Guid appointmentId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<AppointmentEntity>(
            """SELECT id, tenant_id AS TenantId, patient_name AS PatientName, patient_phone AS PatientPhone, service_id AS ServiceId, service_name AS ServiceName, staff_id AS StaffId, staff_name AS StaffName, date, start_time AS StartTime, end_time AS EndTime, status, source, notes, created_at AS CreatedAt, updated_at AS UpdatedAt FROM booking.appointments WHERE tenant_id = @TenantId AND id = @Id""",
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

    public async Task UpdateAsync(AppointmentEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE booking.appointments SET status = @Status, notes = @Notes, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            entity);
    }

    private static DateTime ToDbDateParameter(DateOnly value) => value.ToDateTime(TimeOnly.MinValue);

    private static TimeSpan ToDbTimeParameter(TimeOnly value) => value.ToTimeSpan();
}
