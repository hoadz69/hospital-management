using ApiGateway.Application.Notifications;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Notification Service.
/// </summary>
public static class NotificationGatewayEndpoints
{
    /// <summary>
    /// Map notification routes tenant-scoped cho Clinic Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map notification routes.</returns>
    public static IEndpointRouteBuilder MapNotificationGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/notifications")
            .WithTags("Notifications")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        // Forward notification inbox read-model; Gateway không đọc DB hoặc xử lý realtime fan-out.
        group.MapGet("/", async (
            Guid tenantId,
            string? type,
            bool? unreadOnly,
            int? limit,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListTenantNotificationsAsync(
                tenantId,
                type,
                unreadOnly,
                limit,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListTenantNotifications");

        // Forward mark-read để Notification Service cập nhật read-state và audit trong transaction.
        group.MapPut("/read", async (
            Guid tenantId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.MarkTenantNotificationsReadAsync(
                tenantId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayMarkTenantNotificationsRead");

        // Forward preference read-model; Gateway giữ vai trò tenant guard và không đọc DB Notification.
        group.MapGet("/preferences", async (
            Guid tenantId,
            int? limit,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListTenantNotificationPreferencesAsync(
                tenantId,
                limit,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListTenantNotificationPreferences");

        // Forward preference update để Notification Service tự ghi persistence/audit trong transaction.
        group.MapPut("/preferences", async (
            Guid tenantId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.UpdateTenantNotificationPreferencesAsync(
                tenantId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayUpdateTenantNotificationPreferences");

        // Forward test probe history để UI xem audit gần nhất; Gateway không đọc DB Notification.
        group.MapGet("/test-probes", async (
            Guid tenantId,
            int? limit,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListTenantNotificationTestProbesAsync(
                tenantId,
                limit,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListTenantNotificationTestProbes");

        // Forward delivery outbox read-model; Gateway chỉ relay queue visibility, không claim provider work.
        group.MapGet("/delivery-outbox", async (
            Guid tenantId,
            int? limit,
            string? status,
            string? channel,
            string? digestMode,
            string? createdWindow,
            string? eventId,
            string? quietHoursState,
            string? sourceType,
            string? sourceId,
            string? deliveryCorrelationId,
            string? deliveryActorId,
            string? lastErrorState,
            string? claimState,
            string? completionState,
            string? providerReferenceState,
            string? retryState,
            string? cancelState,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.ListTenantNotificationDeliveryOutboxAsync(
                tenantId,
                limit,
                status,
                channel,
                digestMode,
                createdWindow,
                eventId,
                quietHoursState,
                sourceType,
                sourceId,
                deliveryCorrelationId,
                deliveryActorId,
                lastErrorState,
                claimState,
                completionState,
                providerReferenceState,
                retryState,
                cancelState,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayListTenantNotificationDeliveryOutbox");

        // Forward summary queue provider-free; Gateway chỉ giữ tenant guard và không đọc DB Notification.
        group.MapGet("/delivery-outbox/summary", async (
            Guid tenantId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetTenantNotificationDeliveryOutboxSummaryAsync(
                tenantId,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetTenantNotificationDeliveryOutboxSummary");

        // Forward delivery outbox detail để UI xem payload an toàn; Gateway không đọc DB Notification.
        group.MapGet("/delivery-outbox/{outboxId:guid}", async (
            Guid tenantId,
            Guid outboxId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.GetTenantNotificationDeliveryOutboxAsync(
                tenantId,
                outboxId,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayGetTenantNotificationDeliveryOutbox");

        // Forward retry delivery outbox; Gateway giữ tenant guard và không claim provider work.
        group.MapPost("/delivery-outbox/{outboxId:guid}/retry", async (
            Guid tenantId,
            Guid outboxId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RetryTenantNotificationDeliveryOutboxAsync(
                tenantId,
                outboxId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRetryTenantNotificationDeliveryOutbox");

        // Forward cancel delivery outbox; Gateway giữ tenant guard và không claim provider work.
        group.MapPost("/delivery-outbox/{outboxId:guid}/cancel", async (
            Guid tenantId,
            Guid outboxId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.CancelTenantNotificationDeliveryOutboxAsync(
                tenantId,
                outboxId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayCancelTenantNotificationDeliveryOutbox");

        // Forward test probe provider-free; Notification Service ghi audit, Gateway không gọi provider delivery.
        group.MapPost("/test-probes", async (
            Guid tenantId,
            INotificationServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            using var response = await client.RegisterTenantNotificationTestProbeAsync(
                tenantId,
                httpContext.Request.Body,
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, httpContext, ct);
        }).WithName("GatewayRegisterTenantNotificationTestProbe");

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
