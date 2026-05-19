namespace ApiGateway.Application.Domains;

/// <summary>
/// Port HTTP client de API Gateway forward public domain resolver sang Domain Service.
/// </summary>
public interface IDomainServiceClient
{
    /// <summary>
    /// Forward request resolve domain/subdomain public sang Domain Service.
    /// </summary>
    /// <param name="domainName">Domain hoac host public can resolve.</param>
    /// <param name="correlationId">Correlation id can propagate sang Domain Service neu co.</param>
    /// <param name="cancellationToken">Token huy request forwarding.</param>
    /// <returns>HTTP response goc tu Domain Service.</returns>
    Task<HttpResponseMessage> ResolveTenantAsync(
        string domainName,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<HttpResponseMessage> ListDomainsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> GetDomainAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> RegisterDomainAsync(
        Guid tenantId,
        HttpContent content,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<HttpResponseMessage> VerifyDomainAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> GetVerifyStatusAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> GetSslStatusAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> PublishAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);
}
