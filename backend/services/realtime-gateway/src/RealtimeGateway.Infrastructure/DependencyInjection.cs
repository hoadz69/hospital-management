using Microsoft.Extensions.DependencyInjection;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Infrastructure.Realtime;

namespace RealtimeGateway.Infrastructure;

/// <summary>
/// Đăng ký các thành phần Infrastructure layer của Realtime Gateway.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký publisher realtime in-memory mặc định vào DI container.
    /// </summary>
    /// <param name="services">Service collection của ứng dụng Realtime Gateway.</param>
    /// <returns>Service collection sau khi đăng ký Infrastructure layer.</returns>
    public static IServiceCollection AddRealtimeGatewayInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryClinicRealtimePublisher>();
        services.AddSingleton<IClinicRealtimePublisher>(provider =>
            provider.GetRequiredService<InMemoryClinicRealtimePublisher>());
        return services;
    }
}
