using CustomerService.Application.Patients;
using CustomerService.Infrastructure.Persistence;
using CustomerService.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomerInfrastructure(this IServiceCollection services)
    {
        services.AddDataProtection()
            .SetApplicationName("ClinicSaaS.CustomerService");
        services.AddScoped<IPatientFieldProtector, DataProtectionPatientFieldProtector>();
        services.AddScoped<IPatientRepository, DapperPatientRepository>();
        return services;
    }
}
