using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ReportService.Application.Reports;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ReportService.Api.Endpoints;

/// <summary>
/// HTTP endpoints tenant-scoped cung cấp KPI tổng quan cho Clinic Dashboard.
/// </summary>
public static class ClinicDashboardEndpoints
{
    /// <summary>
    /// Map route <c>GET /api/tenants/{tenantId:guid}/dashboard/overview</c> cho Clinic Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Report Service.</param>
    /// <returns>Endpoint route builder sau khi map dashboard routes.</returns>
    public static IEndpointRouteBuilder MapClinicDashboardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/dashboard")
            .WithTags("Clinic Dashboard")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/overview", async (
            Guid tenantId,
            DateOnly? date,
            ClinicDashboardHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetOverviewAsync(tenantId, date, cancellationToken);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetClinicDashboardOverview");

        return endpoints;
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "reports.validation" => HttpResults.ValidationProblem(error.Details?.ToDictionary(
                item => item.Key,
                item => item.Value) ?? new Dictionary<string, string[]>
            {
                ["request"] = [error.Message]
            }),
            "reports.tenant_mismatch" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status403Forbidden,
                title: "Tenant scope mismatch"),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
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
                    detail: "Authenticated JWT is required for tenant Dashboard endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant Dashboard endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        if ((headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Dashboard endpoints.",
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
