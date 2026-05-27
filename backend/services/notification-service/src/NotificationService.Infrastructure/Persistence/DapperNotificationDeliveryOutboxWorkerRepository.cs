using Dapper;
using Npgsql;
using NotificationService.Application.Notifications;

namespace NotificationService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository claim và cập nhật notification delivery outbox cho worker Notification Service.
/// </summary>
public sealed class DapperNotificationDeliveryOutboxWorkerRepository : INotificationDeliveryOutboxWorkerRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository bằng connection string PostgreSQL của Notification Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL Notification Service.</param>
    public DapperNotificationDeliveryOutboxWorkerRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperNotificationDeliveryOutboxWorkerRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<NotificationDeliveryWorkItem?> ClaimNextAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        await using var db = _connectionFactory();
        await db.OpenAsync(cancellationToken);
        await using var transaction = await db.BeginTransactionAsync(cancellationToken);

        var item = await db.QuerySingleOrDefaultAsync<NotificationDeliveryWorkItem>(
            new CommandDefinition(
                """
                UPDATE notification.tenant_notification_delivery_outbox outbox
                SET status = 'claimed',
                    claimed_at_utc = now(),
                    completed_at_utc = null,
                    last_error = null
                WHERE outbox.id = (
                    SELECT next_outbox.id
                    FROM notification.tenant_notification_delivery_outbox next_outbox
                    WHERE next_outbox.status = 'queued-provider-free'
                       OR (
                            next_outbox.status = 'claimed'
                            AND next_outbox.claimed_at_utc <= now() - @ProcessingLease
                       )
                    ORDER BY next_outbox.created_at_utc
                    FOR UPDATE SKIP LOCKED
                    LIMIT 1
                )
                RETURNING
                    outbox.id AS OutboxId,
                    outbox.tenant_id AS TenantId,
                    outbox.source_type AS SourceType,
                    outbox.source_id AS SourceId,
                    outbox.event_id AS EventId,
                    outbox.event_label AS EventLabel,
                    outbox.channel AS Channel,
                    outbox.provider_payload_json::text AS ProviderPayloadJson;
                """,
                new { ProcessingLease = processingLease },
                transaction,
                cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        return item;
    }

    /// <inheritdoc />
    public async Task MarkSentAsync(
        Guid outboxId,
        string providerReference,
        CancellationToken cancellationToken)
    {
        await using var db = _connectionFactory();
        await db.ExecuteAsync(new CommandDefinition(
            """
            UPDATE notification.tenant_notification_delivery_outbox
            SET status = 'sent',
                completed_at_utc = now(),
                last_error = null,
                provider_payload_json = provider_payload_json || jsonb_build_object(
                    'providerReference', @ProviderReference,
                    'sentAtUtc', now()
                )
            WHERE id = @OutboxId
              AND status = 'claimed'
            """,
            new { OutboxId = outboxId, ProviderReference = providerReference },
            cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task MarkFailedAsync(
        Guid outboxId,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        var safeError = $"{errorCode}: {errorMessage}";
        await using var db = _connectionFactory();
        await db.ExecuteAsync(new CommandDefinition(
            """
            UPDATE notification.tenant_notification_delivery_outbox
            SET status = 'failed',
                completed_at_utc = now(),
                last_error = @SafeError,
                provider_payload_json = provider_payload_json || jsonb_build_object(
                    'errorCode', @ErrorCode,
                    'errorMessage', @ErrorMessage,
                    'failedAtUtc', now()
                )
            WHERE id = @OutboxId
              AND status = 'claimed'
            """,
            new
            {
                OutboxId = outboxId,
                SafeError = safeError,
                ErrorCode = errorCode,
                ErrorMessage = errorMessage
            },
            cancellationToken: cancellationToken));
    }
}
