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

    private readonly string _connectionString;

    /// <summary>
    /// Tạo repository với connection string ReportDb đã validate ở DI.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Report Service.</param>
    public DapperReportExportRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public async Task<ReportExportResponse> RegisterExportRequestAsync(
        ReportExportResponse request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        await using var db = CreateConnection();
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
        await using var db = CreateConnection();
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
        var items = (await grid.ReadAsync<ReportExportResponse>()).AsList();
        var total = await grid.ReadSingleAsync<int>();
        return new ReportExportQueryResult(items, total);
    }

    /// <inheritdoc />
    public async Task<ReportExportResponse?> GetExportRequestAsync(
        Guid tenantId,
        Guid exportRequestId,
        CancellationToken cancellationToken)
    {
        await using var db = CreateConnection();
        return await db.QuerySingleOrDefaultAsync<ReportExportResponse>(new CommandDefinition(
            $"""
            SELECT {SelectColumns}
            FROM report.report_export_requests
            WHERE tenant_id = @TenantId
              AND id = @ExportRequestId
            LIMIT 1
            """,
            new { TenantId = tenantId, ExportRequestId = exportRequestId },
            cancellationToken: cancellationToken));
    }

    private NpgsqlConnection CreateConnection() => new(_connectionString);
}
