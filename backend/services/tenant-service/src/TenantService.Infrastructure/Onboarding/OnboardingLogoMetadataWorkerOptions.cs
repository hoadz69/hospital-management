namespace TenantService.Infrastructure.Onboarding;

/// <summary>
/// Cấu hình hosted worker xử lý operation-intent logo-upload metadata trong Tenant Service.
/// </summary>
public sealed class OnboardingLogoMetadataWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "OnboardingLogoMetadataWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi runtime đã sẵn sàng Website CMS.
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
    /// Base URL mặc định của Website CMS Service nội bộ.
    /// </summary>
    public string? WebsiteCmsBaseUrl { get; init; } = "http://localhost:5010";

    /// <summary>
    /// Tên biến môi trường override base URL của Website CMS Service.
    /// </summary>
    public string? WebsiteCmsBaseUrlEnvironmentVariable { get; init; } = "WEBSITE_CMS_URL";

    /// <summary>
    /// Prefix public URL dùng cho logo đã được upload qua kênh media riêng.
    /// </summary>
    public string LogoUrlPrefix { get; init; } = "/assets/tenants";

    /// <summary>
    /// Resolve base URL Website CMS từ env hoặc config.
    /// </summary>
    /// <returns>Base URL absolute dùng cho typed HttpClient.</returns>
    public string ResolveWebsiteCmsBaseUrl()
    {
        var environmentValue = string.IsNullOrWhiteSpace(WebsiteCmsBaseUrlEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(WebsiteCmsBaseUrlEnvironmentVariable);
        var candidate = string.IsNullOrWhiteSpace(environmentValue)
            ? WebsiteCmsBaseUrl
            : environmentValue;

        if (string.IsNullOrWhiteSpace(candidate)
            || candidate.Contains('<', StringComparison.Ordinal)
            || candidate.Contains('>', StringComparison.Ordinal)
            || candidate.Contains("${", StringComparison.Ordinal)
            || !Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "OnboardingLogoMetadataWorker WebsiteCmsBaseUrl must be an absolute http/https URL.");
        }

        return candidate;
    }

    /// <summary>
    /// Tạo URL logo public từ tenant và file name đã validate ở operation-intent.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu logo.</param>
    /// <param name="logoFileName">Tên file logo metadata từ onboarding.</param>
    /// <returns>URL logo public tương đối để Website CMS lưu trong settings.</returns>
    public string BuildLogoUrl(Guid tenantId, string logoFileName)
    {
        var trimmedFileName = logoFileName.Trim();
        var safeFileName = Path.GetFileName(trimmedFileName);
        if (string.IsNullOrWhiteSpace(safeFileName)
            || !string.Equals(trimmedFileName, safeFileName, StringComparison.Ordinal)
            || safeFileName.Contains('<', StringComparison.Ordinal)
            || safeFileName.Contains('>', StringComparison.Ordinal)
            || safeFileName.Contains("${", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Logo file name must be a safe file name.");
        }

        return $"{LogoUrlPrefix.TrimEnd('/')}/{tenantId:D}/logos/{Uri.EscapeDataString(safeFileName)}";
    }
}
