namespace ApiGateway.Infrastructure.Notifications;

/// <summary>
/// Cấu hình base URL cho Notification Service client của API Gateway.
/// </summary>
public sealed class NotificationServiceClientOptions
{
    /// <summary>
    /// Tên section cấu hình trong appsettings.
    /// </summary>
    public const string SectionName = "Services:NotificationService";

    /// <summary>
    /// Base URL cấu hình trực tiếp trong appsettings.
    /// </summary>
    public string? BaseUrl { get; init; }

    /// <summary>
    /// Tên biến môi trường có thể override base URL.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; init; } = "NOTIFICATION_SERVICE_URL";
}
