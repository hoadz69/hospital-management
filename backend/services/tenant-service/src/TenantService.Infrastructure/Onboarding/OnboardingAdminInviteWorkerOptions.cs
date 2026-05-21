namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// Cấu hình hosted worker xử lý operation-intent admin-invite trong Tenant Service.
/// </summary>
public sealed class OnboardingAdminInviteWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "OnboardingAdminInviteWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi runtime đã sẵn sàng Identity contract/provider.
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

    /// <summary>
    /// Base URL mặc định của Identity Service nội bộ.
    /// </summary>
    public string? IdentityServiceBaseUrl { get; init; } = "http://localhost:5283";

    /// <summary>
    /// Tên biến môi trường override base URL của Identity Service.
    /// </summary>
    public string? IdentityServiceBaseUrlEnvironmentVariable { get; init; } = "IDENTITY_SERVICE_URL";

    /// <summary>
    /// Resolve base URL Identity Service từ env hoặc config.
    /// </summary>
    /// <returns>Base URL absolute dùng cho typed HttpClient.</returns>
    public string ResolveIdentityServiceBaseUrl()
    {
        var environmentValue = string.IsNullOrWhiteSpace(IdentityServiceBaseUrlEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(IdentityServiceBaseUrlEnvironmentVariable);
        var candidate = string.IsNullOrWhiteSpace(environmentValue)
            ? IdentityServiceBaseUrl
            : environmentValue;

        if (string.IsNullOrWhiteSpace(candidate)
            || candidate.Contains('<', StringComparison.Ordinal)
            || candidate.Contains('>', StringComparison.Ordinal)
            || candidate.Contains("${", StringComparison.Ordinal)
            || !Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "OnboardingAdminInviteWorker IdentityServiceBaseUrl must be an absolute http/https URL.");
        }

        return candidate;
    }
}
