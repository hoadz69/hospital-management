using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using TenantService.Application.Domains;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace TenantService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Domain DNS/SSL state do Tenant Service persist.
/// </summary>
public static class TenantDomainOperationsEndpoints
{
    /// <summary>
    /// Map cac endpoint FE dung de bo mock DNS retry va SSL pending.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua Tenant Service API.</param>
    /// <returns>Endpoint route builder sau khi map nhom domain operations.</returns>
    public static IEndpointRouteBuilder MapTenantDomainOperationsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/internal/domains/resolve", (
            string? domain,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.ResolvePublicDomainAsync(domain, cancellationToken)))
            .AllowPlatformScope()
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithTags("Tenant Domain Operations")
            .WithName("TenantServiceResolvePublicDomain")
            .WithSummary("Resolves a public domain to its owning tenant from the persisted domain registry.");

        var internalGroup = endpoints.MapGroup("/api/internal/tenants/{tenantId:guid}")
            .WithTags("Tenant Domain Operations")
            .AllowPlatformScope();

        internalGroup.MapGet("/domains", (
            Guid tenantId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToDomainListResultAsync(tenantId, handler.ListDomainsAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("TenantServiceInternalListTenantDomains")
            .WithSummary("Lists persisted tenant domains for Domain Service.");

        internalGroup.MapGet("/domains/{domainId:guid}", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToDomainResponseResultAsync(tenantId, handler.GetSslStatusAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("TenantServiceInternalGetTenantDomain")
            .WithSummary("Gets one persisted tenant domain for Domain Service.");

        internalGroup.MapPost("/domains", (
            Guid tenantId,
            RegisterDomainRequest request,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.RegisterDomainAsync(tenantId, request, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("TenantServiceInternalRegisterTenantDomain")
            .WithSummary("Registers a tenant domain for Domain Service.");

        internalGroup.MapPost("/domains/{domainId:guid}/verify", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToVerificationResultAsync(domainId, handler.RetryDnsAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("TenantServiceInternalVerifyTenantDomain")
            .WithSummary("Updates DNS verification state for Domain Service.");

        internalGroup.MapGet("/domains/{domainId:guid}/verify-status", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToVerificationResultAsync(domainId, handler.GetSslStatusAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("TenantServiceInternalGetTenantDomainVerifyStatus")
            .WithSummary("Reads DNS verification state for Domain Service.");

        internalGroup.MapGet("/domains/{domainId:guid}/ssl-status", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToDomainResponseResultAsync(tenantId, handler.GetSslStatusAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("TenantServiceInternalGetTenantDomainSslStatus")
            .WithSummary("Reads SSL state for Domain Service.");

        internalGroup.MapPost("/domains/{domainId:guid}/ssl-request", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            ISslIssuanceQueue sslIssuanceQueue,
            CancellationToken cancellationToken) => ToDomainResponseResultAsync(
                tenantId,
                RequestSslIssuanceAndEnqueueAsync(tenantId, domainId, handler, sslIssuanceQueue, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("TenantServiceInternalRequestTenantDomainSslIssuance")
            .WithSummary("Queues safe SSL pending state for Domain Service without issuing certificates.");

        internalGroup.MapPost("/publish", (
            Guid tenantId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.PublishAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("TenantServiceInternalPublishTenantWebsite")
            .WithSummary("Publishes tenant website against persisted primary domain.");

        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}")
            .WithTags("Tenant Domain Operations")
            .RequireTenantContext()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireOwnerWhenRoleIsPresentAsync);

        group.MapGet("/domains", (
            Guid tenantId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.ListDomainsAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("TenantServiceListTenantDomainDnsSslStates")
            .WithSummary("Lists persisted DNS/SSL state for tenant domains.");

        group.MapPost("/domains/{domainId:guid}/dns-retry", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.RetryDnsAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("TenantServiceRetryTenantDomainDns")
            .WithSummary("Persists DNS retry request and returns updated DNS/SSL state.");

        group.MapGet("/domains/{domainId:guid}/ssl-status", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.GetSslStatusAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("TenantServiceGetTenantDomainSslStatus")
            .WithSummary("Returns persisted SSL state for one tenant domain.");

        group.MapPost("/domains/{domainId:guid}/ssl-request", (
            Guid tenantId,
            Guid domainId,
            TenantDomainOperationsHandler handler,
            ISslIssuanceQueue sslIssuanceQueue,
            CancellationToken cancellationToken) => ToResultAsync(
                RequestSslIssuanceAndEnqueueAsync(tenantId, domainId, handler, sslIssuanceQueue, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("TenantServiceRequestTenantDomainSslIssuance")
            .WithSummary("Persists SSL pending state after DNS verification without issuing certificates.");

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
                    detail: "Authenticated JWT is required for tenant domain DNS/SSL endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Owner Super Admin role is required for tenant domain DNS/SSL endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Owner role required"));
            }

            return next(context);
        }

        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(ownerRoleHeader);
        var headerIsOwner = IsOwnerRole(ownerRoleHeader);

        if ((headerHasRole && !headerIsOwner)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.OwnerSuperAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Owner Super Admin role is required for tenant domain DNS/SSL endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Owner role required"));
        }

        return next(context);
    }

    private static bool IsOwnerRole(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }

    private static async Task<Result<DomainDnsSslStateResponse>> RequestSslIssuanceAndEnqueueAsync(
        Guid tenantId,
        Guid domainId,
        TenantDomainOperationsHandler handler,
        ISslIssuanceQueue sslIssuanceQueue,
        CancellationToken cancellationToken)
    {
        var result = await handler.RequestSslIssuanceAsync(tenantId, domainId, cancellationToken);
        if (result.IsSuccess)
        {
            await sslIssuanceQueue.EnqueueAsync(
                new SslIssuanceWorkItem(tenantId, domainId),
                cancellationToken);
        }

        return result;
    }

    private static IResult ToResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    private static async Task<IResult> ToResultAsync<T>(Task<Result<T>> resultTask)
    {
        return ToResult(await resultTask);
    }

    private static async Task<IResult> ToDomainListResultAsync(
        Guid tenantId,
        Task<Result<DomainDnsSslListResponse>> resultTask)
    {
        var result = await resultTask;
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(new DomainListResponse(
                result.Value.Items.Select(item => ToDomainResponse(tenantId, item)).ToArray()))
            : ToErrorResult(result.Error);
    }

    private static async Task<IResult> ToDomainResponseResultAsync(
        Guid tenantId,
        Task<Result<DomainDnsSslStateResponse>> resultTask)
    {
        var result = await resultTask;
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(ToDomainResponse(tenantId, result.Value))
            : ToErrorResult(result.Error);
    }

    private static async Task<IResult> ToVerificationResultAsync(
        Guid domainId,
        Task<Result<DomainDnsSslStateResponse>> resultTask)
    {
        var result = await resultTask;
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(new DomainVerificationResponse(
                domainId,
                result.Value.DnsStatus,
                result.Value.SslStatus,
                result.Value.NextRetryAt ?? DateTimeOffset.UtcNow.AddMinutes(2),
                result.Value.Message ?? "Domain verification state is persisted."))
            : ToErrorResult(result.Error);
    }

    private static DomainResponse ToDomainResponse(Guid tenantId, DomainDnsSslStateResponse state)
    {
        var dnsTarget = state.DnsRecords.FirstOrDefault()?.ExpectedValue ?? "cname.clinicos.local";
        var status = string.Equals(state.DnsStatus, "verified", StringComparison.OrdinalIgnoreCase)
            ? "Active"
            : "Pending";

        return new DomainResponse(
            state.DomainId,
            tenantId,
            state.DomainName,
            state.DomainName.Trim().TrimEnd('.').ToLowerInvariant(),
            "Custom",
            status,
            state.IsPrimary,
            state.SslStatus,
            dnsTarget,
            string.Equals(state.DnsStatus, "verified", StringComparison.OrdinalIgnoreCase) ? state.LastCheckedAt : null,
            state.LastCheckedAt,
            state.Message);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "domains.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "domains.conflict" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status409Conflict,
                title: "Domain conflict"),
            "domains.not_found" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status404NotFound,
                title: "Domain not found"),
            "domains.forbidden" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status403Forbidden,
                title: "Domain is not public"),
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
