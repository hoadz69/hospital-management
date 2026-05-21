namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// Cấu hình hosted worker xử lý operation-intent template-apply trong Tenant Service.
/// </summary>
public sealed class OnboardingTemplateApplyWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "OnboardingTemplateApplyWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi runtime đã sẵn sàng provider.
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
    /// Base URL mặc định của Template Service nội bộ.
    /// </summary>
    public string? TemplateServiceBaseUrl { get; init; } = "http://localhost:5011";

    /// <summary>
    /// Tên biến môi trường override base URL của Template Service.
    /// </summary>
    public string? TemplateServiceBaseUrlEnvironmentVariable { get; init; } = "TEMPLATE_SERVICE_URL";

    /// <summary>
    /// Resolve base URL Template Service từ env hoặc config.
    /// </summary>
    /// <returns>Base URL absolute dùng cho typed HttpClient.</returns>
    public string ResolveTemplateServiceBaseUrl()
    {
        var environmentValue = string.IsNullOrWhiteSpace(TemplateServiceBaseUrlEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(TemplateServiceBaseUrlEnvironmentVariable);
        var candidate = string.IsNullOrWhiteSpace(environmentValue)
            ? TemplateServiceBaseUrl
            : environmentValue;

        if (string.IsNullOrWhiteSpace(candidate)
            || candidate.Contains('<', StringComparison.Ordinal)
            || candidate.Contains('>', StringComparison.Ordinal)
            || candidate.Contains("${", StringComparison.Ordinal)
            || !Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "OnboardingTemplateApplyWorker TemplateServiceBaseUrl must be an absolute http/https URL.");
        }

        return candidate;
    }
}
