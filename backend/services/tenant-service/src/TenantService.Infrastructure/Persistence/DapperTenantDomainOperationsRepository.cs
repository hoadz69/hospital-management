using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;
using Dapper;
using Npgsql;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql doc va cap nhat DNS/SSL state tren `platform.tenant_domains`.
/// </summary>
public sealed class DapperTenantDomainOperationsRepository : ITenantDomainOperationsRepository, ISslRenewalRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPostgreSqlConnectionFactory _connectionFactory;

    /// <summary>
    /// Khoi tao repository voi connection factory cua Tenant Service.
    /// </summary>
    /// <param name="connectionFactory">Factory tao ket noi PostgreSQL da mo.</param>
    public DapperTenantDomainOperationsRepository(IPostgreSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <inheritdoc />
    public async Task<bool> TenantExistsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            select exists (
                select 1
                from platform.tenants
                where id = @TenantId
            );
            """,
            new { TenantId = tenantId },
            cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DomainDnsSslStateResponse>> ListDomainsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<DomainOperationRow>(new CommandDefinition(
            $"""
            {SelectDomainOperationColumns()}
            where d.tenant_id = @TenantId
            order by d.is_primary desc, d.created_at_utc;
            """,
            new { TenantId = tenantId },
            cancellationToken: cancellationToken));

        return rows.Select(ToResponse).ToArray();
    }

    /// <inheritdoc />
    public async Task<DomainDnsSslStateResponse?> GetDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<DomainOperationRow>(new CommandDefinition(
            $"""
            {SelectDomainOperationColumns()}
            where d.tenant_id = @TenantId
              and d.id = @DomainId;
            """,
            new { TenantId = tenantId, DomainId = domainId },
            cancellationToken: cancellationToken));

        return row is null ? null : ToResponse(row);
    }

    /// <inheritdoc />
    public async Task<DomainDnsSslStateResponse?> RetryDnsAsync(
        Guid tenantId,
        Guid domainId,
        DateTimeOffset now,
        DateTimeOffset nextRetryAt,
        string dnsStatus,
        IReadOnlyList<DomainDnsRecordResponse> dnsRecords,
        string statusMessage,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<DomainOperationRow>(new CommandDefinition(
            """
            update platform.tenant_domains d
            set
                retry_count = d.retry_count + 1,
                last_checked_at_utc = @Now,
                next_retry_at_utc = @NextRetryAt,
                dns_status = @DnsStatus,
                status_message = @StatusMessage,
                dns_records = @DnsRecords::jsonb
            where d.tenant_id = @TenantId
              and d.id = @DomainId
            returning
                d.id as domain_id,
                d.domain_name,
                d.dns_status,
                coalesce(d.dns_records, '[]'::jsonb)::text as dns_records_json,
                d.last_checked_at_utc as last_checked_at,
                d.retry_count,
                d.next_retry_at_utc as next_retry_at,
                d.is_primary,
                d.ssl_status,
                d.ssl_issuer,
                d.expires_at_utc as expires_at,
                d.status_message as message;
            """,
            new
            {
                TenantId = tenantId,
                DomainId = domainId,
                Now = now,
                NextRetryAt = nextRetryAt,
                DnsStatus = dnsStatus,
                DnsRecords = JsonSerializer.Serialize(dnsRecords, JsonOptions),
                StatusMessage = statusMessage
            },
            cancellationToken: cancellationToken));

        return row is null ? null : ToResponse(row);
    }

    /// <inheritdoc />
    public async Task<DomainDnsSslStateResponse?> RequestSslIssuanceAsync(
        Guid tenantId,
        Guid domainId,
        DateTimeOffset requestedAt,
        string sslStatus,
        string statusMessage,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<DomainOperationRow>(new CommandDefinition(
            """
            update platform.tenant_domains d
            set
                ssl_status = @SslStatus,
                ssl_issuer = null,
                expires_at_utc = null,
                ssl_certificate_ref = null,
                ssl_fingerprint_sha256 = null,
                ssl_not_before_utc = null,
                ssl_renewal_due_at_utc = null,
                status_message = @StatusMessage
            where d.tenant_id = @TenantId
              and d.id = @DomainId
              and d.dns_status = 'verified'
            returning
                d.id as domain_id,
                d.domain_name,
                d.dns_status,
                coalesce(d.dns_records, '[]'::jsonb)::text as dns_records_json,
                d.last_checked_at_utc as last_checked_at,
                d.retry_count,
                d.next_retry_at_utc as next_retry_at,
                d.is_primary,
                d.ssl_status,
                d.ssl_issuer,
                d.expires_at_utc as expires_at,
                d.status_message as message;
            """,
            new
            {
                TenantId = tenantId,
                DomainId = domainId,
                RequestedAt = requestedAt,
                SslStatus = sslStatus,
                StatusMessage = statusMessage
            },
            cancellationToken: cancellationToken));

        return row is null ? null : ToResponse(row);
    }

    /// <inheritdoc />
    public async Task<DomainDnsSslStateResponse?> CompleteSslIssuanceAsync(
        Guid tenantId,
        Guid domainId,
        string sslStatus,
        string? sslIssuer,
        DateTimeOffset? expiresAt,
        string? certificateReference,
        string? fingerprintSha256,
        DateTimeOffset? notBefore,
        DateTimeOffset? renewalDueAt,
        string statusMessage,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<DomainOperationRow>(new CommandDefinition(
            """
            update platform.tenant_domains d
            set
                ssl_status = @SslStatus,
                ssl_issuer = @SslIssuer,
                expires_at_utc = @ExpiresAt,
                ssl_certificate_ref = @CertificateReference,
                ssl_fingerprint_sha256 = @FingerprintSha256,
                ssl_not_before_utc = @NotBefore,
                ssl_renewal_due_at_utc = @RenewalDueAt,
                status_message = @StatusMessage
            where d.tenant_id = @TenantId
              and d.id = @DomainId
              and d.dns_status = 'verified'
              and d.ssl_status = 'pending'
            returning
                d.id as domain_id,
                d.domain_name,
                d.dns_status,
                coalesce(d.dns_records, '[]'::jsonb)::text as dns_records_json,
                d.last_checked_at_utc as last_checked_at,
                d.retry_count,
                d.next_retry_at_utc as next_retry_at,
                d.is_primary,
                d.ssl_status,
                d.ssl_issuer,
                d.expires_at_utc as expires_at,
                d.status_message as message;
            """,
            new
            {
                TenantId = tenantId,
                DomainId = domainId,
                SslStatus = sslStatus,
                SslIssuer = sslIssuer,
                ExpiresAt = expiresAt,
                CertificateReference = certificateReference,
                FingerprintSha256 = fingerprintSha256,
                NotBefore = notBefore,
                RenewalDueAt = renewalDueAt,
                StatusMessage = statusMessage
            },
            cancellationToken: cancellationToken));

        return row is null ? null : ToResponse(row);
    }

    /// <inheritdoc />
    public async Task<Result<DomainResponse>> RegisterDomainAsync(
        Guid tenantId,
        RegisterDomainRequest request,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var normalizedDomainName = NormalizeDomain(request.DomainName);

        try
        {
            if (request.IsPrimary)
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    """
                    update platform.tenant_domains
                    set is_primary = false
                    where tenant_id = @TenantId;
                    """,
                    new { TenantId = tenantId },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            var row = await connection.QuerySingleAsync<DomainResponseRow>(new CommandDefinition(
                """
                insert into platform.tenant_domains (
                    id,
                    tenant_id,
                    domain_name,
                    normalized_domain_name,
                    domain_type,
                    status,
                    is_primary,
                    created_at_utc,
                    verified_at_utc,
                    dns_status,
                    dns_records,
                    last_checked_at_utc,
                    retry_count,
                    next_retry_at_utc,
                    ssl_status,
                    ssl_issuer,
                    expires_at_utc,
                    status_message)
                values (
                    @DomainId,
                    @TenantId,
                    @DomainName,
                    @NormalizedDomainName,
                    @DomainType,
                    'Pending',
                    @IsPrimary,
                    @Now,
                    null,
                    'pending',
                    jsonb_build_array(jsonb_build_object(
                        'recordType', 'CNAME',
                        'host', @DomainName,
                        'expectedValue', 'cname.clinicos.local',
                        'actualValue', null,
                        'status', 'pending',
                        'message', 'CNAME should point to the Clinic SaaS gateway.'
                    )),
                    @Now,
                    0,
                    null,
                    'pending',
                    null,
                    null,
                    'Domain is waiting for DNS propagation and SSL provisioning.')
                returning
                    id,
                    tenant_id,
                    domain_name,
                    normalized_domain_name,
                    domain_type,
                    status,
                    is_primary,
                    ssl_status as ssl_state,
                    'cname.clinicos.local' as dns_target,
                    verified_at_utc,
                    last_checked_at_utc,
                    status_message as last_error_message;
                """,
                new
                {
                    DomainId = Guid.NewGuid(),
                    TenantId = tenantId,
                    DomainName = request.DomainName.Trim(),
                    NormalizedDomainName = normalizedDomainName,
                    DomainType = request.DomainType ?? "Custom",
                    IsPrimary = request.IsPrimary,
                    Now = now
                },
                transaction,
                cancellationToken: cancellationToken));

            await transaction.CommitAsync(cancellationToken);
            return Result<DomainResponse>.Success(ToDomainResponse(row));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<DomainResponse>.Failure(
                TenantDomainOperationErrors.Conflict("domainName", "Domain name is already registered."));
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<DomainPublishResponse?> PublishAsync(
        Guid tenantId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var domainName = await connection.QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            """
            select d.domain_name
            from platform.tenant_domains d
            where d.tenant_id = @TenantId
            order by d.is_primary desc, d.created_at_utc
            limit 1;
            """,
            new { TenantId = tenantId },
            cancellationToken: cancellationToken));

        return string.IsNullOrWhiteSpace(domainName)
            ? null
            : new DomainPublishResponse(tenantId, "queued", domainName, now);
    }

    /// <inheritdoc />
    public async Task<PublicDomainResolution?> ResolvePublicDomainAsync(
        string normalizedDomainName,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<PublicDomainResolution>(new CommandDefinition(
            """
            select
                d.tenant_id,
                t.status as tenant_status,
                d.domain_type,
                d.status as domain_status,
                d.dns_status,
                d.domain_name,
                d.normalized_domain_name,
                d.is_primary
            from platform.tenant_domains d
            inner join platform.tenants t on t.id = d.tenant_id
            where d.normalized_domain_name = @NormalizedDomainName;
            """,
            new { NormalizedDomainName = normalizedDomainName },
            cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SslIssuanceWorkItem>> ClaimDueSslRenewalsAsync(
        DateTimeOffset now,
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<SslRenewalCandidateRow>(new CommandDefinition(
            """
            with due_domains as (
                select d.id, d.tenant_id
                from platform.tenant_domains d
                where d.dns_status = 'verified'
                  and d.ssl_status = 'issued'
                  and d.ssl_certificate_ref is not null
                  and d.ssl_renewal_due_at_utc is not null
                  and d.ssl_renewal_due_at_utc <= @Now
                order by d.ssl_renewal_due_at_utc, d.created_at_utc
                for update skip locked
                limit @BatchSize
            )
            update platform.tenant_domains d
            set
                ssl_status = 'pending',
                status_message = 'SSL renewal queued by background scheduler.'
            from due_domains due
            where d.id = due.id
            returning
                d.tenant_id,
                d.id as domain_id;
            """,
            new
            {
                Now = now,
                BatchSize = Math.Max(batchSize, 1)
            },
            cancellationToken: cancellationToken));

        return rows
            .Select(row => new SslIssuanceWorkItem(row.TenantId, row.DomainId))
            .ToArray();
    }

    private static string SelectDomainOperationColumns()
    {
        return """
            select
                d.id as domain_id,
                d.domain_name,
                coalesce(d.dns_status, case when d.status = 'Active' then 'verified' else 'pending' end) as dns_status,
                coalesce(d.dns_records, jsonb_build_array(jsonb_build_object(
                    'recordType', 'CNAME',
                    'host', d.domain_name,
                    'expectedValue', 'cname.clinicos.local',
                    'actualValue', null,
                    'status', case when d.status = 'Active' then 'verified' else 'pending' end,
                    'message', 'CNAME should point to the Clinic SaaS gateway.'
                )))::text as dns_records_json,
                coalesce(d.last_checked_at_utc, d.verified_at_utc, d.created_at_utc) as last_checked_at,
                coalesce(d.retry_count, 0) as retry_count,
                d.next_retry_at_utc as next_retry_at,
                d.is_primary,
                coalesce(d.ssl_status, case when d.status = 'Active' then 'issued' else 'pending' end) as ssl_status,
                d.ssl_issuer,
                d.expires_at_utc as expires_at,
                coalesce(d.status_message, case
                    when d.status = 'Active' then 'Domain DNS verified and SSL state is available.'
                    else 'Domain is waiting for DNS propagation and SSL provisioning.'
                end) as message
            from platform.tenant_domains d
            """;
    }

    private static DomainDnsSslStateResponse ToResponse(DomainOperationRow row)
    {
        return new DomainDnsSslStateResponse(
            row.DomainId,
            row.DomainName,
            row.DnsStatus,
            DeserializeDnsRecords(row.DnsRecordsJson),
            row.LastCheckedAt,
            row.RetryCount,
            row.NextRetryAt,
            row.IsPrimary,
            row.SslStatus,
            row.SslIssuer,
            row.ExpiresAt,
            row.Message);
    }

    private static DomainResponse ToDomainResponse(DomainResponseRow row)
    {
        return new DomainResponse(
            row.Id,
            row.TenantId,
            row.DomainName,
            row.NormalizedDomainName,
            row.DomainType,
            row.Status,
            row.IsPrimary,
            row.SslState,
            row.DnsTarget,
            row.VerifiedAtUtc,
            row.LastCheckedAtUtc,
            row.LastErrorMessage);
    }

    private static string NormalizeDomain(string domainName)
        => domainName.Trim().TrimEnd('.').ToLowerInvariant();

    private static IReadOnlyList<DomainDnsRecordResponse> DeserializeDnsRecords(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<DomainDnsRecordResponse>();
        }

        return JsonSerializer.Deserialize<DomainDnsRecordResponse[]>(json, JsonOptions)
            ?? Array.Empty<DomainDnsRecordResponse>();
    }

    private sealed class DomainOperationRow
    {
        public Guid DomainId { get; set; }

        public string DomainName { get; set; } = string.Empty;

        public string DnsStatus { get; set; } = string.Empty;

        public string? DnsRecordsJson { get; set; }

        public DateTimeOffset? LastCheckedAt { get; set; }

        public int RetryCount { get; set; }

        public DateTimeOffset? NextRetryAt { get; set; }

        public bool IsPrimary { get; set; }

        public string SslStatus { get; set; } = string.Empty;

        public string? SslIssuer { get; set; }

        public DateTimeOffset? ExpiresAt { get; set; }

        public string? Message { get; set; }
    }

    private sealed class DomainResponseRow
    {
        public Guid Id { get; set; }

        public Guid TenantId { get; set; }

        public string DomainName { get; set; } = string.Empty;

        public string NormalizedDomainName { get; set; } = string.Empty;

        public string DomainType { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }

        public string SslState { get; set; } = string.Empty;

        public string DnsTarget { get; set; } = string.Empty;

        public DateTimeOffset? VerifiedAtUtc { get; set; }

        public DateTimeOffset? LastCheckedAtUtc { get; set; }

        public string? LastErrorMessage { get; set; }
    }

    private sealed class SslRenewalCandidateRow
    {
        public Guid TenantId { get; set; }

        public Guid DomainId { get; set; }
    }
}
