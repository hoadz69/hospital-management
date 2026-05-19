using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using DomainService.Application.Domains;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace DomainService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Domain Service contract/stub Wave A.
/// </summary>
public static class DomainEndpoints
{
    /// <summary>
    /// Map endpoint domain tenant-scoped phục vụ FE Wave A.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Domain Service API.</param>
    /// <returns>Endpoint route builder sau khi đã map domain endpoints.</returns>
    public static IEndpointRouteBuilder MapDomainEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/public/tenants/resolve", async (
            string? domain,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.ResolveDomainAsync(domain, cancellationToken)))
            .AllowPlatformScope()
            .WithTags("Public Tenant Resolver")
            .WithName("DomainServiceResolvePublicTenant")
            .WithSummary("Resolves public domain/subdomain to tenant through Tenant Service domain registry.");

        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}")
            .WithTags("Domains")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin);

        group.MapGet("/domains", (
            Guid tenantId,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.ListDomainsAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("DomainServiceListDomains")
            .WithSummary("Lists tenant domains through Tenant Service persisted registry.");

        group.MapGet("/domains/{domainId:guid}", (
            Guid tenantId,
            Guid domainId,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.GetDomainAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("DomainServiceGetDomain")
            .WithSummary("Gets one tenant domain through Tenant Service persisted registry.");

        group.MapPost("/domains", (
            Guid tenantId,
            RegisterDomainRequest request,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToCreatedResultAsync(handler.RegisterDomainAsync(tenantId, request, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("DomainServiceRegisterDomain")
            .WithSummary("Registers a tenant domain through Tenant Service persisted registry.");

        group.MapPost("/domains/{domainId:guid}/verify", (
            Guid tenantId,
            Guid domainId,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.VerifyDomainAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("DomainServiceVerifyDomain")
            .WithSummary("Starts DNS verification state update for a tenant domain.");

        group.MapGet("/domains/{domainId:guid}/verify-status", (
            Guid tenantId,
            Guid domainId,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.VerifyDomainAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("DomainServiceGetVerifyStatus")
            .WithSummary("Gets DNS verification status for polling.");

        group.MapGet("/domains/{domainId:guid}/ssl-status", (
            Guid tenantId,
            Guid domainId,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.GetDomainAsync(tenantId, domainId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("DomainServiceGetSslStatus")
            .WithSummary("Gets persisted SSL status for a tenant domain.");

        group.MapPost("/publish", (
            Guid tenantId,
            DomainContractStubHandler handler,
            CancellationToken cancellationToken) => ToResultAsync(handler.PublishAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("DomainServicePublishTenantWebsite")
            .WithSummary("Queues website publish for tenant persisted primary domain.");

        return endpoints;
    }

    private static async Task<IResult> ToCreatedResultAsync(Task<Result<DomainResponse>> resultTask)
    {
        var result = await resultTask;
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Created($"/api/tenants/{result.Value.TenantId}/domains/{result.Value.Id}", result.Value)
            : ToErrorResult(result.Error);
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

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "domains.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "domains.conflict" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status409Conflict, title: "Domain conflict"),
            "domains.not_found" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status404NotFound, title: "Domain not found"),
            "domains.forbidden" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status403Forbidden, title: "Domain is not public"),
            "domains.tenant_mismatch" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status403Forbidden, title: "Tenant scope mismatch"),
            "domains.upstream_unavailable" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status503ServiceUnavailable, title: "Tenant resolver unavailable"),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
