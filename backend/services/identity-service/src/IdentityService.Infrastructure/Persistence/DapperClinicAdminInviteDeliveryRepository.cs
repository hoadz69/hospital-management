using System.Data;
using System.Security.Cryptography;
using System.Text;
using Dapper;
using IdentityService.Application.Invites;
using Npgsql;

namespace IdentityService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository claim outbox và cấp token đặt mật khẩu cho email invite Clinic Admin.
/// </summary>
public sealed class DapperClinicAdminInviteDeliveryRepository : IClinicAdminInviteDeliveryRepository
{
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository bằng connection string Identity Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Identity Service.</param>
    public DapperClinicAdminInviteDeliveryRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperClinicAdminInviteDeliveryRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<ClinicAdminInviteDeliveryWorkItem?> ClaimNextEmailAsync(
        TimeSpan processingLease,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        return await db.QuerySingleOrDefaultAsync<ClinicAdminInviteDeliveryWorkItem>(
            new CommandDefinition(
                """
                update identity.invite_delivery_outbox outbox
                set
                    status = 'processing',
                    delivery_attempts = delivery_attempts + 1,
                    last_error_code = null,
                    last_error_message = null,
                    updated_at_utc = now()
                where outbox.id = (
                    select next_outbox.id
                    from identity.invite_delivery_outbox next_outbox
                    join identity.clinic_admin_invites invite
                        on invite.id = next_outbox.invite_id
                    where next_outbox.delivery_channel = 'email'
                      and next_outbox.template_key = 'clinic_admin_invite'
                      and (
                          next_outbox.status = 'queued'
                          or (
                              next_outbox.status = 'processing'
                              and next_outbox.updated_at_utc <= now() - @ProcessingLease
                          )
                      )
                      and invite.status in ('queued', 'failed')
                    order by next_outbox.created_at_utc
                    for update skip locked
                    limit 1
                )
                returning
                    outbox.id as OutboxId,
                    outbox.tenant_id as TenantId,
                    outbox.invite_id as InviteId,
                    outbox.user_id as UserId,
                    outbox.recipient_email as RecipientEmail,
                    outbox.template_key as TemplateKey;
                """,
                new { ProcessingLease = processingLease },
                cancellationToken: cancellationToken));
    }

    /// <inheritdoc />
    public async Task<PasswordSetupTokenIssue> CreatePasswordSetupTokenAsync(
        Guid tenantId,
        Guid userId,
        TimeSpan ttl,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        using var transaction = db.BeginTransaction();
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.password_setup_tokens
                set
                    status = 'revoked',
                    updated_at_utc = now()
                where tenant_id = @TenantId
                  and user_id = @UserId
                  and status = 'active';
                """,
                new { TenantId = tenantId, UserId = userId },
                transaction,
                cancellationToken: cancellationToken));

        var tokenId = Guid.NewGuid();
        var rawTokenValue = GeneratePasswordSetupToken();
        var expiresAtUtc = DateTimeOffset.UtcNow.Add(ttl);
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into identity.password_setup_tokens (
                    id,
                    tenant_id,
                    user_id,
                    token_hash,
                    status,
                    expires_at_utc
                )
                values (
                    @TokenId,
                    @TenantId,
                    @UserId,
                    @TokenHash,
                    'active',
                    @ExpiresAtUtc
                );
                """,
                new
                {
                    TokenId = tokenId,
                    TenantId = tenantId,
                    UserId = userId,
                    TokenHash = HashPasswordSetupToken(rawTokenValue),
                    ExpiresAtUtc = expiresAtUtc
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
        return new PasswordSetupTokenIssue(tokenId, rawTokenValue, expiresAtUtc);
    }

    /// <inheritdoc />
    public async Task MarkEmailSentAsync(
        Guid outboxId,
        Guid inviteId,
        Guid setupTokenId,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        using var transaction = db.BeginTransaction();
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.invite_delivery_outbox
                set
                    status = 'sent',
                    sent_at_utc = now(),
                    payload_json = payload_json || jsonb_build_object(
                        'passwordSetupTokenId', @SetupTokenId,
                        'sentAtUtc', now()),
                    updated_at_utc = now()
                where id = @OutboxId
                  and status = 'processing';
                """,
                new { OutboxId = outboxId, SetupTokenId = setupTokenId },
                transaction,
                cancellationToken: cancellationToken));

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.clinic_admin_invites
                set
                    status = 'sent',
                    updated_at_utc = now()
                where id = @InviteId
                  and status in ('queued', 'failed');
                """,
                new { InviteId = inviteId },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
    }

    /// <inheritdoc />
    public async Task MarkEmailFailedAsync(
        Guid outboxId,
        string errorCode,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        EnsureOpen(db);
        await db.ExecuteAsync(
            new CommandDefinition(
                """
                update identity.invite_delivery_outbox
                set
                    status = 'failed',
                    last_error_code = @ErrorCode,
                    last_error_message = @ErrorMessage,
                    payload_json = payload_json || jsonb_build_object(
                        'errorCode', @ErrorCode,
                        'errorMessage', @ErrorMessage,
                        'failedAtUtc', now()),
                    updated_at_utc = now()
                where id = @OutboxId
                  and status = 'processing';
                """,
                new
                {
                    OutboxId = outboxId,
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage
                },
                cancellationToken: cancellationToken));
    }

    private static void EnsureOpen(IDbConnection db)
    {
        if (db.State != ConnectionState.Open)
        {
            db.Open();
        }
    }

    private static string GeneratePasswordSetupToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashPasswordSetupToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}
