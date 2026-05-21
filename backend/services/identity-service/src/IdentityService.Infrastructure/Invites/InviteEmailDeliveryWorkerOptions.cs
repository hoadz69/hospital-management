namespace IdentityService.Infrastructure.Invites;

/// <summary>
/// Cấu hình worker gửi email invite Clinic Admin và provider SMTP tương ứng.
/// </summary>
public sealed class InviteEmailDeliveryWorkerOptions
{
    /// <summary>
    /// Tên section cấu hình worker trong appsettings/env.
    /// </summary>
    public const string SectionName = "InviteEmailDeliveryWorker";

    /// <summary>
    /// Cho phép worker chạy vòng polling khi SMTP/provider và setup URL đã sẵn sàng.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Thời gian chờ giữa hai lần poll khi không claim được message.
    /// </summary>
    public TimeSpan PollDelay { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Thời gian lease tối đa cho outbox processing trước khi được claim lại.
    /// </summary>
    public TimeSpan ProcessingLease { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Thời gian sống của token đặt mật khẩu cấp ngay trước khi gửi email.
    /// </summary>
    public TimeSpan PasswordSetupTokenTtl { get; init; } = TimeSpan.FromDays(7);

    /// <summary>
    /// URL trang đặt mật khẩu, worker sẽ append tokenId và token vào query string.
    /// </summary>
    public string? PasswordSetupBaseUrl { get; init; } = "http://localhost:5173/password-setup";

    /// <summary>
    /// Host SMTP dùng để gửi email invite khi worker được bật.
    /// </summary>
    public string? SmtpHost { get; init; }

    /// <summary>
    /// Port SMTP dùng để gửi email invite.
    /// </summary>
    public int SmtpPort { get; init; } = 25;

    /// <summary>
    /// Bật TLS/SSL cho kết nối SMTP nếu provider yêu cầu.
    /// </summary>
    public bool SmtpUseSsl { get; init; }

    /// <summary>
    /// Email From dùng cho invite.
    /// </summary>
    public string? SmtpFromEmail { get; init; }

    /// <summary>
    /// Tên hiển thị From dùng cho invite.
    /// </summary>
    public string? SmtpFromName { get; init; } = "Clinic SaaS";

    /// <summary>
    /// Username SMTP nếu provider yêu cầu authentication.
    /// </summary>
    public string? SmtpUsername { get; init; }

    /// <summary>
    /// Biến môi trường chứa password SMTP; không đọc password trực tiếp từ appsettings repo.
    /// </summary>
    public string? SmtpPasswordEnvironmentVariable { get; init; } = "CLINICSAAS_IDENTITY_INVITE_SMTP_PASSWORD";

    /// <summary>
    /// Resolve và validate URL setup link trước khi gửi email.
    /// </summary>
    /// <returns>Base URL absolute hợp lệ.</returns>
    public Uri ResolvePasswordSetupBaseUrl()
    {
        if (string.IsNullOrWhiteSpace(PasswordSetupBaseUrl)
            || PasswordSetupBaseUrl.Contains('<', StringComparison.Ordinal)
            || PasswordSetupBaseUrl.Contains('>', StringComparison.Ordinal)
            || PasswordSetupBaseUrl.Contains("${", StringComparison.Ordinal)
            || PasswordSetupBaseUrl.Contains('}', StringComparison.Ordinal)
            || !Uri.TryCreate(PasswordSetupBaseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "InviteEmailDeliveryWorker PasswordSetupBaseUrl must be an absolute http/https URL.");
        }

        return uri;
    }

    /// <summary>
    /// Kiểm tra URL setup link chỉ khi worker được bật để startup fail-fast trước khi claim outbox.
    /// </summary>
    /// <returns>True nếu worker tắt hoặc setup URL absolute http/https hợp lệ.</returns>
    public bool HasValidPasswordSetupBaseUrl()
    {
        if (!Enabled)
        {
            return true;
        }

        try
        {
            _ = ResolvePasswordSetupBaseUrl();
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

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
}
