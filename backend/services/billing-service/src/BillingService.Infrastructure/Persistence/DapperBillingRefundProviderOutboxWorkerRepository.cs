using System.Data;
using BillingService.Application.Billing;
using Dapper;
using Npgsql;

namespace BillingService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository claim và cập nhật refund provider outbox cho worker Billing Service.
/// </summary>
public sealed class DapperBillingRefundProviderOutboxWorkerRepository : IBillingRefundProviderOutboxWorkerRepository
{
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository bằng connection string PostgreSQL của Billing Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL Billing Service.</param>
    public DapperBillingRefundProviderOutboxWorkerRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperBillingRefundProviderOutboxWorkerRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<BillingRefundProviderWorkItem?> ClaimNextRefundAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        using var transaction = db.BeginTransaction();

        var item = await db.QuerySingleOrDefaultAsync<BillingRefundProviderWorkItem>(
            new CommandDefinition(
                """
                update billing.refund_provider_outbox outbox
                set
                    status = 'claimed',
                    attempt_count = attempt_count + 1,
                    claimed_at_utc = now(),
                    completed_at_utc = null,
                    last_error = null,
                    updated_at_utc = now()
                where outbox.id = (
                    select next_outbox.id
                    from billing.refund_provider_outbox next_outbox
                    where (
                            next_outbox.status = 'queued-provider-free'
                            and (
                                next_outbox.next_attempt_at_utc is null
                                or next_outbox.next_attempt_at_utc <= now()
                            )
                        )
                        or (
                            next_outbox.status = 'claimed'
                            and next_outbox.claimed_at_utc <= now() - @ProcessingLease
                        )
                    order by next_outbox.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    outbox.id as OutboxId,
                    outbox.tenant_id as TenantId,
                    outbox.operation_request_id as OperationId,
                    outbox.refund_ledger_id as RefundLedgerId,
                    outbox.invoice_id as InvoiceId,
                    outbox.provider_payload_json::text as ProviderPayloadJson,
                    outbox.attempt_count as AttemptCount;
                """,
                new { ProcessingLease = processingLease },
                transaction,
                cancellationToken: cancellationToken));

        if (item is null)
        {
            transaction.Commit();
            return null;
        }

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update billing.refund_ledger
                set
                    status = 'processing',
                    updated_at_utc = now()
                where id = @RefundLedgerId
                    and tenant_id = @TenantId;

                update billing.operation_requests
                set
                    status = 'processing',
                    updated_at_utc = now()
                where id = @OperationId
                    and tenant_id = @TenantId;
                """,
                new { item.RefundLedgerId, item.OperationId, item.TenantId },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
        return item;
    }

    /// <inheritdoc />
    public async Task MarkRefundSentAsync(
        Guid outboxId,
        Guid refundLedgerId,
        Guid operationId,
        string providerReference,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        using var transaction = db.BeginTransaction();

        var updated = await db.ExecuteScalarAsync<int?>(
            new CommandDefinition(
                """
                update billing.refund_provider_outbox
                set
                    status = 'sent',
                    provider_reference = @ProviderReference,
                    completed_at_utc = now(),
                    last_error = null,
                    provider_payload_json = provider_payload_json || jsonb_build_object(
                        'providerReference', @ProviderReference,
                        'sentAtUtc', now()
                    ),
                    updated_at_utc = now()
                where id = @OutboxId
                    and status = 'claimed'
                returning 1;
                """,
                new { OutboxId = outboxId, ProviderReference = providerReference },
                transaction,
                cancellationToken: cancellationToken));

        if (updated is null)
        {
            transaction.Commit();
            return;
        }

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update billing.refund_ledger
                set
                    status = 'settled',
                    provider_reference = @ProviderReference,
                    metadata_json = metadata_json || jsonb_build_object(
                        'providerReference', @ProviderReference,
                        'settledAtUtc', now()
                    ),
                    updated_at_utc = now()
                where id = @RefundLedgerId;

                update billing.operation_requests
                set
                    status = 'completed',
                    updated_at_utc = now()
                where id = @OperationId;
                """,
                new
                {
                    RefundLedgerId = refundLedgerId,
                    OperationId = operationId,
                    ProviderReference = providerReference
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
    }

    /// <inheritdoc />
    public async Task MarkRefundFailedAsync(
        Guid outboxId,
        Guid refundLedgerId,
        Guid operationId,
        string errorCode,
        string errorMessage,
        TimeSpan retryDelay,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        using var transaction = db.BeginTransaction();

        var safeError = $"{errorCode}: {errorMessage}";
        var updated = await db.ExecuteScalarAsync<int?>(
            new CommandDefinition(
                """
                update billing.refund_provider_outbox
                set
                    status = 'failed',
                    next_attempt_at_utc = now() + @RetryDelay,
                    completed_at_utc = now(),
                    last_error = @SafeError,
                    provider_payload_json = provider_payload_json || jsonb_build_object(
                        'errorCode', @ErrorCode,
                        'errorMessage', @ErrorMessage,
                        'failedAtUtc', now()
                    ),
                    updated_at_utc = now()
                where id = @OutboxId
                    and status = 'claimed'
                returning 1;
                """,
                new
                {
                    OutboxId = outboxId,
                    RetryDelay = retryDelay,
                    SafeError = safeError,
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage
                },
                transaction,
                cancellationToken: cancellationToken));

        if (updated is null)
        {
            transaction.Commit();
            return;
        }

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update billing.refund_ledger
                set
                    status = 'failed',
                    metadata_json = metadata_json || jsonb_build_object(
                        'errorCode', @ErrorCode,
                        'errorMessage', @ErrorMessage,
                        'failedAtUtc', now()
                    ),
                    updated_at_utc = now()
                where id = @RefundLedgerId;

                update billing.operation_requests
                set
                    status = 'failed',
                    updated_at_utc = now()
                where id = @OperationId;
                """,
                new
                {
                    RefundLedgerId = refundLedgerId,
                    OperationId = operationId,
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
    }

    private static void EnsureOpen(IDbConnection db)
    {
        if (db.State != ConnectionState.Open)
        {
            db.Open();
        }
    }
}
