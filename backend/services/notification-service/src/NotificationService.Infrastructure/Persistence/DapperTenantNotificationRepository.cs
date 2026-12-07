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
    private static readonly TenantNotificationQuietHoursPreference DefaultQuietHours = new(true, "22:00", "07:00");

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

    private const string DeliveryOutboxSelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        source_type AS SourceType,
        source_id AS SourceId,
        event_id AS EventId,
        event_label AS EventLabel,
        channel AS Channel,
        digest_mode AS DigestMode,
        quiet_hours_enabled AS QuietHoursEnabled,
        status AS Status,
        created_at_utc AS CreatedAtUtc,
        'read-model' AS Source
        """;

    private static readonly string DeliveryOutboxDetailSelectColumns = $"""
        {DeliveryOutboxSelectColumns},
        provider_payload_json::text AS ProviderPayloadJson
        """;

    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Tạo repository với connection string NotificationDb đã validate ở DI.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Notification Service.</param>
    public DapperTenantNotificationRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperTenantNotificationRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<TenantNotificationInboxQueryResult> ListInboxAsync(
        Guid tenantId,
        string? type,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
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
        var rows = (await grid.ReadAsync<TenantNotificationInboxRow>()).AsList();
        var total = await grid.ReadSingleAsync<int>();
        var unread = await grid.ReadSingleAsync<int>();
        var items = rows.Select(row => row.ToItem()).ToArray();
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
        using var db = _connectionFactory();
        await OpenConnectionAsync(db, cancellationToken);
        using var transaction = db.BeginTransaction();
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
        transaction.Commit();
        return markedRead;
    }

    /// <inheritdoc />
    public async Task<TenantNotificationPreferencesQueryResult> ListPreferencesAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var command = new CommandDefinition(
            """
            SELECT event_id AS EventId,
                   event_label AS EventLabel,
                   event_description AS EventDescription,
                   enabled_channels AS EnabledChannels,
                   quiet_hours_enabled AS QuietHoursEnabled,
                   quiet_hours_start AS QuietHoursStart,
                   quiet_hours_end AS QuietHoursEnd,
                   digest_mode AS DigestMode
            FROM notification.tenant_notification_preferences
            WHERE tenant_id = @TenantId
            ORDER BY event_id
            LIMIT @Limit
            """,
            new { TenantId = tenantId, Limit = limit },
            cancellationToken: cancellationToken);

        var rows = (await db.QueryAsync<TenantNotificationPreferenceRow>(command)).AsList();
        var first = rows.FirstOrDefault();
        var quietHours = first is null
            ? DefaultQuietHours
            : new TenantNotificationQuietHoursPreference(
                first.QuietHoursEnabled,
                first.QuietHoursStart,
                first.QuietHoursEnd);
        var digestMode = string.IsNullOrWhiteSpace(first?.DigestMode) ? "realtime" : first.DigestMode;
        var items = rows
            .Select(row => new TenantNotificationPreferenceItem(
                row.EventId,
                row.EventLabel,
                row.EventDescription,
                row.EnabledChannels))
            .ToArray();

        return new TenantNotificationPreferencesQueryResult(items, quietHours, digestMode);
    }

    /// <inheritdoc />
    public async Task<int> UpsertPreferencesAsync(
        Guid tenantId,
        IReadOnlyList<TenantNotificationPreferenceItem> items,
        TenantNotificationQuietHoursPreference quietHours,
        string digestMode,
        DateTimeOffset updatedAtUtc,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        await OpenConnectionAsync(db, cancellationToken);
        using var transaction = db.BeginTransaction();
        var updated = 0;

        foreach (var item in items)
        {
            updated += await db.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO notification.tenant_notification_preferences
                    (id, tenant_id, event_id, event_label, event_description, enabled_channels,
                     quiet_hours_enabled, quiet_hours_start, quiet_hours_end, digest_mode,
                     created_at_utc, updated_at_utc)
                VALUES
                    (@Id, @TenantId, @EventId, @EventLabel, @EventDescription, @EnabledChannels,
                     @QuietHoursEnabled, @QuietHoursStart, @QuietHoursEnd, @DigestMode,
                     @UpdatedAtUtc, @UpdatedAtUtc)
                ON CONFLICT (tenant_id, event_id) DO UPDATE
                SET event_label = EXCLUDED.event_label,
                    event_description = EXCLUDED.event_description,
                    enabled_channels = EXCLUDED.enabled_channels,
                    quiet_hours_enabled = EXCLUDED.quiet_hours_enabled,
                    quiet_hours_start = EXCLUDED.quiet_hours_start,
                    quiet_hours_end = EXCLUDED.quiet_hours_end,
                    digest_mode = EXCLUDED.digest_mode,
                    updated_at_utc = EXCLUDED.updated_at_utc
                """,
                new
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    item.EventId,
                    item.EventLabel,
                    item.EventDescription,
                    EnabledChannels = item.EnabledChannels.ToArray(),
                    QuietHoursEnabled = quietHours.Enabled,
                    QuietHoursStart = quietHours.Start,
                    QuietHoursEnd = quietHours.End,
                    DigestMode = digestMode,
                    UpdatedAtUtc = updatedAtUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));
        }

        await InsertPreferenceAuditAsync(
            db,
            transaction,
            tenantId,
            items,
            quietHours,
            digestMode,
            updated,
            updatedAtUtc,
            auditReason,
            actorId,
            correlationId,
            cancellationToken);

        transaction.Commit();
        return updated;
    }

    /// <inheritdoc />
    public async Task<TenantNotificationTestProbeResponse> RegisterTestProbeAsync(
        Guid tenantId,
        TenantNotificationTestProbeResponse probe,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        await OpenConnectionAsync(db, cancellationToken);
        using var transaction = db.BeginTransaction();

        await db.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO notification.tenant_notification_test_probes
                (id, tenant_id, event_id, event_label, channels, digest_mode, quiet_hours_enabled,
                 status, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, @EventId, @EventLabel, @Channels, @DigestMode, @QuietHoursEnabled,
                 @Status, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            new
            {
                probe.Id,
                TenantId = tenantId,
                probe.EventId,
                probe.EventLabel,
                Channels = probe.Channels.ToArray(),
                probe.DigestMode,
                probe.QuietHoursEnabled,
                probe.Status,
                AuditReason = auditReason,
                ActorId = actorId,
                CorrelationId = correlationId,
                CreatedAtUtc = probe.CreatedAtUtc.UtcDateTime
            },
            transaction,
            cancellationToken: cancellationToken));

        if (probe.Channels.Contains("in-app", StringComparer.OrdinalIgnoreCase))
        {
            // Kênh in-app materialize ngay vào inbox; mọi channel vẫn có outbox row provider-free để worker slice sau xử lý.
            await db.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO notification.tenant_notifications
                    (id, tenant_id, title, message, type, tone, icon, created_at_utc, updated_at_utc)
                VALUES
                    (@Id, @TenantId, @Title, @Message, 'alert', 'info', 'bell', @CreatedAtUtc, @CreatedAtUtc)
                """,
                new
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Title = $"Test notification: {probe.EventLabel}",
                    Message = $"Provider-free test probe queued for {probe.Channels.Count} channel(s).",
                    CreatedAtUtc = probe.CreatedAtUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));
        }

        await InsertDeliveryOutboxAsync(
            db,
            transaction,
            tenantId,
            probe,
            actorId,
            correlationId,
            cancellationToken);

        await db.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO notification.tenant_notification_test_probe_audit_logs
                (id, tenant_id, probe_id, payload_json, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, @ProbeId, CAST(@PayloadJson AS jsonb), @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            new
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProbeId = probe.Id,
                PayloadJson = JsonSerializer.Serialize(new
                {
                    probe.EventId,
                    probe.Channels,
                    probe.DigestMode,
                    probe.QuietHoursEnabled,
                    probe.Status
                }),
                AuditReason = auditReason,
                ActorId = actorId,
                CorrelationId = correlationId,
                CreatedAtUtc = probe.CreatedAtUtc.UtcDateTime
            },
            transaction,
            cancellationToken: cancellationToken));

        transaction.Commit();
        return probe;
    }

    /// <inheritdoc />
    public async Task<TenantNotificationTestProbeQueryResult> ListTestProbesAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var command = new CommandDefinition(
            """
            SELECT id AS Id,
                   tenant_id AS TenantId,
                   event_id AS EventId,
                   event_label AS EventLabel,
                   channels AS Channels,
                   digest_mode AS DigestMode,
                   quiet_hours_enabled AS QuietHoursEnabled,
                   status AS Status,
                   created_at_utc AS CreatedAtUtc,
                   'read-model' AS Source
            FROM notification.tenant_notification_test_probes
            WHERE tenant_id = @TenantId
            ORDER BY created_at_utc DESC
            LIMIT @Limit;

            SELECT count(*)
            FROM notification.tenant_notification_test_probes
            WHERE tenant_id = @TenantId;
            """,
            new { TenantId = tenantId, Limit = limit },
            cancellationToken: cancellationToken);

        using var grid = await db.QueryMultipleAsync(command);
        var rows = (await grid.ReadAsync<TenantNotificationTestProbeRow>()).AsList();
        var total = await grid.ReadSingleAsync<int>();
        var items = rows
            .Select(row => new TenantNotificationTestProbeResponse(
                row.Id,
                row.TenantId,
                row.EventId,
                row.EventLabel,
                row.Channels,
                row.DigestMode,
                row.QuietHoursEnabled,
                row.Status,
                ToUtcOffset(row.CreatedAtUtc),
                row.Source))
            .ToArray();

        return new TenantNotificationTestProbeQueryResult(items, total);
    }

    /// <inheritdoc />
    public async Task<TenantNotificationDeliveryOutboxQueryResult> ListDeliveryOutboxAsync(
        Guid tenantId,
        int limit,
        string? status,
        string? channel,
        string? digestMode,
        string? createdWindow,
        string? eventId,
        string? quietHoursState,
        string? sourceType,
        Guid? sourceId,
        string? deliveryCorrelationId,
        string? deliveryActorId,
        string? lastErrorState,
        string? claimState,
        string? completionState,
        string? providerReferenceState,
        string? retryState,
        string? cancelState,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var command = new CommandDefinition(
            $"""
            SELECT {DeliveryOutboxSelectColumns}
            FROM notification.tenant_notification_delivery_outbox
            WHERE tenant_id = @TenantId
                AND (@Status IS NULL OR status = @Status)
                AND (@Channel IS NULL OR channel = @Channel)
                AND (@DigestMode IS NULL OR digest_mode = @DigestMode)
                AND (@EventId IS NULL OR event_id = @EventId)
                AND (@SourceType IS NULL OR source_type = @SourceType)
                AND (@SourceId IS NULL OR source_id = @SourceId)
                AND (@DeliveryCorrelationId IS NULL OR correlation_id = @DeliveryCorrelationId)
                AND (@DeliveryActorId IS NULL OR actor_id = @DeliveryActorId)
                AND (
                    @LastErrorState IS NULL
                    OR (@LastErrorState = 'present' AND last_error IS NOT NULL AND btrim(last_error) <> '')
                    OR (@LastErrorState = 'absent' AND (last_error IS NULL OR btrim(last_error) = ''))
                )
                AND (
                    @ClaimState IS NULL
                    OR (@ClaimState = 'claimed' AND claimed_at_utc IS NOT NULL)
                    OR (@ClaimState = 'unclaimed' AND claimed_at_utc IS NULL)
                )
                AND (
                    @CompletionState IS NULL
                    OR (@CompletionState = 'completed' AND completed_at_utc IS NOT NULL)
                    OR (@CompletionState = 'open' AND completed_at_utc IS NULL)
                )
                AND (
                    @ProviderReferenceState IS NULL
                    OR (@ProviderReferenceState = 'present' AND provider_payload_json ? 'providerReference')
                    OR (@ProviderReferenceState = 'absent' AND NOT (provider_payload_json ? 'providerReference'))
                )
                AND (
                    @RetryState IS NULL
                    OR (@RetryState = 'present' AND provider_payload_json ? 'retryRequestedAtUtc')
                    OR (@RetryState = 'absent' AND NOT (provider_payload_json ? 'retryRequestedAtUtc'))
                )
                AND (
                    @CancelState IS NULL
                    OR (@CancelState = 'present' AND provider_payload_json ? 'cancelRequestedAtUtc')
                    OR (@CancelState = 'absent' AND NOT (provider_payload_json ? 'cancelRequestedAtUtc'))
                )
                AND (
                    @QuietHoursState IS NULL
                    OR (@QuietHoursState = 'enabled' AND quiet_hours_enabled = true)
                    OR (@QuietHoursState = 'disabled' AND quiet_hours_enabled = false)
                )
                AND (
                    @CreatedWindow IS NULL
                    OR (@CreatedWindow = 'last-30-days' AND created_at_utc >= now() - interval '30 days')
                    OR (@CreatedWindow = 'days-31-90' AND created_at_utc < now() - interval '30 days' AND created_at_utc >= now() - interval '90 days')
                    OR (@CreatedWindow = 'older-than-90-days' AND created_at_utc < now() - interval '90 days')
                )
            ORDER BY created_at_utc DESC
            LIMIT @Limit;

            SELECT count(*)
            FROM notification.tenant_notification_delivery_outbox
            WHERE tenant_id = @TenantId
                AND (@Status IS NULL OR status = @Status)
                AND (@Channel IS NULL OR channel = @Channel)
                AND (@DigestMode IS NULL OR digest_mode = @DigestMode)
                AND (@EventId IS NULL OR event_id = @EventId)
                AND (@SourceType IS NULL OR source_type = @SourceType)
                AND (@SourceId IS NULL OR source_id = @SourceId)
                AND (@DeliveryCorrelationId IS NULL OR correlation_id = @DeliveryCorrelationId)
                AND (@DeliveryActorId IS NULL OR actor_id = @DeliveryActorId)
                AND (
                    @LastErrorState IS NULL
                    OR (@LastErrorState = 'present' AND last_error IS NOT NULL AND btrim(last_error) <> '')
                    OR (@LastErrorState = 'absent' AND (last_error IS NULL OR btrim(last_error) = ''))
                )
                AND (
                    @ClaimState IS NULL
                    OR (@ClaimState = 'claimed' AND claimed_at_utc IS NOT NULL)
                    OR (@ClaimState = 'unclaimed' AND claimed_at_utc IS NULL)
                )
                AND (
                    @CompletionState IS NULL
                    OR (@CompletionState = 'completed' AND completed_at_utc IS NOT NULL)
                    OR (@CompletionState = 'open' AND completed_at_utc IS NULL)
                )
                AND (
                    @ProviderReferenceState IS NULL
                    OR (@ProviderReferenceState = 'present' AND provider_payload_json ? 'providerReference')
                    OR (@ProviderReferenceState = 'absent' AND NOT (provider_payload_json ? 'providerReference'))
                )
                AND (
                    @RetryState IS NULL
                    OR (@RetryState = 'present' AND provider_payload_json ? 'retryRequestedAtUtc')
                    OR (@RetryState = 'absent' AND NOT (provider_payload_json ? 'retryRequestedAtUtc'))
                )
                AND (
                    @CancelState IS NULL
                    OR (@CancelState = 'present' AND provider_payload_json ? 'cancelRequestedAtUtc')
                    OR (@CancelState = 'absent' AND NOT (provider_payload_json ? 'cancelRequestedAtUtc'))
                )
                AND (
                    @QuietHoursState IS NULL
                    OR (@QuietHoursState = 'enabled' AND quiet_hours_enabled = true)
                    OR (@QuietHoursState = 'disabled' AND quiet_hours_enabled = false)
                )
                AND (
                    @CreatedWindow IS NULL
                    OR (@CreatedWindow = 'last-30-days' AND created_at_utc >= now() - interval '30 days')
                    OR (@CreatedWindow = 'days-31-90' AND created_at_utc < now() - interval '30 days' AND created_at_utc >= now() - interval '90 days')
                    OR (@CreatedWindow = 'older-than-90-days' AND created_at_utc < now() - interval '90 days')
                );
            """,
            new { TenantId = tenantId, Limit = limit, Status = status, Channel = channel, DigestMode = digestMode, CreatedWindow = createdWindow, EventId = eventId, QuietHoursState = quietHoursState, SourceType = sourceType, SourceId = sourceId, DeliveryCorrelationId = deliveryCorrelationId, DeliveryActorId = deliveryActorId, LastErrorState = lastErrorState, ClaimState = claimState, CompletionState = completionState, ProviderReferenceState = providerReferenceState, RetryState = retryState, CancelState = cancelState },
            cancellationToken: cancellationToken);

        using var grid = await db.QueryMultipleAsync(command);
        var rows = (await grid.ReadAsync<TenantNotificationDeliveryOutboxRow>()).AsList();
        var total = await grid.ReadSingleAsync<int>();
        var items = rows.Select(row => row.ToItem()).ToArray();
        return new TenantNotificationDeliveryOutboxQueryResult(items, total);
    }

    /// <inheritdoc />
    public async Task<TenantNotificationDeliveryOutboxSummaryResponse> GetDeliveryOutboxSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleAsync<TenantNotificationDeliveryOutboxSummaryRow>(new CommandDefinition(
            """
            SELECT
                @TenantId AS TenantId,
                count(*)::int AS Total,
                count(*) FILTER (WHERE status = 'queued-provider-free')::int AS QueuedProviderFree,
                count(*) FILTER (WHERE status = 'claimed')::int AS Claimed,
                count(*) FILTER (WHERE status = 'failed')::int AS Failed,
                count(*) FILTER (WHERE status = 'sent')::int AS Sent,
                count(*) FILTER (WHERE status = 'cancelled')::int AS Cancelled,
                min(created_at_utc) FILTER (WHERE status = 'queued-provider-free') AS OldestQueuedAtUtc,
                max(completed_at_utc) FILTER (WHERE status = 'failed') AS LastFailedAtUtc,
                'read-model' AS Source
            FROM notification.tenant_notification_delivery_outbox
            WHERE tenant_id = @TenantId
            """,
            new { TenantId = tenantId },
            cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantNotificationDeliveryOutboxItem?> GetDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantNotificationDeliveryOutboxRow>(new CommandDefinition(
            $"""
            SELECT {DeliveryOutboxSelectColumns}
            FROM notification.tenant_notification_delivery_outbox
            WHERE tenant_id = @TenantId
              AND id = @OutboxId
            LIMIT 1
            """,
            new { TenantId = tenantId, OutboxId = outboxId },
            cancellationToken: cancellationToken));

        return row?.ToItem();
    }

    /// <inheritdoc />
    public async Task<TenantNotificationDeliveryOutboxDetailResponse?> GetDeliveryOutboxDetailAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantNotificationDeliveryOutboxDetailRow>(new CommandDefinition(
            $"""
            SELECT {DeliveryOutboxDetailSelectColumns}
            FROM notification.tenant_notification_delivery_outbox
            WHERE tenant_id = @TenantId
              AND id = @OutboxId
            LIMIT 1
            """,
            new { TenantId = tenantId, OutboxId = outboxId },
            cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    /// <inheritdoc />
    public async Task<TenantNotificationDeliveryOutboxItem?> RetryDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantNotificationDeliveryOutboxRow>(new CommandDefinition(
            $"""
            UPDATE notification.tenant_notification_delivery_outbox
            SET status = 'queued-provider-free',
                claimed_at_utc = null,
                completed_at_utc = null,
                last_error = null,
                provider_payload_json = provider_payload_json || jsonb_build_object(
                    'retryRequestedBy', @RequestedBy,
                    'retryReason', @Reason,
                    'retryRequestedAtUtc', now()
                )
            WHERE tenant_id = @TenantId
              AND id = @OutboxId
              AND status = 'failed'
            RETURNING {DeliveryOutboxSelectColumns}
            """,
            new { TenantId = tenantId, OutboxId = outboxId, RequestedBy = requestedBy, Reason = reason },
            cancellationToken: cancellationToken));

        return row?.ToItem();
    }

    /// <inheritdoc />
    public async Task<TenantNotificationDeliveryOutboxItem?> CancelDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<TenantNotificationDeliveryOutboxRow>(new CommandDefinition(
            $"""
            UPDATE notification.tenant_notification_delivery_outbox
            SET status = 'cancelled',
                claimed_at_utc = null,
                completed_at_utc = now(),
                last_error = null,
                provider_payload_json = provider_payload_json || jsonb_build_object(
                    'cancelRequestedBy', @RequestedBy,
                    'cancelReason', @Reason,
                    'cancelRequestedAtUtc', now()
                )
            WHERE tenant_id = @TenantId
              AND id = @OutboxId
              AND status in ('queued-provider-free', 'failed')
            RETURNING {DeliveryOutboxSelectColumns}
            """,
            new { TenantId = tenantId, OutboxId = outboxId, RequestedBy = requestedBy, Reason = reason },
            cancellationToken: cancellationToken));

        return row?.ToItem();
    }

    private static async Task OpenConnectionAsync(IDbConnection db, CancellationToken cancellationToken)
    {
        if (db.State == ConnectionState.Open)
        {
            return;
        }

        if (db is NpgsqlConnection npgsqlConnection)
        {
            await npgsqlConnection.OpenAsync(cancellationToken);
            return;
        }

        db.Open();
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
        => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static DateTimeOffset? ToUtcOffset(DateTime? value)
        => value is null ? null : ToUtcOffset(value.Value);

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

    private static Task InsertPreferenceAuditAsync(
        IDbConnection db,
        IDbTransaction transaction,
        Guid tenantId,
        IReadOnlyList<TenantNotificationPreferenceItem> items,
        TenantNotificationQuietHoursPreference quietHours,
        string digestMode,
        int updated,
        DateTimeOffset updatedAtUtc,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var preferencesJson = JsonSerializer.Serialize(new
        {
            items = items.Select(item => new
            {
                item.EventId,
                item.EnabledChannels
            }),
            quietHours,
            digestMode
        });

        return db.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO notification.tenant_notification_preference_audit_logs
                (id, tenant_id, preferences_json, updated_count, audit_reason, actor_id, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, CAST(@PreferencesJson AS jsonb), @UpdatedCount, @AuditReason, @ActorId, @CorrelationId, @CreatedAtUtc)
            """,
            new
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PreferencesJson = preferencesJson,
                UpdatedCount = updated,
                AuditReason = auditReason,
                ActorId = actorId,
                CorrelationId = correlationId,
                CreatedAtUtc = updatedAtUtc.UtcDateTime
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertDeliveryOutboxAsync(
        IDbConnection db,
        IDbTransaction transaction,
        Guid tenantId,
        TenantNotificationTestProbeResponse probe,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        foreach (var channel in probe.Channels)
        {
            var payloadJson = JsonSerializer.Serialize(new
            {
                probe.EventId,
                probe.EventLabel,
                channel,
                probe.DigestMode,
                probe.QuietHoursEnabled,
                title = $"Test notification: {probe.EventLabel}",
                message = $"Provider-free test probe queued for {channel}.",
                source = "test-probe"
            });

            await db.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO notification.tenant_notification_delivery_outbox
                    (id, tenant_id, source_type, source_id, event_id, event_label, channel,
                     digest_mode, quiet_hours_enabled, provider_payload_json, status,
                     actor_id, correlation_id, created_at_utc)
                VALUES
                    (@Id, @TenantId, 'test-probe', @SourceId, @EventId, @EventLabel, @Channel,
                     @DigestMode, @QuietHoursEnabled, CAST(@ProviderPayloadJson AS jsonb), 'queued-provider-free',
                     @ActorId, @CorrelationId, @CreatedAtUtc)
                ON CONFLICT (tenant_id, source_type, source_id, channel) DO NOTHING
                """,
                new
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    SourceId = probe.Id,
                    probe.EventId,
                    probe.EventLabel,
                    Channel = channel,
                    probe.DigestMode,
                    probe.QuietHoursEnabled,
                    ProviderPayloadJson = payloadJson,
                    ActorId = actorId,
                    CorrelationId = correlationId,
                    CreatedAtUtc = probe.CreatedAtUtc.UtcDateTime
                },
                transaction,
                cancellationToken: cancellationToken));
        }
    }

    private sealed class TenantNotificationPreferenceRow
    {
        public string EventId { get; init; } = string.Empty;

        public string EventLabel { get; init; } = string.Empty;

        public string EventDescription { get; init; } = string.Empty;

        public string[] EnabledChannels { get; init; } = [];

        public bool QuietHoursEnabled { get; init; }

        public string QuietHoursStart { get; init; } = "22:00";

        public string QuietHoursEnd { get; init; } = "07:00";

        public string DigestMode { get; init; } = "realtime";
    }

    private sealed class TenantNotificationInboxRow
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public string Title { get; init; } = string.Empty;

        public string Message { get; init; } = string.Empty;

        public string Type { get; init; } = string.Empty;

        public string Tone { get; init; } = string.Empty;

        public string Icon { get; init; } = string.Empty;

        public bool IsRead { get; init; }

        public DateTime CreatedAtUtc { get; init; }

        public DateTime? ReadAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public TenantNotificationInboxItem ToItem() => new(
            Id,
            TenantId,
            Title,
            Message,
            Type,
            Tone,
            Icon,
            IsRead,
            ToUtcOffset(CreatedAtUtc),
            ToUtcOffset(ReadAtUtc),
            Source);
    }

    private sealed class TenantNotificationDeliveryOutboxRow
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public string SourceType { get; init; } = string.Empty;

        public Guid SourceId { get; init; }

        public string EventId { get; init; } = string.Empty;

        public string EventLabel { get; init; } = string.Empty;

        public string Channel { get; init; } = string.Empty;

        public string DigestMode { get; init; } = string.Empty;

        public bool QuietHoursEnabled { get; init; }

        public string Status { get; init; } = string.Empty;

        public DateTime CreatedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public TenantNotificationDeliveryOutboxItem ToItem() => new(
            Id,
            TenantId,
            SourceType,
            SourceId,
            EventId,
            EventLabel,
            Channel,
            DigestMode,
            QuietHoursEnabled,
            Status,
            ToUtcOffset(CreatedAtUtc),
            Source);
    }

    private sealed class TenantNotificationDeliveryOutboxDetailRow
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public string SourceType { get; init; } = string.Empty;

        public Guid SourceId { get; init; }

        public string EventId { get; init; } = string.Empty;

        public string EventLabel { get; init; } = string.Empty;

        public string Channel { get; init; } = string.Empty;

        public string DigestMode { get; init; } = string.Empty;

        public bool QuietHoursEnabled { get; init; }

        public string Status { get; init; } = string.Empty;

        public DateTime CreatedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public string ProviderPayloadJson { get; init; } = "{}";

        public TenantNotificationDeliveryOutboxDetailResponse ToResponse() => new(
            Id,
            TenantId,
            SourceType,
            SourceId,
            EventId,
            EventLabel,
            Channel,
            DigestMode,
            QuietHoursEnabled,
            Status,
            ToUtcOffset(CreatedAtUtc),
            Source,
            ProviderPayloadJson);
    }

    private sealed class TenantNotificationDeliveryOutboxSummaryRow
    {
        public Guid TenantId { get; init; }

        public int Total { get; init; }

        public int QueuedProviderFree { get; init; }

        public int Claimed { get; init; }

        public int Failed { get; init; }

        public int Sent { get; init; }

        public int Cancelled { get; init; }

        public DateTime? OldestQueuedAtUtc { get; init; }

        public DateTime? LastFailedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public TenantNotificationDeliveryOutboxSummaryResponse ToResponse() => new(
            TenantId,
            Total,
            QueuedProviderFree,
            Claimed,
            Failed,
            Sent,
            Cancelled,
            ToUtcOffset(OldestQueuedAtUtc),
            ToUtcOffset(LastFailedAtUtc),
            Source);
    }

    private sealed class TenantNotificationTestProbeRow
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public string EventId { get; init; } = string.Empty;

        public string EventLabel { get; init; } = string.Empty;

        public string[] Channels { get; init; } = [];

        public string DigestMode { get; init; } = "realtime";

        public bool QuietHoursEnabled { get; init; }

        public string Status { get; init; } = "queued-provider-free";

        public DateTime CreatedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";
    }
}
