using BookingService.Api.Endpoints;
using BookingService.Application;
using BookingService.Infrastructure;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Realtime;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBookingInfrastructure();
builder.Services.AddRealtimeEventDispatcher(builder.Configuration, builder.Environment);
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<BookingHandler>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseRouting();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
app.MapHealthChecks("/health")
    .AllowPlatformScope()
    .WithTags("System");
app.MapBookingEndpoints();

app.Run();
