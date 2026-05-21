using System.Data;
using BillingService.Application.Billing;
using ClinicSaaS.Contracts.Billing;
using Dapper;
using Npgsql;

namespace BillingService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql đọc billing read model theo tenant trong schema `billing`.
/// </summary>
public sealed class DapperTenantBillingReadModelRepository : ITenantBillingReadModelRepository
{
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository bằng connection string PostgreSQL của Billing Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL đã được validate ở startup.</param>
    public DapperTenantBillingReadModelRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperTenantBillingReadModelRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<TenantBillingDetailResponse?> GetTenantBillingAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        if (db is NpgsqlConnection npgsqlConnection)
        {
            await npgsqlConnection.OpenAsync(cancellationToken);
        }
        else
        {
            db.Open();
        }

        const string summarySql = """
            select
                tenant_id as TenantId,
                plan_code as PlanCode,
                plan_name as PlanName,
                mrr as Mrr,
                outstanding as Outstanding,
                next_invoice_date as NextInvoiceDate,
                source as Source
            from billing.tenant_billing_summaries
            where tenant_id = @TenantId
            """;

        var summary = await db.QuerySingleOrDefaultAsync<TenantBillingSummaryRow>(
            new CommandDefinition(summarySql, new { TenantId = tenantId }, cancellationToken: cancellationToken));
        if (summary is null)
        {
            return null;
        }

        var invoices = await db.QueryAsync<TenantBillingInvoiceResponse>(
            new CommandDefinition(
                """
                select
                    id as InvoiceId,
                    invoice_number as InvoiceNumber,
                    issued_date as IssuedDate,
                    due_date as DueDate,
                    amount as Amount,
                    status as Status
                from billing.invoices
                where tenant_id = @TenantId
                order by due_date desc, issued_date desc
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        var payments = await db.QueryAsync<TenantBillingPaymentResponse>(
            new CommandDefinition(
                """
                select
                    id as PaymentId,
                    paid_at_utc as PaidAt,
                    amount as Amount,
                    method as Method,
                    status as Status
                from billing.payments
                where tenant_id = @TenantId
                order by paid_at_utc desc
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        var planChanges = await db.QueryAsync<TenantBillingPlanChangeResponse>(
            new CommandDefinition(
                """
                select
                    changed_at_utc as ChangedAt,
                    from_plan_code as FromPlanCode,
                    to_plan_code as ToPlanCode,
                    reason as Reason
                from billing.plan_changes
                where tenant_id = @TenantId
                order by changed_at_utc desc
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        var usage = await db.QueryAsync<TenantBillingUsageResponse>(
            new CommandDefinition(
                """
                select
                    metric as Metric,
                    used_value as Used,
                    limit_value as Limit,
                    unit as Unit
                from billing.usage_snapshots
                where tenant_id = @TenantId
                order by metric
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        return new TenantBillingDetailResponse(
            summary.TenantId,
            summary.PlanCode,
            summary.PlanName,
            summary.Mrr,
            summary.Outstanding,
            summary.NextInvoiceDate,
            invoices.AsList(),
            payments.AsList(),
            planChanges.AsList(),
            usage.AsList(),
            summary.Source);
    }

    private sealed record TenantBillingSummaryRow(
        Guid TenantId,
        string PlanCode,
        string PlanName,
        decimal Mrr,
        decimal Outstanding,
        DateOnly NextInvoiceDate,
        string Source);
}
