using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Operations;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace TenantService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Owner Audit Logs và Platform Settings trong Tenant Service.
/// </summary>
public static class OwnerOperationsEndpoints
{
    /// <summary>
    /// Map các endpoint vận hành nền tảng và kiểm toán cross-tenant cho Owner Super Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Tenant Service API.</param>
    /// <returns>Endpoint route builder sau khi map nhóm route <c>/api/owner</c>.</returns>
    public static IEndpointRouteBuilder MapOwnerOperationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/owner")
            .WithTags("Owner Operations")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync);

        group.MapGet("/audit-logs", async (
            string? severity,
            string? action,
            string? tenant,
            string? search,
            int? limit,
            int? offset,
            OwnerAuditLogHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.ListAsync(
                severity,
                action,
                tenant,
                search,
                limit,
                offset,
                cancellationToken);
            return ToResult(result);
        })
            .RequirePermission(PermissionCodes.AuditLogsRead)
            .WithName("TenantServiceOwnerListAuditLogs")
            .WithSummary("Queries sanitized platform and cross-tenant audit logs for Owner Super Admin.");

        group.MapGet("/platform-settings", async (
            OwnerPlatformSettingsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.GetAsync(cancellationToken);
            return ToResult(result);
        })
            .RequirePermission(PermissionCodes.PlatformSettingsRead)
            .WithName("TenantServiceOwnerGetPlatformSettings")
            .WithSummary("Reads singleton platform settings for Owner Super Admin.");

        group.MapPut("/platform-settings", async (
            HttpContext httpContext,
            UpdateOwnerPlatformSettingsRequest request,
            OwnerPlatformSettingsHandler handler,
            CancellationToken cancellationToken) =>
        {
            var headerActor = httpContext.Request.Headers["X-Owner-Actor"].FirstOrDefault();
            var result = await handler.UpdateAsync(request, headerActor, cancellationToken);
            return ToResult(result);
        })
            .RequirePermission(PermissionCodes.PlatformSettingsWrite)
            .WithName("TenantServiceOwnerUpdatePlatformSettings")
            .WithSummary("Validates and persists platform settings with audit trail in a PostgreSQL transaction.");

        return endpoints;
    }

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (userContext is null || !userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return UnauthorizedResult();
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ForbiddenResult();
            }

            return next(context);
        }

        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(clinicRoleHeader) && !IsOwnerRole(clinicRoleHeader))
        {
            return ForbiddenResult();
        }

        if (userContext is not null && userContext.Roles.Count > 0)
        {
            if (!userContext.HasRole(RoleNames.OwnerSuperAdmin)
                || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsOwnerRole(ownerRoleHeader)))
            {
                return ForbiddenResult();
            }

            return next(context);
        }

        if (!IsOwnerRole(ownerRoleHeader))
        {
            return ForbiddenResult();
        }

        return next(context);
    }

    private static ValueTask<object?> UnauthorizedResult()
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Authenticated JWT is required for platform operations endpoints.",
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Authentication required"));
    }

    private static ValueTask<object?> ForbiddenResult()
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for platform operations endpoints.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static bool IsOwnerRole(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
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
            "audit_logs.validation" or "platform_settings.validation"
                => HttpResults.ValidationProblem(ToValidationDetails(error)),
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
