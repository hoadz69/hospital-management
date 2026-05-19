namespace DomainService.Infrastructure.TenantService;

/// <summary>
/// Cau hinh base URL de Domain Service goi Tenant Service cho public domain resolver.
/// </summary>
public sealed class TenantDomainResolverClientOptions
{
    /// <summary>
    /// Ten section cau hinh trong appsettings.
    /// </summary>
    public const string SectionName = "Services:TenantService";

    /// <summary>
    /// Base URL cau hinh truc tiep neu khong dung bien moi truong.
    /// </summary>
    public string? BaseUrl { get; init; }

    /// <summary>
    /// Bien moi truong uu tien chua Tenant Service base URL.
    /// </summary>
    public string? BaseUrlEnvironmentVariable { get; init; } = "CLINICSAAS_TENANT_SERVICE_BASE_URL";
}
