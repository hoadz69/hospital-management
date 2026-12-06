using BillingService.Application.Billing;
using BillingService.Application.ClinicBilling;
using Microsoft.Extensions.DependencyInjection;

namespace BillingService.Application;

/// <summary>
/// Dang ky cac use case Application cua Billing Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Dang ky handler read-only billing cho Owner Admin.
    /// </summary>
    /// <param name="services">Service collection cua Billing Service.</param>
    /// <returns>Service collection sau khi bo sung application services.</returns>
    public static IServiceCollection AddBillingServiceApplication(this IServiceCollection services)
    {
        services.AddScoped<TenantBillingReadModelHandler>();
        services.AddScoped<TenantBillingOperationHandler>();
        services.AddScoped<BillingRefundProviderProcessor>();
        services.AddScoped<ClinicBillingHandler>();
        return services;
    }
}
