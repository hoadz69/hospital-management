using BookingService.Application;
using BookingService.Infrastructure;
using BookingService.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBookingInfrastructure();
builder.Services.AddScoped<BookingHandler>();

var app = builder.Build();

app.MapBookingEndpoints();

app.Run();
