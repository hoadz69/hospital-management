using BookingService.Api.Endpoints;
using BookingService.Application;
using BookingService.Infrastructure;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBookingInfrastructure();
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<BookingHandler>();

var app = builder.Build();

app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
app.MapBookingEndpoints();

app.Run();
