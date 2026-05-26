using ApiGateway.Application.Booking;
using System.Globalization;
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

        var patientPortalGroup = endpoints.MapGroup("/api/tenants/{tenantId:guid}/patients/{patientId:guid}/appointments")
            .WithTags("Booking")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (
            Guid tenantId,
            string? date,
            string? from,
            string? to,
            string? staffId,
            string? serviceId,
            string? status,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var rangeValidation = ValidateAppointmentRange(from, to);
            if (rangeValidation is not null)
            {
                return rangeValidation;
            }

            using var response = await client.ListAppointmentsAsync(
                tenantId,
                date,
                from,
                to,
                staffId,
                serviceId,
                status,
                GetCorrelationId(httpContext),
                ct);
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

        // Forward audit đổi trạng thái lịch hẹn; Gateway không đọc DB hoặc tự tổng hợp audit.
        group.MapGet("/{appointmentId:guid}/status-audit", async (
            Guid tenantId,
            Guid appointmentId,
            int? limit,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListAppointmentStatusAuditAsync(tenantId, appointmentId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListAppointmentStatusAudit");

        // Forward lịch sử lịch hẹn patient portal; Gateway không đọc DB hoặc tự xử lý patient data.
        patientPortalGroup.MapGet("/", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientAppointmentsAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientAppointments");

        // Forward chi tiết lịch hẹn patient portal theo đúng tenant/bệnh nhân.
        patientPortalGroup.MapGet("/{appointmentId:guid}", async (
            Guid tenantId,
            Guid patientId,
            Guid appointmentId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetPatientAppointmentAsync(tenantId, patientId, appointmentId, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetPatientAppointment");

        // Forward action rating/rebook intent của patient portal; Gateway giữ vai trò relay, không ghi DB.
        patientPortalGroup.MapGet("/actions", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientAppointmentActionsAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientAppointmentActions");

        // Forward ghi action rating/rebook intent trong đúng tenant/bệnh nhân/lịch hẹn.
        patientPortalGroup.MapPost("/{appointmentId:guid}/actions", async (
            Guid tenantId,
            Guid patientId,
            Guid appointmentId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RegisterPatientAppointmentActionAsync(
                tenantId,
                patientId,
                appointmentId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRegisterPatientAppointmentAction");

        // Forward yêu cầu rebook/giữ slot provider-free; Gateway không tự tạo lịch hẹn hoặc khóa slot.
        patientPortalGroup.MapGet("/rebook-requests", async (
            Guid tenantId,
            Guid patientId,
            int? limit,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListPatientAppointmentRebookRequestsAsync(tenantId, patientId, limit, GetCorrelationId(httpContext), ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListPatientAppointmentRebookRequests");

        // Forward ghi yêu cầu rebook/giữ slot trong đúng tenant/bệnh nhân/lịch hẹn gốc.
        patientPortalGroup.MapPost("/{appointmentId:guid}/rebook-requests", async (
            Guid tenantId,
            Guid patientId,
            Guid appointmentId,
            IBookingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RegisterPatientAppointmentRebookRequestAsync(
                tenantId,
                patientId,
                appointmentId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRegisterPatientAppointmentRebookRequest");

        return endpoints;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static IResult? ValidateAppointmentRange(string? from, string? to)
    {
        if (string.IsNullOrWhiteSpace(from) && string.IsNullOrWhiteSpace(to))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
        {
            return HttpResults.BadRequest(new { error = "from va to phai duoc truyen cung nhau." });
        }

        if (!DateOnly.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate)
            || !DateOnly.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDate))
        {
            return HttpResults.BadRequest(new { error = "from/to phai dung dinh dang yyyy-MM-dd." });
        }

        if (fromDate > toDate)
        {
            return HttpResults.BadRequest(new { error = "from phai nho hon hoac bang to." });
        }

        return null;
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
