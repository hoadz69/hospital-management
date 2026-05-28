using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Notifications;
using ClinicSaaS.Contracts.Security;
using NotificationService.Application.Notifications;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace NotificationService.Api.Endpoints;

/// <summary>
/// HTTP endpoints tenant-scoped cho Notification Service inbox/read-state.
/// </summary>
public static class TenantNotificationEndpoints
{
    /// <summary>
    /// Map notification inbox routes cho Clinic Admin trong đúng tenant.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Notification Service.</param>
    /// <returns>Endpoint route builder sau khi map notification routes.</returns>
    public static IEndpointRouteBuilder MapTenantNotificationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/notifications")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        // Đọc inbox theo tenant; delivery/realtime provider không chạy trong route read-model này.
        group.MapGet("/", async (
            Guid tenantId,
            string? type,
            bool? unreadOnly,
            int? limit,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListInboxAsync(tenantId, type, unreadOnly ?? false, limit ?? 20, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListTenantNotifications");

        // Cập nhật read-state và audit mark-read; không gửi notification delivery side effect.
        group.MapPut("/read", async (
            Guid tenantId,
            MarkTenantNotificationsReadRequest request,
            TenantNotificationHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var result = await handler.MarkReadAsync(
                tenantId,
                request,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
                ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("MarkTenantNotificationsRead");

        // Đọc preference đã lưu; delivery providers chỉ đọc dữ liệu này ở worker/provider slice sau.
        group.MapGet("/preferences", async (
            Guid tenantId,
            int? limit,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListPreferencesAsync(tenantId, limit ?? 20, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListTenantNotificationPreferences");

        // Lưu preference và audit; route này không phát thử Email/SMS/Zalo trong request lifecycle.
        group.MapPut("/preferences", async (
            Guid tenantId,
            UpdateTenantNotificationPreferencesRequest request,
            TenantNotificationHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var result = await handler.UpdatePreferencesAsync(
                tenantId,
                request,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
                ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("UpdateTenantNotificationPreferences");

        // Đọc lịch sử test probe provider-free để UI hiển thị audit trail gần nhất.
        group.MapGet("/test-probes", async (
            Guid tenantId,
            int? limit,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListTestProbesAsync(tenantId, limit ?? 5, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListTenantNotificationTestProbes");

        // Đọc delivery outbox provider-free để UI thấy queue chờ worker/provider xử lý.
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
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListDeliveryOutboxAsync(tenantId, limit ?? 5, status, channel, digestMode, createdWindow, eventId, quietHoursState, sourceType, sourceId, deliveryCorrelationId, deliveryActorId, lastErrorState, claimState, completionState, providerReferenceState, retryState, cancelState, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListTenantNotificationDeliveryOutbox");

        // Đọc summary queue provider-free để UI theo dõi backlog worker; route này không claim hoặc gọi provider.
        group.MapGet("/delivery-outbox/summary", async (
            Guid tenantId,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.GetDeliveryOutboxSummaryAsync(tenantId, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetTenantNotificationDeliveryOutboxSummary");

        // Đọc payload provider an toàn của một delivery outbox; route này chỉ read-model và không claim provider work.
        group.MapGet("/delivery-outbox/{outboxId:guid}", async (
            Guid tenantId,
            Guid outboxId,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.GetDeliveryOutboxDetailAsync(tenantId, outboxId, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetTenantNotificationDeliveryOutbox");

        // Retry delivery outbox lỗi về queue provider-free; route này không claim hoặc gọi provider thật.
        group.MapPost("/delivery-outbox/{outboxId:guid}/retry", async (
            Guid tenantId,
            Guid outboxId,
            RetryTenantNotificationDeliveryOutboxRequest request,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.RetryDeliveryOutboxAsync(tenantId, outboxId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Accepted($"/api/tenants/{tenantId}/notifications/delivery-outbox", result.Value)
                : ToErrorResult(result.Error);
        }).WithName("RetryTenantNotificationDeliveryOutbox");

        // Hủy delivery outbox chưa gửi provider; route này không claim hoặc gọi provider thật.
        group.MapPost("/delivery-outbox/{outboxId:guid}/cancel", async (
            Guid tenantId,
            Guid outboxId,
            CancelTenantNotificationDeliveryOutboxRequest request,
            TenantNotificationHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CancelDeliveryOutboxAsync(tenantId, outboxId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Accepted($"/api/tenants/{tenantId}/notifications/delivery-outbox", result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CancelTenantNotificationDeliveryOutbox");

        // Ghi nhận test notification provider-free; route này không gọi Email/SMS/Zalo trực tiếp.
        group.MapPost("/test-probes", async (
            Guid tenantId,
            RegisterTenantNotificationTestProbeRequest request,
            TenantNotificationHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var result = await handler.RegisterTestProbeAsync(
                tenantId,
                request,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault(),
                ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Accepted($"/api/tenants/{tenantId}/notifications/test-probes/{result.Value.Id}", result.Value)
                : ToErrorResult(result.Error);
        }).WithName("RegisterTenantNotificationTestProbe");

        return endpoints;
    }

    private static IResult ToErrorResult(ClinicSaaS.BuildingBlocks.Results.Error error)
    {
        return error.Code switch
        {
            "notifications.validation" => HttpResults.ValidationProblem(error.Details?.ToDictionary(
                item => item.Key,
                item => item.Value) ?? new Dictionary<string, string[]>
            {
                ["request"] = [error.Message]
            }),
            "notifications.not_found" => HttpResults.NotFound(new { error = error.Code, message = error.Message }),
            "notifications.audit_reason_required" => HttpResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["auditReason"] = [error.Message]
            }),
            "notifications.invalid_preference" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            "notifications.invalid_digest_mode" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            "notifications.invalid_quiet_hours" => HttpResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["quietHours"] = [error.Message]
            }),
            "notifications.invalid_type" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            "notifications.too_many_ids" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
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

    private static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var userContext = context.HttpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var clinicRoleHeader = context.HttpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        if ((headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Notification endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role, RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role, "ClinicAdmin", StringComparison.Ordinal);
    }

    private static string? ResolveActorId(UserContext userContext)
    {
        if (!string.IsNullOrWhiteSpace(userContext.UserId))
            return userContext.UserId;
        if (!string.IsNullOrWhiteSpace(userContext.Email))
            return userContext.Email;
        return null;
    }
}
