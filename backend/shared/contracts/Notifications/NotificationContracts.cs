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

/// <summary>
/// Một dòng cấu hình kênh nhận notification theo sự kiện trong phạm vi tenant.
/// </summary>
/// <param name="EventId">Mã sự kiện nghiệp vụ, ví dụ booking-created hoặc lab-result-ready.</param>
/// <param name="EventLabel">Nhãn hiển thị cho Clinic Admin.</param>
/// <param name="EventDescription">Mô tả ngắn giúp UI giải thích sự kiện.</param>
/// <param name="EnabledChannels">Danh sách kênh đang bật cho sự kiện.</param>
public sealed record TenantNotificationPreferenceItem(
    string EventId,
    string EventLabel,
    string EventDescription,
    IReadOnlyList<string> EnabledChannels);

/// <summary>
/// Cấu hình quiet hours dùng để tạm ngưng delivery ngoài khung giờ cho phép.
/// </summary>
/// <param name="Enabled">Cho biết quiet hours đang bật hay tắt.</param>
/// <param name="Start">Giờ bắt đầu dạng HH:mm theo timezone tenant đã chọn ở tầng cấu hình.</param>
/// <param name="End">Giờ kết thúc dạng HH:mm theo timezone tenant đã chọn ở tầng cấu hình.</param>
public sealed record TenantNotificationQuietHoursPreference(
    bool Enabled,
    string Start,
    string End);

/// <summary>
/// Response cấu hình notification preference hiện tại của tenant.
/// </summary>
/// <param name="Items">Các cấu hình sự kiện đã tenant-scope.</param>
/// <param name="QuietHours">Cấu hình quiet hours áp dụng chung cho tenant.</param>
/// <param name="DigestMode">Cadence gom notification như realtime, hourly hoặc daily-summary.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ read-model PostgreSQL.</param>
public sealed record TenantNotificationPreferencesResponse(
    IReadOnlyList<TenantNotificationPreferenceItem> Items,
    TenantNotificationQuietHoursPreference QuietHours,
    string DigestMode,
    string Source);

/// <summary>
/// Một dòng preference cần cập nhật trong request lưu cấu hình notification.
/// </summary>
/// <param name="EventId">Mã sự kiện nghiệp vụ cần cập nhật.</param>
/// <param name="EnabledChannels">Danh sách kênh muốn bật cho sự kiện.</param>
public sealed record UpdateTenantNotificationPreferenceItem(
    string EventId,
    IReadOnlyList<string> EnabledChannels);

/// <summary>
/// Request lưu cấu hình notification preference tenant-scoped.
/// </summary>
/// <param name="Items">Danh sách preference theo sự kiện cần upsert.</param>
/// <param name="QuietHours">Cấu hình quiet hours áp dụng chung cho tenant.</param>
/// <param name="DigestMode">Cadence gom notification cần lưu.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi thay đổi cấu hình delivery.</param>
public sealed record UpdateTenantNotificationPreferencesRequest(
    IReadOnlyList<UpdateTenantNotificationPreferenceItem> Items,
    TenantNotificationQuietHoursPreference QuietHours,
    string DigestMode,
    string AuditReason);

/// <summary>
/// Response sau khi lưu notification preference.
/// </summary>
/// <param name="Updated">Số dòng preference được upsert.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật theo UTC.</param>
public sealed record UpdateTenantNotificationPreferencesResponse(
    int Updated,
    DateTimeOffset UpdatedAtUtc);

/// <summary>
/// Request ghi nhận một lần Clinic Admin bấm test notification trong phạm vi tenant.
/// </summary>
/// <param name="EventId">Mã sự kiện dùng để dựng nội dung test notification.</param>
/// <param name="Channels">Danh sách kênh muốn test như in-app, email, sms hoặc zalo-oa.</param>
/// <param name="DigestMode">Digest mode hiện đang chọn trên màn hình cài đặt.</param>
/// <param name="QuietHoursEnabled">Cho biết quiet hours đang bật tại thời điểm test.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi nhận test probe.</param>
public sealed record RegisterTenantNotificationTestProbeRequest(
    string EventId,
    IReadOnlyList<string> Channels,
    string DigestMode,
    bool QuietHoursEnabled,
    string AuditReason);

