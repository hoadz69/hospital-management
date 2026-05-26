namespace ApiGateway.Infrastructure.Reports;

/// <summary>
/// Cấu hình base URL cho Report Service khi API Gateway forward report routes.
/// </summary>
public sealed class ReportServiceClientOptions
{
    /// <summary>
    /// Section cấu hình trong appsettings.
    /// </summary>
    public const string SectionName = "Services:ReportService";

    /// <summary>
    /// Base URL cấu hình trực tiếp nếu không dùng biến môi trường.
    /// </summary>
    public string? BaseUrl { get; init; }

    /// <summary>
    /// Tên biến môi trường chứa base URL Report Service.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; init; } = "REPORT_SERVICE_URL";
}
