using ApiGateway.Application.Catalog;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Catalog Service (dich vu + nhan su phong kham).
/// Gateway khong truy DB, chi relay request/response sang CatalogService.
/// </summary>
public static class CatalogGatewayEndpoints
{
    /// <summary>
    /// Map catalog forward-only routes tai gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map catalog routes.</returns>
    public static IEndpointRouteBuilder MapCatalogGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/catalog")
            .WithTags("Catalog")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/services", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListServicesAsync(tenantId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListCatalogServices");

        group.MapGet("/services/{serviceId:guid}", async (
            Guid tenantId,
            Guid serviceId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetServiceAsync(tenantId, serviceId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetCatalogService");

        group.MapPost("/services", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CreateServiceAsync(tenantId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCreateCatalogService");

        group.MapPut("/services/{serviceId:guid}", async (
            Guid tenantId,
            Guid serviceId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdateServiceAsync(tenantId, serviceId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdateCatalogService");

        group.MapGet("/staff", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListStaffAsync(tenantId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListCatalogStaff");

        group.MapGet("/staff/{staffId:guid}", async (
            Guid tenantId,
            Guid staffId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetStaffAsync(tenantId, staffId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetCatalogStaff");

        group.MapPost("/staff", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CreateStaffAsync(tenantId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCreateCatalogStaff");

        group.MapPut("/staff/{staffId:guid}", async (
            Guid tenantId,
            Guid staffId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdateStaffAsync(tenantId, staffId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdateCatalogStaff");

        group.MapPut("/staff/{staffId:guid}/schedule", async (
            Guid tenantId,
            Guid staffId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdateStaffScheduleAsync(tenantId, staffId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdateCatalogStaffSchedule");

        return endpoints;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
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

        return HttpResults.Text(body, "application/json", statusCode: (int)response.StatusCode);
    }
}
