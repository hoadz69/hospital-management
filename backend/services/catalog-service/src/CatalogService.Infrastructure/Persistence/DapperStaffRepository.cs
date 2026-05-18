using System.Data;
using Dapper;
using Npgsql;
using CatalogService.Application.Staff;
using CatalogService.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace CatalogService.Infrastructure.Persistence;

/// <summary>
/// Repository PostgreSQL/Dapper cho nhan su phong kham.
/// Truy van theo tenant_id dam bao tenant isolation.
/// </summary>
public sealed class DapperStaffRepository : IStaffRepository
{
    private readonly string _connectionString;

    public DapperStaffRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("CatalogDb")
            ?? throw new InvalidOperationException("Thieu connection string CatalogDb.");
    }

    private IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    public async Task<IReadOnlyList<StaffMemberEntity>> ListByTenantAsync(Guid tenantId)
    {
        using var db = CreateConnection();
        var result = await db.QueryAsync<StaffMemberEntity>(
            """SELECT id, tenant_id AS TenantId, full_name AS FullName, role, specialization, phone, email, avatar_url AS AvatarUrl, status, created_at AS CreatedAt, updated_at AS UpdatedAt FROM catalog.staff_members WHERE tenant_id = @TenantId ORDER BY full_name""",
            new { TenantId = tenantId });
        return result.AsList();
    }

    public async Task<StaffMemberEntity?> GetByIdAsync(Guid tenantId, Guid staffId)
    {
        using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<StaffMemberEntity>(
            """SELECT id, tenant_id AS TenantId, full_name AS FullName, role, specialization, phone, email, avatar_url AS AvatarUrl, status, created_at AS CreatedAt, updated_at AS UpdatedAt FROM catalog.staff_members WHERE tenant_id = @TenantId AND id = @Id""",
            new { TenantId = tenantId, Id = staffId });
    }

    public async Task InsertAsync(StaffMemberEntity entity)
    {
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """INSERT INTO catalog.staff_members (id, tenant_id, full_name, role, specialization, phone, email, avatar_url, status, created_at, updated_at) VALUES (@Id, @TenantId, @FullName, @Role, @Specialization, @Phone, @Email, @AvatarUrl, @Status, @CreatedAt, @UpdatedAt)""",
            entity);
    }

    public async Task UpdateAsync(StaffMemberEntity entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        using var db = CreateConnection();
        await db.ExecuteAsync(
            """UPDATE catalog.staff_members SET full_name = @FullName, role = @Role, specialization = @Specialization, phone = @Phone, email = @Email, avatar_url = @AvatarUrl, status = @Status, updated_at = @UpdatedAt WHERE tenant_id = @TenantId AND id = @Id""",
            entity);
    }
}
