using System.Text.RegularExpressions;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Regression tests kiểm tra SQL shape của Migration 0007, <c>init.sql</c>,
/// <c>DapperOwnerAuditLogRepository</c> và <c>DapperOwnerPlatformSettingsRepository</c>.
/// </summary>
public sealed class OwnerOperationsSqlShapeTests
{
    [Fact]
    public void Migration0007_And_InitSql_ContainIdempotentPlatformTablesConstraintsIndexesAndProviderFreeDefaults()
    {
        var migrationSql = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Migrations",
            "0007_create_platform_audit_logs_and_settings.sql"));
        var initSql = File.ReadAllText(FindRepoFile("infrastructure", "postgres", "init.sql"));

        foreach (var sql in new[] { migrationSql, initSql })
        {
            Assert.Contains("CREATE SCHEMA IF NOT EXISTS platform", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("CREATE TABLE IF NOT EXISTS platform.platform_audit_logs", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("CREATE TABLE IF NOT EXISTS platform.platform_settings", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("ck_platform_audit_logs_severity", sql, StringComparison.Ordinal);
            Assert.Contains("ck_platform_audit_logs_retention", sql, StringComparison.Ordinal);
            Assert.Contains("idx_platform_audit_logs_occurred_at", sql, StringComparison.Ordinal);
            Assert.Contains("idx_platform_audit_logs_severity_action_occurred_at", sql, StringComparison.Ordinal);
            Assert.Contains("idx_platform_audit_logs_tenant_id_occurred_at", sql, StringComparison.Ordinal);
            Assert.Contains("ck_platform_settings_singleton", sql, StringComparison.Ordinal);
            Assert.Contains("ck_platform_settings_linear_audit_days", sql, StringComparison.Ordinal);
            Assert.Contains("ck_platform_settings_hipaa_archive_years", sql, StringComparison.Ordinal);
            Assert.Contains("ON CONFLICT (settings_key) DO NOTHING", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("COMMENT ON TABLE platform.platform_audit_logs", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("COMMENT ON TABLE platform.platform_settings", sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("pay-vietqr", sql, StringComparison.Ordinal);
            Assert.Contains("notif-realtime", sql, StringComparison.Ordinal);

            Assert.DoesNotContain("sk_live_", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("-----BEGIN", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Password=", sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void DapperOwnerAuditLogRepository_QueriesPlatformAuditLogsDirectlyWithoutUnionAll()
    {
        var source = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Persistence",
            "DapperOwnerAuditLogRepository.cs"));

        Assert.Contains("from platform.platform_audit_logs", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DynamicParameters", source, StringComparison.Ordinal);
        Assert.Contains("AuditPayloadSanitizer.SanitizeJson", source, StringComparison.Ordinal);
        Assert.Contains("AuditPayloadSanitizer.SerializeSanitized", source, StringComparison.Ordinal);
        Assert.Contains("critical_count", source, StringComparison.Ordinal);
        Assert.Contains("pii_access_count", source, StringComparison.Ordinal);

        Assert.DoesNotContain("union all", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tenant_plan_assignment_changes", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tenant_onboarding_operation_requests", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DapperOwnerPlatformSettingsRepository_UpdatesSettingsAndWritesAuditLogInsideTransaction()
    {
        var source = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Persistence",
            "DapperOwnerPlatformSettingsRepository.cs"));

        Assert.Contains("BeginTransactionAsync", source, StringComparison.Ordinal);
        Assert.Contains("on conflict (settings_key) do update", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DapperOwnerAuditLogRepository.InsertAuditLogAsync", source, StringComparison.Ordinal);
        Assert.Contains("CommitAsync", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DapperOwnerRepositories_UseDateTimeOffsetInsteadOfDbTypeDateTimeForTimestamptzColumns()
    {
        var auditRepoSource = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Persistence",
            "DapperOwnerAuditLogRepository.cs"));
        var settingsRepoSource = File.ReadAllText(FindRepoFile(
            "backend", "services", "tenant-service", "src", "TenantService.Infrastructure", "Persistence",
            "DapperOwnerPlatformSettingsRepository.cs"));

        Assert.DoesNotMatch(@"\bDbType\.DateTime\b", auditRepoSource);
        Assert.Contains("DbType.DateTimeOffset", auditRepoSource, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\bDbType\.DateTime\b", settingsRepoSource);
        Assert.Contains("DbType.DateTimeOffset", settingsRepoSource, StringComparison.Ordinal);
    }

    private static string FindRepoFile(params string[] segments)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(segments).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"File '{Path.Combine(segments)}' was not found from test output path.");
    }
}
