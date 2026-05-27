using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Application.Notifications;
using NotificationService.Infrastructure.Delivery;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Infrastructure;

/// <summary>
/// Đăng ký Infrastructure persistence của Notification Service.
/// </summary>
public static class DependencyInjection
{
    private const string NotificationDbConnectionStringName = "NotificationDb";
    private const string NotificationDbEnvironmentVariable = "CLINICSAAS_NOTIFICATION_POSTGRESQL";

    /// <summary>
    /// Đăng ký repository notification và validate cấu hình PostgreSQL bắt buộc.
    /// </summary>
    /// <param name="services">Service collection của Notification Service.</param>
    /// <param name="configuration">Cấu hình runtime dùng để lấy connection string NotificationDb.</param>
    /// <returns>Service collection sau khi đăng ký Infrastructure layer.</returns>
    public static IServiceCollection AddNotificationServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = ResolveNotificationDbConnectionString(configuration);
        services.AddScoped<ITenantNotificationRepository>(
            _ => new DapperTenantNotificationRepository(connectionString));
        services.AddScoped<INotificationDeliveryOutboxWorkerRepository>(
            _ => new DapperNotificationDeliveryOutboxWorkerRepository(connectionString));
        if (IsSmtpDeliveryProvider(configuration))
        {
            services.AddScoped<INotificationDeliveryProviderClient, SmtpNotificationDeliveryProviderClient>();
        }
        else if (IsHttpNotificationDeliveryProvider(configuration))
        {
            services.AddHttpClient<INotificationDeliveryProviderClient, HttpNotificationDeliveryProviderClient>((serviceProvider, httpClient) =>
            {
                var options = serviceProvider
                    .GetRequiredService<Microsoft.Extensions.Options.IOptions<NotificationDeliveryWorkerOptions>>()
                    .Value;
                httpClient.Timeout = options.ProviderTimeout;
            });
        }
        else
        {
            services.AddScoped<INotificationDeliveryProviderClient, UnavailableNotificationDeliveryProviderClient>();
        }

        services.AddOptions<NotificationDeliveryWorkerOptions>()
            .Bind(configuration.GetSection(NotificationDeliveryWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "NotificationDeliveryWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "NotificationDeliveryWorker ProcessingLease phai lon hon 0.")
            .Validate(options => options.HasValidProviderConfiguration(), "NotificationDeliveryWorker chua the bat khi Email/SMS/Zalo provider that chua duoc cau hinh.");
        services.AddHostedService<NotificationDeliveryWorker>();
        return services;
    }

    private static string ResolveNotificationDbConnectionString(IConfiguration configuration)
    {
        var fromConfiguration = configuration.GetConnectionString(NotificationDbConnectionStringName);
        var fromEnvironment = Environment.GetEnvironmentVariable(NotificationDbEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromConfiguration) ? fromEnvironment : fromConfiguration;

        if (string.IsNullOrWhiteSpace(connectionString)
            || connectionString.Contains('<', StringComparison.Ordinal)
            || connectionString.Contains('>', StringComparison.Ordinal)
            || connectionString.Contains("${", StringComparison.Ordinal)
            || connectionString.Contains('}', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Notification PostgreSQL connection string is missing. Set ConnectionStrings:{NotificationDbConnectionStringName} or {NotificationDbEnvironmentVariable}.");
        }

        return connectionString;
    }

    private static bool IsSmtpDeliveryProvider(IConfiguration configuration)
    {
        var provider = configuration[$"{NotificationDeliveryWorkerOptions.SectionName}:Provider"];
        return string.Equals(provider, NotificationDeliveryWorkerOptions.SmtpProvider, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsHttpNotificationDeliveryProvider(IConfiguration configuration)
    {
        var provider = configuration[$"{NotificationDeliveryWorkerOptions.SectionName}:Provider"];
        return string.Equals(provider, NotificationDeliveryWorkerOptions.SmsHttpProvider, StringComparison.OrdinalIgnoreCase)
            || string.Equals(provider, NotificationDeliveryWorkerOptions.ZaloHttpProvider, StringComparison.OrdinalIgnoreCase);
    }
}
