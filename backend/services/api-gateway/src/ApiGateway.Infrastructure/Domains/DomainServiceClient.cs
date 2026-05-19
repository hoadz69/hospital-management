using ApiGateway.Application.Domains;
using ClinicSaaS.Contracts.Authorization;

namespace ApiGateway.Infrastructure.Domains;

/// <summary>
/// HTTP client implementation de API Gateway forward public resolver sang Domain Service.
/// </summary>
public sealed class DomainServiceClient(HttpClient httpClient) : IDomainServiceClient
{
    private const string CorrelationIdHeaderName = "X-Correlation-Id";
    private const string TenantHeaderName = "X-Tenant-Id";
    private const string ClinicRoleHeaderName = "X-Clinic-Role";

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
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains", tenantId, null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetDomainAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}", tenantId, null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> RegisterDomainAsync(
        Guid tenantId,
        HttpContent content,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/domains", tenantId, content, correlationId, cancellationToken);

    public Task<HttpResponseMessage> VerifyDomainAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/domains/{domainId}/verify", tenantId, null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetVerifyStatusAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}/verify-status", tenantId, null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetSslStatusAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}/ssl-status", tenantId, null, correlationId, cancellationToken);

    public Task<HttpResponseMessage> PublishAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/publish", tenantId, null, correlationId, cancellationToken);

    private Task<HttpResponseMessage> SendTenantScopedAsync(
        HttpMethod method,
        string path,
        Guid tenantId,
        HttpContent? content,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = CreateMessage(method, path, content, correlationId);
        message.Headers.TryAddWithoutValidation(TenantHeaderName, tenantId.ToString());
        message.Headers.TryAddWithoutValidation(ClinicRoleHeaderName, RoleNames.ClinicAdmin);

        return httpClient.SendAsync(message, cancellationToken);
    }

    private Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        HttpContent? content,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = CreateMessage(method, path, content, correlationId);

        return httpClient.SendAsync(message, cancellationToken);
    }

    private static HttpRequestMessage CreateMessage(
        HttpMethod method,
        string path,
        HttpContent? content,
        string? correlationId)
    {
        var message = new HttpRequestMessage(method, path)
        {
            Content = content
        };
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            message.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
        }

        return message;
    }
}
