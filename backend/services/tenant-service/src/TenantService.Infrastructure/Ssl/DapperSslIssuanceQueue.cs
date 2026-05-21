using Dapper;
using Microsoft.Extensions.Options;
using TenantService.Application.Domains;
using TenantService.Infrastructure.Persistence;

namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Durable queue PostgreSQL cho SSL issuance jobs cua Tenant Service.
/// </summary>
public sealed class DapperSslIssuanceQueue : ISslIssuanceQueue
{
    private readonly IPostgreSqlConnectionFactory _connectionFactory;
    private readonly SslIssuanceQueueOptions _options;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khoi tao queue voi connection factory va clock he thong.
    /// </summary>
    /// <param name="connectionFactory">Factory tao ket noi PostgreSQL da mo.</param>
    public DapperSslIssuanceQueue(IPostgreSqlConnectionFactory connectionFactory)
        : this(connectionFactory, Options.Create(new SslIssuanceQueueOptions()), TimeProvider.System)
    {
    }

    /// <summary>
    /// Khoi tao queue voi options da bind tu configuration va clock he thong.
    /// </summary>
    /// <param name="connectionFactory">Factory tao ket noi PostgreSQL da mo.</param>
    /// <param name="options">Cau hinh retry/backoff/lease cua SSL issuance queue.</param>
    public DapperSslIssuanceQueue(
        IPostgreSqlConnectionFactory connectionFactory,
        IOptions<SslIssuanceQueueOptions> options)
        : this(connectionFactory, options, TimeProvider.System)
    {
    }

    /// <summary>
    /// Khoi tao queue voi clock cau hinh duoc cho test va options mac dinh.
    /// </summary>
    /// <param name="connectionFactory">Factory tao ket noi PostgreSQL da mo.</param>
    /// <param name="timeProvider">Clock UTC dung de ghi moc queue.</param>
    internal DapperSslIssuanceQueue(
        IPostgreSqlConnectionFactory connectionFactory,
        TimeProvider timeProvider)
        : this(connectionFactory, Options.Create(new SslIssuanceQueueOptions()), timeProvider)
    {
    }

    /// <summary>
    /// Khoi tao queue voi options va clock cau hinh duoc cho test.
    /// </summary>
    /// <param name="connectionFactory">Factory tao ket noi PostgreSQL da mo.</param>
    /// <param name="options">Cau hinh retry/backoff/lease cua SSL issuance queue.</param>
    /// <param name="timeProvider">Clock UTC dung de ghi moc queue.</param>
    internal DapperSslIssuanceQueue(
        IPostgreSqlConnectionFactory connectionFactory,
        IOptions<SslIssuanceQueueOptions> options,
        TimeProvider timeProvider)
    {
        _connectionFactory = connectionFactory;
        _options = options.Value;
        _timeProvider = timeProvider;
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <inheritdoc />
    public async ValueTask EnqueueAsync(SslIssuanceWorkItem item, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var now = _timeProvider.GetUtcNow();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            update platform.ssl_issuance_jobs
            set
                status = 'queued',
                attempt = @Attempt,
                available_at_utc = @AvailableAt,
                updated_at_utc = @Now
            where tenant_id = @TenantId
              and domain_id = @DomainId
              and status = 'processing'
              and @Attempt > 1;
            """,
            new
            {
                item.TenantId,
                item.DomainId,
                Attempt = Math.Max(item.Attempt, 1),
                AvailableAt = now.Add(_options.RetryDelay),
                Now = now
            },
            cancellationToken: cancellationToken));

        if (affected > 0)
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into platform.ssl_issuance_jobs (
                id,
                tenant_id,
                domain_id,
                status,
                attempt,
                available_at_utc,
                created_at_utc,
                updated_at_utc)
            select
                @Id,
                @TenantId,
                @DomainId,
                'queued',
                @Attempt,
                @Now,
                @Now,
                @Now
            where not exists (
                select 1
                from platform.ssl_issuance_jobs existing
                where existing.tenant_id = @TenantId
                  and existing.domain_id = @DomainId
                  and existing.status in ('queued', 'processing')
            );
            """,
            new
            {
                Id = Guid.NewGuid(),
                item.TenantId,
                item.DomainId,
                Attempt = Math.Max(item.Attempt, 1),
                Now = now
            },
            cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async ValueTask<SslIssuanceWorkItem> DequeueAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var now = _timeProvider.GetUtcNow();
            await RecoverStaleProcessingJobsAsync(connection, now, cancellationToken);
            var row = await connection.QuerySingleOrDefaultAsync<SslIssuanceJobRow>(new CommandDefinition(
                """
                update platform.ssl_issuance_jobs job
                set
                    status = 'processing',
                    updated_at_utc = @Now
                where job.id = (
                    select next_job.id
                    from platform.ssl_issuance_jobs next_job
                    where next_job.status = 'queued'
                      and next_job.available_at_utc <= @Now
                    order by next_job.available_at_utc, next_job.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    job.tenant_id,
                    job.domain_id,
                    job.attempt;
                """,
                new { Now = now },
                cancellationToken: cancellationToken));

            if (row is not null)
            {
                return new SslIssuanceWorkItem(row.TenantId, row.DomainId, row.Attempt);
            }

            await Task.Delay(_options.PollDelay, cancellationToken);
        }
    }

