using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Tenants;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace TenantService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho tenant lifecycle trong Tenant Service.
/// </summary>
public static class TenantEndpoints
{
    /// <summary>
    /// Map các endpoint tạo/list/get/update status tenant ở phạm vi platform.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Tenant Service API.</param>
    /// <returns>Endpoint route builder sau khi đã map nhóm `/api/tenants`.</returns>
    public static IEndpointRouteBuilder MapTenantEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants")
            .WithTags("Tenants")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerWhenRoleIsPresentAsync);

        endpoints.MapGet("/api/public/tenants/{tenantId:guid}/status", async (
            Guid tenantId,
            GetTenantByIdHandler handler,
            CancellationToken cancellationToken) =>
            {
                if (tenantId == Guid.Empty)
                {
                    return HttpResults.BadRequest(new { error = "Tenant id is required." });
                }

                var result = await handler.HandleAsync(tenantId, cancellationToken);
                if (!result.IsSuccess || result.Value is null)
                {
                    return ToErrorResult(result.Error);
                }

                var tenant = result.Value;
                var isSuspended = string.Equals(tenant.Status, TenantStatusCodes.Suspended, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tenant.Status, TenantStatusCodes.Archived, StringComparison.OrdinalIgnoreCase);
                var name = string.IsNullOrWhiteSpace(tenant.DisplayName)
                    ? tenant.Profile.ClinicName
                    : tenant.DisplayName;

                return HttpResults.Ok(new
                {
                    tenantId = Guid.TryParse(tenant.Id, out var parsedId) ? parsedId : tenantId,
                    slug = tenant.Slug,
                    name,
                    displayName = tenant.DisplayName,
                    status = tenant.Status,
                    isSuspended
                });
            })
            .WithTags("Public Tenants")
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithName("TenantServiceGetPublicTenantStatus")
            .WithSummary("Gets public tenant lifecycle status without requiring authentication.");

        group.MapPost("/", async (
            CreateTenantRequest request,
            CreateTenantHandler handler,
            CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess && result.Value is not null
                    ? HttpResults.Created($"/api/tenants/{result.Value.Id}", result.Value)
                    : ToErrorResult(result.Error);
            })
            .RequirePermission(PermissionCodes.TenantsWrite)
            .WithName("TenantServiceCreateTenant")
            .WithSummary("Creates a tenant in Tenant Service.");

        group.MapGet("/", async (
            string? status,
            string? search,
            int? limit,
            int? offset,
            ListTenantsHandler handler,
            CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(status, search, limit, offset, cancellationToken);
                return result.IsSuccess && result.Value is not null
                    ? HttpResults.Ok(result.Value)
                    : ToErrorResult(result.Error);
            })
            .RequirePermission(PermissionCodes.TenantsRead)
            .WithName("TenantServiceListTenants")
            .WithSummary("Lists tenants for Owner Super Admin.");

        group.MapGet("/{tenantId:guid}", async (
            Guid tenantId,
            GetTenantByIdHandler handler,
            CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(tenantId, cancellationToken);
                return result.IsSuccess && result.Value is not null
                    ? HttpResults.Ok(result.Value)
                    : ToErrorResult(result.Error);
            })
            .RequirePermission(PermissionCodes.TenantsRead)
            .WithName("TenantServiceGetTenantById")
            .WithSummary("Gets one tenant by id.");

        group.MapPatch("/{tenantId:guid}/status", async (
            Guid tenantId,
            UpdateTenantStatusRequest request,
            UpdateTenantStatusHandler handler,
            CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(tenantId, request, cancellationToken);
                return result.IsSuccess && result.Value is not null
                    ? HttpResults.Ok(result.Value)
                    : ToErrorResult(result.Error);
            })
            .RequirePermission(PermissionCodes.TenantsWrite)
            .WithName("TenantServiceUpdateTenantStatus")
            .WithSummary("Updates tenant status without billing/domain side effects.");

        return endpoints;
    }

    private static ValueTask<object?> RequireOwnerWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for platform tenant endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Owner Super Admin role is required for platform tenant endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Owner role required"));
            }

            return next(context);
        }

        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var hasOwnerHeader = !string.IsNullOrWhiteSpace(ownerRoleHeader);
        var hasClinicHeader = !string.IsNullOrWhiteSpace(clinicRoleHeader);

        if ((hasOwnerHeader && !IsOwnerRole(ownerRoleHeader))
            || (hasClinicHeader && !IsOwnerRole(clinicRoleHeader))
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.OwnerSuperAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Owner Super Admin role is required for platform tenant endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Owner role required"));
        }

        return next(context);
    }

    private static bool IsOwnerRole(string? role)
    {
        return string.Equals(role?.Trim(), RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role?.Trim(), "OwnerSuperAdmin", StringComparison.Ordinal);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "tenants.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "tenants.conflict" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status409Conflict,
                title: "Tenant conflict",
                extensions: BuildConflictExtensions(error)),
            "tenants.not_found" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status404NotFound,
                title: "Tenant not found"),
            _ => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title: error.Code)
        };
    }

    /// <summary>
    /// Trích danh sách field bị conflict từ <see cref="Error.Details"/> để gắn vào
    /// `extensions.fields` của ProblemDetails 409, giúp FE định vị input lỗi mà không
    /// phải regex parse trường `detail`.
    /// </summary>
    private static IDictionary<string, object?>? BuildConflictExtensions(Error error)
    {
        if (error.Details is null
            || !error.Details.TryGetValue(TenantErrors.FieldsDetailKey, out var fields)
            || fields.Length == 0)
        {
            return null;
        }

        return new Dictionary<string, object?>
        {
            [TenantErrors.FieldsDetailKey] = fields
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
