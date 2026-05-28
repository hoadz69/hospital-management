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
        IReadOnlyCollection<string>? paymentStatuses,
        IReadOnlyCollection<string>? paymentMethods,
        IReadOnlyCollection<string>? paymentWindows,
        IReadOnlyCollection<string>? paymentAmountBands,
        IReadOnlyCollection<string>? invoiceStatuses,
        IReadOnlyCollection<string>? invoiceDueStates,
        IReadOnlyCollection<string>? invoiceIssuedWindows,
        IReadOnlyCollection<string>? invoiceAmountBands,
        IReadOnlyCollection<string>? planChangeToPlanCodes,
        IReadOnlyCollection<string>? planChangeFromPlanCodes,
        IReadOnlyCollection<string>? planChangeReasons,
        IReadOnlyCollection<string>? planChangeDirections,
        IReadOnlyCollection<string>? planChangeWindows,
        IReadOnlyCollection<string>? usageMetrics,
        IReadOnlyCollection<string>? usageLimitStates,
        IReadOnlyCollection<string>? usageUnits,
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

        var normalizedInvoiceStatuses = invoiceStatuses?.ToArray() ?? [];
        var normalizedInvoiceDueStates = invoiceDueStates?.ToArray() ?? [];
        var normalizedInvoiceIssuedWindows = invoiceIssuedWindows?.ToArray() ?? [];
        var normalizedInvoiceAmountBands = invoiceAmountBands?.ToArray() ?? [];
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
                    and (@HasInvoiceStatus = false or lower(status) = any(@InvoiceStatuses))
                    and (
                        @HasInvoiceDueState = false
                        or ('past-due' = any(@InvoiceDueStates) and due_date < current_date)
                        or (
                            'due-soon' = any(@InvoiceDueStates)
                            and due_date >= current_date
                            and due_date <= current_date + 30
                        )
                        or ('future-due' = any(@InvoiceDueStates) and due_date > current_date + 30)
                    )
                    and (
                        @HasInvoiceIssuedWindow = false
                        or ('last-30-days' = any(@InvoiceIssuedWindows) and issued_date >= current_date - interval '30 days')
                        or (
                            'days-31-90' = any(@InvoiceIssuedWindows)
                            and issued_date >= current_date - interval '90 days'
                            and issued_date < current_date - interval '30 days'
                        )
                        or ('older-than-90-days' = any(@InvoiceIssuedWindows) and issued_date < current_date - interval '90 days')
                    )
                    and (
                        @HasInvoiceAmountBand = false
                        or ('under-1m' = any(@InvoiceAmountBands) and amount < 1000000)
                        or (
                            '1m-5m' = any(@InvoiceAmountBands)
                            and amount >= 1000000
                            and amount <= 5000000
                        )
                        or ('over-5m' = any(@InvoiceAmountBands) and amount > 5000000)
                    )
                order by due_date desc, issued_date desc
                """,
                new
                {
                    TenantId = tenantId,
                    HasInvoiceStatus = normalizedInvoiceStatuses.Length > 0,
                    InvoiceStatuses = normalizedInvoiceStatuses,
                    HasInvoiceDueState = normalizedInvoiceDueStates.Length > 0,
                    InvoiceDueStates = normalizedInvoiceDueStates,
                    HasInvoiceIssuedWindow = normalizedInvoiceIssuedWindows.Length > 0,
                    InvoiceIssuedWindows = normalizedInvoiceIssuedWindows,
                    HasInvoiceAmountBand = normalizedInvoiceAmountBands.Length > 0,
                    InvoiceAmountBands = normalizedInvoiceAmountBands
                },
                cancellationToken: cancellationToken));

        var normalizedPaymentStatuses = paymentStatuses?.ToArray() ?? [];
        var normalizedPaymentMethods = paymentMethods?.ToArray() ?? [];
        var normalizedPaymentWindows = paymentWindows?.ToArray() ?? [];
        var normalizedPaymentAmountBands = paymentAmountBands?.ToArray() ?? [];
        var paymentRows = await db.QueryAsync<TenantBillingPaymentRow>(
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
                    and (@HasPaymentStatus = false or lower(status) = any(@PaymentStatuses))
                    and (@HasPaymentMethod = false or lower(method) = any(@PaymentMethods))
                    and (
                        @HasPaymentWindow = false
                        or ('last-30-days' = any(@PaymentWindows) and paid_at_utc >= current_date - interval '30 days')
                        or (
                            'days-31-90' = any(@PaymentWindows)
                            and paid_at_utc >= current_date - interval '90 days'
                            and paid_at_utc < current_date - interval '30 days'
                        )
                        or ('older-than-90-days' = any(@PaymentWindows) and paid_at_utc < current_date - interval '90 days')
                    )
                    and (
                        @HasPaymentAmountBand = false
                        or ('under-1m' = any(@PaymentAmountBands) and amount < 1000000)
                        or (
                            '1m-5m' = any(@PaymentAmountBands)
                            and amount >= 1000000
                            and amount <= 5000000
                        )
                        or ('over-5m' = any(@PaymentAmountBands) and amount > 5000000)
                    )
                order by paid_at_utc desc
                """,
                new
                {
                    TenantId = tenantId,
                    HasPaymentStatus = normalizedPaymentStatuses.Length > 0,
                    PaymentStatuses = normalizedPaymentStatuses,
                    HasPaymentMethod = normalizedPaymentMethods.Length > 0,
                    PaymentMethods = normalizedPaymentMethods,
                    HasPaymentWindow = normalizedPaymentWindows.Length > 0,
                    PaymentWindows = normalizedPaymentWindows,
                    HasPaymentAmountBand = normalizedPaymentAmountBands.Length > 0,
                    PaymentAmountBands = normalizedPaymentAmountBands
                },
                cancellationToken: cancellationToken));

        var normalizedPlanChangeToPlanCodes = planChangeToPlanCodes?.ToArray() ?? [];
        var normalizedPlanChangeFromPlanCodes = planChangeFromPlanCodes?.ToArray() ?? [];
        var normalizedPlanChangeReasons = planChangeReasons?.ToArray() ?? [];
        var normalizedPlanChangeDirections = planChangeDirections?.ToArray() ?? [];
        var normalizedPlanChangeWindows = planChangeWindows?.ToArray() ?? [];
        var planChangeRows = await db.QueryAsync<TenantBillingPlanChangeRow>(
            new CommandDefinition(
                """
                select
                    id as PlanChangeId,
                    changed_at_utc as ChangedAt,
                    from_plan_code as FromPlanCode,
                    to_plan_code as ToPlanCode,
                    reason as Reason
                from billing.plan_changes
                where tenant_id = @TenantId
                    and (@HasPlanChangeToPlan = false or lower(to_plan_code) = any(@PlanChangeToPlanCodes))
                    and (
                        @HasPlanChangeFromPlan = false
                        or ('initial' = any(@PlanChangeFromPlanCodes) and nullif(trim(from_plan_code), '') is null)
                        or lower(from_plan_code) = any(@PlanChangeFromPlanCodes)
                    )
                    and (@HasPlanChangeReason = false or lower(reason) = any(@PlanChangeReasons))
                    and (
                        @HasPlanChangeDirection = false
                        or ('initial' = any(@PlanChangeDirections) and nullif(trim(from_plan_code), '') is null)
                        or (
                            nullif(trim(from_plan_code), '') is not null
                            and 'same-plan' = any(@PlanChangeDirections)
                            and lower(from_plan_code) = lower(to_plan_code)
                        )
                        or (
                            nullif(trim(from_plan_code), '') is not null
                            and 'upgrade' = any(@PlanChangeDirections)
                            and case lower(from_plan_code)
                                when 'starter' then 1
                                when 'growth' then 2
                                when 'premium' then 3
                                when 'enterprise' then 4
                            end < case lower(to_plan_code)
                                when 'starter' then 1
                                when 'growth' then 2
                                when 'premium' then 3
                                when 'enterprise' then 4
                            end
                        )
                        or (
                            nullif(trim(from_plan_code), '') is not null
                            and 'downgrade' = any(@PlanChangeDirections)
                            and case lower(from_plan_code)
                                when 'starter' then 1
                                when 'growth' then 2
                                when 'premium' then 3
                                when 'enterprise' then 4
                            end > case lower(to_plan_code)
                                when 'starter' then 1
                                when 'growth' then 2
                                when 'premium' then 3
                                when 'enterprise' then 4
                            end
                        )
                    )
                    and (
                        @HasPlanChangeWindow = false
                        or ('last-30-days' = any(@PlanChangeWindows) and changed_at_utc >= current_date - interval '30 days')
                        or (
                            'days-31-90' = any(@PlanChangeWindows)
                            and changed_at_utc >= current_date - interval '90 days'
                            and changed_at_utc < current_date - interval '30 days'
                        )
                        or ('older-than-90-days' = any(@PlanChangeWindows) and changed_at_utc < current_date - interval '90 days')
                    )
                order by changed_at_utc desc
                """,
                new
                {
                    TenantId = tenantId,
                    HasPlanChangeToPlan = normalizedPlanChangeToPlanCodes.Length > 0,
                    PlanChangeToPlanCodes = normalizedPlanChangeToPlanCodes,
                    HasPlanChangeFromPlan = normalizedPlanChangeFromPlanCodes.Length > 0,
                    PlanChangeFromPlanCodes = normalizedPlanChangeFromPlanCodes,
                    HasPlanChangeReason = normalizedPlanChangeReasons.Length > 0,
                    PlanChangeReasons = normalizedPlanChangeReasons,
                    HasPlanChangeDirection = normalizedPlanChangeDirections.Length > 0,
                    PlanChangeDirections = normalizedPlanChangeDirections,
                    HasPlanChangeWindow = normalizedPlanChangeWindows.Length > 0,
                    PlanChangeWindows = normalizedPlanChangeWindows
                },
                cancellationToken: cancellationToken));

        var normalizedUsageMetrics = usageMetrics?.ToArray() ?? [];
        var normalizedUsageLimitStates = usageLimitStates?.ToArray() ?? [];
        var normalizedUsageUnits = usageUnits?.ToArray() ?? [];
        var usage = await db.QueryAsync<TenantBillingUsageResponse>(
            new CommandDefinition(
                """
                select
                    id as UsageId,
                    metric as Metric,
                    used_value as Used,
                    limit_value as Limit,
                    unit as Unit
                from billing.usage_snapshots
                where tenant_id = @TenantId
                    and (@HasUsageMetric = false or lower(metric) = any(@UsageMetrics))
                    and (@HasUsageUnit = false or lower(unit) = any(@UsageUnits))
                    and (
                        @HasUsageLimitState = false
                        or ('over-limit' = any(@UsageLimitStates) and limit_value is not null and used_value > limit_value)
                        or ('within-limit' = any(@UsageLimitStates) and limit_value is not null and used_value <= limit_value)
                        or ('unlimited' = any(@UsageLimitStates) and limit_value is null)
                    )
                order by metric
                """,
                new
                {
                    TenantId = tenantId,
                    HasUsageMetric = normalizedUsageMetrics.Length > 0,
                    UsageMetrics = normalizedUsageMetrics,
                    HasUsageLimitState = normalizedUsageLimitStates.Length > 0,
                    UsageLimitStates = normalizedUsageLimitStates,
                    HasUsageUnit = normalizedUsageUnits.Length > 0,
                    UsageUnits = normalizedUsageUnits
                },
                cancellationToken: cancellationToken));

        return new TenantBillingDetailResponse(
            summary.TenantId,
            summary.PlanCode,
            summary.PlanName,
            summary.Mrr,
            summary.Outstanding,
            summary.NextInvoiceDate,
            invoices.AsList(),
            paymentRows.Select(row => new TenantBillingPaymentResponse(
                row.PaymentId,
                ToUtcOffset(row.PaidAt),
                row.Amount,
                row.Method,
                row.Status)).ToList(),
            planChangeRows.Select(row => new TenantBillingPlanChangeResponse(
                row.PlanChangeId,
                ToUtcOffset(row.ChangedAt),
                row.FromPlanCode,
                row.ToPlanCode,
                row.Reason)).ToList(),
            usage.AsList(),
            summary.Source);
    }

    /// <inheritdoc />
    public async Task<TenantBillingInvoiceDetailResponse?> GetTenantInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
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

        return await db.QuerySingleOrDefaultAsync<TenantBillingInvoiceDetailResponse>(
            new CommandDefinition(
                """
                select
                    id as InvoiceId,
                    tenant_id as TenantId,
                    invoice_number as InvoiceNumber,
                    issued_date as IssuedDate,
                    due_date as DueDate,
                    amount as Amount,
                    status as Status,
                    'read-model' as Source
                from billing.invoices
                where tenant_id = @TenantId
                    and id = @InvoiceId
                """,
                new { TenantId = tenantId, InvoiceId = invoiceId },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<TenantBillingPaymentDetailResponse?> GetTenantPaymentAsync(
        Guid tenantId,
        Guid paymentId,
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

        var row = await db.QuerySingleOrDefaultAsync<TenantBillingPaymentDetailRow>(
            new CommandDefinition(
                """
                select
                    id as PaymentId,
                    tenant_id as TenantId,
                    paid_at_utc as PaidAt,
                    amount as Amount,
                    method as Method,
                    status as Status,
                    concat('payment:', replace(id::text, '-', '')) as ReceiptReference,
                    'read-model' as Source
                from billing.payments
                where tenant_id = @TenantId
                    and id = @PaymentId
                """,
                new { TenantId = tenantId, PaymentId = paymentId },
                cancellationToken: cancellationToken));

        return row is null
            ? null
            : new TenantBillingPaymentDetailResponse(
                row.PaymentId,
                row.TenantId,
                ToUtcOffset(row.PaidAt),
                row.Amount,
                row.Method,
                row.Status,
                row.ReceiptReference,
                row.Source);
    }

    /// <inheritdoc />
    public async Task<TenantBillingPlanChangeDetailResponse?> GetTenantPlanChangeAsync(
        Guid tenantId,
        Guid planChangeId,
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

        var row = await db.QuerySingleOrDefaultAsync<TenantBillingPlanChangeDetailRow>(
            new CommandDefinition(
                """
                select
                    id as PlanChangeId,
                    tenant_id as TenantId,
                    changed_at_utc as ChangedAt,
                    from_plan_code as FromPlanCode,
                    to_plan_code as ToPlanCode,
                    reason as Reason,
                    'read-model' as Source
                from billing.plan_changes
                where tenant_id = @TenantId
                    and id = @PlanChangeId
                """,
                new { TenantId = tenantId, PlanChangeId = planChangeId },
                cancellationToken: cancellationToken));

        return row is null
            ? null
            : new TenantBillingPlanChangeDetailResponse(
                row.PlanChangeId,
                row.TenantId,
                ToUtcOffset(row.ChangedAt),
                row.FromPlanCode,
                row.ToPlanCode,
                row.Reason,
                row.Source);
    }

    /// <inheritdoc />
    public async Task<TenantBillingUsageDetailResponse?> GetTenantUsageAsync(
        Guid tenantId,
        Guid usageId,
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

        return await db.QuerySingleOrDefaultAsync<TenantBillingUsageDetailResponse>(
            new CommandDefinition(
                """
                select
                    id as UsageId,
                    tenant_id as TenantId,
                    metric as Metric,
                    used_value as Used,
                    limit_value as Limit,
                    unit as Unit,
                    'read-model' as Source
                from billing.usage_snapshots
                where tenant_id = @TenantId
                    and id = @UsageId
                """,
                new { TenantId = tenantId, UsageId = usageId },
                cancellationToken: cancellationToken));
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTimeOffset(utcValue);
    }

    private sealed record TenantBillingSummaryRow(
        Guid TenantId,
        string PlanCode,
        string PlanName,
        decimal Mrr,
        decimal Outstanding,
        DateOnly NextInvoiceDate,
        string Source);

    private sealed record TenantBillingPaymentRow(
        Guid PaymentId,
        DateTime PaidAt,
        decimal Amount,
        string Method,
        string Status);

    private sealed record TenantBillingPaymentDetailRow(
        Guid PaymentId,
        Guid TenantId,
        DateTime PaidAt,
        decimal Amount,
        string Method,
        string Status,
        string ReceiptReference,
        string Source);

    private sealed record TenantBillingPlanChangeRow(
        Guid PlanChangeId,
        DateTime ChangedAt,
        string? FromPlanCode,
        string ToPlanCode,
        string Reason);

    private sealed record TenantBillingPlanChangeDetailRow(
        Guid PlanChangeId,
        Guid TenantId,
        DateTime ChangedAt,
        string? FromPlanCode,
        string ToPlanCode,
        string Reason,
        string Source);
}
