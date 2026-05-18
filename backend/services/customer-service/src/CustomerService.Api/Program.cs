using CustomerService.Application;
using CustomerService.Infrastructure;
using CustomerService.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCustomerInfrastructure();
builder.Services.AddScoped<CustomerHandler>();

var app = builder.Build();

app.MapCustomerEndpoints();

app.Run();
