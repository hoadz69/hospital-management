using BillingService.Application.Billing;
using BillingService.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BillingService.Tests;

/// <summary>
/// Unit test cho cấu hình persistence của Billing Service.
/// </summary>
public sealed class BillingInfrastructureDependencyInjectionTests
{
    /// <summary>
    /// Xác nhận cấu hình PostgreSQL hợp lệ đăng ký repository read model.
    /// </summary>
    [Fact]
    public void AddBillingServiceInfrastructure_ConfiguredBillingDb_RegistersReadModelRepository()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:BillingDb"] = "Host=localhost;Database=clinic_saas_billing;Username=clinic;Password=clinic"
            })
            .Build();
        var services = new ServiceCollection();

        services.AddBillingServiceInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<ITenantBillingReadModelRepository>());
    }

    /// <summary>
    /// Xác nhận thiếu connection string bị chặn lúc startup thay vì để request runtime rơi lỗi mơ hồ.
    /// </summary>
    [Fact]
    public void AddBillingServiceInfrastructure_MissingBillingDb_FailsFast()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        var error = Assert.Throws<InvalidOperationException>(
            () => services.AddBillingServiceInfrastructure(configuration));

        Assert.Contains("ConnectionStrings:BillingDb", error.Message);
    }
}
