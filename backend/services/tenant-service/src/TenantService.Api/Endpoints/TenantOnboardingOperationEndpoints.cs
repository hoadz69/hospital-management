using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Onboarding;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace TenantService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Owner Admin tao onboarding operation-intent cua tenant.
/// </summary>
public static class TenantOnboardingOperationEndpoints
{
    /// <summary>
    /// Map cac endpoint onboarding operation-intent tenant-scoped cho Owner Super Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua Tenant Service API.</param>
    /// <returns>Endpoint route builder sau khi map onboarding routes.</returns>
    public static IEndpointRouteBuilder MapTenantOnboardingOperationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/template-apply-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            TenantOnboardingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestTemplateApplyAsync(parsedTenantId, request, ct)))
            .WithTags("Owner Tenant Onboarding")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantOnboardingTemplateApplyRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/logo-upload-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            TenantOnboardingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestLogoUploadAsync(parsedTenantId, request, ct)))
            .WithTags("Owner Tenant Onboarding")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantOnboardingLogoUploadRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/custom-domain-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            TenantOnboardingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestCustomDomainAsync(parsedTenantId, request, ct)))
            .WithTags("Owner Tenant Onboarding")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantOnboardingCustomDomainRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/admin-invite-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            TenantOnboardingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestAdminInviteAsync(parsedTenantId, request, ct)))
            .WithTags("Owner Tenant Onboarding")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantOnboardingAdminInviteRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/onboarding/operation-requests", async (
            string tenantId,
            TenantOnboardingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.ListOperationRequestsAsync(parsedTenantId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Owner Tenant Onboarding")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsRead)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("ListTenantOnboardingOperationRequests");

        return endpoints;
    }

    private static async Task<IResult> ToOperationResultAsync(
        string tenantId,
        Func<Guid, Task<Result<TenantOnboardingOperationResponse>>> operation)
    {
        if (!Guid.TryParse(tenantId, out var parsedTenantId))
        {
            return HttpResults.Problem(
                detail: "Tenant id must be a valid GUID.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid tenant id");
        }

        var result = await operation(parsedTenantId);
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Accepted($"/api/owner/tenants/{parsedTenantId}/onboarding/operation-requests", result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "onboarding.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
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
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for tenant onboarding.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Owner Super Admin role is required for tenant onboarding.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Owner role required"));
            }

            return next(context);
        }

        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        if (IsOwnerSuperAdmin(ownerRoleHeader) || userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true)
            return next(context);

        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for tenant onboarding.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }
}
