using System.Data;
using ClinicSaaS.Contracts.Identity;
using Dapper;
using IdentityService.Application.Auth;
using IdentityService.Infrastructure.Auth;
using Npgsql;

namespace IdentityService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper xác thực Clinic Admin active bằng read model Identity.
/// </summary>
public sealed class DapperClinicAdminLoginRepository : IClinicAdminLoginRepository
{
    private const string ClinicAdminRoleName = "clinic.admin";
    private const string Source = "read-model";
    private const string AuthMode = "placeholder-rbac";
    private readonly Func<IDbConnection> _connectionFactory;

    /// <summary>
    /// Tạo repository dùng PostgreSQL connection string của Identity Service.
    /// </summary>
    /// <param name="connectionString">Connection string PostgreSQL đã validate từ cấu hình runtime.</param>
    public DapperClinicAdminLoginRepository(string connectionString)
        : this(() => new NpgsqlConnection(connectionString))
    {
    }

    internal DapperClinicAdminLoginRepository(Func<IDbConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <inheritdoc />
    public async Task<ClinicAdminLoginResponse?> LoginAsync(
        ClinicAdminLoginModel model,
        CancellationToken cancellationToken)
    {
        using var db = _connectionFactory();
        db.Open();

        var row = await db.QuerySingleOrDefaultAsync<ClinicAdminLoginRow>(
            new CommandDefinition(
                """
                select
                    users.tenant_id as TenantId,
                    users.id as UserId,
                    users.normalized_email as Email,
                    roles.role_name as Role,
                    users.status as Status,
                    users.password_hash as PasswordHash
                from identity.users users
                join identity.user_roles roles
                    on roles.user_id = users.id
                    and roles.role_name = @RoleName
                where users.tenant_id = @TenantId
                    and users.normalized_email = @Email
                    and users.status = 'active'
                    and users.password_hash is not null
                limit 1;
                """,
                new
                {
                    model.TenantId,
                    model.Email,
                    RoleName = ClinicAdminRoleName
                },
                cancellationToken: cancellationToken));

        if (row is null || !PasswordHashing.VerifyPassword(model.Password, row.PasswordHash))
        {
            return null;
        }

        return new ClinicAdminLoginResponse(
            row.TenantId,
            row.UserId,
            row.Email,
            row.Role,
            row.Status,
            Source,
            AuthMode,
            AccessToken: null,
            TokenType: null,
            ExpiresAtUtc: null,
            ClaimsMode: "none");
    }

    private sealed record ClinicAdminLoginRow(
        Guid TenantId,
        Guid UserId,
        string Email,
        string Role,
        string Status,
        string PasswordHash);
}
