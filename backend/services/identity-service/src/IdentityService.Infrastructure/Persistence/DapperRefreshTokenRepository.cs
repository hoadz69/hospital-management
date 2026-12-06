using System.Data;
using Dapper;
using IdentityService.Application.Auth;
using Npgsql;

namespace IdentityService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/PostgreSQL cho bảng `identity.refresh_tokens` hỗ trợ xoay vòng (rotation) nguyên tử.
/// </summary>
public sealed class DapperRefreshTokenRepository : IRefreshTokenRepository
{
    private const string SelectColumns = """
        rt.id as Id,
        rt.tenant_id as TenantId,
        rt.subject_id as SubjectId,
        rt.subject_type as SubjectType,
        rt.role as Role,
        rt.token_hash as TokenHash,
        rt.expires_at_utc as ExpiresAtUtc,
        rt.revoked_at_utc as RevokedAtUtc,
        rt.created_at_utc as CreatedAtUtc,
        coalesce(u.normalized_email, pa.email) as Email,
        pa.patient_id as PatientId,
        coalesce(u.status, pa.status) as SubjectStatus
        """;

    private readonly Func<IDbConnection> _connectionFactory;

    public DapperRefreshTokenRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperRefreshTokenRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task CreateAsync(RefreshTokenRecord record, CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into identity.refresh_tokens (
                    id,
                    tenant_id,
                    subject_id,
                    subject_type,
                    role,
                    token_hash,
                    expires_at_utc,
                    revoked_at_utc,
                    created_at_utc)
                values (
                    @Id,
                    @TenantId,
                    @SubjectId,
                    @SubjectType,
                    @Role,
                    @TokenHash,
                    @ExpiresAtUtc,
                    @RevokedAtUtc,
                    @CreatedAtUtc);
                """,
                new
                {
                    record.Id,
                    record.TenantId,
                    record.SubjectId,
                    record.SubjectType,
                    record.Role,
                    record.TokenHash,
                    ExpiresAtUtc = record.ExpiresAtUtc.UtcDateTime,
                    RevokedAtUtc = record.RevokedAtUtc?.UtcDateTime,
                    CreatedAtUtc = record.CreatedAtUtc.UtcDateTime
                },
                cancellationToken: cancellationToken));
    }

    public async Task<RefreshTokenRecord?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        var row = await db.QuerySingleOrDefaultAsync<RefreshTokenRow>(
            new CommandDefinition(
                $"""
                select
                    {SelectColumns}
                from identity.refresh_tokens rt
                left join identity.users u
                    on rt.subject_type = 'clinic_admin'
                    and u.id = rt.subject_id
                    and u.tenant_id = rt.tenant_id
                left join identity.patient_accounts pa
                    on rt.subject_type = 'patient'
                    and pa.id = rt.subject_id
                    and pa.tenant_id = rt.tenant_id
                where rt.token_hash = @TokenHash
                limit 1;
                """,
                new { TokenHash = tokenHash },
                cancellationToken: cancellationToken));

        return row?.ToRecord();
    }

    public async Task<bool> RotateAsync(
        Guid oldTokenId,
        RefreshTokenRecord replacement,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();

        try
        {
            var affected = await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    update identity.refresh_tokens
                    set revoked_at_utc = @RevokedAtUtc
                    where id = @OldTokenId
                        and revoked_at_utc is null;
                    """,
                    new
                    {
                        OldTokenId = oldTokenId,
                        RevokedAtUtc = revokedAtUtc.UtcDateTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            if (affected != 1)
            {
                transaction.Rollback();
                return false;
            }

            await db.ExecuteAsync(
                new CommandDefinition(
                    """
                    insert into identity.refresh_tokens (
                        id,
                        tenant_id,
                        subject_id,
                        subject_type,
                        role,
                        token_hash,
                        expires_at_utc,
                        revoked_at_utc,
                        created_at_utc)
                    values (
                        @Id,
                        @TenantId,
                        @SubjectId,
                        @SubjectType,
                        @Role,
                        @TokenHash,
                        @ExpiresAtUtc,
                        @RevokedAtUtc,
                        @CreatedAtUtc);
                    """,
                    new
                    {
                        replacement.Id,
                        replacement.TenantId,
                        replacement.SubjectId,
                        replacement.SubjectType,
                        replacement.Role,
                        replacement.TokenHash,
                        ExpiresAtUtc = replacement.ExpiresAtUtc.UtcDateTime,
                        RevokedAtUtc = replacement.RevokedAtUtc?.UtcDateTime,
                        CreatedAtUtc = replacement.CreatedAtUtc.UtcDateTime
                    },
                    transaction,
                    cancellationToken: cancellationToken));

            transaction.Commit();
            return true;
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
    /// Row POCO có constructor không tham số và <see cref="DateTime"/> để Dapper materialize an toàn cột `timestamptz` của PostgreSQL.
    /// </summary>
    private sealed class RefreshTokenRow
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public Guid SubjectId { get; set; }
        public string SubjectType { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string TokenHash { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? RevokedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string? Email { get; set; }
        public Guid? PatientId { get; set; }
        public string? SubjectStatus { get; set; }

        public RefreshTokenRecord ToRecord() => new(
            Id,
            TenantId,
            SubjectId,
            SubjectType,
            Role,
            TokenHash,
            ToUtcOffset(ExpiresAtUtc),
            ToUtcOffset(RevokedAtUtc),
            ToUtcOffset(CreatedAtUtc),
            Email,
            PatientId,
            SubjectStatus);
    }
}
