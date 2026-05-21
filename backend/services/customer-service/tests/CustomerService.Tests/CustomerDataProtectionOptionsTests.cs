using CustomerService.Application.Patients;
using CustomerService.Infrastructure;
using CustomerService.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CustomerService.Tests;

/// <summary>
/// Unit test cho cấu hình Data Protection key ring của Customer Service.
/// </summary>
public sealed class CustomerDataProtectionOptionsTests
{
    [Fact]
    public void Defaults_KeepKeyRingPathDisabled()
    {
        var options = new CustomerDataProtectionOptions();

        Assert.Equal("CustomerService:DataProtection", CustomerDataProtectionOptions.SectionName);
        Assert.Null(options.KeyRingPath);
        Assert.False(options.HasConfiguredKeyRingPath);
    }

    [Fact]
    public void EmptyPath_KeepKeyRingPathDisabled()
    {
        var options = new CustomerDataProtectionOptions { KeyRingPath = string.Empty };

        Assert.False(options.HasConfiguredKeyRingPath);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("<SET_KEY_RING_PATH>")]
    [InlineData("${CUSTOMER_KEY_RING_PATH}")]
    [InlineData("relative/key-ring")]
    public void Validate_RejectsUnsafeConfiguredPath(string keyRingPath)
    {
        var options = new CustomerDataProtectionOptions { KeyRingPath = keyRingPath };

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            (Action)(() => options.ResolveKeyRingDirectory()));
        Assert.Contains("CustomerService:DataProtection:KeyRingPath", error.Message);
    }

    [Fact]
    public void ResolveKeyRingDirectory_AcceptsAbsolutePath()
    {
        var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-customer-dp-{Guid.NewGuid():N}");
        var options = new CustomerDataProtectionOptions { KeyRingPath = root };

        var directory = options.ResolveKeyRingDirectory();

        Assert.Equal(Path.GetFullPath(root), directory.FullName);
    }

    [Fact]
    public void AddCustomerInfrastructure_EmptyKeyRingPath_RegistersFieldProtector()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        services.AddCustomerInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IPatientFieldProtector>());
    }

    [Fact]
    public void AddCustomerInfrastructure_ConfiguredKeyRingPath_CreatesDirectoryAndRegistersFieldProtector()
    {
        var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-customer-dp-{Guid.NewGuid():N}");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CustomerService:DataProtection:KeyRingPath"] = root
            })
            .Build();
        var services = new ServiceCollection();

        services.AddCustomerInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.True(Directory.Exists(root));
        Assert.NotNull(provider.GetRequiredService<IPatientFieldProtector>());
    }

    [Fact]
    public void AddCustomerInfrastructure_InvalidKeyRingPath_FailsFast()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CustomerService:DataProtection:KeyRingPath"] = "<SET_KEY_RING_PATH>"
            })
            .Build();
        var services = new ServiceCollection();

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            (Action)(() => services.AddCustomerInfrastructure(configuration)));
        Assert.Contains("CustomerService:DataProtection:KeyRingPath", error.Message);
    }
}
