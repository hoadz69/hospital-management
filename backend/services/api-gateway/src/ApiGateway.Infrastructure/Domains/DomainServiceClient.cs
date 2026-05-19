using ApiGateway.Application.Domains;

namespace ApiGateway.Infrastructure.Domains;

/// <summary>
/// HTTP client implementation de API Gateway forward public resolver sang Domain Service.
/// </summary>
public sealed class DomainServiceClient(HttpClient httpClient) : IDomainServiceClient
{
    private const string CorrelationIdHeaderName = "X-Correlation-Id";

    public Task<HttpResponseMessage> ResolveTenantAsync(
        string domainName,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var path = $"/api/public/tenants/resolve?domain={Uri.EscapeDataString(domainName)}";
        return SendAsync(HttpMethod.Get, path, null, correlationId, cancellationToken);
    }

    public Task<HttpResponseMessage> ListDomainsAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains", null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetDomainAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}", null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> RegisterDomainAsync(
        Guid tenantId,
        HttpContent content,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/domains", content, correlationId, cancellationToken);

    public Task<HttpResponseMessage> VerifyDomainAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/domains/{domainId}/verify", null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetVerifyStatusAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}/verify-status", null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetSslStatusAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}/ssl-status", null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> PublishAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/publish", null, correlationId, cancellationToken);

    private Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        HttpContent? content,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(method, path)
        {
            Content = content
        };

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            message.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
        }

        return httpClient.SendAsync(message, cancellationToken);
    }
}
