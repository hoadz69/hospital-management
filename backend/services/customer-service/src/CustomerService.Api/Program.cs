using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using CustomerService.Api.Endpoints;
using CustomerService.Application;
using CustomerService.Application.ClinicalRecords;
using CustomerService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCustomerInfrastructure(builder.Configuration);
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<CustomerHandler>();
builder.Services.AddScoped<ClinicalRecordHandler>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
app.MapHealthChecks("/health")
    .AllowPlatformScope()
    .WithTags("System");
app.MapCustomerEndpoints();
app.MapClinicalRecordEndpoints();

app.Run();
