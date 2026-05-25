namespace ClinicSaaS.Contracts.Notifications;

/// <summary>
/// Một dòng notification inbox đã được tenant-scope để Clinic Admin xem và đánh dấu đã đọc.
/// </summary>
/// <param name="Id">ID notification dùng cho read-state và audit.</param>
/// <param name="TenantId">Tenant sở hữu notification.</param>
/// <param name="Title">Tiêu đề ngắn hiển thị trong inbox.</param>
/// <param name="Message">Nội dung tóm tắt an toàn để hiển thị cho Clinic Admin.</param>
/// <param name="Type">Nhóm notification như booking, payment hoặc alert.</param>
/// <param name="Tone">Tone UI gợi ý cho frontend.</param>
/// <param name="Icon">Nhãn icon ngắn gợi ý cho frontend.</param>
/// <param name="IsRead">Cho biết notification đã được Clinic Admin đánh dấu đã đọc hay chưa.</param>
/// <param name="CreatedAtUtc">Thời điểm notification được ghi nhận theo UTC.</param>
/// <param name="ReadAtUtc">Thời điểm notification được đánh dấu đã đọc nếu có.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model PostgreSQL của Notification Service.</param>
public sealed record TenantNotificationInboxItem(
    Guid Id,
    Guid TenantId,
    string Title,
    string Message,
    string Type,
    string Tone,
    string Icon,
    bool IsRead,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ReadAtUtc,
    string Source);

/// <summary>
/// Response danh sách notification inbox của một tenant.
/// </summary>
/// <param name="Items">Danh sách notification đã lọc theo tenant và query.</param>
/// <param name="Total">Tổng số notification khớp query hiện tại.</param>
/// <param name="Unread">Tổng số notification chưa đọc khớp query hiện tại.</param>
public sealed record TenantNotificationInboxResponse(
    IReadOnlyList<TenantNotificationInboxItem> Items,
    int Total,
    int Unread);

/// <summary>
/// Request đánh dấu notification đã đọc trong phạm vi tenant.
/// </summary>
/// <param name="NotificationIds">Danh sách notification cần mark-read; rỗng hoặc null nghĩa là mark tất cả notification chưa đọc theo tenant.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi thay đổi read-state.</param>
public sealed record MarkTenantNotificationsReadRequest(
    IReadOnlyList<Guid>? NotificationIds,
    string AuditReason);

/// <summary>
/// Response sau khi cập nhật read-state notification.
/// </summary>
/// <param name="MarkedRead">Số notification được chuyển từ chưa đọc sang đã đọc.</param>
/// <param name="ReadAtUtc">Thời điểm read-state được ghi theo UTC.</param>
public sealed record MarkTenantNotificationsReadResponse(
    int MarkedRead,
    DateTimeOffset ReadAtUtc);
