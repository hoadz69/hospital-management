using BillingService.Application.Billing;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace BillingService.Api.Endpoints;

/// <summary>
/// HTTP endpoints read-only cho Owner Admin xem billing cua tenant.
/// </summary>
public static class TenantBillingEndpoints
{
    /// <summary>
    /// Map endpoint billing detail theo tenant cho Owner Super Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua Billing Service.</param>
    /// <returns>Endpoint route builder sau khi map Billing routes.</returns>
    public static IEndpointRouteBuilder MapTenantBillingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing", async (
            string tenantId,
            TenantBillingReadModelHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.GetTenantBillingAsync(parsedTenantId, ct);
            if (result.IsFailure)
            {
                var statusCode = string.Equals(result.Error.Code, "billing.not_found", StringComparison.Ordinal)
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status400BadRequest;

                return HttpResults.Problem(
                    detail: result.Error.Message,
                    statusCode: statusCode,
                    title: result.Error.Code);
            }

            return HttpResults.Ok(result.Value);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingDetail");

        return endpoints;
    }

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;

        if (IsOwnerSuperAdmin(ownerRoleHeader) || userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true)
            return next(context);

        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for tenant billing.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }
}
