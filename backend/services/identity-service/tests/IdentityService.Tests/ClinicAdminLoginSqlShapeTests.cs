using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Source-shape tests cho SQL login Clinic Admin trong Identity Service.
/// </summary>
public sealed class ClinicAdminLoginSqlShapeTests
{
    [Fact]
    public void Repository_ReadsActiveClinicAdminUserByTenantEmailAndRole()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("from identity.users", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("join identity.user_roles", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id = @TenantId", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("normalized_email = @Email", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'active'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("role_name = @RoleName", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("password_hash", source, StringComparison.OrdinalIgnoreCase);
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
                "DapperClinicAdminLoginRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("DapperClinicAdminLoginRepository.cs was not found from test output path.");
    }
}
