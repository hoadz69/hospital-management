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
    private readonly string _connectionString;

    public DapperAppointmentRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("BookingDb")
            ?? throw new InvalidOperationException("Thieu connection string BookingDb.");
    }

    private IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    public async Task<IReadOnlyList<AppointmentEntity>> ListByDateAsync(Guid tenantId, DateOnly date)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<AppointmentEntity>(
            """SELECT id, tenant_id AS TenantId, patient_name AS PatientName, patient_phone AS PatientPhone, service_id AS ServiceId, service_name AS ServiceName, staff_id AS StaffId, staff_name AS StaffName, date, start_time AS StartTime, end_time AS EndTime, status, source, notes, created_at AS CreatedAt, updated_at AS UpdatedAt FROM booking.appointments WHERE tenant_id = @TenantId AND date = @Date ORDER BY start_time""",
            new { TenantId = tenantId, Date = date });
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
            entity);
    }

    public async Task UpdateAsync(AppointmentEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE booking.appointments SET status = @Status, notes = @Notes, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            entity);
    }
}
