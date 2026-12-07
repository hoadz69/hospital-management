using System.Data;
using ClinicSaaS.Contracts.Reports;
using Dapper;
using Npgsql;
using ReportService.Application.Reports;

namespace ReportService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository cho report export request tenant-scoped.
/// </summary>
public sealed class DapperReportExportRepository : IReportExportRepository
{
    private const string SelectColumns = """
        id AS Id,
        tenant_id AS TenantId,
        report_key AS ReportKey,
        range_key AS RangeKey,
        format AS Format,
        file_name AS FileName,
        metric_count AS MetricCount,
        status AS Status,
        requested_by AS RequestedBy,
        audit_reason AS AuditReason,
        created_at_utc AS CreatedAtUtc,
        'read-model' AS Source
        """;

    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Tạo repository với connection string ReportDb đã validate ở DI.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Report Service.</param>
    public DapperReportExportRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperReportExportRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<ReportExportResponse> RegisterExportRequestAsync(
        ReportExportResponse request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        await db.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO report.report_export_requests
                (id, tenant_id, report_key, range_key, format, file_name, metric_count,
                 status, requested_by, audit_reason, correlation_id, created_at_utc)
            VALUES
                (@Id, @TenantId, @ReportKey, @RangeKey, @Format, @FileName, @MetricCount,
                 @Status, @RequestedBy, @AuditReason, @CorrelationId, @CreatedAtUtc)
            """,
            new
            {
                request.Id,
                request.TenantId,
                request.ReportKey,
                request.RangeKey,
                request.Format,
                request.FileName,
                request.MetricCount,
                request.Status,
                request.RequestedBy,
                request.AuditReason,
                CorrelationId = correlationId,
                CreatedAtUtc = request.CreatedAtUtc.UtcDateTime
            },
            cancellationToken: cancellationToken));

        return request;
    }

    /// <inheritdoc />
    public async Task<ReportExportQueryResult> ListExportRequestsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var command = new CommandDefinition(
            $"""
            SELECT {SelectColumns}
            FROM report.report_export_requests
            WHERE tenant_id = @TenantId
            ORDER BY created_at_utc DESC
            LIMIT @Limit;

            SELECT count(*)
            FROM report.report_export_requests
            WHERE tenant_id = @TenantId;
            """,
            new { TenantId = tenantId, Limit = limit },
            cancellationToken: cancellationToken);

        using var grid = await db.QueryMultipleAsync(command);
        var rows = (await grid.ReadAsync<ReportExportRow>()).AsList();
        var total = await grid.ReadSingleAsync<int>();
        var items = rows.Select(row => row.ToResponse()).ToArray();
        return new ReportExportQueryResult(items, total);
    }

    /// <inheritdoc />
    public async Task<ReportExportResponse?> GetExportRequestAsync(
        Guid tenantId,
        Guid exportRequestId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        var row = await db.QuerySingleOrDefaultAsync<ReportExportRow>(new CommandDefinition(
            $"""
            SELECT {SelectColumns}
            FROM report.report_export_requests
            WHERE tenant_id = @TenantId
              AND id = @ExportRequestId
            LIMIT 1
            """,
            new { TenantId = tenantId, ExportRequestId = exportRequestId },
            cancellationToken: cancellationToken));

        return row?.ToResponse();
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
        => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private sealed class ReportExportRow
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public string ReportKey { get; init; } = string.Empty;

        public string RangeKey { get; init; } = string.Empty;

        public string Format { get; init; } = string.Empty;

        public string FileName { get; init; } = string.Empty;

        public int MetricCount { get; init; }

        public string Status { get; init; } = string.Empty;

        public string? RequestedBy { get; init; }

        public string AuditReason { get; init; } = string.Empty;

        public DateTime CreatedAtUtc { get; init; }

        public string Source { get; init; } = "read-model";

        public ReportExportResponse ToResponse() => new(
            Id,
            TenantId,
            ReportKey,
            RangeKey,
            Format,
            FileName,
            MetricCount,
            Status,
            RequestedBy,
            AuditReason,
            ToUtcOffset(CreatedAtUtc),
            Source);
    }
}
