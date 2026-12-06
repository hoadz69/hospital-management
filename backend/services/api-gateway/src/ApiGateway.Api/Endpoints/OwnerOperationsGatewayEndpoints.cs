using ApiGateway.Application.Monitoring;
using ApiGateway.Application.Templates;
using ApiGateway.Application.Tenants;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway routes cho nhóm vận hành Owner Super Admin: Global Template Library, Audit Logs, Monitoring Health và Platform Settings.
/// </summary>
public static class OwnerOperationsGatewayEndpoints
{
    /// <summary>
    /// Map các endpoint `/api/owner/*` phục vụ Owner Operations tại API Gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của API Gateway.</param>
    /// <returns>Endpoint route builder sau khi đã map nhóm route Owner Operations.</returns>
    public static IEndpointRouteBuilder MapOwnerOperationsGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/owner")
            .WithTags("Owner Operations")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync);

        group.MapGet("/templates", async (
            string? search,
            string? specialty,
            ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            using var response = await templateServiceClient.ListOwnerTemplatesAsync(
                search,
                specialty,
                ResolveForwardedOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                cancellationToken);

            return await ToGatewayResultAsync(response, httpContext, cancellationToken);
        })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("GatewayListOwnerTemplates")
            .WithSummary("Forwards Owner Global Template Library queries to Template Service.");

        group.MapGet("/audit-logs", async (
            string? severity,
            string? action,
            string? tenant,
            string? search,
            int? limit,
            int? offset,
            ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            using var response = await tenantServiceClient.ListOwnerAuditLogsAsync(
                severity,
                action,
                tenant,
                search,
                limit,
                offset,
                ResolveForwardedOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                cancellationToken);

            return await ToGatewayResultAsync(response, httpContext, cancellationToken);
        })
            .RequirePermission(PermissionCodes.AuditLogsRead)
            .WithName("GatewayListOwnerAuditLogs")
            .WithSummary("Forwards Owner cross-tenant audit log queries to Tenant Service.");

        group.MapGet("/monitoring/health", async (
            string? group,
            string? status,
            string? search,
            IPlatformMonitoringService monitoringService,
            CancellationToken cancellationToken) =>
        {
            var result = await monitoringService.GetHealthAsync(group, status, search, cancellationToken);
            return HttpResults.Ok(result);
        })
            .RequirePermission(PermissionCodes.MonitoringRead)
            .WithName("GatewayGetOwnerMonitoringHealth")
            .WithSummary("Aggregates live /health probe results for all 13 microservices at API Gateway.");

        group.MapGet("/platform-settings", async (
            ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            using var response = await tenantServiceClient.GetOwnerPlatformSettingsAsync(
                ResolveForwardedOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                cancellationToken);

            return await ToGatewayResultAsync(response, httpContext, cancellationToken);
        })
            .RequirePermission(PermissionCodes.PlatformSettingsRead)
            .WithName("GatewayGetOwnerPlatformSettings")
            .WithSummary("Forwards Owner platform settings read requests to Tenant Service.");

        group.MapPut("/platform-settings", async (
            UpdateOwnerPlatformSettingsRequest request,
            ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            using var response = await tenantServiceClient.UpdateOwnerPlatformSettingsAsync(
                request,
                ResolveForwardedOwnerRole(httpContext),
                ResolveForwardedOwnerActor(httpContext),
                GetCorrelationId(httpContext),
                cancellationToken);

            return await ToGatewayResultAsync(response, httpContext, cancellationToken);
        })
            .RequirePermission(PermissionCodes.PlatformSettingsWrite)
            .WithName("GatewayUpdateOwnerPlatformSettings")
            .WithSummary("Forwards Owner platform settings update requests to Tenant Service.");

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
            if (userContext is { IsAuthenticated: true } && userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return next(context);
            }

            return ForbiddenOwnerResult();
        }

        var ownerRoleHeader = GetOwnerRoleHeader(httpContext);
        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(clinicRoleHeader) && !IsOwnerSuperAdmin(clinicRoleHeader))
        {
            return ForbiddenOwnerResult();
        }

        if (userContext is not null && userContext.Roles.Count > 0)
        {
            if (!userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ForbiddenOwnerResult();
            }

            if (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsOwnerSuperAdmin(ownerRoleHeader))
            {
                return ForbiddenOwnerResult();
            }

            return next(context);
        }

        if (IsOwnerSuperAdmin(ownerRoleHeader))
        {
            return next(context);
        }

        return ForbiddenOwnerResult();
    }

    private static ValueTask<object?> ForbiddenOwnerResult()
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for Owner operations endpoints.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static string? GetOwnerRoleHeader(HttpContext httpContext)
    {
        return ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext)
            ? httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault()
            : null;
    }

    private static string? ResolveForwardedOwnerRole(HttpContext httpContext)
    {
        var ownerRoleHeader = GetOwnerRoleHeader(httpContext);
        if (!string.IsNullOrWhiteSpace(ownerRoleHeader))
        {
            return ownerRoleHeader.Trim();
        }

        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        return userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true
            ? RoleNames.OwnerSuperAdmin
            : null;
    }

    private static string? ResolveForwardedOwnerActor(HttpContext httpContext)
    {
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        if (!string.IsNullOrWhiteSpace(userContext?.Email))
        {
            return userContext.Email.Trim();
        }

        if (!string.IsNullOrWhiteSpace(userContext?.UserId))
        {
            return userContext.UserId.Trim();
        }

        var actorHeader = httpContext.Request.Headers["X-Owner-Actor"].FirstOrDefault();
        return string.IsNullOrWhiteSpace(actorHeader) ? null : actorHeader.Trim();
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role?.Trim(), RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role?.Trim(), "OwnerSuperAdmin", StringComparison.Ordinal);
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (response.Headers.Location is not null)
        {
            httpContext.Response.Headers.Location = response.Headers.Location.ToString();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
        return HttpResults.Content(body, contentType, statusCode: (int)response.StatusCode);
    }
}
