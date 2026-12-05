using CatalogService.Api.Endpoints;
using CatalogService.Application;
using CatalogService.Infrastructure;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCatalogInfrastructure();
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<CatalogHandler>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
app.MapHealthChecks("/health")
    .AllowPlatformScope()
    .WithTags("System");
app.MapCatalogEndpoints();

app.Run();
