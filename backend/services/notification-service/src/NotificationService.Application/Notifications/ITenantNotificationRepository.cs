using ClinicSaaS.Contracts.Notifications;

namespace NotificationService.Application.Notifications;

/// <summary>
/// Port persistence cho tenant notification inbox và read-state audit.
/// </summary>
public interface ITenantNotificationRepository
{
    /// <summary>
    /// Đọc notification inbox theo tenant và filter đã validate.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu notification.</param>
    /// <param name="type">Nhóm notification cần lọc, hoặc null để lấy mọi nhóm.</param>
    /// <param name="unreadOnly">Cho biết chỉ lấy notification chưa đọc hay không.</param>
    /// <param name="limit">Số dòng tối đa cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Danh sách notification và số đếm khớp query.</returns>
    Task<TenantNotificationInboxQueryResult> ListInboxAsync(
        Guid tenantId,
        string? type,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đánh dấu notification đã đọc trong cùng transaction với audit log.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu notification.</param>
    /// <param name="notificationIds">Danh sách notification cần mark-read; null nghĩa là tất cả notification chưa đọc của tenant.</param>
    /// <param name="readAtUtc">Thời điểm ghi read-state.</param>
    /// <param name="auditReason">Lý do audit đã validate.</param>
    /// <param name="actorId">Actor thực hiện thao tác nếu xác định được.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Số notification được chuyển sang đã đọc.</returns>
    Task<int> MarkReadAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid>? notificationIds,
        DateTimeOffset readAtUtc,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc cấu hình notification preference đã lưu cho tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu cấu hình.</param>
    /// <param name="limit">Số dòng tối đa cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Preference đã lưu cùng cấu hình chung của tenant.</returns>
    Task<TenantNotificationPreferencesQueryResult> ListPreferencesAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Upsert notification preference và ghi audit trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu cấu hình.</param>
    /// <param name="items">Danh sách preference đã validate.</param>
    /// <param name="quietHours">Quiet hours đã validate.</param>
    /// <param name="digestMode">Digest mode đã validate.</param>
    /// <param name="updatedAtUtc">Thời điểm cập nhật theo UTC.</param>
    /// <param name="auditReason">Lý do audit đã validate.</param>
    /// <param name="actorId">Actor thao tác nếu xác định được.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Số dòng preference được upsert.</returns>
    Task<int> UpsertPreferencesAsync(
        Guid tenantId,
        IReadOnlyList<TenantNotificationPreferenceItem> items,
        TenantNotificationQuietHoursPreference quietHours,
        string digestMode,
        DateTimeOffset updatedAtUtc,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Ghi nhận test notification probe provider-free và audit trong cùng transaction.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu probe.</param>
    /// <param name="probe">Probe đã validate cần lưu.</param>
    /// <param name="auditReason">Lý do audit đã validate.</param>
    /// <param name="actorId">Actor thao tác nếu xác định được.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Probe đã lưu để trả về API caller.</returns>
    Task<TenantNotificationTestProbeResponse> RegisterTestProbeAsync(
        Guid tenantId,
        TenantNotificationTestProbeResponse probe,
        string auditReason,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc các test notification probe gần nhất của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu probe.</param>
    /// <param name="limit">Số dòng tối đa cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Danh sách probe và tổng số dòng khớp tenant.</returns>
    Task<TenantNotificationTestProbeQueryResult> ListTestProbesAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc các delivery outbox row provider-free gần nhất của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery intent.</param>
    /// <param name="limit">Số dòng tối đa cần đọc.</param>
    /// <param name="status">Trạng thái delivery outbox đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="channel">Channel delivery đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="digestMode">Digest mode đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="createdWindow">Khoảng thời gian queue đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="eventId">Mã sự kiện notification đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="quietHoursState">Trạng thái quiet-hours đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="sourceType">Loại nguồn tạo delivery intent đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="sourceId">ID nguồn tạo delivery intent đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="deliveryCorrelationId">Correlation id được ghi trên delivery intent đã validate, hoặc null để đọc tất cả.</param>
    /// <param name="deliveryActorId">Actor id được ghi trên delivery intent đã validate, hoặc null để đọc tất cả.</param>
    /// <param name="lastErrorState">Trạng thái last_error đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="claimState">Trạng thái claimed_at_utc đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="completionState">Trạng thái completed_at_utc đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="providerReferenceState">Trạng thái providerReference trong payload đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="retryState">Trạng thái retryRequestedAtUtc trong payload đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="cancelState">Trạng thái cancelRequestedAtUtc trong payload đã được Application validate, hoặc null để đọc tất cả.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Danh sách delivery intent và tổng số dòng khớp tenant.</returns>
    Task<TenantNotificationDeliveryOutboxQueryResult> ListDeliveryOutboxAsync(
        Guid tenantId,
        int limit,
        string? status,
        string? channel,
        string? digestMode,
        string? createdWindow,
        string? eventId,
        string? quietHoursState,
        string? sourceType,
        Guid? sourceId,
        string? deliveryCorrelationId,
        string? deliveryActorId,
        string? lastErrorState,
        string? claimState,
        string? completionState,
        string? providerReferenceState,
        string? retryState,
        string? cancelState,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc summary vận hành của delivery outbox trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery outbox.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Summary số lượng theo trạng thái và mốc backlog/lỗi gần nhất.</returns>
    Task<TenantNotificationDeliveryOutboxSummaryResponse> GetDeliveryOutboxSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc một delivery outbox row trong tenant scope để kiểm tra trạng thái trước khi retry.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery intent.</param>
    /// <param name="outboxId">ID delivery outbox cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Delivery intent nếu tồn tại trong tenant; null nếu không tìm thấy.</returns>
    Task<TenantNotificationDeliveryOutboxItem?> GetDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc chi tiết một delivery outbox row trong tenant scope kèm payload provider an toàn.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery intent.</param>
    /// <param name="outboxId">ID delivery outbox cần đọc chi tiết.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Chi tiết delivery intent nếu tồn tại trong tenant; null nếu không tìm thấy.</returns>
    Task<TenantNotificationDeliveryOutboxDetailResponse?> GetDeliveryOutboxDetailAsync(
        Guid tenantId,
        Guid outboxId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đưa delivery outbox lỗi về queue provider-free và ghi metadata retry an toàn vào payload.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery intent.</param>
    /// <param name="outboxId">ID delivery outbox cần retry.</param>
    /// <param name="requestedBy">Actor thao tác retry đã validate.</param>
    /// <param name="reason">Lý do retry đã validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Delivery intent sau khi retry, hoặc null nếu row/status không khớp.</returns>
    Task<TenantNotificationDeliveryOutboxItem?> RetryDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Hủy delivery outbox queued/failed trước khi provider worker claim và ghi metadata hủy an toàn vào payload.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu delivery intent.</param>
    /// <param name="outboxId">ID delivery outbox cần hủy.</param>
    /// <param name="requestedBy">Actor thao tác hủy đã validate.</param>
    /// <param name="reason">Lý do hủy đã validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Delivery intent sau khi hủy, hoặc null nếu row/status không khớp.</returns>
    Task<TenantNotificationDeliveryOutboxItem?> CancelDeliveryOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string requestedBy,
        string reason,
        CancellationToken cancellationToken);
}

/// <summary>
/// Kết quả đọc notification inbox từ repository.
/// </summary>
/// <param name="Items">Các notification đã map sang shared contract.</param>
/// <param name="Total">Tổng số notification khớp query.</param>
/// <param name="Unread">Tổng số notification chưa đọc khớp query.</param>
public sealed record TenantNotificationInboxQueryResult(
    IReadOnlyList<TenantNotificationInboxItem> Items,
    int Total,
    int Unread);

/// <summary>
/// Kết quả đọc notification preference từ repository.
/// </summary>
/// <param name="Items">Các preference theo sự kiện đã map sang shared contract.</param>
/// <param name="QuietHours">Quiet hours lưu chung trên các dòng preference.</param>
/// <param name="DigestMode">Digest mode lưu chung trên các dòng preference.</param>
public sealed record TenantNotificationPreferencesQueryResult(
    IReadOnlyList<TenantNotificationPreferenceItem> Items,
    TenantNotificationQuietHoursPreference QuietHours,
    string DigestMode);

/// <summary>
/// Kết quả đọc test notification probe từ repository.
/// </summary>
/// <param name="Items">Các probe đã map sang shared contract.</param>
/// <param name="Total">Tổng số probe của tenant hiện tại.</param>
public sealed record TenantNotificationTestProbeQueryResult(
    IReadOnlyList<TenantNotificationTestProbeResponse> Items,
    int Total);

/// <summary>
/// Kết quả đọc delivery outbox từ repository.
/// </summary>
/// <param name="Items">Các delivery intent đã map sang shared contract.</param>
/// <param name="Total">Tổng số delivery intent của tenant hiện tại.</param>
public sealed record TenantNotificationDeliveryOutboxQueryResult(
    IReadOnlyList<TenantNotificationDeliveryOutboxItem> Items,
    int Total);
