namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Cấu hình scheduler renew SSL dựa trên metadata `ssl_renewal_due_at_utc`.
/// </summary>
public sealed class SslRenewalSchedulerOptions
{
    /// <summary>
    /// Tên section cấu hình trong Tenant Service.
    /// </summary>
    public const string SectionName = "SslRenewalScheduler";

    /// <summary>
    /// Cho phép scheduler claim renewal jobs; mặc định tắt để không chạy renew khi issuer vẫn disabled.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Thời gian nghỉ giữa hai vòng scan renewal.
    /// </summary>
    public TimeSpan PollDelay { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Số domain tối đa được claim trong một vòng scheduler.
    /// </summary>
    public int BatchSize { get; init; } = 25;
}
