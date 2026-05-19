using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Domains;
using ClinicSaaS.Contracts.Domains;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho public tenant resolver route tai API Gateway.
/// </summary>
public sealed class PublicTenantResolverGatewayEndpointTests
{
    [Fact]
    public async Task PublicTenantResolverRoute_ValidDomain_ForwardsToDomainServiceWithoutTenantHeader()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var domain = $"{tenantId:N}.clinicos.local";
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/public/tenants/resolve?domain={domain}");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-public-resolve");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<ResolveDomainResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.DomainClient.InvocationCount);
        Assert.Equal(domain, fixture.DomainClient.LastDomain);
        Assert.Equal("corr-public-resolve", fixture.DomainClient.LastCorrelationId);
    }

    [Fact]
    public async Task PublicTenantResolverRoute_MissingDomain_ReturnsBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();

        using var response = await fixture.Client.GetAsync("/api/public/tenants/resolve");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.DomainClient.InvocationCount);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var domainClient = new RecordingDomainServiceClient();
        builder.Services.AddSingleton(domainClient);
        builder.Services.AddSingleton<IDomainServiceClient>(provider =>
            provider.GetRequiredService<RecordingDomainServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.MapPhase5PublicTenantResolverEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), domainClient);
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingDomainServiceClient DomainClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class RecordingDomainServiceClient : IDomainServiceClient
    {
        public int InvocationCount { get; private set; }

        public string? LastDomain { get; private set; }

        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> ResolveTenantAsync(
            string domainName,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastDomain = domainName;
            LastCorrelationId = correlationId;
            var tenantId = Guid.Parse(domainName.Split('.')[0]);
            var response = new ResolveDomainResponse(
                tenantId,
                domainName,
                domainName,
                "ResolvedStub",
                true);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(response)
            });
        }

        public Task<HttpResponseMessage> ListDomainsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");

        public Task<HttpResponseMessage> GetDomainAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");

        public Task<HttpResponseMessage> RegisterDomainAsync(Guid tenantId, HttpContent content, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");

        public Task<HttpResponseMessage> VerifyDomainAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");

        public Task<HttpResponseMessage> GetVerifyStatusAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");

        public Task<HttpResponseMessage> GetSslStatusAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");

        public Task<HttpResponseMessage> PublishAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke domain management.");
    }
}
