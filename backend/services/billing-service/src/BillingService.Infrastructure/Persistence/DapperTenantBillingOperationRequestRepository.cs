using System.Data;
using BillingService.Application.Billing;
using ClinicSaaS.Contracts.Billing;
using Dapper;
using Npgsql;

namespace BillingService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository ghi/doc operation-intent billing trong PostgreSQL.
/// </summary>
public sealed class DapperTenantBillingOperationRequestRepository : ITenantBillingOperationRequestRepository
{
    private const string RefundOperation = "refund";

    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khoi tao repository bang connection string Billing Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL cua Billing Service.</param>
    public DapperTenantBillingOperationRequestRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperTenantBillingOperationRequestRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<TenantBillingOperationResponse> CreateAsync(
        TenantBillingOperationCreateModel operation,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        try
        {
            var operationId = Guid.NewGuid();
            var row = await db.QuerySingleAsync<TenantBillingOperationRow>(
                new CommandDefinition(
                    """
                    insert into billing.operation_requests (
                        id,
                        tenant_id,
                        operation_type,
                        status,
                        invoice_id,
                        target_plan_code,
                        requested_by,
                        reason
                    )
                    values (
                        @OperationId,
                        @TenantId,
                        @OperationType,
                        'queued',
                        @InvoiceId,
                        @TargetPlanCode,
                        @RequestedBy,
                        @Reason
                    )
                    returning
                        id as OperationId,
                        tenant_id as TenantId,
                        operation_type as OperationType,
                        status as Status,
                        invoice_id as InvoiceId,
                        target_plan_code as TargetPlanCode,
                        requested_by as RequestedBy,
                        reason as Reason,
                        created_at_utc as CreatedAt
                    """,
                    new
                    {
                        OperationId = operationId,
                        operation.TenantId,
                        operation.OperationType,
                        operation.InvoiceId,
                        operation.TargetPlanCode,
                        operation.RequestedBy,
                        operation.Reason
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            if (string.Equals(operation.OperationType, RefundOperation, StringComparison.Ordinal))
            {
                await InsertRefundLedgerAsync(db, transaction, operation, operationId, cancellationToken);
                await InsertRefundProviderOutboxAsync(db, transaction, operation, operationId, cancellationToken);
            }

            transaction.Commit();
            return row.ToResponse();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<TenantBillingOperationResponse>> ListAsync(
        Guid tenantId,
        int limit,
        string? status,
        string? operationType,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var rows = await db.QueryAsync<TenantBillingOperationRow>(
            new CommandDefinition(
                """
                select
                    id as OperationId,
                    tenant_id as TenantId,
                    operation_type as OperationType,
                    status as Status,
                    invoice_id as InvoiceId,
                    target_plan_code as TargetPlanCode,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                from billing.operation_requests
                where tenant_id = @TenantId
                    and (@Status is null or status = @Status)
                    and (@OperationType is null or operation_type = @OperationType)
                order by created_at_utc desc
                limit @Limit
                """,
                new
                {
                    TenantId = tenantId,
                    Limit = limit,
                    Status = status,
                    OperationType = operationType
                },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToList();
    }

    /// <inheritdoc />
    public async Task<TenantBillingOperationResponse?> GetAsync(
        Guid tenantId,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingOperationRow>(
            new CommandDefinition(
                """
                select
                    id as OperationId,
                    tenant_id as TenantId,
                    operation_type as OperationType,
                    status as Status,
                    invoice_id as InvoiceId,
                    target_plan_code as TargetPlanCode,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                from billing.operation_requests
                where tenant_id = @TenantId
                    and id = @OperationId
                limit 1
                """,
                new { TenantId = tenantId, OperationId = operationId },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingOperationMetadataResponse?> GetMetadataAsync(
        Guid tenantId,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        return await db.QuerySingleOrDefaultAsync<TenantBillingOperationMetadataResponse>(
            new CommandDefinition(
                """
                select
                    id as OperationId,
                    tenant_id as TenantId,
                    coalesce(metadata_json::text, '{}'::text) as MetadataJson,
                    'read-model' as Source
                from billing.operation_requests
                where tenant_id = @TenantId
                    and id = @OperationId
                limit 1
                """,
                new { TenantId = tenantId, OperationId = operationId },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<TenantBillingOperationResponse?> CancelOperationAsync(
        Guid tenantId,
        Guid operationId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingOperationRow>(
            new CommandDefinition(
                """
                update billing.operation_requests
                set
                    status = 'cancelled',
                    metadata_json = metadata_json || jsonb_build_object(
                        'cancelledBy', @RequestedBy,
                        'cancelReason', @Reason,
                        'cancelledAtUtc', now()
                    ),
                    updated_at_utc = now()
                where tenant_id = @TenantId
                    and id = @OperationId
                    and operation_type <> 'refund'
                    and status in ('queued', 'failed')
                returning
                    id as OperationId,
                    tenant_id as TenantId,
                    operation_type as OperationType,
                    status as Status,
                    invoice_id as InvoiceId,
                    target_plan_code as TargetPlanCode,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                """,
                new
                {
                    TenantId = tenantId,
                    OperationId = operationId,
                    RequestedBy = requestedBy,
                    Reason = reason
                },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingOperationResponse?> RetryOperationAsync(
        Guid tenantId,
        Guid operationId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingOperationRow>(
            new CommandDefinition(
                """
                update billing.operation_requests
                set
                    status = 'queued',
                    metadata_json = metadata_json || jsonb_build_object(
                        'retryRequestedBy', @RequestedBy,
                        'retryReason', @Reason,
                        'retryRequestedAtUtc', now()
                    ),
                    updated_at_utc = now()
                where tenant_id = @TenantId
                    and id = @OperationId
                    and operation_type <> 'refund'
                    and status in ('failed', 'cancelled')
                returning
                    id as OperationId,
                    tenant_id as TenantId,
                    operation_type as OperationType,
                    status as Status,
                    invoice_id as InvoiceId,
                    target_plan_code as TargetPlanCode,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                """,
                new
                {
                    TenantId = tenantId,
                    OperationId = operationId,
                    RequestedBy = requestedBy,
                    Reason = reason
                },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingOperationSummaryResponse> GetSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleAsync<TenantBillingOperationSummaryRow>(
            new CommandDefinition(
                """
                select
                    @TenantId as TenantId,
                    count(*)::int as Total,
                    count(*) filter (where status = 'queued')::int as Queued,
                    count(*) filter (where status = 'processing')::int as Processing,
                    count(*) filter (where status = 'completed')::int as Completed,
                    count(*) filter (where status = 'failed')::int as Failed,
                    count(*) filter (where status = 'cancelled')::int as Cancelled,
                    min(created_at_utc) filter (where status = 'queued') as OldestQueuedAtUtc,
                    max(updated_at_utc) filter (where status = 'failed') as LatestFailedAtUtc,
                    max(updated_at_utc) filter (where status = 'completed') as LatestCompletedAtUtc,
                    'read-model' as Source
                from billing.operation_requests
                where tenant_id = @TenantId
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<TenantBillingRefundLedgerResponse>> ListRefundLedgerAsync(
        Guid tenantId,
        int limit,
        string? status,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var rows = await db.QueryAsync<TenantBillingRefundLedgerRow>(
            new CommandDefinition(
                """
                select
                    id as RefundLedgerId,
                    tenant_id as TenantId,
                    operation_request_id as OperationId,
                    invoice_id as InvoiceId,
                    requested_amount as RequestedAmount,
                    status as Status,
                    requested_by as RequestedBy,
                    reason as Reason,
                    provider_reference as ProviderReference,
                    created_at_utc as CreatedAt,
                    updated_at_utc as UpdatedAt
                from billing.refund_ledger
                where tenant_id = @TenantId
                    and (@Status is null or status = @Status)
                order by created_at_utc desc
                limit @Limit
                """,
                new { TenantId = tenantId, Limit = limit, Status = status },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToList();
    }

    /// <inheritdoc />
    public async Task<TenantBillingRefundLedgerSummaryResponse> GetRefundLedgerSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleAsync<TenantBillingRefundLedgerSummaryRow>(
            new CommandDefinition(
                """
                select
                    @TenantId as TenantId,
                    count(*)::int as Total,
                    count(*) filter (where status = 'requested')::int as Requested,
                    count(*) filter (where status = 'processing')::int as Processing,
                    count(*) filter (where status = 'settled')::int as Settled,
                    count(*) filter (where status = 'failed')::int as Failed,
                    count(*) filter (where status = 'cancelled')::int as Cancelled,
                    coalesce(sum(requested_amount), 0)::numeric as RequestedAmountTotal,
                    coalesce(sum(requested_amount) filter (where status = 'settled'), 0)::numeric as SettledAmountTotal,
                    coalesce(sum(requested_amount) filter (where status = 'failed'), 0)::numeric as FailedAmountTotal,
                    min(created_at_utc) filter (where status = 'requested') as OldestRequestedAtUtc,
                    max(updated_at_utc) filter (where status = 'failed') as LatestFailedAtUtc,
                    max(updated_at_utc) filter (where status = 'settled') as LatestSettledAtUtc,
                    'read-model' as Source
                from billing.refund_ledger
                where tenant_id = @TenantId
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingRefundLedgerResponse?> GetRefundLedgerAsync(
        Guid tenantId,
        Guid refundLedgerId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingRefundLedgerRow>(
            new CommandDefinition(
                """
                select
                    id as RefundLedgerId,
                    tenant_id as TenantId,
                    operation_request_id as OperationId,
                    invoice_id as InvoiceId,
                    requested_amount as RequestedAmount,
                    status as Status,
                    requested_by as RequestedBy,
                    reason as Reason,
                    provider_reference as ProviderReference,
                    created_at_utc as CreatedAt,
                    updated_at_utc as UpdatedAt
                from billing.refund_ledger
                where tenant_id = @TenantId
                    and id = @RefundLedgerId
                limit 1
                """,
                new { TenantId = tenantId, RefundLedgerId = refundLedgerId },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<TenantBillingRefundProviderOutboxResponse>> ListRefundProviderOutboxAsync(
        Guid tenantId,
        int limit,
        string? status,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var rows = await db.QueryAsync<TenantBillingRefundProviderOutboxRow>(
            new CommandDefinition(
                """
                select
                    id as OutboxId,
                    tenant_id as TenantId,
                    operation_request_id as OperationId,
                    refund_ledger_id as RefundLedgerId,
                    invoice_id as InvoiceId,
                    status as Status,
                    provider_reference as ProviderReference,
                    attempt_count as AttemptCount,
                    next_attempt_at_utc as NextAttemptAt,
                    last_error as LastError,
                    created_at_utc as CreatedAt,
                    updated_at_utc as UpdatedAt
                from billing.refund_provider_outbox
                where tenant_id = @TenantId
                    and (@Status is null or status = @Status)
                order by created_at_utc desc
                limit @Limit
                """,
                new { TenantId = tenantId, Limit = limit, Status = status },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToList();
    }

    /// <inheritdoc />
    public async Task<TenantBillingRefundProviderOutboxSummaryResponse> GetRefundProviderOutboxSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleAsync<TenantBillingRefundProviderOutboxSummaryRow>(
            new CommandDefinition(
                """
                select
                    @TenantId as TenantId,
                    count(*)::int as Total,
                    count(*) filter (where status = 'queued-provider-free')::int as QueuedProviderFree,
                    count(*) filter (where status = 'claimed')::int as Claimed,
                    count(*) filter (where status = 'failed')::int as Failed,
                    count(*) filter (where status = 'sent')::int as Sent,
                    count(*) filter (where status = 'cancelled')::int as Cancelled,
                    min(created_at_utc) filter (where status = 'queued-provider-free') as OldestQueuedAtUtc,
                    max(completed_at_utc) filter (where status = 'failed') as LatestFailedAtUtc,
                    'read-model' as Source
                from billing.refund_provider_outbox
                where tenant_id = @TenantId
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingRefundProviderOutboxDetailResponse?> GetRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingRefundProviderOutboxDetailRow>(
            new CommandDefinition(
                """
                select
                    id as OutboxId,
                    tenant_id as TenantId,
                    operation_request_id as OperationId,
                    refund_ledger_id as RefundLedgerId,
                    invoice_id as InvoiceId,
                    status as Status,
                    provider_reference as ProviderReference,
                    attempt_count as AttemptCount,
                    next_attempt_at_utc as NextAttemptAt,
                    last_error as LastError,
                    provider_payload_json::text as ProviderPayloadJson,
                    created_at_utc as CreatedAt,
                    updated_at_utc as UpdatedAt
                from billing.refund_provider_outbox
                where tenant_id = @TenantId
                    and id = @OutboxId
                limit 1
                """,
                new { TenantId = tenantId, OutboxId = outboxId },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingRefundProviderOutboxDetailResponse?> RetryRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingRefundProviderOutboxDetailRow>(
            new CommandDefinition(
                """
                update billing.refund_provider_outbox
                set
                    status = 'queued-provider-free',
                    provider_reference = null,
                    next_attempt_at_utc = null,
                    claimed_at_utc = null,
                    completed_at_utc = null,
                    last_error = null,
                    provider_payload_json = provider_payload_json || jsonb_build_object(
                        'retryRequestedBy', @RequestedBy,
                        'retryReason', @Reason,
                        'retryRequestedAtUtc', now()
                    ),
                    updated_at_utc = now()
                where tenant_id = @TenantId
                    and id = @OutboxId
                    and status in ('failed', 'cancelled')
                returning
                    id as OutboxId,
                    tenant_id as TenantId,
                    operation_request_id as OperationId,
                    refund_ledger_id as RefundLedgerId,
                    invoice_id as InvoiceId,
                    status as Status,
                    provider_reference as ProviderReference,
                    attempt_count as AttemptCount,
                    next_attempt_at_utc as NextAttemptAt,
                    last_error as LastError,
                    provider_payload_json::text as ProviderPayloadJson,
                    created_at_utc as CreatedAt,
                    updated_at_utc as UpdatedAt
                """,
                new { TenantId = tenantId, OutboxId = outboxId, RequestedBy = requestedBy, Reason = reason },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantBillingRefundProviderOutboxDetailResponse?> CancelRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantBillingRefundProviderOutboxDetailRow>(
            new CommandDefinition(
                """
                update billing.refund_provider_outbox
                set
                    status = 'cancelled',
                    provider_reference = null,
                    next_attempt_at_utc = null,
                    claimed_at_utc = null,
                    completed_at_utc = now(),
                    last_error = null,
                    provider_payload_json = provider_payload_json || jsonb_build_object(
                        'cancelRequestedBy', @RequestedBy,
                        'cancelReason', @Reason,
                        'cancelRequestedAtUtc', now()
                    ),
                    updated_at_utc = now()
                where tenant_id = @TenantId
                    and id = @OutboxId
                    and status in ('queued-provider-free', 'failed')
                returning
                    id as OutboxId,
                    tenant_id as TenantId,
                    operation_request_id as OperationId,
                    refund_ledger_id as RefundLedgerId,
                    invoice_id as InvoiceId,
                    status as Status,
                    provider_reference as ProviderReference,
                    attempt_count as AttemptCount,
                    next_attempt_at_utc as NextAttemptAt,
                    last_error as LastError,
                    provider_payload_json::text as ProviderPayloadJson,
                    created_at_utc as CreatedAt,
                    updated_at_utc as UpdatedAt
                """,
                new { TenantId = tenantId, OutboxId = outboxId, RequestedBy = requestedBy, Reason = reason },
                cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    private static async Task InsertRefundLedgerAsync(
        IDbConnection db,
        IDbTransaction transaction,
        TenantBillingOperationCreateModel operation,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into billing.refund_ledger (
                    id,
                    tenant_id,
                    operation_request_id,
                    invoice_id,
                    requested_amount,
                    status,
                    requested_by,
                    reason
                )
                values (
                    @RefundLedgerId,
                    @TenantId,
                    @OperationId,
                    @InvoiceId,
                    (
                        select amount
                        from billing.invoices
                        where tenant_id = @TenantId
                            and id = @InvoiceId
                        limit 1
                    ),
                    'requested',
                    @RequestedBy,
                    @Reason
                )
                on conflict (operation_request_id) do nothing
                """,
                new
                {
                    RefundLedgerId = Guid.NewGuid(),
                    operation.TenantId,
                    OperationId = operationId,
                    operation.InvoiceId,
                    operation.RequestedBy,
                    operation.Reason
                },
                transaction,
                cancellationToken: cancellationToken));
    }

    private static async Task InsertRefundProviderOutboxAsync(
        IDbConnection db,
        IDbTransaction transaction,
        TenantBillingOperationCreateModel operation,
        Guid operationId,
        CancellationToken cancellationToken)
    {
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into billing.refund_provider_outbox (
                    id,
                    tenant_id,
                    operation_request_id,
                    refund_ledger_id,
                    invoice_id,
                    provider_payload_json,
                    status,
                    created_at_utc,
                    updated_at_utc
                )
                select
                    @OutboxId,
                    operation_request.tenant_id,
                    operation_request.id,
                    ledger.id,
                    ledger.invoice_id,
                    jsonb_build_object(
                        'source', 'refund-operation-request',
                        'operationId', operation_request.id,
                        'refundLedgerId', ledger.id,
                        'invoiceId', ledger.invoice_id,
                        'requestedAmount', ledger.requested_amount,
                        'requestedBy', operation_request.requested_by,
                        'reason', operation_request.reason
                    ),
                    'queued-provider-free',
                    operation_request.created_at_utc,
                    operation_request.created_at_utc
                from billing.operation_requests operation_request
                join billing.refund_ledger ledger
                    on ledger.operation_request_id = operation_request.id
                    and ledger.tenant_id = operation_request.tenant_id
                where operation_request.tenant_id = @TenantId
                    and operation_request.id = @OperationId
                    and operation_request.operation_type = @RefundOperation
                on conflict (operation_request_id) do nothing
                """,
                new
                {
                    OutboxId = Guid.NewGuid(),
                    operation.TenantId,
                    OperationId = operationId,
                    RefundOperation
                },
                transaction,
                cancellationToken: cancellationToken));
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        return new DateTimeOffset(utcValue);
    }

    private static DateTimeOffset? ToUtcOffset(DateTime? value)
    {
        return value is null ? null : ToUtcOffset(value.Value);
    }

    private sealed record TenantBillingOperationRow(
        Guid OperationId,
        Guid TenantId,
        string OperationType,
        string Status,
        Guid? InvoiceId,
        string? TargetPlanCode,
        string RequestedBy,
        string Reason,
        DateTime CreatedAt)
    {
        public TenantBillingOperationResponse ToResponse()
        {
            return new TenantBillingOperationResponse(
                OperationId,
                TenantId,
                OperationType,
                Status,
                InvoiceId,
                TargetPlanCode,
                RequestedBy,
                Reason,
                ToUtcOffset(CreatedAt));
        }
    }

    private sealed record TenantBillingRefundLedgerRow(
        Guid RefundLedgerId,
        Guid TenantId,
        Guid OperationId,
        Guid InvoiceId,
        decimal? RequestedAmount,
        string Status,
        string RequestedBy,
        string Reason,
        string? ProviderReference,
        DateTime CreatedAt,
        DateTime UpdatedAt)
    {
        public TenantBillingRefundLedgerResponse ToResponse()
        {
            return new TenantBillingRefundLedgerResponse(
                RefundLedgerId,
                TenantId,
                OperationId,
                InvoiceId,
                RequestedAmount,
                Status,
                RequestedBy,
                Reason,
                ProviderReference,
                ToUtcOffset(CreatedAt),
                ToUtcOffset(UpdatedAt));
        }
    }

    private sealed record TenantBillingRefundProviderOutboxRow(
        Guid OutboxId,
        Guid TenantId,
        Guid OperationId,
        Guid RefundLedgerId,
        Guid InvoiceId,
        string Status,
        string? ProviderReference,
        int AttemptCount,
        DateTime? NextAttemptAt,
        string? LastError,
        DateTime CreatedAt,
        DateTime UpdatedAt)
    {
        public TenantBillingRefundProviderOutboxResponse ToResponse()
        {
            return new TenantBillingRefundProviderOutboxResponse(
                OutboxId,
                TenantId,
                OperationId,
                RefundLedgerId,
                InvoiceId,
                Status,
                ProviderReference,
                AttemptCount,
                ToUtcOffset(NextAttemptAt),
                LastError,
                ToUtcOffset(CreatedAt),
                ToUtcOffset(UpdatedAt));
        }
    }

    private sealed record TenantBillingRefundProviderOutboxDetailRow(
        Guid OutboxId,
        Guid TenantId,
        Guid OperationId,
        Guid RefundLedgerId,
        Guid InvoiceId,
        string Status,
        string? ProviderReference,
        int AttemptCount,
        DateTime? NextAttemptAt,
        string? LastError,
        string ProviderPayloadJson,
        DateTime CreatedAt,
        DateTime UpdatedAt)
    {
        public TenantBillingRefundProviderOutboxDetailResponse ToResponse()
        {
            return new TenantBillingRefundProviderOutboxDetailResponse(
                OutboxId,
                TenantId,
                OperationId,
                RefundLedgerId,
                InvoiceId,
                Status,
                ProviderReference,
                AttemptCount,
                ToUtcOffset(NextAttemptAt),
                LastError,
                ProviderPayloadJson,
                ToUtcOffset(CreatedAt),
                ToUtcOffset(UpdatedAt));
        }
    }

    private sealed class TenantBillingOperationSummaryRow
    {
        public Guid TenantId { get; init; }

        public int Total { get; init; }

        public int Queued { get; init; }

        public int Processing { get; init; }

        public int Completed { get; init; }

        public int Failed { get; init; }

        public int Cancelled { get; init; }

        public DateTime? OldestQueuedAtUtc { get; init; }

        public DateTime? LatestFailedAtUtc { get; init; }

        public DateTime? LatestCompletedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public TenantBillingOperationSummaryResponse ToResponse() => new(
            TenantId,
            Total,
            Queued,
            Processing,
            Completed,
            Failed,
            Cancelled,
            ToUtcOffset(OldestQueuedAtUtc),
            ToUtcOffset(LatestFailedAtUtc),
            ToUtcOffset(LatestCompletedAtUtc),
            Source);
    }

    private sealed class TenantBillingRefundLedgerSummaryRow
    {
        public Guid TenantId { get; init; }

        public int Total { get; init; }

        public int Requested { get; init; }

        public int Processing { get; init; }

        public int Settled { get; init; }

        public int Failed { get; init; }

        public int Cancelled { get; init; }

        public decimal RequestedAmountTotal { get; init; }

        public decimal SettledAmountTotal { get; init; }

        public decimal FailedAmountTotal { get; init; }

        public DateTime? OldestRequestedAtUtc { get; init; }

        public DateTime? LatestFailedAtUtc { get; init; }

        public DateTime? LatestSettledAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public TenantBillingRefundLedgerSummaryResponse ToResponse() => new(
            TenantId,
            Total,
            Requested,
            Processing,
            Settled,
            Failed,
            Cancelled,
            RequestedAmountTotal,
            SettledAmountTotal,
            FailedAmountTotal,
            ToUtcOffset(OldestRequestedAtUtc),
            ToUtcOffset(LatestFailedAtUtc),
            ToUtcOffset(LatestSettledAtUtc),
            Source);
    }

    private sealed class TenantBillingRefundProviderOutboxSummaryRow
    {
        public Guid TenantId { get; init; }

        public int Total { get; init; }

        public int QueuedProviderFree { get; init; }

        public int Claimed { get; init; }

        public int Failed { get; init; }

        public int Sent { get; init; }

        public int Cancelled { get; init; }

        public DateTime? OldestQueuedAtUtc { get; init; }

        public DateTime? LatestFailedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public TenantBillingRefundProviderOutboxSummaryResponse ToResponse() => new(
            TenantId,
            Total,
            QueuedProviderFree,
            Claimed,
            Failed,
            Sent,
            Cancelled,
            ToUtcOffset(OldestQueuedAtUtc),
            ToUtcOffset(LatestFailedAtUtc),
            Source);
    }
}
