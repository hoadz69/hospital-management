using System.Data;
using ClinicSaaS.Contracts.Tenancy;
using Dapper;
using Npgsql;
using TenantService.Application.Operations;

namespace TenantService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql truy vấn và ghi nhật ký kiểm toán trực tiếp trên bảng <c>platform.platform_audit_logs</c>.
/// </summary>
public sealed class DapperOwnerAuditLogRepository : IOwnerAuditLogRepository
{
    private const string SourceTag = "tenant-service-db";
    private const string DefaultSettingsKey = "default";

    private readonly IPostgreSqlConnectionFactory _connectionFactory;

    /// <summary>
    /// Khởi tạo repository audit log với PostgreSQL connection factory.
    /// </summary>
    /// <param name="connectionFactory">Factory tạo kết nối PostgreSQL đã mở.</param>
    public DapperOwnerAuditLogRepository(IPostgreSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <inheritdoc />
    public async Task<OwnerAuditLogListResponse> ListAsync(
        OwnerAuditLogQuery query,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var maskPii = await ReadMaskPiiSettingAsync(connection, transaction: null, cancellationToken);

        var filterParameters = new DynamicParameters();

        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.Severity))
        {
            filters.Add("severity = @Severity");
            filterParameters.Add("Severity", query.Severity, DbType.String);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            filters.Add("action = @Action");
            filterParameters.Add("Action", query.Action, DbType.String);
        }

        if (!string.IsNullOrWhiteSpace(query.Tenant))
        {
            filters.Add("(coalesce(tenant_id::text, '') ilike @TenantFilter or tenant_slug ilike @TenantFilter or tenant_name ilike @TenantFilter)");
            filterParameters.Add("TenantFilter", $"%{query.Tenant}%", DbType.String);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            filters.Add("(tenant_slug ilike @Search or tenant_name ilike @Search or actor ilike @Search or coalesce(correlation_id, '') ilike @Search or summary ilike @Search or action_label ilike @Search)");
            filterParameters.Add("Search", $"%{query.Search}%", DbType.String);
        }

        var whereClause = filters.Count == 0
            ? string.Empty
            : $"where {string.Join(" and ", filters)}";

        var summarySql = $"""
            select
                count(*)::int as total,
                count(*) filter (where severity = 'critical')::int as critical_count,
                count(*) filter (
                    where action ilike '%pii%'
                       or action ilike '%invite%'
                       or action ilike '%patient%'
                       or action ilike '%customer%'
                       or sanitized_payload_json ?| array[
                            'email',
                            'invite_email',
                            'inviteEmail',
                            'contactEmail',
                            'contact_email',
                            'nationalId',
                            'national_id',
                            'cardNumber',
                            'card_number',
                            'cccd',
                            'phoneNumber',
                            'phone_number'
                       ]
                )::int as pii_access_count
            from platform.platform_audit_logs
            {whereClause};
            """;

        var totals = await connection.QuerySingleAsync<AuditLogTotalsRow>(new CommandDefinition(
            summarySql,
            filterParameters,
            cancellationToken: cancellationToken));

        var itemParameters = new DynamicParameters(filterParameters);
        itemParameters.Add("Limit", query.Limit, DbType.Int32);
        itemParameters.Add("Offset", query.Offset, DbType.Int32);

        var itemsSql = $"""
            select
                id::text as id,
                occurred_at_utc,
                action,
                action_label,
                severity,
                tenant_id::text as tenant_id,
                tenant_slug,
                tenant_name,
                actor,
                actor_role,
                correlation_id,
                retention_policy,
                summary,
                sanitized_payload_json::text as sanitized_payload_json
            from platform.platform_audit_logs
            {whereClause}
            order by occurred_at_utc desc, created_at_utc desc
            limit @Limit offset @Offset;
            """;

        var rows = (await connection.QueryAsync<AuditLogRow>(new CommandDefinition(
            itemsSql,
            itemParameters,
            cancellationToken: cancellationToken))).ToArray();

        var items = rows.Select(row => new OwnerAuditLogEntryResponse(
            row.Id,
            row.OccurredAtUtc,
            row.Action,
            row.ActionLabel,
            row.Severity,
            row.TenantId,
            row.TenantSlug,
            row.TenantName,
            row.Actor,
            row.ActorRole,
            row.CorrelationId,
            row.RetentionPolicy,
            row.Summary,
            AuditPayloadSanitizer.SanitizeJson(row.SanitizedPayloadJson, maskPii))).ToArray();

