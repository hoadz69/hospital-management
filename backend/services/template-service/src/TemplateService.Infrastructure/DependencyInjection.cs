using TemplateService.Application.Templates;
using TemplateService.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace TemplateService.Infrastructure;

/// <summary>
/// Đăng ký dependency tầng Infrastructure của Template Service.
/// </summary>
public static class DependencyInjection
{
    private const string TemplateDbConnectionStringName = "TemplateDb";
    private const string TemplateDbEnvironmentVariable = "CLINICSAAS_TEMPLATE_POSTGRESQL";

    /// <summary>
    /// Đăng ký repository active template và validate cấu hình PostgreSQL bắt buộc.
    /// </summary>
    /// <param name="services">Service collection của Template Service.</param>
    /// <param name="configuration">Configuration runtime dùng để lấy connection string TemplateDb.</param>
    /// <returns>Service collection đã đăng ký Infrastructure services.</returns>
    public static IServiceCollection AddTemplateServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = ResolveTemplateDbConnectionString(configuration);
        services.AddScoped<ITenantTemplateStateRepository>(
            _ => new DapperTenantTemplateStateRepository(connectionString));
        return services;
    }

    private static string ResolveTemplateDbConnectionString(IConfiguration configuration)
    {
        var fromConfiguration = configuration.GetConnectionString(TemplateDbConnectionStringName);
        var fromEnvironment = Environment.GetEnvironmentVariable(TemplateDbEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromConfiguration) ? fromEnvironment : fromConfiguration;

        if (string.IsNullOrWhiteSpace(connectionString)
            || connectionString.Contains('<', StringComparison.Ordinal)
            || connectionString.Contains('>', StringComparison.Ordinal)
            || connectionString.Contains("${", StringComparison.Ordinal)
            || connectionString.Contains('}', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Template PostgreSQL connection string is missing. Set ConnectionStrings:{TemplateDbConnectionStringName} or {TemplateDbEnvironmentVariable}.");
        }

        return connectionString;
    }
}
