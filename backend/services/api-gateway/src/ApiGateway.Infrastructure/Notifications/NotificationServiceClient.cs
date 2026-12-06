using ApiGateway.Application.Notifications;

namespace ApiGateway.Infrastructure.Notifications;

/// <summary>
/// Forward-only HTTP client gọi Notification Service từ API Gateway.
/// </summary>
public sealed class NotificationServiceClient : INotificationServiceClient
{
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Tạo client với HttpClient đã gắn base URL Notification Service.
    /// </summary>
    /// <param name="httpClient">HttpClient do DI cấu hình.</param>
    public NotificationServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListTenantNotificationsAsync(
        Guid tenantId,
        string? type,
        bool? unreadOnly,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = BuildQuery(type, unreadOnly, limit);
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> MarkTenantNotificationsReadAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/notifications/read")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListTenantNotificationPreferencesAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications/preferences{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> UpdateTenantNotificationPreferencesAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/notifications/preferences")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListTenantNotificationTestProbesAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications/test-probes{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListTenantNotificationDeliveryOutboxAsync(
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
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var parameters = new List<string>();
        if (limit.HasValue)
        {
            parameters.Add($"limit={limit.Value}");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            parameters.Add($"status={Uri.EscapeDataString(status)}");
        }

        if (!string.IsNullOrWhiteSpace(channel))
        {
            parameters.Add($"channel={Uri.EscapeDataString(channel)}");
        }

        if (!string.IsNullOrWhiteSpace(digestMode))
        {
            parameters.Add($"digestMode={Uri.EscapeDataString(digestMode)}");
        }

        if (!string.IsNullOrWhiteSpace(createdWindow))
        {
            parameters.Add($"createdWindow={Uri.EscapeDataString(createdWindow)}");
        }

        if (!string.IsNullOrWhiteSpace(eventId))
        {
            parameters.Add($"eventId={Uri.EscapeDataString(eventId)}");
        }

        if (!string.IsNullOrWhiteSpace(quietHoursState))
        {
            parameters.Add($"quietHoursState={Uri.EscapeDataString(quietHoursState)}");
        }

        if (!string.IsNullOrWhiteSpace(sourceType))
        {
            parameters.Add($"sourceType={Uri.EscapeDataString(sourceType)}");
        }

        if (!string.IsNullOrWhiteSpace(sourceId))
        {
            parameters.Add($"sourceId={Uri.EscapeDataString(sourceId)}");
        }

        if (!string.IsNullOrWhiteSpace(deliveryCorrelationId))
        {
            parameters.Add($"deliveryCorrelationId={Uri.EscapeDataString(deliveryCorrelationId)}");
        }

        if (!string.IsNullOrWhiteSpace(deliveryActorId))
        {
            parameters.Add($"deliveryActorId={Uri.EscapeDataString(deliveryActorId)}");
        }

        if (!string.IsNullOrWhiteSpace(lastErrorState))
        {
            parameters.Add($"lastErrorState={Uri.EscapeDataString(lastErrorState)}");
        }

        if (!string.IsNullOrWhiteSpace(claimState))
        {
            parameters.Add($"claimState={Uri.EscapeDataString(claimState)}");
        }

        if (!string.IsNullOrWhiteSpace(completionState))
        {
            parameters.Add($"completionState={Uri.EscapeDataString(completionState)}");
        }

        if (!string.IsNullOrWhiteSpace(providerReferenceState))
        {
            parameters.Add($"providerReferenceState={Uri.EscapeDataString(providerReferenceState)}");
        }

        if (!string.IsNullOrWhiteSpace(retryState))
        {
            parameters.Add($"retryState={Uri.EscapeDataString(retryState)}");
        }

        if (!string.IsNullOrWhiteSpace(cancelState))
        {
            parameters.Add($"cancelState={Uri.EscapeDataString(cancelState)}");
        }

        var query = parameters.Count == 0 ? string.Empty : $"?{string.Join("&", parameters)}";
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications/delivery-outbox{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> GetTenantNotificationDeliveryOutboxSummaryAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications/delivery-outbox/summary");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> GetTenantNotificationDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/notifications/delivery-outbox/{outboxId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> RetryTenantNotificationDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/notifications/delivery-outbox/{outboxId}/retry")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> CancelTenantNotificationDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/notifications/delivery-outbox/{outboxId}/cancel")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> RegisterTenantNotificationTestProbeAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/notifications/test-probes")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static string BuildQuery(string? type, bool? unreadOnly, int? limit)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(type))
            query.Add($"type={Uri.EscapeDataString(type)}");
        if (unreadOnly.HasValue)
            query.Add($"unreadOnly={unreadOnly.Value.ToString().ToLowerInvariant()}");
        if (limit.HasValue)
            query.Add($"limit={limit.Value}");
        return query.Count == 0 ? string.Empty : "?" + string.Join("&", query);
    }

    private static void AddHeaders(HttpRequestMessage request, Guid tenantId, string? correlationId)
    {
        request.Headers.TryAddWithoutValidation("X-Tenant-Id", tenantId.ToString());
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
        }
    }
}
