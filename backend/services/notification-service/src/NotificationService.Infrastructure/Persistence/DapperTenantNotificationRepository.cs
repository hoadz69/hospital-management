using System.Data;
using System.Text.Json;
using ClinicSaaS.Contracts.Notifications;
using Dapper;
using Npgsql;
using NotificationService.Application.Notifications;

namespace NotificationService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository cho notification inbox tenant-scoped.
/// </summary>
public sealed class DapperTenantNotificationRepository : ITenantNotificationRepository
{
    private const string NotificationSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        title AS Title,
        message AS Message,
        type AS Type,
        tone AS Tone,
        icon AS Icon,
        (read_at_utc IS NOT NULL) AS IsRead,
        created_at_utc AS CreatedAtUtc,
        read_at_utc AS ReadAtUtc,
        'read-model' AS Source
        """;

    private readonly string _connectionString;

    /// <summary>
    /// Tạo repository với connection string NotificationDb đã validate ở DI.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Notification Service.</param>
    public DapperTenantNotificationRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public async Task<TenantNotificationInboxQueryResult> ListInboxAsync(
        Guid tenantId,
        string? type,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var db = CreateConnection();
        var command = new CommandDefinition(
            $"""
            SELECT {NotificationSelectColumns}
            FROM notification.tenant_notifications
            WHERE tenant_id = @TenantId
              AND (@Type IS NULL OR type = @Type)
              AND (@UnreadOnly = false OR read_at_utc IS NULL)
            ORDER BY created_at_utc DESC
            LIMIT @Limit;

            SELECT count(*)
            FROM notification.tenant_notifications
            WHERE tenant_id = @TenantId
              AND (@Type IS NULL OR type = @Type)
              AND (@UnreadOnly = false OR read_at_utc IS NULL);

            SELECT count(*)
            FROM notification.tenant_notifications
            WHERE tenant_id = @TenantId
              AND (@Type IS NULL OR type = @Type)
              AND read_at_utc IS NULL;
            """,
            new { TenantId = tenantId, Type = type, UnreadOnly = unreadOnly, Limit = limit },
            cancellationToken: cancellationToken);

        using var grid = await db.QueryMultipleAsync(command);
        var items = (await grid.ReadAsync<TenantNotificationInboxItem>()).AsList();
        var total = await grid.ReadSingleAsync<int>();
        var unread = await grid.ReadSingleAsync<int>();
        return new TenantNotificationInboxQueryResult(items, total, unread);
    }

    /// <inheritdoc />
    public async Task<int> MarkReadAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid>? notificationIds,
        DateTimeOffset readAtUtc,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        await using var db = CreateConnection();
        await db.OpenAsync(cancellationToken);
        await using var transaction = await db.BeginTransactionAsync(cancellationToken);
        var ids = notificationIds?.ToArray();
        var updateSql = ids is { Length: > 0 }
            ? """
              UPDATE notification.tenant_notifications
              SET read_at_utc = @ReadAtUtc,
                  updated_at_utc = @ReadAtUtc
              WHERE tenant_id = @TenantId
                AND id = ANY(@NotificationIds)
                AND read_at_utc IS NULL
              """
            : """
              UPDATE notification.tenant_notifications
              SET read_at_utc = @ReadAtUtc,
                  updated_at_utc = @ReadAtUtc
              WHERE tenant_id = @TenantId
                AND read_at_utc IS NULL
              """;

        var parameters = new
        {
            TenantId = tenantId,
            NotificationIds = ids,
            ReadAtUtc = readAtUtc.UtcDateTime
        };
        var markedRead = await db.ExecuteAsync(new CommandDefinition(
            updateSql,
            parameters,
            transaction,
            cancellationToken: cancellationToken));

        await InsertReadAuditAsync(
            db,
            transaction,
            tenantId,
            ids,
            markedRead,
            readAtUtc,
            auditReason,
            actorId,
            correlationId,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return markedRead;
    }

    private NpgsqlConnection CreateConnection() => new(_connectionString);

    private static Task InsertReadAuditAsync(
        IDbConnection db,
        IDbTransaction transaction,
        Guid tenantId,
        Guid[]? notificationIds,
        int markedRead,
        DateTimeOffset readAtUtc,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var notificationIdsJson = notificationIds is null
            ? "[]"
            : JsonSerializer.Serialize(notificationIds);
        return db.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO notification.tenant_notification_read_audit_logs
                (id, tenant_id, notification_ids_json, marked_read, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, CAST(@NotificationIdsJson AS jsonb), @MarkedRead, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            new
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                NotificationIdsJson = notificationIdsJson,
                MarkedRead = markedRead,
                AuditReason = auditReason,
                ActorId = actorId,
                CorrelationId = correlationId,
                CreatedAtUtc = readAtUtc.UtcDateTime
            },
            transaction,
            cancellationToken: cancellationToken));
    }
}
