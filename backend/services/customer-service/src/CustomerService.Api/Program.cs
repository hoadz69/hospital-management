using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using CustomerService.Api.Endpoints;
using CustomerService.Application;
using CustomerService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCustomerInfrastructure(builder.Configuration);
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<CustomerHandler>();

var app = builder.Build();

app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
app.MapCustomerEndpoints();

app.Run();
