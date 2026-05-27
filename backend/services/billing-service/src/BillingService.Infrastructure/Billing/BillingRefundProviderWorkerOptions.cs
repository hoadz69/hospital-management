namespace BillingService.Infrastructure.Billing;

/// <summary>
/// Cấu hình hosted worker xử lý refund provider outbox trong Billing Service.
/// </summary>
public sealed class BillingRefundProviderWorkerOptions
{
    /// <summary>
    /// Provider tắt hoàn toàn; worker không được bật với provider này.
    /// </summary>
    public const string DisabledProvider = "Disabled";

    /// <summary>
    /// Provider HTTP nội bộ/đối tác cho refund payment.
    /// </summary>
    public const string HttpRefundApiProvider = "HttpRefundApi";

    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "BillingRefundProviderWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi payment provider thật đã được cấu hình.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Provider thật dùng khi worker được bật. Mặc định giữ worker ở chế độ an toàn.
    /// </summary>
    public string? Provider { get; init; } = DisabledProvider;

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
    /// Endpoint tuyệt đối của payment provider nhận refund request khi provider là HttpRefundApi.
    /// </summary>
    public string? RefundEndpointUrl { get; init; }

    /// <summary>
    /// Timeout cho lời gọi HTTP provider.
    /// </summary>
    public TimeSpan ProviderTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Header chứa API key gửi tới payment provider nếu provider yêu cầu.
    /// </summary>
    public string? ApiKeyHeaderName { get; init; } = "X-Api-Key";

    /// <summary>
    /// Biến môi trường chứa API key provider; không ghi key trực tiếp trong repo/appsettings.
    /// </summary>
    public string? ApiKeyEnvironmentVariable { get; init; } = "CLINICSAAS_BILLING_REFUND_PROVIDER_API_KEY";

    /// <summary>
    /// Kiểm tra worker chỉ có thể bật sau khi có payment provider thật.
    /// </summary>
    /// <returns>True nếu worker đang tắt hoặc provider đã được cấu hình tối thiểu.</returns>
    public bool HasValidProviderConfiguration()
    {
        if (!Enabled)
        {
            return true;
        }

        return IsHttpRefundApiProvider && HasUsableHttpProviderConfiguration();
    }

    /// <summary>
    /// Kiểm tra provider hiện tại có phải HTTP refund API không.
    /// </summary>
    public bool IsHttpRefundApiProvider =>
        string.Equals(Provider, HttpRefundApiProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Kiểm tra cấu hình HTTP provider tối thiểu độc lập với trạng thái bật worker.
    /// </summary>
    public bool HasUsableHttpProviderConfiguration()
    {
        return IsHttpRefundApiProvider
            && ProviderTimeout > TimeSpan.Zero
            && IsUsableAbsoluteHttpUrl(RefundEndpointUrl)
            && !string.IsNullOrWhiteSpace(ApiKeyHeaderName)
            && !ApiKeyHeaderName.Contains('<', StringComparison.Ordinal)
            && !ApiKeyHeaderName.Contains('>', StringComparison.Ordinal)
            && !ApiKeyHeaderName.Contains("${", StringComparison.Ordinal)
            && !ApiKeyHeaderName.Contains('}', StringComparison.Ordinal);
    }

    /// <summary>
    /// Resolve endpoint provider sau khi options đã được validate.
    /// </summary>
    /// <returns>Endpoint tuyệt đối của payment provider.</returns>
    public Uri ResolveRefundEndpoint()
    {
        if (!IsUsableAbsoluteHttpUrl(RefundEndpointUrl)
            || !Uri.TryCreate(RefundEndpointUrl, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException(
                "BillingRefundProviderWorker RefundEndpointUrl must be an absolute http/https URL.");
        }

        return uri;
    }

    private static bool IsUsableAbsoluteHttpUrl(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && !value.Contains('<', StringComparison.Ordinal)
            && !value.Contains('>', StringComparison.Ordinal)
            && !value.Contains("${", StringComparison.Ordinal)
            && !value.Contains('}', StringComparison.Ordinal)
            && Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
