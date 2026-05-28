namespace ApiGateway.Application.Notifications;

/// <summary>
/// HTTP client port để API Gateway forward notification tenant routes sang Notification Service.
/// </summary>
public interface INotificationServiceClient
{
    /// <summary>
    /// Forward GET danh sách notification inbox của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc notification.</param>
    /// <param name="type">Nhóm notification cần lọc, hoặc null.</param>
    /// <param name="unreadOnly">Cho biết chỉ lấy notification chưa đọc hay không.</param>
    /// <param name="limit">Số dòng tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> ListTenantNotificationsAsync(
        Guid tenantId,
        string? type,
        bool? unreadOnly,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT mark-read notification theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu notification.</param>
    /// <param name="body">Request body cần relay sang Notification Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> MarkTenantNotificationsReadAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET cấu hình notification preference của tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc preference.</param>
    /// <param name="limit">Số dòng tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> ListTenantNotificationPreferencesAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT lưu cấu hình notification preference theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu preference.</param>
    /// <param name="body">Request body cần relay sang Notification Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> UpdateTenantNotificationPreferencesAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET lịch sử test notification probe theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc probe history.</param>
    /// <param name="limit">Số dòng tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> ListTenantNotificationTestProbesAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách delivery outbox provider-free theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc delivery outbox.</param>
    /// <param name="limit">Số dòng tối đa cần lấy.</param>
    /// <param name="status">Trạng thái delivery outbox cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="channel">Channel delivery cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="digestMode">Digest mode cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="createdWindow">Khoảng thời gian queue cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="eventId">Mã sự kiện notification cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="quietHoursState">Trạng thái quiet-hours cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="sourceType">Loại nguồn tạo delivery intent cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="sourceId">ID nguồn tạo delivery intent cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="deliveryCorrelationId">Correlation id đã ghi trên delivery intent cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="deliveryActorId">Actor id đã ghi trên delivery intent cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="lastErrorState">Trạng thái last_error cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="claimState">Trạng thái claimed_at_utc cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="completionState">Trạng thái completed_at_utc cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="providerReferenceState">Trạng thái providerReference trong payload cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="retryState">Trạng thái retryRequestedAtUtc trong payload cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="cancelState">Trạng thái cancelRequestedAtUtc trong payload cần lọc, null để Notification Service trả tất cả.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> ListTenantNotificationDeliveryOutboxAsync(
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
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET summary delivery outbox provider-free theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc summary delivery outbox.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> GetTenantNotificationDeliveryOutboxSummaryAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết delivery outbox provider-free theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="outboxId">ID delivery outbox cần đọc chi tiết.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> GetTenantNotificationDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST retry một delivery outbox provider-free theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="outboxId">ID delivery outbox cần retry.</param>
    /// <param name="body">Request body cần relay sang Notification Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> RetryTenantNotificationDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST hủy một delivery outbox provider-free theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="outboxId">ID delivery outbox cần hủy.</param>
    /// <param name="body">Request body cần relay sang Notification Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> CancelTenantNotificationDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST ghi nhận test notification probe theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu probe.</param>
    /// <param name="body">Request body cần relay sang Notification Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Notification Service.</returns>
    Task<HttpResponseMessage> RegisterTenantNotificationTestProbeAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);
}
