namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// Cấu hình hosted worker xử lý operation-intent custom-domain trong Tenant Service.
/// </summary>
public sealed class OnboardingCustomDomainWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "OnboardingCustomDomainWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi runtime đã sẵn sàng xử lý custom domain.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Thời gian chờ giữa hai lần poll khi chưa claim được operation.
    /// </summary>
    public TimeSpan PollDelay { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Thời gian lease tối đa cho operation ở trạng thái processing trước khi được claim lại.
    /// </summary>
    public TimeSpan ProcessingLease { get; init; } = TimeSpan.FromMinutes(5);
}

