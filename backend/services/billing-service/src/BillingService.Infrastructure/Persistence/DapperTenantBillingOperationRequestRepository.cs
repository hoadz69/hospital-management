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
                    OperationId = Guid.NewGuid(),
                    operation.TenantId,
                    operation.OperationType,
                    operation.InvoiceId,
                    operation.TargetPlanCode,
                    operation.RequestedBy,
                    operation.Reason
                },
                cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<TenantBillingOperationResponse>> ListAsync(
        Guid tenantId,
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
                order by created_at_utc desc
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToList();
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
            var utcValue = CreatedAt.Kind == DateTimeKind.Utc
                ? CreatedAt
                : DateTime.SpecifyKind(CreatedAt, DateTimeKind.Utc);

            return new TenantBillingOperationResponse(
                OperationId,
                TenantId,
                OperationType,
                Status,
                InvoiceId,
                TargetPlanCode,
                RequestedBy,
                Reason,
                new DateTimeOffset(utcValue));
        }
    }
}
