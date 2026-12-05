using Microsoft.Extensions.DependencyInjection;
using RealtimeGateway.Application.Realtime;

namespace RealtimeGateway.Application;

/// <summary>
/// Đăng ký các thành phần Application layer của Realtime Gateway.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký validator và use case điều phối realtime vào DI container.
    /// </summary>
    /// <param name="services">Service collection của ứng dụng Realtime Gateway.</param>
    /// <returns>Service collection sau khi đăng ký Application layer.</returns>
    public static IServiceCollection AddRealtimeGatewayApplication(this IServiceCollection services)
    {
        services.AddSingleton<ClinicRealtimeSubscriptionValidator>();
        return services;
    }
}
