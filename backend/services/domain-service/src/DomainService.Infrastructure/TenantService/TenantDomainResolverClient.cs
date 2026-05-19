using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Domains;
using DomainService.Application.Domains;
using Microsoft.AspNetCore.Mvc;

namespace DomainService.Infrastructure.TenantService;

/// <summary>
/// HTTP client de Domain Service hoi Tenant Service ve domain registry dang duoc Tenant Service so huu.
/// </summary>
public sealed class TenantDomainResolverClient(HttpClient httpClient) : ITenantDomainResolverClient, ITenantDomainManagementClient
{
    /// <inheritdoc />
    public async Task<Result<ResolveDomainResponse>> ResolveDomainAsync(
        string domainName,
        CancellationToken cancellationToken)
    {
        var path = $"/api/internal/domains/resolve?domain={Uri.EscapeDataString(domainName)}";
        using var response = await httpClient.GetAsync(path, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadFromJsonAsync<ResolveDomainResponse>(cancellationToken);
            return body is null
                ? Result<ResolveDomainResponse>.Failure(DomainContractErrors.UpstreamUnavailable)
                : Result<ResolveDomainResponse>.Success(body);
        }

        return Result<ResolveDomainResponse>.Failure(await ToErrorAsync(response, cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<DomainListResponse>> ListDomainsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/api/internal/tenants/{tenantId}/domains", cancellationToken);
        return await ReadResultAsync<DomainListResponse>(response, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<DomainResponse>> GetDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(
            $"/api/internal/tenants/{tenantId}/domains/{domainId}",
            cancellationToken);
        return await ReadResultAsync<DomainResponse>(response, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<DomainResponse>> RegisterDomainAsync(
        Guid tenantId,
        RegisterDomainRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            $"/api/internal/tenants/{tenantId}/domains",
            request,
            cancellationToken);
        return await ReadResultAsync<DomainResponse>(response, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<DomainVerificationResponse>> VerifyDomainAsync(
        Guid tenantId,
        Guid domainId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsync(
            $"/api/internal/tenants/{tenantId}/domains/{domainId}/verify",
            null,
            cancellationToken);
        return await ReadResultAsync<DomainVerificationResponse>(response, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<DomainPublishResponse>> PublishAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsync(
            $"/api/internal/tenants/{tenantId}/publish",
            null,
            cancellationToken);
        return await ReadResultAsync<DomainPublishResponse>(response, cancellationToken);
    }

    private static async Task<Result<T>> ReadResultAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            return body is null
                ? Result<T>.Failure(DomainContractErrors.UpstreamUnavailable)
                : Result<T>.Success(body);
        }

        return Result<T>.Failure(await ToErrorAsync(response, cancellationToken));
    }

    private static async Task<Error> ToErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken);
        var message = string.IsNullOrWhiteSpace(problem?.Detail)
            ? problem?.Title ?? "Tenant Service domain resolver failed."
            : problem.Detail;

        return response.StatusCode switch
        {
            HttpStatusCode.BadRequest => DomainContractErrors.Validation("domain", message),
            HttpStatusCode.Conflict => DomainContractErrors.Conflict("domainName", message),
            HttpStatusCode.Forbidden => DomainContractErrors.Forbidden(message),
            HttpStatusCode.NotFound => DomainContractErrors.NotFound,
            _ => DomainContractErrors.UpstreamUnavailable
        };
    }
}
