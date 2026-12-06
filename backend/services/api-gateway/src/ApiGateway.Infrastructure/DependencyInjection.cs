using ClinicSaaS.BuildingBlocks.Options;
using ApiGateway.Application.Billing;
using ApiGateway.Application.Domains;
using ApiGateway.Application.Tenants;
using ApiGateway.Application.Templates;
using ApiGateway.Application.WebsiteCms;
using ApiGateway.Application.Catalog;
using ApiGateway.Application.Booking;
using ApiGateway.Infrastructure.Billing;
using ApiGateway.Infrastructure.Booking;
using ApiGateway.Infrastructure.Catalog;
using ApiGateway.Infrastructure.Domains;
using ApiGateway.Infrastructure.Http;
using ApiGateway.Application.Customer;
using ApiGateway.Infrastructure.Customer;
using ApiGateway.Application.Identity;
using ApiGateway.Application.Monitoring;
using ApiGateway.Application.Notifications;
using ApiGateway.Application.Reports;
using ApiGateway.Infrastructure.Identity;
using ApiGateway.Infrastructure.Monitoring;
using ApiGateway.Infrastructure.Notifications;
using ApiGateway.Infrastructure.Reports;
using ApiGateway.Infrastructure.Templates;
using ApiGateway.Infrastructure.Tenants;
using ApiGateway.Infrastructure.WebsiteCms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ApiGateway.Infrastructure;

/// <summary>
/// Đăng ký dependency tầng Infrastructure của API Gateway.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký config PostgreSQL placeholder và typed HttpClient tới Tenant Service.
    /// </summary>
    /// <param name="services">Service collection của API Gateway.</param>
    /// <param name="configuration">Configuration dùng để bind service URLs và placeholder options.</param>
    /// <returns>Service collection đã đăng ký Infrastructure services.</returns>
    public static IServiceCollection AddApiGatewayInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<GatewayForwardingHeadersHandler>();

        services.Configure<PostgreSqlOptions>(configuration.GetSection(PostgreSqlOptions.SectionName));
        services.Configure<TenantServiceClientOptions>(configuration.GetSection(TenantServiceClientOptions.SectionName));
        services.Configure<DomainServiceClientOptions>(configuration.GetSection(DomainServiceClientOptions.SectionName));
        services.Configure<TemplateServiceClientOptions>(configuration.GetSection(TemplateServiceClientOptions.SectionName));
        services.Configure<WebsiteCmsServiceClientOptions>(configuration.GetSection(WebsiteCmsServiceClientOptions.SectionName));
        services.AddHttpClient<IDomainServiceClient, DomainServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<DomainServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Domain Service",
                "Services:DomainService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();
        services.AddHttpClient<ITenantServiceClient, TenantServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TenantServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Tenant Service",
                "Services:TenantService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();
        services.AddHttpClient<IOwnerTenantOnboardingServiceClient, TenantServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TenantServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Tenant Service",
                "Services:TenantService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();
        services.AddHttpClient<ITemplateServiceClient, TemplateServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TemplateServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Template Service",
                "Services:TemplateService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();
        services.AddHttpClient<IWebsiteCmsServiceClient, WebsiteCmsServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<WebsiteCmsServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Website CMS Service",
                "Services:WebsiteCmsService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<BookingServiceClientOptions>(configuration.GetSection(BookingServiceClientOptions.SectionName));
        services.AddHttpClient<IBookingServiceClient, BookingServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BookingServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Booking Service",
                "Services:BookingService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<CatalogServiceClientOptions>(configuration.GetSection(CatalogServiceClientOptions.SectionName));
        services.AddHttpClient<ICatalogServiceClient, CatalogServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CatalogServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Catalog Service",
                "Services:CatalogService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<CustomerServiceClientOptions>(configuration.GetSection(CustomerServiceClientOptions.SectionName));
        services.AddHttpClient<ICustomerServiceClient, CustomerServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<CustomerServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Customer Service",
                "Services:CustomerService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<BillingServiceClientOptions>(configuration.GetSection(BillingServiceClientOptions.SectionName));
        services.AddHttpClient<IBillingServiceClient, BillingServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<BillingServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Billing Service",
                "Services:BillingService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<NotificationServiceClientOptions>(configuration.GetSection(NotificationServiceClientOptions.SectionName));
        services.AddHttpClient<INotificationServiceClient, NotificationServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<NotificationServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Notification Service",
                "Services:NotificationService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<ReportServiceClientOptions>(configuration.GetSection(ReportServiceClientOptions.SectionName));
        services.AddHttpClient<IReportServiceClient, ReportServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ReportServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Report Service",
                "Services:ReportService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.Configure<IdentityServiceClientOptions>(configuration.GetSection(IdentityServiceClientOptions.SectionName));
        services.AddHttpClient<IIdentityServiceClient, IdentityServiceClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<IdentityServiceClientOptions>>().Value;
            var baseUrl = ResolveServiceBaseUrl(
                options.BaseUrl,
                options.BaseUrlEnvironmentVariable,
                "Identity Service",
                "Services:IdentityService:BaseUrl");
            httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }).AddHttpMessageHandler<GatewayForwardingHeadersHandler>();

        services.AddHttpClient(HttpPlatformMonitoringService.ProbeHttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(2);
        });
        services.AddScoped<IPlatformMonitoringService, HttpPlatformMonitoringService>();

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