/// <summary>
/// Response sau khi ghi nhận test notification probe provider-free.
/// </summary>
/// <param name="Id">ID probe dùng để truy vết trong audit/runtime sau này.</param>
/// <param name="TenantId">Tenant sở hữu probe.</param>
/// <param name="EventId">Mã sự kiện được test.</param>
/// <param name="EventLabel">Nhãn sự kiện để UI hiển thị lại.</param>
/// <param name="Channels">Danh sách kênh đã ghi nhận để provider worker xử lý sau.</param>
/// <param name="DigestMode">Digest mode đã ghi nhận.</param>
/// <param name="QuietHoursEnabled">Trạng thái quiet hours tại thời điểm ghi nhận.</param>
/// <param name="Status">Trạng thái provider-free của probe, chưa đồng nghĩa đã gửi notification thật.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi nhận probe theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model PostgreSQL.</param>
public sealed record TenantNotificationTestProbeResponse(
    Guid Id,
    Guid TenantId,
    string EventId,
    string EventLabel,
    IReadOnlyList<string> Channels,
    string DigestMode,
    bool QuietHoursEnabled,
    string Status,
    DateTimeOffset CreatedAtUtc,
    string Source);

/// <summary>
/// Response danh sách test notification probe gần nhất của một tenant.
/// </summary>
/// <param name="Items">Các probe provider-free đã ghi nhận theo tenant.</param>
/// <param name="Total">Tổng số probe khớp query hiện tại.</param>
public sealed record TenantNotificationTestProbeListResponse(
    IReadOnlyList<TenantNotificationTestProbeResponse> Items,
    int Total);

/// <summary>
/// Một dòng delivery outbox provider-free đã được queue cho tenant notification.
/// </summary>
/// <param name="Id">ID outbox row dùng để worker/provider slice sau claim và audit.</param>
/// <param name="TenantId">Tenant sở hữu delivery intent.</param>
/// <param name="SourceType">Nguồn tạo intent, hiện là test-probe.</param>
/// <param name="SourceId">ID nghiệp vụ nguồn tạo outbox row.</param>
/// <param name="EventId">Mã sự kiện notification cần delivery.</param>
/// <param name="EventLabel">Nhãn sự kiện an toàn để hiển thị cho Clinic Admin.</param>
/// <param name="Channel">Channel cần delivery như in-app, email, sms hoặc zalo-oa.</param>
/// <param name="DigestMode">Digest mode đã ghi tại thời điểm queue.</param>
/// <param name="QuietHoursEnabled">Cho biết quiet hours đang bật khi intent được tạo.</param>
/// <param name="Status">Trạng thái delivery intent provider-free hiện tại.</param>
/// <param name="CreatedAtUtc">Thời điểm queue intent theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model PostgreSQL.</param>
public sealed record TenantNotificationDeliveryOutboxItem(
    Guid Id,
    Guid TenantId,
    string SourceType,
    Guid SourceId,
    string EventId,
    string EventLabel,
    string Channel,
    string DigestMode,
    bool QuietHoursEnabled,
    string Status,
    DateTimeOffset CreatedAtUtc,
    string Source);

