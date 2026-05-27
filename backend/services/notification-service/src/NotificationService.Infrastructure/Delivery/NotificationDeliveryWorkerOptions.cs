namespace NotificationService.Infrastructure.Delivery;

/// <summary>
/// Cấu hình hosted worker xử lý notification delivery outbox.
/// </summary>
public sealed class NotificationDeliveryWorkerOptions
{
    /// <summary>
    /// Provider tắt hoàn toàn; worker không được bật với provider này.
    /// </summary>
    public const string DisabledProvider = "Disabled";

    /// <summary>
    /// Provider SMTP cho delivery channel email.
    /// </summary>
    public const string SmtpProvider = "Smtp";

    /// <summary>
    /// Provider HTTP nội bộ/đối tác cho delivery channel sms.
    /// </summary>
    public const string SmsHttpProvider = "SmsHttpApi";

    /// <summary>
    /// Provider HTTP nội bộ/đối tác cho delivery channel zalo-oa.
    /// </summary>
    public const string ZaloHttpProvider = "ZaloHttpApi";

    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "NotificationDeliveryWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi email provider thật đã được cấu hình; in-app dùng local materialization.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Provider thật dùng khi worker được bật. Giá trị mặc định giữ worker ở chế độ an toàn.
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
    /// Host SMTP dùng để gửi notification email khi provider là Smtp.
    /// </summary>
    public string? SmtpHost { get; init; }

    /// <summary>
    /// Port SMTP dùng cho notification email.
    /// </summary>
    public int SmtpPort { get; init; } = 25;

    /// <summary>
    /// Bật TLS/SSL cho SMTP nếu provider yêu cầu.
    /// </summary>
    public bool SmtpUseSsl { get; init; }

    /// <summary>
    /// Email From dùng cho notification email.
    /// </summary>
    public string? SmtpFromEmail { get; init; }

    /// <summary>
    /// Tên hiển thị From dùng cho notification email.
    /// </summary>
    public string? SmtpFromName { get; init; } = "Clinic SaaS";

    /// <summary>
    /// Username SMTP nếu provider yêu cầu authentication.
    /// </summary>
    public string? SmtpUsername { get; init; }

    /// <summary>
    /// Biến môi trường chứa SMTP password; không ghi password trực tiếp trong repo/appsettings.
    /// </summary>
    public string? SmtpPasswordEnvironmentVariable { get; init; } = "CLINICSAAS_NOTIFICATION_DELIVERY_SMTP_PASSWORD";

    /// <summary>
    /// Endpoint tuyệt đối của SMS provider khi provider là SmsHttpApi.
    /// </summary>
    public string? SmsEndpointUrl { get; init; }

    /// <summary>
    /// Endpoint tuyệt đối của Zalo OA provider khi provider là ZaloHttpApi.
    /// </summary>
    public string? ZaloEndpointUrl { get; init; }

    /// <summary>
    /// Timeout cho lời gọi HTTP SMS/Zalo provider.
    /// </summary>
    public TimeSpan ProviderTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Header chứa API key gửi tới SMS/Zalo provider nếu provider yêu cầu.
    /// </summary>
    public string? ApiKeyHeaderName { get; init; } = "X-Api-Key";

    /// <summary>
    /// Biến môi trường chứa API key SMS provider; không ghi key trực tiếp trong repo/appsettings.
    /// </summary>
    public string? SmsApiKeyEnvironmentVariable { get; init; } = "CLINICSAAS_NOTIFICATION_DELIVERY_SMS_API_KEY";

    /// <summary>
    /// Biến môi trường chứa API key Zalo provider; không ghi key trực tiếp trong repo/appsettings.
    /// </summary>
    public string? ZaloApiKeyEnvironmentVariable { get; init; } = "CLINICSAAS_NOTIFICATION_DELIVERY_ZALO_API_KEY";

    /// <summary>
    /// Kiểm tra worker chỉ có thể bật khi provider thật đã được cấu hình.
    /// </summary>
    /// <returns>True nếu worker đang tắt hoặc provider đã sẵn sàng cho runtime.</returns>
    public bool HasValidProviderConfiguration()
    {
        if (!Enabled)
        {
            return true;
        }

        return (IsSmtpProvider && HasValidSmtpConfiguration())
            || (IsSmsHttpProvider && HasUsableSmsHttpConfiguration())
            || (IsZaloHttpProvider && HasUsableZaloHttpConfiguration());
    }

