using BookingService.Application.Appointments;
using BookingService.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace BookingService.Infrastructure;

/// <summary>
/// Dang ky dependency injection cho Infrastructure layer cua Booking Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Them repository PostgreSQL cho Booking Service vao DI container.
    /// </summary>
    /// <param name="services">Service collection cua ung dung.</param>
    /// <returns>Service collection da dang ky.</returns>
    public static IServiceCollection AddBookingInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IAppointmentRepository, DapperAppointmentRepository>();
        return services;
    }
}
