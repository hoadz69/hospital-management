using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Regression tests cho SQL shape cua DapperTenantRepository khi schema domain thay doi.
/// </summary>
public sealed class DapperTenantRepositorySqlShapeTests
{
    [Fact]
    public void CreateTenantDomainInsert_IncludesRequiredDnsSslColumns()
    {
        var source = File.ReadAllText(FindRepositorySource());
        var insertStart = source.IndexOf(
            "insert into platform.tenant_domains (",
            StringComparison.Ordinal);
        var insertEnd = source.IndexOf(
            "tenant.Domains.Select",
            insertStart,
            StringComparison.Ordinal);

        Assert.True(insertStart >= 0);
        Assert.True(insertEnd > insertStart);

        var insertBlock = source[insertStart..insertEnd];
        Assert.Contains("dns_status", insertBlock);
        Assert.Contains("dns_records", insertBlock);
        Assert.Contains("last_checked_at_utc", insertBlock);
        Assert.Contains("retry_count", insertBlock);
        Assert.Contains("ssl_status", insertBlock);
        Assert.Contains("status_message", insertBlock);
    }

    private static string FindRepositorySource()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "backend",
                "services",
                "tenant-service",
                "src",
                "TenantService.Infrastructure",
                "Persistence",
                "DapperTenantRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("DapperTenantRepository.cs was not found from the test output path.");
    }
}
