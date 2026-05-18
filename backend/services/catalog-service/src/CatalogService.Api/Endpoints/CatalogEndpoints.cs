using CatalogService.Application;

namespace CatalogService.Api.Endpoints;

/// <summary>
/// Map cac endpoint REST cho Catalog Service: dich vu va nhan su phong kham.
/// Tat ca endpoint yeu cau tenant context qua route parameter tenantId.
/// </summary>
public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tenants/{tenantId:guid}/catalog");

        group.MapGet("/services", async (Guid tenantId, CatalogHandler handler) =>
        {
            var items = await handler.ListServicesAsync(tenantId);
            return Results.Ok(new { items, total = items.Count });
        });

        group.MapGet("/services/{serviceId:guid}", async (Guid tenantId, Guid serviceId, CatalogHandler handler) =>
        {
            var entity = await handler.GetServiceAsync(tenantId, serviceId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPost("/services", async (Guid tenantId, CreateServiceRequest request, CatalogHandler handler) =>
        {
            var entity = await handler.CreateServiceAsync(
                tenantId, request.Name, request.Category, request.Description,
                request.DurationMinutes, request.Price, request.Currency);
            return Results.Created($"/api/tenants/{tenantId}/catalog/services/{entity.Id}", entity);
        });

        group.MapGet("/staff", async (Guid tenantId, CatalogHandler handler) =>
        {
            var items = await handler.ListStaffAsync(tenantId);
            return Results.Ok(new { items, total = items.Count });
        });

        group.MapGet("/staff/{staffId:guid}", async (Guid tenantId, Guid staffId, CatalogHandler handler) =>
        {
            var entity = await handler.GetStaffAsync(tenantId, staffId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPost("/staff", async (Guid tenantId, CreateStaffRequest request, CatalogHandler handler) =>
        {
            var entity = await handler.CreateStaffAsync(
                tenantId, request.FullName, request.Role, request.Specialization,
                request.Phone, request.Email);
            return Results.Created($"/api/tenants/{tenantId}/catalog/staff/{entity.Id}", entity);
        });
    }
}

/// <summary>
/// Request body tao moi dich vu phong kham.
/// </summary>
/// <param name="Name">Ten dich vu bat buoc.</param>
/// <param name="Category">Danh muc dich vu.</param>
/// <param name="Description">Mo ta dich vu.</param>
/// <param name="DurationMinutes">Thoi luong kham tinh bang phut.</param>
/// <param name="Price">Gia dich vu.</param>
/// <param name="Currency">Don vi tien te, mac dinh VND.</param>
public sealed record CreateServiceRequest(
    string Name, string Category, string Description,
    int DurationMinutes, decimal Price, string Currency);

/// <summary>
/// Request body tao moi nhan su phong kham.
/// </summary>
/// <param name="FullName">Ho ten nhan su bat buoc.</param>
/// <param name="Role">Vai tro (doctor, nurse, technician...).</param>
/// <param name="Specialization">Chuyen mon.</param>
/// <param name="Phone">So dien thoai.</param>
/// <param name="Email">Email lien he.</param>
public sealed record CreateStaffRequest(
    string FullName, string Role, string Specialization,
    string Phone, string Email);
