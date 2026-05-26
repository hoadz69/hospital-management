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
        var staff = result.AsList();
        await AttachStaffDetailsAsync(db, tenantId, staff);
        return staff;
    }

    public async Task<StaffMemberEntity?> GetByIdAsync(Guid tenantId, Guid staffId)
    {
        using var db = CreateConnection();
        var staff = await db.QuerySingleOrDefaultAsync<StaffMemberEntity>(
            """SELECT id, tenant_id AS TenantId, full_name AS FullName, role, specialization, phone, email, avatar_url AS AvatarUrl, status, created_at AS CreatedAt, updated_at AS UpdatedAt FROM catalog.staff_members WHERE tenant_id = @TenantId AND id = @Id""",
            new { TenantId = tenantId, Id = staffId });
        if (staff is not null)
        {
            await AttachStaffDetailsAsync(db, tenantId, [staff]);
        }

        return staff;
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

    public async Task ReplaceScheduleAsync(
        Guid tenantId,
        Guid staffId,
        IReadOnlyList<StaffWorkScheduleEntity> schedule,
        IReadOnlyList<Guid> assignedServiceIds,
        StaffScheduleAuditEntry? auditEntry = null)
    {
        await using var db = new NpgsqlConnection(_connectionString);
        await db.OpenAsync();
        await using var transaction = await db.BeginTransactionAsync();
        var now = DateTime.UtcNow;

        await db.ExecuteAsync(
            """
            delete from catalog.staff_work_schedules
            where tenant_id = @TenantId and staff_id = @StaffId
            """,
            new { TenantId = tenantId, StaffId = staffId },
            transaction);

        await db.ExecuteAsync(
            """
            delete from catalog.staff_service_assignments
            where tenant_id = @TenantId and staff_id = @StaffId
            """,
            new { TenantId = tenantId, StaffId = staffId },
            transaction);

        foreach (var item in schedule)
        {
            await db.ExecuteAsync(
                """
                insert into catalog.staff_work_schedules
                    (id, tenant_id, staff_id, day_of_week, start_time, end_time, is_available, created_at, updated_at)
                values
                    (@Id, @TenantId, @StaffId, @DayOfWeek, @StartTime, @EndTime, @IsAvailable, @CreatedAt, @UpdatedAt)
                """,
                new
                {
                    Id = item.Id == Guid.Empty ? Guid.NewGuid() : item.Id,
                    TenantId = tenantId,
                    StaffId = staffId,
                    item.DayOfWeek,
                    item.StartTime,
                    item.EndTime,
                    item.IsAvailable,
                    CreatedAt = item.CreatedAt == default ? now : item.CreatedAt,
                    UpdatedAt = now
                },
                transaction);
        }

        foreach (var serviceId in assignedServiceIds.Distinct())
        {
            await db.ExecuteAsync(
                """
                insert into catalog.staff_service_assignments
                    (tenant_id, staff_id, service_id, created_at, updated_at)
                values
                    (@TenantId, @StaffId, @ServiceId, @Now, @Now)
                """,
                new { TenantId = tenantId, StaffId = staffId, ServiceId = serviceId, Now = now },
                transaction);
        }

        await db.ExecuteAsync(
            """
            update catalog.staff_members
            set updated_at = @Now
            where tenant_id = @TenantId and id = @StaffId
            """,
            new { TenantId = tenantId, StaffId = staffId, Now = now },
            transaction);

        if (auditEntry is not null)
        {
            await db.ExecuteAsync(
                """
                insert into catalog.staff_schedule_audit_logs
                    (id, tenant_id, staff_id, action_type, schedule_day_count, assigned_service_count,
                     requested_by, audit_reason, correlation_id, created_at_utc)
                values
                    (@Id, @TenantId, @StaffId, @ActionType, @ScheduleDayCount, @AssignedServiceCount,
                     @RequestedBy, @AuditReason, @CorrelationId, @CreatedAtUtc)
                """,
                auditEntry,
                transaction);
        }

        await transaction.CommitAsync();
    }

    private static async Task AttachStaffDetailsAsync(
        IDbConnection db,
        Guid tenantId,
        IReadOnlyList<StaffMemberEntity> staff)
    {
        if (staff.Count == 0)
        {
            return;
        }

        var staffIds = staff.Select(item => item.Id).ToArray();
        var schedules = (await db.QueryAsync<StaffWorkScheduleEntity>(
            """
            select
                id,
                tenant_id as TenantId,
                staff_id as StaffId,
                day_of_week as DayOfWeek,
                start_time as StartTime,
                end_time as EndTime,
                is_available as IsAvailable,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from catalog.staff_work_schedules
            where tenant_id = @TenantId and staff_id = any(@StaffIds)
            order by staff_id, day_of_week
            """,
            new { TenantId = tenantId, StaffIds = staffIds })).AsList();
        var assignments = (await db.QueryAsync<StaffServiceAssignmentRow>(
            """
            select staff_id as StaffId, service_id as ServiceId
            from catalog.staff_service_assignments
            where tenant_id = @TenantId and staff_id = any(@StaffIds)
            order by staff_id, service_id
            """,
            new { TenantId = tenantId, StaffIds = staffIds })).AsList();

        var schedulesByStaff = schedules.GroupBy(item => item.StaffId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<StaffWorkScheduleEntity>)group.ToArray());
        var assignmentsByStaff = assignments.GroupBy(item => item.StaffId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Guid>)group.Select(item => item.ServiceId).ToArray());

        foreach (var member in staff)
        {
            member.Schedule = schedulesByStaff.TryGetValue(member.Id, out var memberSchedule) ? memberSchedule : [];
            member.AssignedServices = assignmentsByStaff.TryGetValue(member.Id, out var memberAssignments) ? memberAssignments : [];
        }
    }

    private sealed record StaffServiceAssignmentRow(Guid StaffId, Guid ServiceId);
}
