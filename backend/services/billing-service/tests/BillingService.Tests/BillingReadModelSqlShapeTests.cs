using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Regression tests cho migration billing read model.
/// </summary>
public sealed class BillingReadModelSqlShapeTests
{
    /// <summary>
    /// Xác nhận migration tạo read model tenant-owned và indexes theo query path Owner Admin.
    /// </summary>
    [Fact]
    public void BillingReadModelMigration_CreatesTenantOwnedTablesAndIndexes()
    {
        var sql = File.ReadAllText(FindMigration());

        Assert.Contains("create schema if not exists billing", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists billing.tenant_billing_summaries", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id uuid", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists billing.invoices", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists billing.payments", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists billing.plan_changes", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists billing.usage_snapshots", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_billing_invoices_tenant_due_date", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_billing_payments_tenant_paid_at", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_billing_plan_changes_tenant_changed_at", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_billing_usage_snapshots_tenant_metric", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("comment on table billing.tenant_billing_summaries", sql, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Xác nhận repository alias đúng tên primary-constructor DTO để Dapper map response chính xác.
    /// </summary>
    [Fact]
    public void DapperBillingRepository_UsesDtoConstructorAliases()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("id as InvoiceId", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("id as PaymentId", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("paid_at_utc as PaidAt", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("used_value as Used", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("limit_value as Limit", source, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Xác nhận repository map `timestamptz` qua row nội bộ trước khi tạo DTO có DateTimeOffset.
    /// </summary>
    [Fact]
    public void DapperBillingRepository_ConvertsTimestampRowsToDateTimeOffsetDtos()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("TenantBillingPaymentRow", source, StringComparison.Ordinal);
        Assert.Contains("TenantBillingPlanChangeRow", source, StringComparison.Ordinal);
        Assert.Contains("ToUtcOffset", source, StringComparison.Ordinal);
        Assert.DoesNotContain("QueryAsync<TenantBillingPaymentResponse>", source, StringComparison.Ordinal);
        Assert.DoesNotContain("QueryAsync<TenantBillingPlanChangeResponse>", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Xac nhan migration operation intent tao bang tenant-owned va indexes cho action audit.
    /// </summary>
    [Fact]
    public void BillingOperationRequestsMigration_CreatesTenantOwnedAuditTable()
    {
        var sql = File.ReadAllText(FindOperationMigration());

        Assert.Contains("create table if not exists billing.operation_requests", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id uuid not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("operation_type text not null", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status text not null default 'queued'", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("metadata_json jsonb not null default '{}'::jsonb", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_billing_operation_requests_tenant_created_at", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_billing_operation_requests_tenant_type_status", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("comment on table billing.operation_requests", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindMigration()
    {
        var root = FindRepositoryRoot();
        var matches = Directory.GetFiles(
            Path.Combine(root, "backend", "services", "billing-service", "src", "BillingService.Infrastructure", "Migrations"),
            "0001_*billing_read_model*.sql");
        return Assert.Single(matches);
    }

    private static string FindOperationMigration()
    {
        var root = FindRepositoryRoot();
        var matches = Directory.GetFiles(
            Path.Combine(root, "backend", "services", "billing-service", "src", "BillingService.Infrastructure", "Migrations"),
            "0002_*billing_operation_requests*.sql");
        return Assert.Single(matches);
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

    private static string FindRepositorySource()
    {
        var root = FindRepositoryRoot();
        return Path.Combine(
            root,
            "backend",
            "services",
            "billing-service",
            "src",
            "BillingService.Infrastructure",
            "Persistence",
            "DapperTenantBillingReadModelRepository.cs");
    }
}
