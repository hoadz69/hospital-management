namespace ApiGateway.Infrastructure.WebsiteCms;

/// <summary>
/// Options cau hinh base URL cua WebsiteCmsService cho typed HttpClient.
/// </summary>
public sealed class WebsiteCmsServiceClientOptions
{
    public const string SectionName = "Services:WebsiteCmsService";

    public string? BaseUrl { get; init; }

    public string? BaseUrlEnvironmentVariable { get; init; } = "CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL";
}
