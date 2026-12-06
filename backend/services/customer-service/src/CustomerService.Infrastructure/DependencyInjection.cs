using CustomerService.Application.ClinicalRecords;
using CustomerService.Application.Patients;
using CustomerService.Infrastructure.Persistence;
using CustomerService.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCustomerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var options = new CustomerDataProtectionOptions
        {
            KeyRingPath = configuration[$"{CustomerDataProtectionOptions.SectionName}:KeyRingPath"]
        };

        var dataProtectionBuilder = services.AddDataProtection()
            .SetApplicationName("ClinicSaaS.CustomerService");

        if (options.HasConfiguredKeyRingPath)
        {
            var keyRingDirectory = options.ResolveKeyRingDirectory();
            CreateKeyRingDirectory(keyRingDirectory);
            dataProtectionBuilder.PersistKeysToFileSystem(keyRingDirectory);
        }

        services.AddScoped<IPatientFieldProtector, DataProtectionPatientFieldProtector>();
        services.AddScoped<IPatientRepository, DapperPatientRepository>();
        services.AddScoped<IClinicalRecordRepository, DapperClinicalRecordRepository>();
        return services;
    }

    private static void CreateKeyRingDirectory(DirectoryInfo keyRingDirectory)
    {
        try
        {
            Directory.CreateDirectory(keyRingDirectory.FullName);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException(
                "CustomerService:DataProtection:KeyRingPath directory cannot be created by the Customer Service runtime.",
                ex);
        }
    }
}
