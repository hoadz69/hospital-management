using System.Net;
using System.Text;
using ClinicSaaS.Contracts.Domains;
using DomainService.Infrastructure.TenantService;
using Xunit;

namespace DomainService.Tests;

/// <summary>
/// Unit test cho HTTP client Domain Service khi uy quyen domain registry sang Tenant Service.
/// </summary>
public sealed class TenantDomainResolverClientTests
{
    /// <summary>
    /// Xac nhan duplicate domain tu Tenant Service duoc map thanh conflict thay vi upstream unavailable.
    /// </summary>
    [Fact]
    public async Task RegisterDomainAsync_TenantServiceConflict_ReturnsDomainConflict()
    {
        var tenantId = Guid.NewGuid();
        var client = new TenantDomainResolverClient(new HttpClient(new StubHttpHandler(
            new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = JsonContent("""
                {
                  "title": "Domain conflict",
                  "detail": "Domain name is already registered.",
                  "status": 409
                }
                """)
            }))
        {
            BaseAddress = new Uri("https://tenant-service.test")
        });

        var result = await client.RegisterDomainAsync(
            tenantId,
            new RegisterDomainRequest("taken.clinicos.local", "CustomDomain", true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.conflict", result.Error.Code);
        Assert.Contains("domainName", result.Error.Details!.Keys);
    }

    private static StringContent JsonContent(string json)
        => new(json, Encoding.UTF8, "application/problem+json");

    private sealed class StubHttpHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;

        public StubHttpHandler(HttpResponseMessage response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_response);
        }
    }
}
