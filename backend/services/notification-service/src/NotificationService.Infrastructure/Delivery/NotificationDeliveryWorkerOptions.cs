namespace NotificationService.Infrastructure.Delivery;

/// <summary>
/// Cấu hình hosted worker xử lý notification delivery outbox.
/// </summary>
public sealed class NotificationDeliveryWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "NotificationDeliveryWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi Email/SMS/Zalo provider thật đã được cấu hình.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Thời gian chờ giữa hai lần poll khi chưa claim được outbox.
    /// </summary>
    public TimeSpan PollDelay { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Thời gian lease tối đa cho outbox ở trạng thái claimed trước khi được claim lại.
    /// </summary>
    public TimeSpan ProcessingLease { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Kiểm tra worker chỉ có thể bật ở slice sau khi provider thật đã được cấu hình.
    /// </summary>
    /// <returns>True nếu worker đang tắt; hiện chưa có provider thật để bật.</returns>
    public bool HasValidProviderConfiguration()
    {
        return !Enabled;
    }
}
