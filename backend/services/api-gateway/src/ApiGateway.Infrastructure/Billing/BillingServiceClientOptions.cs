namespace ApiGateway.Infrastructure.Billing;

/// <summary>
/// Options cau hinh URL cua Billing Service de API Gateway forward request.
/// </summary>
public sealed class BillingServiceClientOptions
{
    public const string SectionName = "Services:BillingService";

    /// <summary>
    /// Base URL cua Billing Service.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Ten bien moi truong chua base URL, uu tien hon config file.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; set; } = "BILLING_SERVICE_URL";
}
