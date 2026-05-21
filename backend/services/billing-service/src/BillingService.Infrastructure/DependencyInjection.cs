using Microsoft.Extensions.DependencyInjection;

namespace BillingService.Infrastructure;

/// <summary>
/// Dang ky Infrastructure cua Billing Service; slice hien tai chua co persistence nen chi giu extension rong co chu dich.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Dang ky infrastructure Billing Service khi persistence duoc them o slice sau.
    /// </summary>
    /// <param name="services">Service collection cua Billing Service.</param>
    /// <returns>Service collection hien tai vi slice contract-stub chua can infrastructure dependency.</returns>
    public static IServiceCollection AddBillingServiceInfrastructure(this IServiceCollection services)
    {
        return services;
    }
}