        return new OwnerAuditLogListResponse(
            items,
            totals.Total,
            query.Limit,
            query.Offset,
            totals.CriticalCount,
            totals.PiiAccessCount,
            SourceTag);
    }

    /// <inheritdoc />
    public async Task RecordAsync(OwnerAuditLogWriteModel entry, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var maskPii = await ReadMaskPiiSettingAsync(connection, transaction: null, cancellationToken);
        await InsertAuditLogAsync(
            connection,
            transaction: null,
            entry,
            DateTimeOffset.UtcNow,
            maskPii,
            cancellationToken);
    }

    internal static async Task<bool> ReadMaskPiiSettingAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        CancellationToken cancellationToken)
    {
        var configured = await connection.QuerySingleOrDefaultAsync<bool?>(new CommandDefinition(
            """
            select mask_pii_payload
            from platform.platform_settings
            where settings_key = @SettingsKey;
            """,
            new { SettingsKey = DefaultSettingsKey },
            transaction,
            cancellationToken: cancellationToken));

        return configured ?? true;
    }

    internal static Task InsertAuditLogAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        OwnerAuditLogWriteModel entry,
        DateTimeOffset occurredAtUtc,
        bool maskPii,
        CancellationToken cancellationToken)
    {
        var sanitizedJson = AuditPayloadSanitizer.SerializeSanitized(entry.Payload, maskPii);
        var parameters = new DynamicParameters();
        parameters.Add("Id", Guid.NewGuid(), DbType.Guid);
        parameters.Add("OccurredAtUtc", occurredAtUtc.ToUniversalTime(), DbType.DateTimeOffset);
        parameters.Add("Action", entry.Action, DbType.String);
        parameters.Add("ActionLabel", entry.ActionLabel, DbType.String);
        parameters.Add("Severity", entry.Severity, DbType.String);
        parameters.Add("TenantId", entry.TenantId, DbType.Guid);
        parameters.Add("TenantSlug", string.IsNullOrWhiteSpace(entry.TenantSlug) ? "platform" : entry.TenantSlug, DbType.String);
        parameters.Add("TenantName", string.IsNullOrWhiteSpace(entry.TenantName) ? "Platform" : entry.TenantName, DbType.String);
        parameters.Add("Actor", string.IsNullOrWhiteSpace(entry.Actor) ? OwnerPlatformSettingsHandler.DefaultFallbackActor : entry.Actor, DbType.String);
        parameters.Add("ActorRole", entry.ActorRole, DbType.String);
        parameters.Add("CorrelationId", entry.CorrelationId, DbType.String);
        parameters.Add("RetentionPolicy", entry.RetentionPolicy, DbType.String);
        parameters.Add("Summary", entry.Summary, DbType.String);
        parameters.Add("SanitizedPayloadJson", sanitizedJson, DbType.String);

        return connection.ExecuteAsync(new CommandDefinition(
            """
            insert into platform.platform_audit_logs (
                id,
                occurred_at_utc,
                action,
                action_label,
                severity,
                tenant_id,
                tenant_slug,
                tenant_name,
                actor,
                actor_role,
                correlation_id,
                retention_policy,
                summary,
                sanitized_payload_json,
                created_at_utc)
            values (
                @Id,
                @OccurredAtUtc,
                @Action,
                @ActionLabel,
                @Severity,
                @TenantId,
                @TenantSlug,
                @TenantName,
                @Actor,
                @ActorRole,
                @CorrelationId,
                @RetentionPolicy,
                @Summary,
                @SanitizedPayloadJson::jsonb,
                @OccurredAtUtc);
            """,
            parameters,
            transaction,
            cancellationToken: cancellationToken));
    }

    private sealed record AuditLogTotalsRow(
        int Total,
        int CriticalCount,
        int PiiAccessCount);

    private sealed record AuditLogRow(
        string Id,
        DateTimeOffset OccurredAtUtc,
        string Action,
        string ActionLabel,
        string Severity,
        string? TenantId,
        string TenantSlug,
        string TenantName,
        string Actor,
        string ActorRole,
        string? CorrelationId,
        string RetentionPolicy,
        string Summary,
        string? SanitizedPayloadJson);
}
