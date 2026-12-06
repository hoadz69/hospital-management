using System.Data;
using Dapper;
using IdentityService.Application.PatientAuth;
using Npgsql;

namespace IdentityService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/PostgreSQL cho tài khoản bệnh nhân và thử thách OTP theo từng tenant.
/// </summary>
public sealed class DapperPatientAuthRepository : IPatientAuthRepository
{
    private const string PatientAccountSelectColumns = """
        id as Id,
        tenant_id as TenantId,
        patient_id as PatientId,
        full_name as FullName,
        email as Email,
        phone as Phone,
        password_hash as PasswordHash,
        is_verified as IsVerified,
        status as Status,
        last_login_at_utc as LastLoginAtUtc,
        created_at_utc as CreatedAtUtc,
        updated_at_utc as UpdatedAtUtc
        """;

    private const string PatientOtpChallengeSelectColumns = """
        id as Id,
        tenant_id as TenantId,
        account_id as AccountId,
        recipient as Recipient,
        purpose as Purpose,
        otp_hash as OtpHash,
        expires_at_utc as ExpiresAtUtc,
        consumed_at_utc as ConsumedAtUtc,
        attempt_count as AttemptCount,
        delivery_channel as DeliveryChannel,
        outbox_status as OutboxStatus,
        created_at_utc as CreatedAtUtc
        """;

    private readonly Func<IDbConnection> _connectionFactory;

    public DapperPatientAuthRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperPatientAuthRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<PatientAccountRecord?> GetAccountByEmailAsync(
        Guid tenantId,
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        var row = await db.QuerySingleOrDefaultAsync<PatientAccountRow>(
            new CommandDefinition(
                $"""
                select
                    {PatientAccountSelectColumns}
                from identity.patient_accounts
                where tenant_id = @TenantId
                    and lower(email) = lower(@Email)
                limit 1;
                """,
                new { TenantId = tenantId, Email = normalizedEmail },
                cancellationToken: cancellationToken));

        return row?.ToRecord();
    }

    public async Task<PatientAccountRecord?> GetAccountByIdAsync(
        Guid tenantId,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        var row = await db.QuerySingleOrDefaultAsync<PatientAccountRow>(
            new CommandDefinition(
                $"""
                select
                    {PatientAccountSelectColumns}
                from identity.patient_accounts
                where tenant_id = @TenantId
                    and id = @AccountId
                limit 1;
                """,
                new { TenantId = tenantId, AccountId = accountId },
                cancellationToken: cancellationToken));

        return row?.ToRecord();
    }

