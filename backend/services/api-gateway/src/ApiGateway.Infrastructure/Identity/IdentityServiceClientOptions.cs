namespace ApiGateway.Infrastructure.Identity;

/// <summary>
/// Options cau hinh URL cua Identity Service de API Gateway forward request.
/// </summary>
public sealed class IdentityServiceClientOptions
{
    public const string SectionName = "Services:IdentityService";

    /// <summary>
    /// Base URL cua Identity Service.
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Ten bien moi truong chua base URL, uu tien hon config file.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; set; } = "IDENTITY_SERVICE_URL";
}
