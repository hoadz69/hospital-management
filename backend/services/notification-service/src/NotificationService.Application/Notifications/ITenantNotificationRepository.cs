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
