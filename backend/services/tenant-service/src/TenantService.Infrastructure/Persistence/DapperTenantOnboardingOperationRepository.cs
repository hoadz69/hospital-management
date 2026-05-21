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

    /// <inheritdoc />
    public async Task<TenantOnboardingTemplateApplyWorkItem?> ClaimNextTemplateApplyAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TenantOnboardingTemplateApplyWorkItem>(
            new CommandDefinition(
                """
                update platform.tenant_onboarding_operation_requests operation
                set
                    status = 'processing',
                    updated_at_utc = now()
                where operation.id = (
                    select next_operation.id
                    from platform.tenant_onboarding_operation_requests next_operation
                    where next_operation.operation_type = 'template-apply'
                      and (
                          next_operation.status = 'queued'
                          or (
                              next_operation.status = 'processing'
                              and next_operation.updated_at_utc <= now() - @ProcessingLease
                          )
                      )
                      and next_operation.template_id is not null
                    order by next_operation.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    operation.id as OperationId,
                    operation.tenant_id as TenantId,
                    operation.template_id as TemplateId,
                    operation.requested_by as RequestedBy,
                    operation.reason as Reason;
                """,
                new { ProcessingLease = processingLease },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TenantOnboardingCustomDomainWorkItem>(
            new CommandDefinition(
                """
                update platform.tenant_onboarding_operation_requests operation
                set
                    status = 'processing',
                    updated_at_utc = now()
                where operation.id = (
                    select next_operation.id
                    from platform.tenant_onboarding_operation_requests next_operation
                    where next_operation.operation_type = 'custom-domain'
                      and (
                          next_operation.status = 'queued'
                          or (
                              next_operation.status = 'processing'
                              and next_operation.updated_at_utc <= now() - @ProcessingLease
                          )
                      )
                      and next_operation.custom_domain_name is not null
                    order by next_operation.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    operation.id as OperationId,
                    operation.tenant_id as TenantId,
                    operation.custom_domain_name as CustomDomainName,
                    operation.requested_by as RequestedBy,
                    operation.reason as Reason;
                """,
                new { ProcessingLease = processingLease },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TenantOnboardingLogoMetadataWorkItem>(
            new CommandDefinition(
                """
                update platform.tenant_onboarding_operation_requests operation
                set
                    status = 'processing',
                    updated_at_utc = now()
                where operation.id = (
                    select next_operation.id
                    from platform.tenant_onboarding_operation_requests next_operation
                    where next_operation.operation_type = 'logo-upload'
                      and (
                          next_operation.status = 'queued'
                          or (
                              next_operation.status = 'processing'
                              and next_operation.updated_at_utc <= now() - @ProcessingLease
                          )
                      )
                      and next_operation.logo_file_name is not null
                    order by next_operation.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    operation.id as OperationId,
                    operation.tenant_id as TenantId,
                    operation.logo_file_name as LogoFileName,
                    operation.requested_by as RequestedBy,
                    operation.reason as Reason;
                """,
                new { ProcessingLease = processingLease },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<TenantOnboardingAdminInviteWorkItem>(
            new CommandDefinition(
                """
                update platform.tenant_onboarding_operation_requests operation
                set
                    status = 'processing',
                    updated_at_utc = now()
                where operation.id = (
                    select next_operation.id
                    from platform.tenant_onboarding_operation_requests next_operation
                    where next_operation.operation_type = 'admin-invite'
                      and (
                          next_operation.status = 'queued'
                          or (
                              next_operation.status = 'processing'
                              and next_operation.updated_at_utc <= now() - @ProcessingLease
                          )
                      )
                      and next_operation.invite_email is not null
                    order by next_operation.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    operation.id as OperationId,
                    operation.tenant_id as TenantId,
                    operation.invite_email as InviteEmail,
                    operation.requested_by as RequestedBy,
                    operation.reason as Reason;
                """,
                new { ProcessingLease = processingLease },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task MarkCompletedAsync(Guid operationId, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(
            new CommandDefinition(
                """
                update platform.tenant_onboarding_operation_requests
                set
                    status = 'completed',
                    metadata_json = metadata_json || jsonb_build_object('completedAtUtc', now()),
                    updated_at_utc = now()
                where id = @OperationId
                  and status = 'processing';
                """,
                new { OperationId = operationId },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task MarkFailedAsync(
        Guid operationId,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(
            new CommandDefinition(
                """
                update platform.tenant_onboarding_operation_requests
                set
                    status = 'failed',
                    metadata_json = metadata_json || jsonb_build_object(
                        'errorCode', @ErrorCode,
                        'errorMessage', @ErrorMessage,
                        'failedAtUtc', now()),
                    updated_at_utc = now()
                where id = @OperationId
                  and status = 'processing';
                """,
                new
                {
                    OperationId = operationId,
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage
                },
                cancellationToken: cancellationToken));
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
