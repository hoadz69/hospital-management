using Xunit;

namespace CatalogService.Tests;

/// <summary>
/// Regression tests cho schema va SQL staff schedule/assigned-service cua Catalog Service.
/// </summary>
public sealed class StaffScheduleSqlShapeTests
{
    [Fact]
    public void StaffScheduleMigration_CreatesTenantOwnedTablesAndIndexes()
    {
        var sql = File.ReadAllText(FindMigration());

        Assert.Contains("create table if not exists catalog.staff_work_schedules", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id uuid not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("staff_id uuid not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("constraint ux_staff_work_schedules_tenant_staff_day", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists catalog.staff_service_assignments", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("constraint pk_staff_service_assignments primary key (tenant_id, staff_id, service_id)", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("comment on table catalog.staff_work_schedules", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("comment on table catalog.staff_service_assignments", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StaffScheduleMigration_DoesNotCommentMissingRedundantAssignmentUniqueConstraint()
    {
        var sql = File.ReadAllText(FindMigration());

        Assert.DoesNotContain(
            "comment on constraint ux_staff_service_assignments_tenant_staff_service",
            sql,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            "comment on constraint pk_staff_service_assignments on catalog.staff_service_assignments",
            sql,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DapperStaffRepository_UsesTransactionForScheduleReplacement()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("ReplaceScheduleAsync", source);
        Assert.Contains("BeginTransaction", source);
        Assert.Contains("delete from catalog.staff_work_schedules", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("delete from catalog.staff_service_assignments", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("insert into catalog.staff_work_schedules", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("insert into catalog.staff_service_assignments", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Commit", source);
    }

    private static string FindMigration()
    {
        var root = FindRepositoryRoot();
        var matches = Directory.GetFiles(
            Path.Combine(root, "backend", "services", "catalog-service", "src", "CatalogService.Infrastructure", "Migrations"),
            "0002_*staff_schedule*.sql");
        return Assert.Single(matches);
    }

    private static string FindRepositorySource()
    {
        var root = FindRepositoryRoot();
        return Path.Combine(
            root,
            "backend",
            "services",
            "catalog-service",
            "src",
            "CatalogService.Infrastructure",
            "Persistence",
            "DapperStaffRepository.cs");
    }

    private static string FindRepositoryRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (File.Exists(Path.Combine(current, "backend", "ClinicSaaS.Backend.sln")))
            {
                return current;
            }

            current = Directory.GetParent(current)?.FullName ?? string.Empty;
        }

        throw new InvalidOperationException("Khong tim thay repository root.");
    }
}
