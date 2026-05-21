using System.Data;
using System.Security.Cryptography;
using System.Text;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using Dapper;
using IdentityService.Application.Invites;
using Npgsql;

namespace IdentityService.Infrastructure.Persistence;

/// <summary>
/// Dapper repository ghi lời mời Clinic Admin trong PostgreSQL schema `identity`.
/// </summary>
public sealed class DapperClinicAdminInviteRepository : IClinicAdminInviteRepository
{
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Khởi tạo repository bằng connection string Identity Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL của Identity Service.</param>
    public DapperClinicAdminInviteRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperClinicAdminInviteRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<OwnerClinicAdminInviteResponse> CreateAsync(
        ClinicAdminInviteCreateModel invite,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        if (db.State != ConnectionState.Open)
        {
            db.Open();
        }

        using var transaction = db.BeginTransaction();
        var inviteId = Guid.NewGuid();
        var provisionedUserId = await db.QuerySingleAsync<Guid>(
            new CommandDefinition(
                """
                insert into identity.users (
                    id,
                    tenant_id,
                    email,
                    normalized_email,
                    status
                )
                values (
                    @UserId,
                    @TenantId,
                    @Email,
                    @NormalizedEmail,
                    'pending_invite'
                )
                on conflict (tenant_id, normalized_email)
                do update set
                    email = excluded.email,
                    updated_at_utc = now()
                returning id;
                """,
                new
                {
                    UserId = Guid.NewGuid(),
                    invite.TenantId,
                    invite.Email,
                    NormalizedEmail = invite.Email.ToLowerInvariant()
                },
                transaction,
                cancellationToken: cancellationToken));

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into identity.user_roles (
                    user_id,
                    tenant_id,
                    role_name
                )
                values (
                    @UserId,
                    @TenantId,
                    @RoleName
                )
                on conflict (user_id, role_name) do nothing;
                """,
                new
                {
                    UserId = provisionedUserId,
                    invite.TenantId,
                    RoleName = RoleNames.ClinicAdmin
                },
                transaction,
                cancellationToken: cancellationToken));

        var setupTokenId = Guid.NewGuid();
        var rawSetupToken = GeneratePasswordSetupToken();
        var setupTokenHash = HashPasswordSetupToken(rawSetupToken);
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
                    TokenId = setupTokenId,
                    invite.TenantId,
                    UserId = provisionedUserId,
                    TokenHash = setupTokenHash,
                    ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7)
                },
                transaction,
                cancellationToken: cancellationToken));

        var row = await db.QuerySingleAsync<ClinicAdminInviteRow>(
            new CommandDefinition(
                """
                insert into identity.clinic_admin_invites (
                    id,
                    tenant_id,
                    email,
                    normalized_email,
                    status,
                    provisioned_user_id,
                    requested_by,
                    reason
                )
                values (
                    @InviteId,
                    @TenantId,
                    @Email,
                    @NormalizedEmail,
                    'queued',
                    @ProvisionedUserId,
                    @RequestedBy,
                    @Reason
                )
                returning
                    id as InviteId,
                    tenant_id as TenantId,
                    email as Email,
                    status as Status,
                    provisioned_user_id as ProvisionedUserId,
                    requested_by as RequestedBy,
                    reason as Reason,
                    created_at_utc as CreatedAt
                """,
                new
                {
                    InviteId = inviteId,
                    invite.TenantId,
                    invite.Email,
                    NormalizedEmail = invite.Email.ToLowerInvariant(),
                    ProvisionedUserId = provisionedUserId,
                    invite.RequestedBy,
                    invite.Reason
                },
                transaction,
                cancellationToken: cancellationToken));

        await db.ExecuteAsync(
            new CommandDefinition(
                """
                insert into identity.invite_delivery_outbox (
                    id,
                    tenant_id,
                    invite_id,
                    user_id,
                    recipient_email,
                    delivery_channel,
                    template_key,
                    payload_json,
                    status
                )
                values (
                    @OutboxId,
                    @TenantId,
                    @InviteId,
                    @UserId,
                    @RecipientEmail,
                    'email',
                    'clinic_admin_invite',
                    jsonb_build_object(
                        'inviteId', @InviteId,
                        'userId', @UserId,
                        'passwordSetupTokenId', @PasswordSetupTokenId),
                    'queued'
                );
                """,
                new
                {
                    OutboxId = Guid.NewGuid(),
                    invite.TenantId,
                    InviteId = inviteId,
                    UserId = provisionedUserId,
                    RecipientEmail = invite.Email,
                    PasswordSetupTokenId = setupTokenId
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
        return row.ToResponse();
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

    private static string HashPasswordSetupToken(string rawToken)
    {
        var bytes = Encoding.UTF8.GetBytes(rawToken);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private sealed record ClinicAdminInviteRow(
        Guid InviteId,
        Guid TenantId,
        string Email,
        string Status,
        Guid ProvisionedUserId,
        string RequestedBy,
        string Reason,
        DateTime CreatedAt)
    {
        public OwnerClinicAdminInviteResponse ToResponse()
        {
            var utcValue = CreatedAt.Kind == DateTimeKind.Utc
                ? CreatedAt
                : DateTime.SpecifyKind(CreatedAt, DateTimeKind.Utc);

            return new OwnerClinicAdminInviteResponse(
                InviteId,
                TenantId,
                Email,
                Status,
                RequestedBy,
                Reason,
                new DateTimeOffset(utcValue),
                "read-model",
                ProvisionedUserId);
        }
    }
}
