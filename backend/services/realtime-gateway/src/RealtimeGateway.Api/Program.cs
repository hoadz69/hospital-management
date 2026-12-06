using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.OpenApi;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;
using RealtimeGateway.Api.Endpoints;
using RealtimeGateway.Api.Realtime;
using RealtimeGateway.Application;
using RealtimeGateway.Application.Realtime;
using RealtimeGateway.Infrastructure;
using RealtimeGateway.Infrastructure.Realtime;

const string RealtimeBrowserCorsPolicy = "RealtimeBrowserCors";

string[] defaultAllowedOrigins =
[
    "http://localhost:5173",
    "http://localhost:5174",
    "http://localhost:5175",
    "http://127.0.0.1:5173",
    "http://127.0.0.1:5174",
    "http://127.0.0.1:5175"
];

var builder = WebApplication.CreateBuilder(args);

var configuredOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()?
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
var allowedOrigins = configuredOrigins is { Length: > 0 }
    ? configuredOrigins
    : defaultAllowedOrigins;

builder.Services.AddRealtimeGatewayApplication();
builder.Services.AddRealtimeGatewayInfrastructure();
builder.Services.AddSingleton<IClinicRealtimePublisher, SignalRClinicRealtimePublisher>();
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddCors(options =>
{
    options.AddPolicy(RealtimeBrowserCorsPolicy, policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services.AddSignalR()
    .AddClinicRedisBackplaneIfConfigured(builder.Configuration, builder.Environment);
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddClinicSaaSOpenApi("realtime-gateway", "Realtime Gateway");

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRouting();
app.UseCors(RealtimeBrowserCorsPolicy);
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();

app.UseClinicSaaSOpenApi("Realtime Gateway");
app.MapHealthChecks("/health")
    .AllowPlatformScope()
    .WithTags("System");
app.MapInternalRealtimeEndpoints();
app.MapClinicRealtimeHubs();

app.Run();

/// <summary>
/// Điểm khởi chạy ứng dụng Realtime Gateway để hỗ trợ khởi tạo trong integration/unit test host.
/// </summary>
public partial class Program;
