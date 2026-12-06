using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.Contracts.Realtime;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NotificationService.Application.Notifications;

namespace NotificationService.Application;

/// <summary>
/// Đăng ký Application use case của Notification Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký handler notification inbox/read-state.
    /// </summary>
    /// <param name="services">Service collection của Notification Service.</param>
    /// <returns>Service collection sau khi đăng ký Application layer.</returns>
    public static IServiceCollection AddNotificationServiceApplication(this IServiceCollection services)
    {
        services.AddScoped<TenantNotificationHandler>();
        services.AddScoped<NotificationDeliveryProcessor>();
        services.TryAddSingleton<IRealtimeEventDispatcher>(NoOpRealtimeEventDispatcher.Instance);
        return services;
    }
}
