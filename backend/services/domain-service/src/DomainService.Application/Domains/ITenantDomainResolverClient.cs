using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;

namespace DomainService.Application.Domains;

/// <summary>
/// Port HTTP/Application de Domain Service resolve domain qua Tenant Service, khong doc truc tiep database cua service khac.
/// </summary>
public interface ITenantDomainResolverClient
{
    /// <summary>
    /// Goi Tenant Service de resolve public domain sang tenant.
    /// </summary>
    /// <param name="domainName">Domain hoac host public can resolve.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>Ket qua resolve domain hoac loi contract duoc map tu Tenant Service.</returns>
    Task<Result<ResolveDomainResponse>> ResolveDomainAsync(
        string domainName,
        CancellationToken cancellationToken);
}
