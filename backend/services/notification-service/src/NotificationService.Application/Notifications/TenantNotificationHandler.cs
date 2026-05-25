using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Notifications;

namespace NotificationService.Application.Notifications;

/// <summary>
/// Use case đọc notification inbox và cập nhật read-state cho một tenant.
/// </summary>
public sealed class TenantNotificationHandler
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "booking",
        "payment",
        "alert"
    };

    private readonly ITenantNotificationRepository _repository;

    /// <summary>
    /// Tạo handler với repository notification tenant-scoped.
    /// </summary>
    /// <param name="repository">Repository persistence cho notification inbox.</param>
    public TenantNotificationHandler(ITenantNotificationRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Đọc notification inbox theo filter đã validate cho Clinic Admin.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc notification.</param>
    /// <param name="type">Nhóm notification tùy chọn.</param>
    /// <param name="unreadOnly">Cho biết chỉ đọc notification chưa đọc hay không.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả inbox hoặc lỗi validation.</returns>
    public async Task<Result<TenantNotificationInboxResponse>> ListInboxAsync(
        Guid tenantId,
        string? type,
        bool unreadOnly,
        int limit,
        CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeType(type);
        if (normalizedType == InvalidTypeSentinel)
        {
            return Result<TenantNotificationInboxResponse>.Failure(NotificationErrors.InvalidType);
        }

        var clampedLimit = Math.Clamp(limit, 1, 50);
        var queryResult = await _repository.ListInboxAsync(
            tenantId,
            normalizedType,
            unreadOnly,
            clampedLimit,
            cancellationToken);

        return Result<TenantNotificationInboxResponse>.Success(new TenantNotificationInboxResponse(
            queryResult.Items,
            queryResult.Total,
            queryResult.Unread));
    }

    /// <summary>
    /// Đánh dấu notification đã đọc và ghi audit reason cho tenant hiện tại.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu notification.</param>
    /// <param name="request">Request mark-read từ API layer.</param>
    /// <param name="actorId">Actor thao tác nếu lấy được từ user context.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Response số dòng được mark-read hoặc lỗi validation.</returns>
    public async Task<Result<MarkTenantNotificationsReadResponse>> MarkReadAsync(
        Guid tenantId,
        MarkTenantNotificationsReadRequest request,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<MarkTenantNotificationsReadResponse>.Failure(NotificationErrors.AuditReasonRequired);
        }

        var notificationIds = NormalizeNotificationIds(request.NotificationIds);
        if (notificationIds is { Count: > 100 })
        {
            return Result<MarkTenantNotificationsReadResponse>.Failure(NotificationErrors.TooManyIds);
        }

        var readAtUtc = DateTimeOffset.UtcNow;
        var markedRead = await _repository.MarkReadAsync(
            tenantId,
            notificationIds,
            readAtUtc,
            request.AuditReason.Trim(),
            actorId,
            correlationId,
            cancellationToken);

        return Result<MarkTenantNotificationsReadResponse>.Success(
            new MarkTenantNotificationsReadResponse(markedRead, readAtUtc));
    }

    private const string InvalidTypeSentinel = "__invalid_notification_type__";

    private static string? NormalizeType(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            return null;
        }

        var normalized = type.Trim().ToLowerInvariant();
        return AllowedTypes.Contains(normalized) ? normalized : InvalidTypeSentinel;
    }

    private static IReadOnlyCollection<Guid>? NormalizeNotificationIds(IReadOnlyList<Guid>? notificationIds)
    {
        if (notificationIds is null || notificationIds.Count == 0)
        {
            return null;
        }

        return notificationIds.Where(id => id != Guid.Empty).Distinct().ToArray();
    }
}

/// <summary>
/// Lỗi nghiệp vụ ổn định của Notification Service Application layer.
/// </summary>
public static class NotificationErrors
{
    /// <summary>
    /// Filter type notification không thuộc whitelist nghiệp vụ.
    /// </summary>
    public static Error InvalidType { get; } = new(
        "notifications.invalid_type",
        "Notification type must be booking, payment, or alert.");

    /// <summary>
    /// Mark-read thiếu lý do audit bắt buộc.
    /// </summary>
    public static Error AuditReasonRequired { get; } = new(
        "notifications.audit_reason_required",
        "Audit reason is required when marking notifications as read.");

    /// <summary>
    /// Request mark-read chứa quá nhiều notification id cho một lần thao tác.
    /// </summary>
    public static Error TooManyIds { get; } = new(
        "notifications.too_many_ids",
        "A mark-read request can include at most 100 notification ids.");
}
