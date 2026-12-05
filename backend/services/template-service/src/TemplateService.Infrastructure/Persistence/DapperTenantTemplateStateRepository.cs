using System.Data;
using ClinicSaaS.Contracts.Templates;
using Dapper;
using Npgsql;
using TemplateService.Application.Templates;

namespace TemplateService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql lưu trạng thái template active theo tenant.
/// </summary>
public sealed class DapperTenantTemplateStateRepository : ITenantTemplateStateRepository
{
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository bằng connection string PostgreSQL của Template Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL đã validate ở startup.</param>
    public DapperTenantTemplateStateRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperTenantTemplateStateRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<TemplateApplyResponse> UpsertActiveTemplateAsync(
        Guid tenantId,
        string templateKey,
        string mode,
        string? appliedBy,
        string? reason,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        await OpenAsync(db, cancellationToken);

        var appliedAtUtc = DateTimeOffset.UtcNow;
        const string sql = """
            insert into template.active_tenant_templates (
                tenant_id,
                template_key,
                mode,
                applied_by,
                reason,
                applied_at_utc,
                created_at_utc,
                updated_at_utc)
            values (
                @TenantId,
                @TemplateKey,
                @Mode,
                @AppliedBy,
                @Reason,
                @AppliedAtUtc,
                @AppliedAtUtc,
                @AppliedAtUtc)
            on conflict (tenant_id) do update
            set
                template_key = excluded.template_key,
                mode = excluded.mode,
                applied_by = excluded.applied_by,
                reason = excluded.reason,
                applied_at_utc = excluded.applied_at_utc,
                updated_at_utc = excluded.updated_at_utc
            returning
                tenant_id as TenantId,
                template_key as TemplateKey,
                mode as Mode,
                applied_at_utc as AppliedAtUtc,
                applied_by as AppliedBy
            """;

        var row = await db.QuerySingleAsync<TemplateApplyRow>(
            new CommandDefinition(
                sql,
                new
                {
                    TenantId = tenantId,
                    TemplateKey = templateKey,
                    Mode = mode,
                    AppliedBy = appliedBy,
                    Reason = reason,
                    AppliedAtUtc = appliedAtUtc
                },
                cancellationToken: cancellationToken));

        return new TemplateApplyResponse(
            row.TenantId,
            row.TemplateKey,
            row.Mode,
            ToUtcOffset(row.AppliedAtUtc),
            row.AppliedBy,
            "applied");
    }

    /// <inheritdoc />
    public async Task<ActiveTemplateResponse?> GetActiveTemplateAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        await OpenAsync(db, cancellationToken);

        const string sql = """
            select
                tenant_id as TenantId,
                template_key as TemplateKey,
                mode as Mode,
                applied_at_utc as AppliedAtUtc
            from template.active_tenant_templates
            where tenant_id = @TenantId
            """;

        var row = await db.QuerySingleOrDefaultAsync<ActiveTemplateRow>(
            new CommandDefinition(sql, new { TenantId = tenantId }, cancellationToken: cancellationToken));

        return row is null
            ? null
            : new ActiveTemplateResponse(
                row.TenantId,
                row.TemplateKey,
                row.Mode,
                ToUtcOffset(row.AppliedAtUtc));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, int>> GetActiveTemplateCountsByKeyAsync(
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        await OpenAsync(db, cancellationToken);

        const string sql = """
            select
                template_key as TemplateKey,
                count(*)::int as ActiveTenantCount
            from template.active_tenant_templates
            group by template_key
            """;

        var rows = await db.QueryAsync<TemplateCountRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.TemplateKey))
            {
                continue;
            }

            counts[row.TemplateKey] = counts.TryGetValue(row.TemplateKey, out var existing)
                ? existing + row.ActiveTenantCount
                : row.ActiveTenantCount;
        }

        return counts;
    }

    private static async Task OpenAsync(IDbConnection db, CancellationToken cancellationToken)
    {
        if (db is NpgsqlConnection npgsqlConnection)
        {
            await npgsqlConnection.OpenAsync(cancellationToken);
            return;
        }

        db.Open();
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTimeOffset(utcValue);
    }

    private sealed record TemplateApplyRow(
        Guid TenantId,
        string TemplateKey,
        string Mode,
        DateTime AppliedAtUtc,
        string? AppliedBy);

    private sealed record ActiveTemplateRow(
        Guid TenantId,
        string TemplateKey,
        string Mode,
        DateTime AppliedAtUtc);

    private sealed record TemplateCountRow(
        string TemplateKey,
        int ActiveTenantCount);
}