    /// <summary>
    /// Kiểm tra provider hiện tại có phải SMTP không.
    /// </summary>
    public bool IsSmtpProvider =>
        string.Equals(Provider, SmtpProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Kiểm tra provider hiện tại có phải SMS HTTP API không.
    /// </summary>
    public bool IsSmsHttpProvider =>
        string.Equals(Provider, SmsHttpProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Kiểm tra provider hiện tại có phải Zalo OA HTTP API không.
    /// </summary>
    public bool IsZaloHttpProvider =>
        string.Equals(Provider, ZaloHttpProvider, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Kiểm tra provider hiện tại có phải một HTTP notification API không.
    /// </summary>
    public bool IsHttpNotificationProvider => IsSmsHttpProvider || IsZaloHttpProvider;

    /// <summary>
    /// Kiểm tra cấu hình SMTP tối thiểu khi worker được bật.
    /// </summary>
    /// <returns>True nếu worker tắt hoặc SMTP host/from/port hợp lệ.</returns>
    public bool HasValidSmtpConfiguration()
    {
        if (!Enabled)
        {
            return true;
        }

        return IsSmtpProvider && HasUsableSmtpConfiguration();
    }

    /// <summary>
    /// Kiểm tra SMTP host/from/port độc lập với trạng thái bật worker để provider không dùng cấu hình rỗng.
    /// </summary>
    public bool HasUsableSmtpConfiguration()
    {
        return !string.IsNullOrWhiteSpace(SmtpHost)
            && !SmtpHost.Contains('<', StringComparison.Ordinal)
            && !SmtpHost.Contains('>', StringComparison.Ordinal)
            && !SmtpHost.Contains("${", StringComparison.Ordinal)
            && !SmtpHost.Contains('}', StringComparison.Ordinal)
            && SmtpPort > 0
            && SmtpPort <= 65535
            && !string.IsNullOrWhiteSpace(SmtpFromEmail)
            && SmtpFromEmail.Contains('@', StringComparison.Ordinal);
    }

    /// <summary>
    /// Kiểm tra cấu hình SMS HTTP provider tối thiểu độc lập với trạng thái bật worker.
    /// </summary>
    public bool HasUsableSmsHttpConfiguration()
    {
        return IsSmsHttpProvider
            && ProviderTimeout > TimeSpan.Zero
            && IsUsableAbsoluteHttpUrl(SmsEndpointUrl)
            && IsUsableHeaderName(ApiKeyHeaderName);
    }

    /// <summary>
    /// Kiểm tra cấu hình Zalo HTTP provider tối thiểu độc lập với trạng thái bật worker.
    /// </summary>
    public bool HasUsableZaloHttpConfiguration()
    {
        return IsZaloHttpProvider
            && ProviderTimeout > TimeSpan.Zero
            && IsUsableAbsoluteHttpUrl(ZaloEndpointUrl)
            && IsUsableHeaderName(ApiKeyHeaderName);
    }

    /// <summary>
    /// Resolve endpoint HTTP provider theo provider đã chọn.
    /// </summary>
    /// <returns>Endpoint tuyệt đối của SMS hoặc Zalo provider.</returns>
    public Uri ResolveHttpProviderEndpoint()
    {
        var endpointUrl = IsSmsHttpProvider ? SmsEndpointUrl : ZaloEndpointUrl;
        if (!IsUsableAbsoluteHttpUrl(endpointUrl)
            || !Uri.TryCreate(endpointUrl, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException(
                "NotificationDeliveryWorker HTTP provider endpoint must be an absolute http/https URL.");
        }

        return uri;
    }

    private static bool IsUsableHeaderName(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && !value.Contains('<', StringComparison.Ordinal)
            && !value.Contains('>', StringComparison.Ordinal)
            && !value.Contains("${", StringComparison.Ordinal)
            && !value.Contains('}', StringComparison.Ordinal);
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
