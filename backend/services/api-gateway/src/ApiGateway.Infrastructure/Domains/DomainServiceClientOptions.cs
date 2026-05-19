namespace ApiGateway.Infrastructure.Domains;

/// <summary>
/// Options cau hinh base URL cua Domain Service cho typed HttpClient.
/// </summary>
public sealed class DomainServiceClientOptions
{
    public const string SectionName = "Services:DomainService";

    public string? BaseUrl { get; init; }

    public string? BaseUrlEnvironmentVariable { get; init; } = "DOMAIN_SERVICE_URL";
}
