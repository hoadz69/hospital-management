using ApiGateway.Application.Booking;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Booking Service (lich hen kham benh).
/// Gateway khong truy DB, chi relay request/response sang BookingService.
/// </summary>
public static class BookingGatewayEndpoints
{
    public static IEndpointRouteBuilder MapBookingGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/appointments")
            .WithTags("Booking")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (
            Guid tenantId,
            string? date,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListAppointmentsAsync(tenantId, date, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListAppointments");

        group.MapGet("/{appointmentId:guid}", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetAppointmentAsync(tenantId, appointmentId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetAppointment");

        group.MapPost("/", async (
            Guid tenantId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CreateAppointmentAsync(tenantId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCreateAppointment");

        group.MapPatch("/{appointmentId:guid}/status", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdateAppointmentStatusAsync(tenantId, appointmentId, httpContext.Request.Body, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdateAppointmentStatus");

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
