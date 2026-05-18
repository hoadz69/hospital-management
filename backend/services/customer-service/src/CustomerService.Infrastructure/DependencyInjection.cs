using CustomerService.Application.Patients;
using CustomerService.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomerInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IPatientRepository, DapperPatientRepository>();
        return services;
    }
}
