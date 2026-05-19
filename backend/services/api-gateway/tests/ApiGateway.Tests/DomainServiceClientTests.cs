using System.Net;
using System.Net.Http.Json;
using ApiGateway.Infrastructure.Domains;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Unit test cho HTTP client forward Domain Service tu API Gateway.
/// </summary>
public sealed class DomainServiceClientTests
{
    [Fact]
    public async Task RegisterDomainAsync_ForwardsTenantContextAndClinicRole()
    {
        var tenantId = Guid.NewGuid();
        var handler = new CapturingHandler();
        var client = CreateClient(handler);
        var content = JsonContent.Create(new RegisterDomainRequest(
            "demo.clinicos.local",
            "CustomDomain",
            true));

        using var response = await client.RegisterDomainAsync(
            tenantId,
            content,
            "corr-domain",
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal($"/api/tenants/{tenantId}/domains", handler.Request.RequestUri!.PathAndQuery);
        Assert.Equal(tenantId.ToString(), handler.Request.Headers.GetValues("X-Tenant-Id").Single());
        Assert.Equal(RoleNames.ClinicAdmin, handler.Request.Headers.GetValues("X-Clinic-Role").Single());
        Assert.Equal("corr-domain", handler.Request.Headers.GetValues("X-Correlation-Id").Single());
    }

    private static DomainServiceClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://domain-service")
        };

        return new DomainServiceClient(httpClient);
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { ok = true })
            });
        }
    }
}
