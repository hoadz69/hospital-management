using ApiGateway.Application.Reports;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Report Service.
/// </summary>
public static class ReportGatewayEndpoints
{
    /// <summary>
    /// Map report routes tenant-scoped cho Clinic Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map report routes.</returns>
    public static IEndpointRouteBuilder MapReportGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/reports/export-requests")
            .WithTags("Reports")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        // Forward export audit history; Gateway không đọc Report DB.
        group.MapGet("/", async (
            Guid tenantId,
            int? limit,
            IReportServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListReportExportRequestsAsync(
                tenantId,
                limit,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListReportExportRequests");

        // Forward export audit detail; Gateway không đọc Report DB.
        group.MapGet("/{exportRequestId:guid}", async (
            Guid tenantId,
            Guid exportRequestId,
            IReportServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetReportExportRequestAsync(
                tenantId,
                exportRequestId,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetReportExportRequest");

        // Forward export audit request; Report Service tự validate và persist tenant-scoped.
        group.MapPost("/", async (
            Guid tenantId,
            IReportServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RegisterReportExportRequestAsync(
                tenantId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRegisterReportExportRequest");

        var dashboardGroup = endpoints.MapGroup("/api/tenants/{tenantId:guid}/dashboard")
            .WithTags("Dashboard")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        // Forward tổng hợp KPI dashboard của Clinic Admin sang Report Service; Gateway không đọc DB.
        dashboardGroup.MapGet("/overview", async (
            Guid tenantId,
            IReportServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetDashboardOverviewAsync(
                tenantId,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetDashboardOverview");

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
