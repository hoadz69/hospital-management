using ApiGateway.Api.Endpoints;
using ApiGateway.Api.Middleware;
using ApiGateway.Application;
using ApiGateway.Infrastructure;
using ClinicSaaS.BuildingBlocks.OpenApi;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiGatewayApplication();
builder.Services.AddApiGatewayInfrastructure(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddClinicSaaSOpenApi("api-gateway", "API Gateway");
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRouting();
app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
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
app.MapOwnerBillingGatewayEndpoints();
app.MapOwnerTenantOnboardingGatewayEndpoints();
app.MapOwnerOperationsGatewayEndpoints();
app.MapPublicIdentityGatewayEndpoints();
app.MapPhase5PublicTenantResolverEndpoints();

app.Run();

public partial class Program;
