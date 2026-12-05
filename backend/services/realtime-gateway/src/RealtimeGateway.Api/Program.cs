using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.OpenApi;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;
using RealtimeGateway.Api.Hubs;
using RealtimeGateway.Application;
using RealtimeGateway.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRealtimeGatewayApplication();
builder.Services.AddRealtimeGatewayInfrastructure();
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddSignalR();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();
builder.Services.AddClinicSaaSOpenApi("realtime-gateway", "Realtime Gateway");

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();

app.UseClinicSaaSOpenApi("Realtime Gateway");
app.MapHealthChecks("/health")
    .AllowPlatformScope()
    .WithTags("System");
app.MapHub<ClinicEventsHub>("/hubs/clinic-events")
    .RequireTenantContext();

app.Run();

/// <summary>
/// Điểm khởi chạy ứng dụng Realtime Gateway để hỗ trợ khởi tạo trong integration/unit test host.
/// </summary>
public partial class Program;
