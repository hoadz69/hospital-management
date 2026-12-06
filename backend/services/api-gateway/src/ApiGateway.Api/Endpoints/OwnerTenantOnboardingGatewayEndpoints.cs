using ApiGateway.Application.Tenants;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Owner Admin onboarding operation-intent cua tenant.
/// </summary>
public static class OwnerTenantOnboardingGatewayEndpoints
{
    /// <summary>
    /// Map route Owner onboarding tai gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map Owner onboarding routes.</returns>
    public static IEndpointRouteBuilder MapOwnerTenantOnboardingGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/template-apply-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            IOwnerTenantOnboardingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "template-apply", request, client, httpContext, ct))
            .WithTags("OwnerTenantOnboarding")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantOnboardingTemplateApplyRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/logo-upload-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            IOwnerTenantOnboardingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "logo-upload", request, client, httpContext, ct))
            .WithTags("OwnerTenantOnboarding")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantOnboardingLogoUploadRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/custom-domain-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            IOwnerTenantOnboardingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "custom-domain", request, client, httpContext, ct))
            .WithTags("OwnerTenantOnboarding")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantOnboardingCustomDomainRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/onboarding/admin-invite-requests", async (
            string tenantId,
            TenantOnboardingOperationRequest request,
            IOwnerTenantOnboardingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "admin-invite", request, client, httpContext, ct))
            .WithTags("OwnerTenantOnboarding")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsWrite)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantOnboardingAdminInviteRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/onboarding/operation-requests", async (
            string tenantId,
            IOwnerTenantOnboardingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.ListOnboardingOperationsAsync(
                parsedTenantId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerTenantOnboarding")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .RequirePermission(PermissionCodes.TenantsRead)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayListTenantOnboardingOperationRequests");

        return endpoints;
    }

    private static async Task<IResult> ForwardOperationAsync(
        string tenantId,
        string operationType,
        TenantOnboardingOperationRequest request,
        IOwnerTenantOnboardingServiceClient client,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (!Guid.TryParse(tenantId, out var parsedTenantId))
        {
            return HttpResults.Problem(
                detail: "Tenant id must be a valid GUID.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid tenant id");
        }

        using var response = await client.CreateOnboardingOperationAsync(
            parsedTenantId,
            operationType,
            request,
            GetOwnerRole(httpContext),
            GetCorrelationId(httpContext),
            ct);
        return await ToGatewayResultAsync(response, ct);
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
            if (userContext is { IsAuthenticated: true }
                && !userContext.HasRole(RoleNames.Patient)
                && userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return next(context);
            }

            return ForbiddenOwnerResult();
        }

        var ownerRoleHeader = GetOwnerRole(httpContext);
        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(clinicRoleHeader) && !IsOwnerSuperAdmin(clinicRoleHeader))
        {
            return ForbiddenOwnerResult();
        }

        if (userContext is not null && userContext.Roles.Count > 0)
        {
            if (!userContext.HasRole(RoleNames.OwnerSuperAdmin)
                || userContext.HasRole(RoleNames.Patient)
                || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsOwnerSuperAdmin(ownerRoleHeader)))
            {
                return ForbiddenOwnerResult();
            }

            return next(context);
        }

        if (IsOwnerSuperAdmin(ownerRoleHeader))
            return next(context);

        return ForbiddenOwnerResult();
    }

    private static ValueTask<object?> ForbiddenOwnerResult()
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for tenant onboarding.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static string? GetOwnerRole(HttpContext httpContext)
    {
        if (ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext))
        {
            var header = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                return header;
            }
        }

        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        return userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true
            ? RoleNames.OwnerSuperAdmin
            : null;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        return HttpResults.Text(body, "application/json", statusCode: (int)response.StatusCode);
    }
}
