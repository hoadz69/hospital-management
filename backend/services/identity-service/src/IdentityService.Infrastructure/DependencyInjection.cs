using ClinicSaaS.BuildingBlocks.Options;
using IdentityService.Application.Invites;
using IdentityService.Application.PasswordSetup;
using IdentityService.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityService.Infrastructure;

/// <summary>
/// Đăng ký dependency tầng Infrastructure của Identity Service.
/// </summary>
public static class DependencyInjection
{
    private const string IdentityDbConnectionStringName = "IdentityDb";
    private const string IdentityDbEnvironmentVariable = "CLINICSAAS_IDENTITY_POSTGRESQL";

    /// <summary>
    /// Đăng ký PostgreSQL placeholder options cho Identity Service.
    /// </summary>
    /// <param name="services">Service collection của Identity Service.</param>
    /// <param name="configuration">Configuration dùng để bind PostgreSQL options.</param>
    /// <returns>Service collection đã đăng ký Infrastructure services.</returns>
    public static IServiceCollection AddIdentityServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<PostgreSqlOptions>(configuration.GetSection(PostgreSqlOptions.SectionName));
        var connectionString = ResolveIdentityDbConnectionString(configuration);
        services.AddScoped<IClinicAdminInviteRepository>(
            _ => new DapperClinicAdminInviteRepository(connectionString));
        services.AddScoped<IPasswordSetupRepository>(
            _ => new DapperPasswordSetupRepository(connectionString));

        return services;
    }

    private static string ResolveIdentityDbConnectionString(IConfiguration configuration)
    {
        var fromConfiguration = configuration.GetConnectionString(IdentityDbConnectionStringName);
        var fromEnvironment = Environment.GetEnvironmentVariable(IdentityDbEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromConfiguration) ? fromEnvironment : fromConfiguration;

        if (string.IsNullOrWhiteSpace(connectionString)
            || connectionString.Contains('<', StringComparison.Ordinal)
            || connectionString.Contains('>', StringComparison.Ordinal)
            || connectionString.Contains("${", StringComparison.Ordinal)
            || connectionString.Contains('}', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Identity PostgreSQL connection string is missing. Set ConnectionStrings:{IdentityDbConnectionStringName} or {IdentityDbEnvironmentVariable}.");
        }

        return connectionString;
    }
}
