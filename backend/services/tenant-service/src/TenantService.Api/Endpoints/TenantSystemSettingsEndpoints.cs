using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.SystemSettings;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace TenantService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints tenant-scoped cho System Settings của từng phòng khám.
/// </summary>
public static class TenantSystemSettingsEndpoints
{
    /// <summary>
    /// Map các endpoint đọc/cập nhật <c>/api/tenants/{tenantId:guid}/system-settings</c> cho Clinic Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Tenant Service API.</param>
    /// <returns>Endpoint route builder sau khi map nhóm system-settings.</returns>
    public static IEndpointRouteBuilder MapTenantSystemSettingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/system-settings")
            .WithTags("Tenant System Settings")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (
            Guid tenantId,
            TenantSystemSettingsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetAsync(tenantId, cancellationToken);
            return ToResult(result);
        })
            .WithName("TenantServiceGetSystemSettings")
            .WithSummary("Gets clinic system settings hydrated with tenant profile defaults.");

        group.MapPut("/", async (
            Guid tenantId,
            HttpContext httpContext,
            UpsertTenantSystemSettingsRequest request,
            TenantSystemSettingsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var headerActor = httpContext.Request.Headers["X-Clinic-Actor"].FirstOrDefault();
            var correlationId = httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault();
            var result = await handler.UpdateAsync(tenantId, request, headerActor, correlationId, cancellationToken);
            return ToResult(result);
        })
            .WithName("TenantServiceUpsertSystemSettings")
            .WithSummary("Validates and persists clinic system settings with sanitized audit log.");

        return endpoints;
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
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for tenant system settings endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant system settings endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasClinicRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerHasOwnerOnly = string.IsNullOrWhiteSpace(clinicRoleHeader)
            && !string.IsNullOrWhiteSpace(ownerRoleHeader)
            && !IsClinicAdminRole(ownerRoleHeader);

        if ((headerHasClinicRole && !IsClinicAdminRole(clinicRoleHeader))
            || headerHasOwnerOnly
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant system settings endpoints.",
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

    private static IResult ToResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "system_settings.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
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

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
