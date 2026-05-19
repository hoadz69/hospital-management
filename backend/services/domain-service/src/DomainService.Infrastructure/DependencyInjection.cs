using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DomainService.Application.Domains;
using DomainService.Infrastructure.TenantService;

namespace DomainService.Infrastructure;

/// <summary>
/// Đăng ký dependency tầng Infrastructure của Domain Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Giữ extension DI cho boundary Infrastructure; Wave A chưa có PostgreSQL/Redis persistence.
    /// </summary>
    /// <param name="services">Service collection của Domain Service.</param>
    /// <param name="configuration">Configuration của service, sẽ dùng khi bật persistence thật.</param>
    /// <returns>Service collection đã đăng ký Infrastructure services.</returns>
    public static IServiceCollection AddDomainServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<TenantDomainResolverClientOptions>(
            configuration.GetSection(TenantDomainResolverClientOptions.SectionName));
        services.AddHttpClient<TenantDomainResolverClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TenantDomainResolverClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Tenant Service",
                "Services:TenantService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        });
        services.AddScoped<ITenantDomainResolverClient>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantDomainResolverClient>());
        services.AddScoped<ITenantDomainManagementClient>(serviceProvider =>
            serviceProvider.GetRequiredService<TenantDomainResolverClient>());

        return services;
    }

    private static string ResolveServiceBaseUrl(
        string? configuredBaseUrl,
        string? environmentVariable,
        string serviceName,
        string configPath)
    {
        var fromEnvironment = string.IsNullOrWhiteSpace(environmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(environmentVariable);
        var baseUrl = string.IsNullOrWhiteSpace(fromEnvironment)
            ? configuredBaseUrl
            : fromEnvironment;

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                $"{serviceName} base URL is missing. Set '{environmentVariable}' or {configPath}.");
        }

        return baseUrl;
    }
}
