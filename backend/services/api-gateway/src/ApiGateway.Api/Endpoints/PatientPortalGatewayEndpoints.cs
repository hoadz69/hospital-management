using System.Text;
using System.Text.Json;
using ApiGateway.Application.Booking;
using ApiGateway.Application.Customer;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// Patient Portal Gateway routes (`/api/tenants/{tenantId}/patient-portal/*`).
/// Trích xuất `patient_id` từ JWT hợp lệ có `role = "patient"` và chuyển tiếp tới Customer/Booking Service.
/// </summary>
public static class PatientPortalGatewayEndpoints
{
    private const string ResolvedPatientIdItemKey = "ClinicSaaS.PatientPortal.PatientId";

    public static IEndpointRouteBuilder MapPatientPortalGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/patient-portal")
            .WithTags("Patient Portal")
            .RequireTenantContext()
            .RequireRole(RoleNames.Patient)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireAuthenticatedPatientAsync);

        group.MapGet("/dashboard", async (
            Guid tenantId,
            ICustomerServiceClient customerClient,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                var correlationId = GetCorrelationId(httpContext);

                using var patientResponse = await customerClient.GetPatientAsync(tenantId, patientId, correlationId, cancellationToken);
                if (!patientResponse.IsSuccessStatusCode)
                {
                    return await ToGatewayResultAsync(patientResponse, httpContext, cancellationToken);
                }

                using var appointmentsResponse = await bookingClient.ListPatientAppointmentsAsync(tenantId, patientId, 5, correlationId, cancellationToken);
                using var labResultsResponse = await customerClient.ListPatientLabResultsAsync(tenantId, patientId, 5, correlationId, cancellationToken);
                using var messagesResponse = await customerClient.ListPatientMessageThreadsAsync(tenantId, patientId, 5, correlationId, cancellationToken);

                var patientJson = await patientResponse.Content.ReadAsStringAsync(cancellationToken);
                using var patientDoc = JsonDocument.Parse(patientJson);

                var appointmentsElement = await ReadJsonOrEmptyArrayAsync(appointmentsResponse, cancellationToken);
                var labResultsElement = await ReadJsonOrEmptyArrayAsync(labResultsResponse, cancellationToken);
                var messagesElement = await ReadJsonOrEmptyArrayAsync(messagesResponse, cancellationToken);

                return HttpResults.Ok(new
                {
                    tenantId,
                    patientId,
                    patient = patientDoc.RootElement.Clone(),
                    appointments = appointmentsElement,
                    labResults = labResultsElement,
                    messages = messagesElement
                });
            })
            .WithName("GatewayPatientPortalDashboard")
            .WithSummary("Aggregates patient portal dashboard overview from Customer and Booking Services.");

        group.MapGet("/appointments", async (
            Guid tenantId,
            int? limit,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.ListPatientAppointmentsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListAppointments");

        group.MapGet("/appointments/{appointmentId:guid}", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.GetPatientAppointmentAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalGetAppointment");

        group.MapGet("/appointments/actions", async (
            Guid tenantId,
            int? limit,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.ListPatientAppointmentActionsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListAppointmentActions");

        group.MapPost("/appointments/{appointmentId:guid}/actions", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.RegisterPatientAppointmentActionAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalRegisterAppointmentAction");

        group.MapGet("/appointments/rebook-requests", async (
            Guid tenantId,
            int? limit,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.ListPatientAppointmentRebookRequestsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListRebookRequests");

        group.MapPost("/appointments/{appointmentId:guid}/rebook-requests", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.RegisterPatientAppointmentRebookRequestAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalRegisterRebookRequest");

        group.MapPost("/appointments/{appointmentId:guid}/rebook", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.RegisterPatientAppointmentRebookRequestAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalRebookAppointment");

        group.MapPost("/appointments/{appointmentId:guid}/reschedule", async (
            Guid tenantId,
            Guid appointmentId,
            IBookingServiceClient bookingClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await bookingClient.RegisterPatientAppointmentRebookRequestAsync(
                    tenantId,
                    patientId,
                    appointmentId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalRescheduleAppointment");

        group.MapPost("/appointments/{appointmentId:guid}/cancel", async (
            Guid tenantId,
            Guid appointmentId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                var cancelActionPayload = await BuildCancelActionBodyStreamAsync(
                    appointmentId,
                    httpContext.Request.Body,
                    cancellationToken);
                using var response = await customerClient.RegisterPatientPortalActionAsync(
                    tenantId,
                    patientId,
                    cancelActionPayload,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalCancelAppointment");

        group.MapGet("/lab-results", async (
            Guid tenantId,
            int? limit,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.ListPatientLabResultsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListLabResults");

        group.MapGet("/lab-results/{labResultId:guid}", async (
            Guid tenantId,
            Guid labResultId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.GetPatientLabResultAsync(
                    tenantId,
                    patientId,
                    labResultId,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalGetLabResult");

        group.MapPut("/lab-results/{labResultId:guid}/read", async (
            Guid tenantId,
            Guid labResultId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.MarkPatientLabResultReadAsync(
                    tenantId,
                    patientId,
                    labResultId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalMarkLabResultRead");

        group.MapGet("/messages", async (
            Guid tenantId,
            int? limit,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.ListPatientMessageThreadsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListMessages");

        group.MapGet("/messages/threads", async (
            Guid tenantId,
            int? limit,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.ListPatientMessageThreadsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListMessageThreadsAlias");

        group.MapGet("/messages/{threadId:guid}", async (
            Guid tenantId,
            Guid threadId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.GetPatientMessageThreadAsync(
                    tenantId,
                    patientId,
                    threadId,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalGetMessageThread");

        group.MapGet("/messages/threads/{threadId:guid}", async (
            Guid tenantId,
            Guid threadId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.GetPatientMessageThreadAsync(
                    tenantId,
                    patientId,
                    threadId,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalGetMessageThreadAlias");

        group.MapPut("/messages/{threadId:guid}/read", async (
            Guid tenantId,
            Guid threadId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.MarkPatientMessageThreadReadAsync(
                    tenantId,
                    patientId,
                    threadId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalMarkMessageThreadRead");

        group.MapPut("/messages/threads/{threadId:guid}/read", async (
            Guid tenantId,
            Guid threadId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.MarkPatientMessageThreadReadAsync(
                    tenantId,
                    patientId,
                    threadId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalMarkMessageThreadReadAlias");

        group.MapPost("/messages/{threadId:guid}/messages", async (
            Guid tenantId,
            Guid threadId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.SendPatientMessageAsync(
                    tenantId,
                    patientId,
                    threadId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalSendMessage");

        group.MapPost("/messages/threads/{threadId:guid}/messages", async (
            Guid tenantId,
            Guid threadId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.SendPatientMessageAsync(
                    tenantId,
                    patientId,
                    threadId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalSendMessageAlias");

        group.MapGet("/portal-actions", async (
            Guid tenantId,
            int? limit,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.ListPatientPortalActionsAsync(
                    tenantId,
                    patientId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalListActions");

        group.MapPost("/portal-actions", async (
            Guid tenantId,
            ICustomerServiceClient customerClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                var patientId = GetResolvedPatientId(httpContext);
                using var response = await customerClient.RegisterPatientPortalActionAsync(
                    tenantId,
                    patientId,
                    httpContext.Request.Body,
                    GetCorrelationId(httpContext),
                    cancellationToken);
                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .WithName("GatewayPatientPortalRegisterAction");

        return endpoints;
    }

    private static ValueTask<object?> RequireAuthenticatedPatientAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (allowPlaceholderHeaders)
        {
            var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
            var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(ownerRoleHeader)
                || (!string.IsNullOrWhiteSpace(clinicRoleHeader)
                    && !string.Equals(clinicRoleHeader.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase)))
            {
                return ForbiddenPatientResult("Administrative role headers cannot be used on patient portal routes.");
            }
        }
        else if (!userContext.IsAuthenticated)
        {
            return ForbiddenPatientResult("Authenticated patient JWT is required for patient portal routes.");
        }

        if (!userContext.HasRole(RoleNames.Patient))
        {
            return ForbiddenPatientResult("Patient role JWT is required for patient portal routes.");
        }

        var patientIdRaw = TenantRouteGuardFilters.ExtractPatientIdClaim(httpContext);
        if (!Guid.TryParse(patientIdRaw, out var patientId) || patientId == Guid.Empty)
        {
            return ForbiddenPatientResult("Authenticated patient token is missing a valid patient_id claim.");
        }

        httpContext.Items[ResolvedPatientIdItemKey] = patientId;
        return next(context);
    }

    private static ValueTask<object?> ForbiddenPatientResult(string detail)
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: detail,
            statusCode: StatusCodes.Status403Forbidden,
            title: "Patient authorization failed"));
    }

    private static Guid GetResolvedPatientId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(ResolvedPatientIdItemKey, out var value) && value is Guid patientId
            ? patientId
            : Guid.Empty;
    }

    private static async Task<MemoryStream> BuildCancelActionBodyStreamAsync(
        Guid appointmentId,
        Stream requestBody,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(requestBody, Encoding.UTF8, leaveOpen: true);
        var raw = await reader.ReadToEndAsync(cancellationToken);
        var detail = "Patient requested appointment cancellation.";
        var auditReason = "Patient requested appointment cancellation from portal.";

        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("detail", out var detailProp) && detailProp.ValueKind == JsonValueKind.String)
                    {
                        var val = detailProp.GetString();
                        if (!string.IsNullOrWhiteSpace(val)) detail = val.Trim();
                    }

                    if (doc.RootElement.TryGetProperty("auditReason", out var reasonProp) && reasonProp.ValueKind == JsonValueKind.String)
                    {
                        var val = reasonProp.GetString();
                        if (!string.IsNullOrWhiteSpace(val)) auditReason = val.Trim();
                    }
                    else if (doc.RootElement.TryGetProperty("reason", out var altProp) && altProp.ValueKind == JsonValueKind.String)
                    {
                        var val = altProp.GetString();
                        if (!string.IsNullOrWhiteSpace(val)) auditReason = val.Trim();
                    }
                }
            }
            catch (JsonException)
            {
            }
        }

        var payloadJson = JsonSerializer.Serialize(new
        {
            actionType = "cancel-appointment",
            surface = "patient-appointments",
            targetId = appointmentId.ToString("D"),
            targetLabel = appointmentId.ToString("D"),
            detail,
            auditReason
        });

        return new MemoryStream(Encoding.UTF8.GetBytes(payloadJson));
    }

    private static async Task<JsonElement> ReadJsonOrEmptyArrayAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            using var emptyDoc = JsonDocument.Parse("{\"items\":[],\"total\":0}");
            return emptyDoc.RootElement.Clone();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            using var emptyDoc = JsonDocument.Parse("{\"items\":[],\"total\":0}");
            return emptyDoc.RootElement.Clone();
        }

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.Clone();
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