    public async Task<bool> CreateAccountWithOtpAsync(
        PatientAccountRecord account,
        PatientOtpChallengeRecord challenge,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        try
        {
            await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    insert into identity.patient_accounts (
                        id,
                        tenant_id,
                        patient_id,
                        full_name,
                        email,
                        phone,
                        password_hash,
                        is_verified,
                        status,
                        last_login_at_utc,
                        created_at_utc,
                        updated_at_utc)
                    values (
                        @Id,
                        @TenantId,
                        @PatientId,
                        @FullName,
                        @Email,
                        @Phone,
                        @PasswordHash,
                        @IsVerified,
                        @Status,
                        @LastLoginAtUtc,
                        @CreatedAtUtc,
                        @UpdatedAtUtc);
                    """,
                    new
                    {
                        account.Id,
                        account.TenantId,
                        account.PatientId,
                        account.FullName,
                        account.Email,
                        account.Phone,
                        account.PasswordHash,
                        account.IsVerified,
                        account.Status,
                        LastLoginAtUtc = account.LastLoginAtUtc?.UtcDateTime,
                        CreatedAtUtc = account.CreatedAtUtc.UtcDateTime,
                        UpdatedAtUtc = account.UpdatedAtUtc.UtcDateTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    insert into identity.patient_otp_challenges (
                        id,
                        tenant_id,
                        account_id,
                        recipient,
                        purpose,
                        otp_hash,
                        expires_at_utc,
                        consumed_at_utc,
                        attempt_count,
                        delivery_channel,
                        outbox_status,
                        created_at_utc)
                    values (
                        @Id,
                        @TenantId,
                        @AccountId,
                        @Recipient,
                        @Purpose,
                        @OtpHash,
                        @ExpiresAtUtc,
                        @ConsumedAtUtc,
                        @AttemptCount,
                        @DeliveryChannel,
                        @OutboxStatus,
                        @CreatedAtUtc);
                    """,
                    new
                    {
                        challenge.Id,
                        challenge.TenantId,
                        challenge.AccountId,
                        challenge.Recipient,
                        challenge.Purpose,
                        challenge.OtpHash,
                        ExpiresAtUtc = challenge.ExpiresAtUtc.UtcDateTime,
                        ConsumedAtUtc = challenge.ConsumedAtUtc?.UtcDateTime,
                        challenge.AttemptCount,
                        challenge.DeliveryChannel,
                        challenge.OutboxStatus,
                        CreatedAtUtc = challenge.CreatedAtUtc.UtcDateTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return true;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            transaction.Rollback();
            return false;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task UpdatePatientIdAsync(
        Guid tenantId,
        Guid accountId,
        Guid patientId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.patient_accounts
                set
                    patient_id = @PatientId,
                    updated_at_utc = now()
                where tenant_id = @TenantId
                    and id = @AccountId;
                """,
                new { TenantId = tenantId, AccountId = accountId, PatientId = patientId },
                cancellationToken: cancellationToken));
    }

    public async Task UpdateLastLoginAsync(
        Guid tenantId,
        Guid accountId,
        DateTimeOffset lastLoginAtUtc,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        var lastLoginUtc = lastLoginAtUtc.UtcDateTime;
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.patient_accounts
                set
                    last_login_at_utc = @LastLoginAtUtc,
                    updated_at_utc = @LastLoginAtUtc
                where tenant_id = @TenantId
                    and id = @AccountId;
                """,
                new { TenantId = tenantId, AccountId = accountId, LastLoginAtUtc = lastLoginUtc },
                cancellationToken: cancellationToken));
    }

    public async Task CreateOtpChallengeAsync(
        PatientOtpChallengeRecord challenge,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into identity.patient_otp_challenges (
                    id,
                    tenant_id,
                    account_id,
                    recipient,
                    purpose,
                    otp_hash,
                    expires_at_utc,
                    consumed_at_utc,
                    attempt_count,
                    delivery_channel,
                    outbox_status,
                    created_at_utc)
                values (
                    @Id,
                    @TenantId,
                    @AccountId,
                    @Recipient,
                    @Purpose,
                    @OtpHash,
                    @ExpiresAtUtc,
                    @ConsumedAtUtc,
                    @AttemptCount,
                    @DeliveryChannel,
                    @OutboxStatus,
                    @CreatedAtUtc);
                """,
                new
                {
                    challenge.Id,
                    challenge.TenantId,
                    challenge.AccountId,
                    challenge.Recipient,
                    challenge.Purpose,
                    challenge.OtpHash,
                    ExpiresAtUtc = challenge.ExpiresAtUtc.UtcDateTime,
                    ConsumedAtUtc = challenge.ConsumedAtUtc?.UtcDateTime,
                    challenge.AttemptCount,
                    challenge.DeliveryChannel,
                    challenge.OutboxStatus,
                    CreatedAtUtc = challenge.CreatedAtUtc.UtcDateTime
                },
                cancellationToken: cancellationToken));
    }

    public async Task<PatientOtpChallengeRecord?> GetLatestActiveOtpChallengeAsync(
        Guid tenantId,
        string recipient,
        string purpose,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        var row = await db.QuerySingleOrDefaultAsync<PatientOtpChallengeRow>(
            new CommandDefinition(
                $"""
                select
                    {PatientOtpChallengeSelectColumns}
                from identity.patient_otp_challenges
                where tenant_id = @TenantId
                    and lower(recipient) = lower(@Recipient)
                    and purpose = @Purpose
                    and consumed_at_utc is null
                order by created_at_utc desc
                limit 1;
                """,
                new { TenantId = tenantId, Recipient = recipient, Purpose = purpose },
                cancellationToken: cancellationToken));

        return row?.ToRecord();
    }

    public async Task IncrementOtpAttemptAsync(
        Guid tenantId,
        Guid challengeId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.patient_otp_challenges
                set attempt_count = attempt_count + 1
                where tenant_id = @TenantId
                    and id = @ChallengeId;
                """,
                new { TenantId = tenantId, ChallengeId = challengeId },
                cancellationToken: cancellationToken));
    }

    public async Task CompleteOtpVerificationAsync(
        Guid tenantId,
        Guid challengeId,
        Guid? accountId,
        string purpose,
        string? newPasswordHash,
        Guid? resolvedPatientId,
        DateTimeOffset consumedAtUtc,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();
        var consumedUtc = consumedAtUtc.UtcDateTime;

        try
        {
            await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    update identity.patient_otp_challenges
                    set consumed_at_utc = @ConsumedAtUtc
                    where tenant_id = @TenantId
                        and id = @ChallengeId;
                    """,
                    new { TenantId = tenantId, ChallengeId = challengeId, ConsumedAtUtc = consumedUtc },
                    transaction,
                    cancellationToken: cancellationToken));

            if (accountId is not null && accountId != Guid.Empty)
            {
                if (string.Equals(purpose, "register_verify", StringComparison.Ordinal))
                {
                    await db.ExecuteAsync(
                        new CommandDefinition(
                            """
                            update identity.patient_accounts
                            set
                                is_verified = true,
                                status = 'active',
                                patient_id = coalesce(patient_id, @ResolvedPatientId),
                                updated_at_utc = @ConsumedAtUtc
                            where tenant_id = @TenantId
                                and id = @AccountId;
                            """,
                            new
                            {
                                TenantId = tenantId,
                                AccountId = accountId.Value,
                                ResolvedPatientId = resolvedPatientId,
                                ConsumedAtUtc = consumedUtc
                            },
                            transaction,
                            cancellationToken: cancellationToken));
                }
                else if (string.Equals(purpose, "password_reset", StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(newPasswordHash))
                {
                    await db.ExecuteAsync(
                        new CommandDefinition(
                            """
                            update identity.patient_accounts
                            set
                                password_hash = @PasswordHash,
                                is_verified = true,
                                status = 'active',
                                updated_at_utc = @ConsumedAtUtc
                            where tenant_id = @TenantId
                                and id = @AccountId;
                            """,
                            new
                            {
                                TenantId = tenantId,
                                AccountId = accountId.Value,
                                PasswordHash = newPasswordHash,
                                ConsumedAtUtc = consumedUtc
                            },
                            transaction,
                            cancellationToken: cancellationToken));
                }
                else if (resolvedPatientId is not null && resolvedPatientId != Guid.Empty)
                {
                    await db.ExecuteAsync(
                        new CommandDefinition(
                            """
                            update identity.patient_accounts
                            set
                                patient_id = coalesce(patient_id, @ResolvedPatientId),
                                updated_at_utc = @ConsumedAtUtc
                            where tenant_id = @TenantId
                                and id = @AccountId;
                            """,
                            new
                            {
                                TenantId = tenantId,
                                AccountId = accountId.Value,
                                ResolvedPatientId = resolvedPatientId,
                                ConsumedAtUtc = consumedUtc
                            },
                            transaction,
                            cancellationToken: cancellationToken));
                }
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        dt.Kind == DateTimeKind.Local
            ? new DateTimeOffset(dt.ToUniversalTime())
            : new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc));

    private static DateTimeOffset? ToUtcOffset(DateTime? dt) =>
        dt.HasValue ? ToUtcOffset(dt.Value) : null;

    /// <summary>
    /// Row POCO dùng parameterless constructor và <see cref="DateTime"/> để Dapper materialize an toàn cột `timestamptz` của PostgreSQL.
    /// </summary>
    private sealed class PatientAccountRow
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public Guid? PatientId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? LastLoginAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }

        public PatientAccountRecord ToRecord() => new(
            Id,
            TenantId,
            PatientId,
            FullName,
            Email,
            Phone,
            PasswordHash,
            IsVerified,
            Status,
            ToUtcOffset(LastLoginAtUtc),
            ToUtcOffset(CreatedAtUtc),
            ToUtcOffset(UpdatedAtUtc));
    }

    /// <summary>
    /// Row POCO dùng parameterless constructor và <see cref="DateTime"/> để Dapper materialize an toàn cột `timestamptz` của bảng OTP challenge.
    /// </summary>
    private sealed class PatientOtpChallengeRow
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public Guid? AccountId { get; set; }
        public string Recipient { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string OtpHash { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? ConsumedAtUtc { get; set; }
        public int AttemptCount { get; set; }
        public string DeliveryChannel { get; set; } = string.Empty;
        public string OutboxStatus { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }

        public PatientOtpChallengeRecord ToRecord() => new(
            Id,
            TenantId,
            AccountId,
            Recipient,
            Purpose,
            OtpHash,
            ToUtcOffset(ExpiresAtUtc),
            ToUtcOffset(ConsumedAtUtc),
            AttemptCount,
            DeliveryChannel,
            OutboxStatus,
            ToUtcOffset(CreatedAtUtc));
    }
}
