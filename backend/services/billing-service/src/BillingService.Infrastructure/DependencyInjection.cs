using BillingService.Application.Billing;
using BillingService.Application.ClinicBilling;
using BillingService.Infrastructure.Billing;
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
        services.AddScoped<IBillingRefundProviderOutboxWorkerRepository>(
            _ => new DapperBillingRefundProviderOutboxWorkerRepository(connectionString));
        services.AddScoped<IClinicBillingRepository>(
            _ => new DapperClinicBillingRepository(connectionString));
        if (IsHttpRefundApiProvider(configuration))
        {
            services.AddHttpClient<IBillingRefundProviderClient, HttpBillingRefundProviderClient>((serviceProvider, httpClient) =>
            {
                var options = serviceProvider
                    .GetRequiredService<Microsoft.Extensions.Options.IOptions<BillingRefundProviderWorkerOptions>>()
                    .Value;
                httpClient.Timeout = options.ProviderTimeout;
            });
        }
        else
        {
            services.AddScoped<IBillingRefundProviderClient, UnavailableBillingRefundProviderClient>();
        }

        services.AddOptions<BillingRefundProviderWorkerOptions>()
            .Bind(configuration.GetSection(BillingRefundProviderWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "BillingRefundProviderWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "BillingRefundProviderWorker ProcessingLease phai lon hon 0.")
            .Validate(options => options.RetryDelay > TimeSpan.Zero, "BillingRefundProviderWorker RetryDelay phai lon hon 0.")
            .Validate(options => options.HasValidProviderConfiguration(), "BillingRefundProviderWorker chua the bat khi payment provider that chua duoc cau hinh.");
        services.AddHostedService<BillingRefundProviderWorker>();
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

    private static bool IsHttpRefundApiProvider(IConfiguration configuration)
    {
        var provider = configuration[$"{BillingRefundProviderWorkerOptions.SectionName}:Provider"];
        return string.Equals(provider, BillingRefundProviderWorkerOptions.HttpRefundApiProvider, StringComparison.OrdinalIgnoreCase);
    }
}