/// <summary>
/// Chi tiết một delivery outbox provider-free kèm payload an toàn để Clinic Admin kiểm tra vận hành.
/// </summary>
/// <param name="Id">ID outbox row dùng để worker/provider slice sau claim và audit.</param>
/// <param name="TenantId">Tenant sở hữu delivery intent.</param>
/// <param name="SourceType">Nguồn tạo intent, hiện là test-probe.</param>
/// <param name="SourceId">ID nghiệp vụ nguồn tạo outbox row.</param>
/// <param name="EventId">Mã sự kiện notification cần delivery.</param>
/// <param name="EventLabel">Nhãn sự kiện an toàn để hiển thị cho Clinic Admin.</param>
/// <param name="Channel">Channel cần delivery như in-app, email, sms hoặc zalo-oa.</param>
/// <param name="DigestMode">Digest mode đã ghi tại thời điểm queue.</param>
/// <param name="QuietHoursEnabled">Cho biết quiet hours đang bật khi intent được tạo.</param>
/// <param name="Status">Trạng thái delivery intent provider-free hiện tại.</param>
/// <param name="CreatedAtUtc">Thời điểm queue intent theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model PostgreSQL.</param>
/// <param name="ProviderPayloadJson">Payload JSON an toàn cho worker/provider, không chứa secret/token.</param>
public sealed record TenantNotificationDeliveryOutboxDetailResponse(
    Guid Id,
    Guid TenantId,
    string SourceType,
    Guid SourceId,
    string EventId,
    string EventLabel,
    string Channel,
    string DigestMode,
    bool QuietHoursEnabled,
    string Status,
    DateTimeOffset CreatedAtUtc,
    string Source,
    string ProviderPayloadJson);

/// <summary>
/// Request đưa một delivery outbox lỗi về queue provider-free để worker thử lại sau.
/// </summary>
/// <param name="RequestedBy">Actor thao tác retry để ghi vào payload audit an toàn.</param>
/// <param name="Reason">Lý do retry bắt buộc giúp vận hành truy vết quyết định.</param>
public sealed record RetryTenantNotificationDeliveryOutboxRequest(
    string RequestedBy,
    string Reason);

/// <summary>
/// Request hủy một delivery outbox chưa gửi provider trong phạm vi tenant.
/// </summary>
/// <param name="RequestedBy">Actor thao tác hủy để ghi vào payload audit an toàn.</param>
/// <param name="Reason">Lý do hủy bắt buộc giúp vận hành truy vết quyết định.</param>
public sealed record CancelTenantNotificationDeliveryOutboxRequest(
    string RequestedBy,
    string Reason);

/// <summary>
/// Response danh sách delivery outbox gần nhất của một tenant.
/// </summary>
/// <param name="Items">Các delivery intent provider-free đã ghi nhận theo tenant.</param>
/// <param name="Total">Tổng số delivery intent của tenant hiện tại.</param>
public sealed record TenantNotificationDeliveryOutboxListResponse(
    IReadOnlyList<TenantNotificationDeliveryOutboxItem> Items,
    int Total);

/// <summary>
/// Summary vận hành của delivery outbox provider-free trong phạm vi một tenant.
/// </summary>
/// <param name="TenantId">Tenant sở hữu các delivery intent được tổng hợp.</param>
/// <param name="Total">Tổng số delivery intent của tenant.</param>
/// <param name="QueuedProviderFree">Số row đang chờ provider worker claim.</param>
/// <param name="Claimed">Số row đang được worker claim hoặc còn trong lease xử lý.</param>
/// <param name="Failed">Số row provider worker đã đánh dấu thất bại và có thể retry/hủy theo rule.</param>
/// <param name="Sent">Số row đã được provider worker đánh dấu gửi thành công.</param>
/// <param name="Cancelled">Số row đã bị Clinic Admin hủy trước khi gửi provider.</param>
/// <param name="OldestQueuedAtUtc">Thời điểm queued-provider-free cũ nhất, giúp vận hành nhận diện backlog.</param>
/// <param name="LastFailedAtUtc">Thời điểm failed mới nhất, giúp vận hành nhận diện lỗi provider gần nhất.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model PostgreSQL.</param>
public sealed record TenantNotificationDeliveryOutboxSummaryResponse(
    Guid TenantId,
    int Total,
    int QueuedProviderFree,
    int Claimed,
    int Failed,
    int Sent,
    int Cancelled,
    DateTimeOffset? OldestQueuedAtUtc,
    DateTimeOffset? LastFailedAtUtc,
    string Source);
