namespace ClinicSaaS.Contracts.Realtime;

/// <summary>
/// Danh sách tên sự kiện realtime chuẩn dùng chung giữa các domain service và Realtime Gateway.
/// </summary>
public static class ClinicRealtimeEventNames
{
    /// <summary>
    /// Sự kiện phát khi lịch hẹn được tạo, xác nhận, đổi giờ hoặc cập nhật trạng thái.
    /// </summary>
    public const string AppointmentUpdated = "appointment.updated";

    /// <summary>
    /// Sự kiện phát khi có notification hoặc probe notification mới cho tenant.
    /// </summary>
    public const string NotificationCreated = "notification.created";

    /// <summary>
    /// Sự kiện phát khi chỉ số KPI hoặc thu ngân trên dashboard phòng khám thay đổi.
    /// </summary>
    public const string DashboardKpiRefreshed = "dashboard.kpi_refreshed";

    /// <summary>
    /// Tập hợp toàn bộ tên sự kiện realtime hợp lệ theo contract.
    /// </summary>
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        AppointmentUpdated,
        NotificationCreated,
        DashboardKpiRefreshed
    };

    /// <summary>
    /// Kiểm tra tên sự kiện realtime có nằm trong whitelist được hỗ trợ hay không.
    /// </summary>
    /// <param name="eventName">Tên sự kiện cần kiểm tra.</param>
    /// <returns>True nếu tên sự kiện hợp lệ; ngược lại là false.</returns>
    public static bool IsSupported(string? eventName)
    {
        return !string.IsNullOrWhiteSpace(eventName) && All.Contains(eventName.Trim());
    }
}

/// <summary>
/// Payload nội bộ gửi từ các domain microservice sang Realtime Gateway để phát sự kiện theo tenant.
/// </summary>
/// <param name="TenantId">ID tenant sở hữu sự kiện (không được rỗng).</param>
/// <param name="EventName">Tên sự kiện chuẩn thuộc <see cref="ClinicRealtimeEventNames"/>.</param>
/// <param name="Payload">Dữ liệu nghiệp vụ an toàn đi kèm sự kiện.</param>
/// <param name="CorrelationId">Correlation ID liên kết trace/log nếu có.</param>
/// <param name="OccurredAtUtc">Thời điểm phát sinh sự kiện theo chuẩn UTC; mặc định dùng UTC hiện tại.</param>
public sealed record PublishRealtimeEventRequest(
    Guid TenantId,
    string EventName,
    object? Payload = null,
    string? CorrelationId = null,
    DateTimeOffset? OccurredAtUtc = null);

/// <summary>
/// Response xác nhận Realtime Gateway đã tiếp nhận và phát sự kiện vào đúng tenant group.
/// </summary>
/// <param name="EventId">ID duy nhất của sự kiện đã phát.</param>
/// <param name="TenantId">ID tenant sở hữu sự kiện.</param>
/// <param name="EventName">Tên sự kiện đã phát.</param>
/// <param name="TenantGroup">Tên SignalR group đích tương ứng với tenant.</param>
/// <param name="OccurredAtUtc">Thời điểm phát sinh sự kiện theo chuẩn UTC.</param>
/// <param name="CorrelationId">Correlation ID liên kết trace/log nếu có.</param>
public sealed record PublishRealtimeEventResponse(
    Guid EventId,
    Guid TenantId,
    string EventName,
    string TenantGroup,
    DateTimeOffset OccurredAtUtc,
    string? CorrelationId);

/// <summary>
/// Port bất đồng bộ gửi sự kiện realtime sang Realtime Gateway theo nguyên tắc resilient (không làm hỏng transaction chính).
/// </summary>
public interface IRealtimeEventDispatcher
{
    /// <summary>
    /// Gửi một sự kiện realtime thuộc phạm vi tenant sang Realtime Gateway.
    /// Cài đặt phải tự xử lý lỗi HTTP/timeout bằng log cảnh báo và không ném exception làm fail nghiệp vụ chính.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu sự kiện (không được rỗng).</param>
    /// <param name="eventName">Tên sự kiện chuẩn thuộc <see cref="ClinicRealtimeEventNames"/>.</param>
    /// <param name="payload">Payload nghiệp vụ an toàn đi kèm sự kiện.</param>
    /// <param name="correlationId">Correlation ID truy vết nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác gọi mạng.</param>
    /// <returns>Task hoàn tất khi đã gửi hoặc đã ghi nhận cảnh báo fallback an toàn.</returns>
    Task DispatchAsync(
        Guid tenantId,
        string eventName,
        object? payload = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default);
}
