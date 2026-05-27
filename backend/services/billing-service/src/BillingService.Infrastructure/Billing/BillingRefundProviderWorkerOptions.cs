namespace BillingService.Infrastructure.Billing;

/// <summary>
/// Cấu hình hosted worker xử lý refund provider outbox trong Billing Service.
/// </summary>
public sealed class BillingRefundProviderWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "BillingRefundProviderWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi payment provider thật đã được cấu hình.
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
    /// Khoảng chờ trước lần retry provider tiếp theo khi provider/client thất bại.
    /// </summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Kiểm tra worker chỉ có thể bật ở slice sau khi có payment provider thật.
    /// </summary>
    /// <returns>True nếu worker đang tắt; hiện chưa có provider thật để bật.</returns>
    public bool HasValidProviderConfiguration()
    {
        return !Enabled;
    }
}
