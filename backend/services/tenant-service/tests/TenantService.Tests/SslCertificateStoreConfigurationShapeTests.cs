using System.Text.Json;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Regression test cho section cấu hình certificate store an toàn trong Tenant Service.
/// </summary>
public sealed class SslCertificateStoreConfigurationShapeTests
{
    [Theory]
    [InlineData("appsettings.json")]
    [InlineData("appsettings.Development.json")]
    public void Appsettings_DefinesDisabledCertificateStoreSectionWithoutMaterial(string fileName)
    {
        var json = File.ReadAllText(FindAppsettingsSource(fileName));

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.True(root.TryGetProperty("SslCertificateStore", out var section));
        Assert.Equal("Disabled", section.GetProperty("Provider").GetString());
        Assert.Equal("tenant-domains/ssl", section.GetProperty("ReferencePrefix").GetString());
        Assert.DoesNotContain("certificate_body", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("certificate_pem", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("private_key", json, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindAppsettingsSource(string fileName)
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
                "TenantService.Api",
                fileName);

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"{fileName} was not found from the test output path.");
    }
}
