using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Source-shape tests cho SQL redemption token đặt mật khẩu trong Identity Service.
/// </summary>
public sealed class PasswordSetupPersistenceSqlShapeTests
{
    [Fact]
    public void Migration_AddsPasswordHashStorageForIdentityUsers()
    {
        var source = File.ReadAllText(FindMigrationSource());

        Assert.Contains("password_hash text", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("comment on column identity.users.password_hash", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_password_setup_tokens_hash_status", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_CompletesTokenAndActivatesUserInTransaction()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("update identity.users", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("password_hash = @PasswordHash", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'active'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("update identity.password_setup_tokens", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'used'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("token_hash = @TokenHash", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires_at_utc > now()", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PasswordHashing.HashPassword", source, StringComparison.Ordinal);
        Assert.Contains("SHA256", source, StringComparison.Ordinal);
    }

    private static string FindRepositorySource()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(
                current.FullName,
                "src",
                "IdentityService.Infrastructure",
                "Persistence",
                "DapperPasswordSetupRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("DapperPasswordSetupRepository.cs was not found from test output path.");
    }

    private static string FindMigrationSource()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(
                current.FullName,
                "src",
                "IdentityService.Infrastructure",
                "Migrations",
                "0001_create_clinic_admin_invites.sql");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("0001_create_clinic_admin_invites.sql was not found from test output path.");
    }
}
