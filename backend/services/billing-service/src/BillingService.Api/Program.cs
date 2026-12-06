using BillingService.Api.Endpoints;
using BillingService.Application;
using BillingService.Infrastructure;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBillingServiceApplication();
builder.Services.AddBillingServiceInfrastructure(builder.Configuration);
builder.Services.AddRealtimeEventDispatcher(builder.Configuration, builder.Environment);
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();

app.MapHealthChecks("/health");
app.MapTenantBillingEndpoints();
app.MapClinicBillingEndpoints();

app.Run();

public partial class Program;
