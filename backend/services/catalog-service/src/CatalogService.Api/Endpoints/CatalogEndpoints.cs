using CatalogService.Application;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace CatalogService.Api.Endpoints;

/// <summary>
/// Map cac endpoint REST cho Catalog Service: dich vu va nhan su phong kham.
/// Tat ca endpoint yeu cau tenant context qua route parameter tenantId.
/// </summary>
public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tenants/{tenantId:guid}/catalog")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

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

        group.MapPut("/services/{serviceId:guid}", async Task<IResult> (
            Guid tenantId,
            Guid serviceId,
            UpdateServiceRequest request,
            CatalogHandler handler) =>
        {
            try
            {
                var entity = await handler.UpdateServiceAsync(
                    tenantId, serviceId, request.Name, request.Category, request.Description,
                    request.DurationMinutes, request.Price, request.Currency, request.Status);
                return entity is null ? Results.NotFound() : Results.Ok(entity);
            }
            catch (ArgumentException ex)
            {
                return Results.ValidationProblem(ToValidationDetails(ex));
            }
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

    private static IDictionary<string, string[]> ToValidationDetails(ArgumentException exception)
    {
        var field = string.IsNullOrWhiteSpace(exception.ParamName) ? "request" : exception.ParamName;
        return new Dictionary<string, string[]> { [field] = [exception.Message] };
    }

    private static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var routeTenantId = context.HttpContext.Request.RouteValues["tenantId"]?.ToString();
        var tenantContextAccessor = context.HttpContext.RequestServices.GetRequiredService<ITenantContextAccessor>();

        if (!string.Equals(routeTenantId, tenantContextAccessor.Current.TenantId, StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Tenant context does not match the tenant route parameter.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Tenant scope mismatch"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var userContext = context.HttpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var clinicRoleHeader = context.HttpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        if ((headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Catalog endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role, RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role, "ClinicAdmin", StringComparison.Ordinal);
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
/// Request body cap nhat dich vu phong kham.
/// </summary>
/// <param name="Name">Ten dich vu bat buoc.</param>
/// <param name="Category">Danh muc dich vu.</param>
/// <param name="Description">Mo ta dich vu.</param>
/// <param name="DurationMinutes">Thoi luong kham tinh bang phut.</param>
/// <param name="Price">Gia dich vu.</param>
/// <param name="Currency">Don vi tien te, mac dinh VND neu bo trong.</param>
/// <param name="Status">Trang thai hien hanh cua dich vu.</param>
public sealed record UpdateServiceRequest(
    string Name, string Category, string Description,
    int DurationMinutes, decimal Price, string Currency, string Status);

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