    private async Task RecoverStaleProcessingJobsAsync(
        System.Data.IDbConnection connection,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var staleBefore = now.Subtract(_options.ProcessingLease);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            update platform.ssl_issuance_jobs
            set
                status = 'dead_letter',
                last_error_code = 'processing_stale',
                completed_at_utc = @Now,
                updated_at_utc = @Now
            where status = 'processing'
              and updated_at_utc <= @StaleBefore
              and attempt >= @MaxAttempts;
            """,
            new
            {
                Now = now,
                StaleBefore = staleBefore,
                MaxAttempts = _options.MaxAttempts
            },
            cancellationToken: cancellationToken));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            update platform.ssl_issuance_jobs
            set
                status = 'queued',
                attempt = attempt + 1,
                last_error_code = 'processing_stale',
                available_at_utc = @Now,
                updated_at_utc = @Now
            where status = 'processing'
              and updated_at_utc <= @StaleBefore
              and attempt < @MaxAttempts;
            """,
            new
            {
                Now = now,
                StaleBefore = staleBefore,
                MaxAttempts = _options.MaxAttempts
            },
            cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async ValueTask CompleteAsync(SslIssuanceWorkItem item, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            """
            update platform.ssl_issuance_jobs
            set
                status = 'completed',
                completed_at_utc = @Now,
                updated_at_utc = @Now
            where tenant_id = @TenantId
              and domain_id = @DomainId
              and status = 'processing';
            """,
            new
            {
                item.TenantId,
                item.DomainId,
                Now = _timeProvider.GetUtcNow()
            },
            cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async ValueTask DeadLetterAsync(SslIssuanceDeadLetterItem item, CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var now = _timeProvider.GetUtcNow();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            update platform.ssl_issuance_jobs
            set
                status = 'dead_letter',
                attempt = @Attempt,
                last_error_code = @Reason,
                completed_at_utc = @Now,
                updated_at_utc = @Now
            where tenant_id = @TenantId
              and domain_id = @DomainId
              and status in ('queued', 'processing');
            """,
            new
            {
                item.TenantId,
                item.DomainId,
                item.Attempt,
                item.Reason,
                Now = now
            },
            cancellationToken: cancellationToken));

        if (affected > 0)
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            """
            insert into platform.ssl_issuance_jobs (
                id,
                tenant_id,
                domain_id,
                status,
                attempt,
                last_error_code,
                available_at_utc,
                completed_at_utc,
                created_at_utc,
                updated_at_utc)
            values (
                @Id,
                @TenantId,
                @DomainId,
                'dead_letter',
                @Attempt,
                @Reason,
                @Now,
                @Now,
                @Now,
                @Now);
            """,
            new
            {
                Id = Guid.NewGuid(),
                item.TenantId,
                item.DomainId,
                item.Attempt,
                item.Reason,
                Now = now
            },
            cancellationToken: cancellationToken));
    }

    private sealed record SslIssuanceJobRow(Guid TenantId, Guid DomainId, int Attempt);
}
