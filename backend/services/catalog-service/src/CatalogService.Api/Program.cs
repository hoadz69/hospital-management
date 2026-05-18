using CatalogService.Application;
using CatalogService.Infrastructure;
using CatalogService.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCatalogInfrastructure();
builder.Services.AddScoped<CatalogHandler>();

var app = builder.Build();

app.MapCatalogEndpoints();

app.Run();
