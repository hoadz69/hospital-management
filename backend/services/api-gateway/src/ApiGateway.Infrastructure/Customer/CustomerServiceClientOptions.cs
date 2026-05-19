namespace ApiGateway.Infrastructure.Customer;

/// <summary>
/// Options cau hinh URL cua Customer Service de API Gateway forward request.
/// </summary>
public sealed class CustomerServiceClientOptions
{
    public const string SectionName = "Services:CustomerService";

    /// <summary>
    /// Base URL cua Customer Service.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Ten bien moi truong chua base URL, uu tien hon config file.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; set; } = "CUSTOMER_SERVICE_URL";
}
