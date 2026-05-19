using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// Endpoint filters dung chung cho cac route gateway tenant-scoped.
/// </summary>
internal static class TenantRouteGuardFilters
{
    /// <summary>
    /// Chan request neu tenant trong route khong khop tenant context da resolve.
    /// </summary>
    /// <param name="context">Context filter cua endpoint dang xu ly.</param>
    /// <param name="next">Filter ke tiep trong pipeline.</param>
    /// <returns>Ket qua 403 khi mismatch, hoac chuyen tiep den endpoint khi hop le.</returns>
    public static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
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

    /// <summary>
    /// Trong giai doan auth placeholder, chan role header/user context khac Clinic Admin.
    /// </summary>
    /// <param name="context">Context filter cua endpoint dang xu ly.</param>
    /// <param name="next">Filter ke tiep trong pipeline.</param>
    /// <returns>Ket qua 403 khi role sai, hoac chuyen tiep den endpoint khi hop le.</returns>
    public static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var userContext = context.HttpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var clinicRoleHeader = context.HttpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        var hasClinicAdminRole = headerIsClinicAdmin || userContext.HasRole(RoleNames.ClinicAdmin);

        if (!hasClinicAdminRole
            || (headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant gateway endpoints.",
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
