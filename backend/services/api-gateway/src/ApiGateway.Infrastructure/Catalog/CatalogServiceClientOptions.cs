namespace ApiGateway.Infrastructure.Catalog;

/// <summary>
/// Options cau hinh URL cua Catalog Service de API Gateway forward request.
/// </summary>
public sealed class CatalogServiceClientOptions
{
    public const string SectionName = "Services:CatalogService";

    /// <summary>
    /// Base URL cua Catalog Service (vd: http://localhost:5030).
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Ten bien moi truong chua base URL, uu tien hon config file.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; set; } = "CATALOG_SERVICE_URL";
}
