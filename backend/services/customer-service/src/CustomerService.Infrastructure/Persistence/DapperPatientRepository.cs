using System.Data;
using Dapper;
using Npgsql;
using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace CustomerService.Infrastructure.Persistence;

public sealed class DapperPatientRepository : IPatientRepository
{
    private readonly Func<IDbConnection> _connectionFactory;

    public DapperPatientRepository(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CustomerDb")
            ?? throw new InvalidOperationException("Thieu connection string CustomerDb.");
        _connectionFactory = () => new NpgsqlConnection(connectionString);
    }

    private DapperPatientRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    private IDbConnection CreateConnection() => _connectionFactory();

    public async Task<IReadOnlyList<PatientEntity>> ListByTenantAsync(Guid tenantId)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<PatientEntity>(
            """SELECT id, tenant_id AS TenantId, full_name AS FullName, gender, date_of_birth AS DateOfBirth, phone, email, address, status, last_visit AS LastVisit, total_visits AS TotalVisits, created_at AS CreatedAt, updated_at AS UpdatedAt FROM customer.patients WHERE tenant_id = @TenantId ORDER BY full_name""",
            new { TenantId = tenantId });
        return result.AsList();
    }

    public async Task<PatientEntity?> GetByIdAsync(Guid tenantId, Guid patientId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<PatientEntity>(
            """SELECT id, tenant_id AS TenantId, full_name AS FullName, gender, date_of_birth AS DateOfBirth, phone, email, address, status, last_visit AS LastVisit, total_visits AS TotalVisits, created_at AS CreatedAt, updated_at AS UpdatedAt FROM customer.patients WHERE tenant_id = @TenantId AND id = @Id""",
            new { TenantId = tenantId, Id = patientId });
    }

    public async Task InsertAsync(PatientEntity entity)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """INSERT INTO customer.patients (id, tenant_id, full_name, gender, date_of_birth, phone, email, address, status, last_visit, total_visits, created_at, updated_at) VALUES (@Id, @TenantId, @FullName, @Gender, @DateOfBirth, @Phone, @Email, @Address, @Status, @LastVisit, @TotalVisits, @CreatedAt, @UpdatedAt)""",
            ToDbWriteParameters(entity));
    }

    public async Task UpdateAsync(PatientEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE customer.patients SET full_name = @FullName, gender = @Gender, date_of_birth = @DateOfBirth, phone = @Phone, email = @Email, address = @Address, status = @Status, last_visit = @LastVisit, total_visits = @TotalVisits, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            ToDbWriteParameters(entity));
    }

    private static DateTime ToDbDateParameter(DateOnly value) => value.ToDateTime(TimeOnly.MinValue);

    private static object ToDbWriteParameters(PatientEntity entity) => new
    {
        entity.Id,
        entity.TenantId,
        entity.FullName,
        entity.Gender,
        DateOfBirth = ToDbDateParameter(entity.DateOfBirth),
        entity.Phone,
        entity.Email,
        entity.Address,
        entity.Status,
        entity.LastVisit,
        entity.TotalVisits,
        entity.CreatedAt,
        entity.UpdatedAt
    };
}
