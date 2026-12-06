using ApiGateway.Api.Endpoints;
using ApiGateway.Api.Middleware;
using ApiGateway.Api.Security;
using ApiGateway.Application;
using ApiGateway.Infrastructure;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.OpenApi;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiGatewayApplication();
builder.Services.AddApiGatewayInfrastructure(builder.Configuration);
builder.Services.AddClinicJwtValidation(builder.Configuration, builder.Environment);
Program.ConfigureGatewaySecurityHeaders(builder.Services, builder.Configuration, builder.Environment);
Program.ConfigureGatewayCors(builder.Services, builder.Configuration, builder.Environment);
Program.ConfigureGatewayRateLimiting(builder.Services, builder.Configuration, builder.Environment);
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddClinicSaaSOpenApi("api-gateway", "API Gateway");
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GatewaySecurityHeadersMiddleware>();
app.UseRouting();
app.UseCors(Program.GatewayBrowserCorsPolicyName);
app.UseRateLimiter();
app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health")
    .AllowPlatformScope()
    .WithTags("System");
app.UseClinicSaaSOpenApi("API Gateway");
app.MapSystemEndpoints("api-gateway");
app.MapTenantEndpoints();
app.MapPhase4ContractEndpoints();
app.MapOwnerPlanCatalogContractEndpoints();
app.MapCatalogGatewayEndpoints();
app.MapBookingGatewayEndpoints();
app.MapCustomerGatewayEndpoints();
app.MapNotificationGatewayEndpoints();
app.MapReportGatewayEndpoints();
app.MapClinicBillingGatewayEndpoints();
app.MapOwnerBillingGatewayEndpoints();
app.MapOwnerTenantOnboardingGatewayEndpoints();
app.MapOwnerOperationsGatewayEndpoints();
app.MapPublicIdentityGatewayEndpoints();
app.MapPublicWebsiteGatewayEndpoints();
app.MapPatientPortalGatewayEndpoints();
app.MapPhase5PublicTenantResolverEndpoints();

app.Run();

/// <summary>
/// Điểm khởi chạy API Gateway và cấu hình CORS policy dùng chung cho host + integration tests.
/// </summary>
public partial class Program
{
    public const string GatewayBrowserCorsPolicyName = "GatewayBrowserCors";

    private static readonly string[] DefaultAllowedCorsOrigins =
    [
        "http://localhost:5173",
        "http://localhost:5174",
        "http://localhost:5175",
        "http://127.0.0.1:5173",
        "http://127.0.0.1:5174",
        "http://127.0.0.1:5175"
    ];

    /// <summary>
    /// Đăng ký tùy chọn security headers cho middleware phản hồi của API Gateway.
    /// </summary>
    /// <param name="services">Service collection của ứng dụng.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <param name="environment">Môi trường thực thi hiện tại.</param>
    public static void ConfigureGatewaySecurityHeaders(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddSingleton(GatewaySecurityHeadersOptions.FromConfiguration(configuration, environment));
    }

    /// <summary>
    /// Đăng ký Rate Limiter cho API Gateway theo IP khách và nhóm route.
    /// </summary>
    /// <param name="services">Service collection của ứng dụng.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <param name="environment">Môi trường thực thi hiện tại.</param>
    public static void ConfigureGatewayRateLimiting(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddGatewayRateLimiting(configuration, environment);
    }

    /// <summary>
    /// Đăng ký CORS policy cho trình duyệt FE dev (5173..5175), Cors:AllowedOrigins và Origin null khi được phép.
    /// </summary>
    /// <param name="services">Service collection của ứng dụng.</param>
    /// <param name="configuration">Cấu hình ứng dụng.</param>
    /// <param name="environment">Môi trường thực thi hiện tại.</param>
    public static void ConfigureGatewayCors(
        IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var configuredOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>()?
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (configuredOrigins is not { Length: > 0 })
        {
            var rawCsv = configuration["Cors:AllowedOrigins"];
            if (!string.IsNullOrWhiteSpace(rawCsv))
            {
                configuredOrigins = rawCsv
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(origin => !string.IsNullOrWhiteSpace(origin))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }

        var allowedOriginSet = new HashSet<string>(
            configuredOrigins is { Length: > 0 } ? configuredOrigins : DefaultAllowedCorsOrigins,
            StringComparer.OrdinalIgnoreCase);

        var allowNullOrigin = configuration.GetValue<bool?>("Cors:AllowNullOrigin")
            ?? environment.IsDevelopment();

        services.AddCors(options =>
        {
            options.AddPolicy(GatewayBrowserCorsPolicyName, policy =>
            {
                policy
                    .SetIsOriginAllowed(origin =>
                    {
                        if (string.IsNullOrWhiteSpace(origin))
                        {
                            return false;
                        }

                        var trimmedOrigin = origin.Trim();
                        if (string.Equals(trimmedOrigin, "null", StringComparison.OrdinalIgnoreCase))
                        {
                            return allowNullOrigin;
                        }

                        return allowedOriginSet.Contains(trimmedOrigin);
                    })
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
    }
}
