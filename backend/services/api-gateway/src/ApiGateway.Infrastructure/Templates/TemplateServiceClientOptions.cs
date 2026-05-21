namespace ApiGateway.Infrastructure.Templates;

/// <summary>
/// Options cấu hình base URL của Template Service cho typed HttpClient.
/// </summary>
public sealed class TemplateServiceClientOptions
{
    public const string SectionName = "Services:TemplateService";

    public string? BaseUrl { get; init; }

    public string? BaseUrlEnvironmentVariable { get; init; } = "TEMPLATE_SERVICE_URL";
}
