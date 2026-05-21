using Xunit;

namespace TemplateService.Tests;

/// <summary>
/// Regression tests cho migration active template của Template Service.
/// </summary>
public sealed class TemplateActiveTemplateSqlShapeTests
{
    /// <summary>
    /// Xác nhận migration tạo bảng tenant-owned và index phục vụ GET active template.
    /// </summary>
    [Fact]
    public void ActiveTemplateMigration_CreatesTenantOwnedTableAndIndexes()
    {
        var sql = File.ReadAllText(FindMigration());

        Assert.Contains("create schema if not exists template", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists template.active_tenant_templates", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id uuid not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("template_key text not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mode text not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("applied_at_utc timestamptz not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("reason text null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_template_active_tenant_templates_tenant", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("comment on table template.active_tenant_templates", sql, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Xác nhận repository dùng UPSERT theo tenant để apply template là idempotent.
    /// </summary>
    [Fact]
    public void DapperTemplateStateRepository_UsesTenantScopedUpsert()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("insert into template.active_tenant_templates", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("on conflict (tenant_id) do update", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("where tenant_id = @TenantId", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("template_key as TemplateKey", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("applied_at_utc as AppliedAtUtc", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindMigration()
    {
        var root = FindRepositoryRoot();
        var matches = Directory.GetFiles(
            Path.Combine(root, "backend", "services", "template-service", "src", "TemplateService.Infrastructure", "Migrations"),
            "0001_*active_tenant_templates*.sql");
        return Assert.Single(matches);
    }

    private static string FindRepositorySource()
    {
        var root = FindRepositoryRoot();
        return Path.Combine(
            root,
            "backend",
            "services",
            "template-service",
            "src",
            "TemplateService.Infrastructure",
            "Persistence",
            "DapperTenantTemplateStateRepository.cs");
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
