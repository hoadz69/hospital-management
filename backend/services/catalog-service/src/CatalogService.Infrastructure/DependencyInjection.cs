using CatalogService.Application.Services;
using CatalogService.Application.Staff;
using CatalogService.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace CatalogService.Infrastructure;

/// <summary>
/// Dang ky dependency injection cho Infrastructure layer cua Catalog Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Them cac repository PostgreSQL cho Catalog Service vao DI container.
    /// </summary>
    /// <param name="services">Service collection cua ung dung.</param>
    /// <returns>Service collection da dang ky.</returns>
    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IClinicServiceRepository, DapperClinicServiceRepository>();
        services.AddScoped<IStaffRepository, DapperStaffRepository>();
        return services;
    }
}
