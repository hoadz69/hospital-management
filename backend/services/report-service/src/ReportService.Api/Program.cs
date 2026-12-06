using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;
using ReportService.Api.Endpoints;
using ReportService.Application;
using ReportService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReportServiceApplication();
builder.Services.AddReportServiceInfrastructure(builder.Configuration);
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();

app.MapHealthChecks("/health")
    .AllowPlatformScope();
app.MapReportExportEndpoints();
app.MapClinicDashboardEndpoints();

app.Run();

public partial class Program;
