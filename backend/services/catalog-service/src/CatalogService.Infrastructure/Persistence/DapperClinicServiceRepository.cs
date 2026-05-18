using System.Data;
using Dapper;
using Npgsql;
using CatalogService.Application.Services;
using CatalogService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace CatalogService.Infrastructure.Persistence;

/// <summary>
/// Repository PostgreSQL/Dapper cho dich vu phong kham.
/// Truy van theo tenant_id dam bao tenant isolation.
/// </summary>
public sealed class DapperClinicServiceRepository : IClinicServiceRepository
{
    private readonly string _connectionString;

    public DapperClinicServiceRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("CatalogDb")
            ?? throw new InvalidOperationException("Thieu connection string CatalogDb.");
    }

    private IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    public async Task<IReadOnlyList<ClinicServiceEntity>> ListByTenantAsync(Guid tenantId)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<ClinicServiceEntity>(
            """SELECT id, tenant_id AS TenantId, name, category, description, duration_minutes AS DurationMinutes, price, currency, status, created_at AS CreatedAt, updated_at AS UpdatedAt FROM catalog.clinic_services WHERE tenant_id = @TenantId ORDER BY name""",
            new { TenantId = tenantId });
        return result.AsList();
    }

    public async Task<ClinicServiceEntity?> GetByIdAsync(Guid tenantId, Guid serviceId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<ClinicServiceEntity>(
            """SELECT id, tenant_id AS TenantId, name, category, description, duration_minutes AS DurationMinutes, price, currency, status, created_at AS CreatedAt, updated_at AS UpdatedAt FROM catalog.clinic_services WHERE tenant_id = @TenantId AND id = @Id""",
            new { TenantId = tenantId, Id = serviceId });
    }

    public async Task InsertAsync(ClinicServiceEntity entity)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """INSERT INTO catalog.clinic_services (id, tenant_id, name, category, description, duration_minutes, price, currency, status, created_at, updated_at) VALUES (@Id, @TenantId, @Name, @Category, @Description, @DurationMinutes, @Price, @Currency, @Status, @CreatedAt, @UpdatedAt)""",
            entity);
    }

    public async Task UpdateAsync(ClinicServiceEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE catalog.clinic_services SET name = @Name, category = @Category, description = @Description, duration_minutes = @DurationMinutes, price = @Price, currency = @Currency, status = @Status, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            entity);
    }
}
