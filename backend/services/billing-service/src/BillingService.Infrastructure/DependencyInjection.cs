using BillingService.Application.Billing;
using BillingService.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BillingService.Infrastructure;

/// <summary>
/// Đăng ký Infrastructure persistence của Billing Service.
/// </summary>
public static class DependencyInjection
{
    private const string BillingDbConnectionStringName = "BillingDb";
    private const string BillingDbEnvironmentVariable = "CLINICSAAS_BILLING_POSTGRESQL";

    /// <summary>
    /// Đăng ký repository read model Billing Service và validate cấu hình PostgreSQL bắt buộc.
    /// </summary>
    /// <param name="services">Service collection cua Billing Service.</param>
    /// <param name="configuration">Cấu hình runtime dùng để lấy connection string BillingDb.</param>
    /// <returns>Service collection sau khi đăng ký persistence.</returns>
    public static IServiceCollection AddBillingServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = ResolveBillingDbConnectionString(configuration);
        services.AddScoped<ITenantBillingReadModelRepository>(
            _ => new DapperTenantBillingReadModelRepository(connectionString));
        services.AddScoped<ITenantBillingOperationRequestRepository>(
            _ => new DapperTenantBillingOperationRequestRepository(connectionString));
        return services;
    }

    private static string ResolveBillingDbConnectionString(IConfiguration configuration)
    {
        var fromConfiguration = configuration.GetConnectionString(BillingDbConnectionStringName);
        var fromEnvironment = Environment.GetEnvironmentVariable(BillingDbEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromConfiguration) ? fromEnvironment : fromConfiguration;

        if (string.IsNullOrWhiteSpace(connectionString)
            || connectionString.Contains('<', StringComparison.Ordinal)
            || connectionString.Contains('>', StringComparison.Ordinal)
            || connectionString.Contains("${", StringComparison.Ordinal)
            || connectionString.Contains('}', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Billing PostgreSQL connection string is missing. Set ConnectionStrings:{BillingDbConnectionStringName} or {BillingDbEnvironmentVariable}.");
        }

        return connectionString;
    }
}
