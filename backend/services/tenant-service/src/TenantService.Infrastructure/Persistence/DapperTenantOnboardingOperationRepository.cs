using ClinicSaaS.Contracts.Tenancy;
using Dapper;
using TenantService.Application.Onboarding;

namespace TenantService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository ghi/doc operation-intent onboarding trong PostgreSQL schema platform.
/// </summary>
public sealed class DapperTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
{
    private readonly IPostgreSqlConnectionFactory _connectionFactory;

    /// <summary>
    /// Khoi tao repository voi connection factory cua Tenant Service.
    /// </summary>
    /// <param name="connectionFactory">Factory tao ket noi PostgreSQL da mo.</param>
    public DapperTenantOnboardingOperationRepository(IPostgreSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<TenantOnboardingOperationResponse> CreateAsync(
        TenantOnboardingOperationCreateModel operation,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleAsync<TenantOnboardingOperationRow>(
            new CommandDefinition(
                """
                insert into platform.tenant_onboarding_operation_requests (
                    id,
                    tenant_id,
                    operation_type,
                    status,
                    template_id,
                    logo_file_name,
                    custom_domain_name,
                    invite_email,
                    requested_by,
                    reason
                )
                values (
                    @OperationId,
                    @TenantId,
                    @OperationType,
                    'queued',
                    @TemplateId,
                    @LogoFileName,
                    @CustomDomainName,
                    @InviteEmail,
                    @RequestedBy,
                    @Reason
                )
                returning
                    id as OperationId,
                    tenant_id as TenantId,
                    operation_type as OperationType,
                    status as Status,
                    template_id as TemplateId,
                    logo_file_name as LogoFileName,
                    custom_domain_name as CustomDomainName,
                    invite_email as InviteEmail,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                """,
                new
                {
                    OperationId = Guid.NewGuid(),
                    operation.TenantId,
                    operation.OperationType,
                    operation.TemplateId,
                    operation.LogoFileName,
                    operation.CustomDomainName,
                    operation.InviteEmail,
                    operation.RequestedBy,
                    operation.Reason
                },
                cancellationToken: cancellationToken));

        return row.ToResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<TenantOnboardingOperationResponse>> ListAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<TenantOnboardingOperationRow>(
            new CommandDefinition(
                """
                select
                    id as OperationId,
                    tenant_id as TenantId,
                    operation_type as OperationType,
                    status as Status,
                    template_id as TemplateId,
                    logo_file_name as LogoFileName,
                    custom_domain_name as CustomDomainName,
                    invite_email as InviteEmail,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                from platform.tenant_onboarding_operation_requests
                where tenant_id = @TenantId
                order by created_at_utc desc
                """,
                new { TenantId = tenantId },
                cancellationToken: cancellationToken));

        return rows.Select(row => row.ToResponse()).ToList();
    }

    private sealed record TenantOnboardingOperationRow(
        Guid OperationId,
        Guid TenantId,
        string OperationType,
        string Status,
        string? TemplateId,
        string? LogoFileName,
        string? CustomDomainName,
        string? InviteEmail,
        string RequestedBy,
        string Reason,
        DateTime CreatedAt)
    {
        public TenantOnboardingOperationResponse ToResponse()
        {
            var utcValue = CreatedAt.Kind == DateTimeKind.Utc
                ? CreatedAt
                : DateTime.SpecifyKind(CreatedAt, DateTimeKind.Utc);

            return new TenantOnboardingOperationResponse(
                OperationId,
                TenantId,
                OperationType,
                Status,
                TemplateId,
                LogoFileName,
                CustomDomainName,
                InviteEmail,
                RequestedBy,
                Reason,
                new DateTimeOffset(utcValue));
        }
    }
}
