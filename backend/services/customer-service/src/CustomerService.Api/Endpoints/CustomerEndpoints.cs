using CustomerService.Application;

namespace CustomerService.Api.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tenants/{tenantId:guid}/patients");

        group.MapGet("/", async (Guid tenantId, CustomerHandler handler) =>
        {
            var items = await handler.ListPatientsAsync(tenantId);
            return Results.Ok(new { items, total = items.Count });
        });

        group.MapGet("/{patientId:guid}", async (Guid tenantId, Guid patientId, CustomerHandler handler) =>
        {
            var entity = await handler.GetPatientAsync(tenantId, patientId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPost("/", async (Guid tenantId, CreatePatientRequest request, CustomerHandler handler) =>
        {
            var entity = await handler.CreatePatientAsync(
                tenantId, request.FullName, request.Gender, request.DateOfBirth,
                request.Phone, request.Email, request.Address);
            return Results.Created($"/api/tenants/{tenantId}/patients/{entity.Id}", entity);
        });
    }
}

public sealed record CreatePatientRequest(
    string FullName, string Gender, DateOnly DateOfBirth,
    string Phone, string Email, string Address);
