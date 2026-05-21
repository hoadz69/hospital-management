using System.Data;
using System.Security.Cryptography;
using System.Text;
using ClinicSaaS.Contracts.Identity;
using Dapper;
using IdentityService.Application.PasswordSetup;
using Npgsql;

namespace IdentityService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper xử lý redeem token đặt mật khẩu lần đầu cho user pending.
/// </summary>
public sealed class DapperPasswordSetupRepository : IPasswordSetupRepository
{
    private const int PasswordHashIterations = 100_000;
    private const int PasswordSaltSize = 16;
    private const int PasswordHashSize = 32;
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Tạo repository dùng PostgreSQL connection string của Identity Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL đã validate từ cấu hình runtime.</param>
    public DapperPasswordSetupRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperPasswordSetupRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<CompletePasswordSetupResponse?> CompleteAsync(
        PasswordSetupCompleteModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();
        using var transaction = db.BeginTransaction();
        var tokenHash = HashPasswordSetupToken(model.RawToken);
        var passwordHash = HashPassword(model.NewPassword);

        var row = await db.QuerySingleOrDefaultAsync<PasswordSetupRow>(
            new CommandDefinition(
                """
                with matched_token as (
                    select
                        id,
                        tenant_id,
                        user_id
                    from identity.password_setup_tokens
                    where id = @TokenId
                        and token_hash = @TokenHash
                        and status = 'active'
                        and expires_at_utc > now()
                    for update
                ),
                used_token as (
                    update identity.password_setup_tokens token
                    set
                        status = 'used',
                        updated_at_utc = now()
                    from matched_token matched
                    where token.id = matched.id
                    returning
                        matched.tenant_id,
                        matched.user_id
                ),
                activated_user as (
                    update identity.users users
                    set
                        password_hash = @PasswordHash,
                        status = 'active',
                        updated_at_utc = now()
                    from used_token used
                    where users.id = used.user_id
                        and users.tenant_id = used.tenant_id
                    returning
                        users.tenant_id as TenantId,
                        users.id as UserId,
                        users.status as Status
                )
                select
                    TenantId,
                    UserId,
                    Status,
                    'read-model' as Source
                from activated_user;
                """,
                new
                {
                    model.TokenId,
                    TokenHash = tokenHash,
                    PasswordHash = passwordHash
                },
                transaction,
                cancellationToken: cancellationToken));

        transaction.Commit();
        return row?.ToResponse();
    }

    private static string HashPasswordSetupToken(string rawToken)
    {
        var bytes = Encoding.UTF8.GetBytes(rawToken);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static string HashPassword(string password)
    {
        Span<byte> salt = stackalloc byte[PasswordSaltSize];
        RandomNumberGenerator.Fill(salt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            PasswordHashIterations,
            HashAlgorithmName.SHA256,
            PasswordHashSize);

        return string.Join(
            '$',
            "pbkdf2_sha256",
            PasswordHashIterations.ToString(),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    private sealed record PasswordSetupRow(
        Guid TenantId,
        Guid UserId,
        string Status,
        string Source)
    {
        public CompletePasswordSetupResponse ToResponse()
        {
            return new CompletePasswordSetupResponse(
                TenantId,
                UserId,
                Status,
                Source);
        }
    }
}
