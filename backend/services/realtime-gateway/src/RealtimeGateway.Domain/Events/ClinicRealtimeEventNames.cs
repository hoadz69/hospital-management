namespace RealtimeGateway.Domain.Events;

/// <summary>
/// Danh sách tên sự kiện realtime chuẩn được hỗ trợ trong hệ thống Clinic SaaS.
/// </summary>
public static class ClinicRealtimeEventNames
{
    /// <summary>
    /// Sự kiện phát khi lịch hẹn được tạo, xác nhận, đổi giờ hoặc cập nhật trạng thái.
    /// </summary>
    public const string AppointmentUpdated = "appointment.updated";

    /// <summary>
    /// Sự kiện phát khi có notification mới cho phòng khám hoặc nhân sự trong tenant.
    /// </summary>
    public const string NotificationCreated = "notification.created";

    /// <summary>
    /// Sự kiện phát khi chỉ số KPI trên dashboard phòng khám được làm mới.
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
