using System.Text.Json;
using ApiGateway.Application.Booking;
using ApiGateway.Application.Catalog;
using ApiGateway.Application.Security;
using ApiGateway.Application.WebsiteCms;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// Anonymous public routes cho website công khai (`public-web`), không yêu cầu `X-Clinic-Role`.
/// </summary>
public static class PublicWebsiteGatewayEndpoints
{
    public static IEndpointRouteBuilder MapPublicWebsiteGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/public/tenants/{tenantId:guid}")
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithMetadata(new PublicAnonymousForwardingMetadata())
            .WithTags("Public Website");

        group.MapGet("/website/settings", async (
            Guid tenantId,
            IWebsiteCmsServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.GetWebsiteSettingsAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicGetWebsiteSettings")
            .WithSummary("Reads public website settings without requiring clinic.admin header.");

        group.MapGet("/website/sliders", async (
            Guid tenantId,
            IWebsiteCmsServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.ListSlidersAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicListWebsiteSliders")
            .WithSummary("Reads public website sliders without requiring clinic.admin header.");

        group.MapGet("/website/pages", async (
            Guid tenantId,
            IWebsiteCmsServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.ListPagesAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicListWebsitePages")
            .WithSummary("Reads public website pages without requiring clinic.admin header.");

        group.MapGet("/website/pages/{pageKey}", async (
            Guid tenantId,
            string pageKey,
            IWebsiteCmsServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.GetPageAsync(tenantId, pageKey, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicGetWebsitePage")
            .WithSummary("Reads one public website page by pageKey without requiring clinic.admin header.");

        group.MapGet("/website/snapshot", async (
            Guid tenantId,
            IWebsiteCmsServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var correlationId = GetCorrelationId(httpContext);
                using var settingsResponse = await client.GetWebsiteSettingsAsync(tenantId, correlationId, cancellationToken);
                if (!settingsResponse.IsSuccessStatusCode)
                {
                    return await ToGatewayResultAsync(settingsResponse, httpContext, cancellationToken);
                }

                using var slidersResponse = await client.ListSlidersAsync(tenantId, correlationId, cancellationToken);
                if (!slidersResponse.IsSuccessStatusCode)
                {
                    return await ToGatewayResultAsync(slidersResponse, httpContext, cancellationToken);
                }

                using var pagesResponse = await client.ListPagesAsync(tenantId, correlationId, cancellationToken);
                if (!pagesResponse.IsSuccessStatusCode)
                {
                    return await ToGatewayResultAsync(pagesResponse, httpContext, cancellationToken);
                }

                var settingsJson = await settingsResponse.Content.ReadAsStringAsync(cancellationToken);
                var slidersJson = await slidersResponse.Content.ReadAsStringAsync(cancellationToken);
                var pagesJson = await pagesResponse.Content.ReadAsStringAsync(cancellationToken);

                using var settingsDoc = JsonDocument.Parse(settingsJson);
                using var slidersDoc = JsonDocument.Parse(slidersJson);
                using var pagesDoc = JsonDocument.Parse(pagesJson);

                return HttpResults.Ok(new
                {
                    settings = settingsDoc.RootElement.Clone(),
                    sliders = slidersDoc.RootElement.Clone(),
                    pages = pagesDoc.RootElement.Clone()
                });
            })
            .WithName("GatewayPublicGetWebsiteSnapshot")
            .WithSummary("Aggregates public website settings, sliders and pages without requiring clinic.admin header.");

        group.MapGet("/catalog/services", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.ListServicesAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicListCatalogServices")
            .WithSummary("Reads public clinic services catalog without requiring clinic.admin header.");

        group.MapGet("/services", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.ListServicesAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicListServicesAlias")
            .WithSummary("Reads public clinic services catalog (alias).");

        group.MapGet("/catalog/staff", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.ListStaffAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicListCatalogStaff")
            .WithSummary("Reads public clinic doctors/staff catalog without requiring clinic.admin header.");

        group.MapGet("/staff", async (
            Guid tenantId,
            ICatalogServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.ListStaffAsync(tenantId, GetCorrelationId(httpContext), cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicListStaffAlias")
            .WithSummary("Reads public clinic doctors/staff catalog (alias).");

        group.MapPost("/appointments", async (
            Guid tenantId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await client.CreatePublicAppointmentAsync(
                    tenantId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPublicCreateAppointment")
            .WithSummary("Creates an appointment from anonymous public-web booking without clinic.admin header.");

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

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
        return HttpResults.Content(body, contentType, statusCode: (int)response.StatusCode);
    }
}
