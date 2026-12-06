using System.Net;
using System.Net.Http.Json;
using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Domains;
using ApiGateway.Application.Tenants;
using ApiGateway.Application.WebsiteCms;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Contracts.WebsiteCms;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Test HTTP boundary cho Domain management route tai API Gateway.
/// </summary>
public sealed class DomainManagementGatewayEndpointTests
{
    [Fact]
    public async Task GetDomainRoute_ValidTenantHeader_ForwardsToDomainService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/domains/{domainId}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-domain-get");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<DomainResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(domainId, body.Id);
        Assert.Equal(1, fixture.DomainClient.InvocationCount);
        Assert.Equal($"/api/tenants/{tenantId}/domains/{domainId}", fixture.DomainClient.LastPath);
        Assert.Equal("corr-domain-get", fixture.DomainClient.LastCorrelationId);
    }

    [Fact]
    public async Task ListDomainsRoute_ValidClinicTenantHeader_ForwardsDnsSslStateToTenantService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/domains");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-domain-list");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<DomainDnsSslListResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var item = Assert.Single(body.Items);
        Assert.Equal("persisted.clinicos.local", item.DomainName);
        Assert.Equal(1, fixture.TenantClient.InvocationCount);
        Assert.Equal($"/api/tenants/{tenantId}/domains", fixture.TenantClient.LastPath);
        Assert.Equal("corr-domain-list", fixture.TenantClient.LastCorrelationId);
    }

    [Fact]
    public async Task RequestSslRoute_ValidTenantHeader_ForwardsToTenantService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/domains/{domainId}/ssl-request");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-ssl-request");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<DomainDnsSslStateResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("pending", body.SslStatus);
        Assert.Equal(1, fixture.TenantClient.InvocationCount);
        Assert.Equal($"/api/tenants/{tenantId}/domains/{domainId}/ssl-request", fixture.TenantClient.LastPath);
        Assert.Equal("corr-ssl-request", fixture.TenantClient.LastCorrelationId);
    }

    [Fact]
    public async Task RequestSslRoute_WrongClinicRole_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        var domainId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/domains/{domainId}/ssl-request");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", "receptionist");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.TenantClient.InvocationCount);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var domainClient = new RecordingDomainServiceClient();
        var tenantClient = new RecordingTenantServiceClient();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<IWebsiteCmsServiceClient, ThrowingWebsiteCmsServiceClient>();
        builder.Services.AddSingleton(domainClient);
        builder.Services.AddSingleton(tenantClient);
        builder.Services.AddSingleton<ITenantServiceClient>(provider =>
            provider.GetRequiredService<RecordingTenantServiceClient>());
        builder.Services.AddSingleton<IDomainServiceClient>(provider =>
            provider.GetRequiredService<RecordingDomainServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapPhase4ContractEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), domainClient, tenantClient);
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingDomainServiceClient DomainClient,
        RecordingTenantServiceClient TenantClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class RecordingTenantServiceClient : ITenantServiceClient
    {
        public int InvocationCount { get; private set; }

        public string? LastPath { get; private set; }

        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> CreateTenantAsync(CreateTenantRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListTenantsAsync(string? status, string? search, int? limit, int? offset, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTenantByIdAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetPublicTenantStatusAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpdateTenantStatusAsync(Guid tenantId, UpdateTenantStatusRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListTenantDomainDnsSslStatesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPath = $"/api/tenants/{tenantId}/domains";
            LastCorrelationId = correlationId;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new DomainDnsSslListResponse([
                    new DomainDnsSslStateResponse(
                        Guid.NewGuid(),
                        "persisted.clinicos.local",
                        "verified",
                        [],
                        DateTimeOffset.UtcNow,
                        0,
                        null,
                        true,
                        "issued",
                        "acme-staging",
                        DateTimeOffset.UtcNow.AddDays(30),
                        "Domain is active.")
                ]))
            });
        }
        public Task<HttpResponseMessage> RetryTenantDomainDnsAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTenantDomainSslStatusAsync(Guid tenantId, Guid domainId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> RequestTenantDomainSslIssuanceAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPath = $"/api/tenants/{tenantId}/domains/{domainId}/ssl-request";
            LastCorrelationId = correlationId;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new DomainDnsSslStateResponse(
                    domainId,
                    "persisted.clinicos.local",
                    "verified",
                    [],
                    DateTimeOffset.UtcNow,
                    0,
                    null,
                    true,
                    "pending",
                    null,
                    null,
                    "SSL issuance queued after DNS verification."))
            });
        }

        public Task<HttpResponseMessage> ListOwnerPlansAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListOwnerModulesAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListOwnerTenantPlanAssignmentsAsync(string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> BulkChangeOwnerTenantPlansAsync(BulkChangeTenantPlanRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListOwnerAuditLogsAsync(string? severity, string? action, string? tenant, string? search, int? limit, int? offset, string? ownerRole, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetOwnerPlatformSettingsAsync(string? ownerRole, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpdateOwnerPlatformSettingsAsync(UpdateOwnerPlatformSettingsRequest request, string? ownerRole, string? ownerActor, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetTenantSystemSettingsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpdateTenantSystemSettingsAsync(Guid tenantId, UpsertTenantSystemSettingsRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class ThrowingWebsiteCmsServiceClient : IWebsiteCmsServiceClient
    {
        public Task<HttpResponseMessage> GetWebsiteSettingsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(Guid tenantId, UpsertWebsiteSettingsRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UploadLogoAsync(Guid tenantId, HttpContent content, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> CreateSliderAsync(Guid tenantId, UpsertSliderRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpdateSliderAsync(Guid tenantId, Guid slideId, UpsertSliderRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> DeleteSliderAsync(Guid tenantId, Guid slideId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetPageAsync(Guid tenantId, string pageKey, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> UpsertPageAsync(Guid tenantId, string pageKey, UpsertWebsitePageRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> RecordPublishHistoryExportAsync(Guid tenantId, WebsitePublishHistoryExportRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListPublishHistoryExportsAsync(Guid tenantId, int? limit, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> GetPublishDiffAsync(Guid tenantId, string version, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> RequestPublishRollbackAsync(Guid tenantId, string version, WebsitePublishRollbackRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> ListPublishRollbackRequestsAsync(Guid tenantId, int? limit, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HttpResponseMessage> RestorePublishSnapshotAsync(Guid tenantId, string version, WebsitePublishRestoreRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
    private sealed class RecordingDomainServiceClient : IDomainServiceClient
    {
        public int InvocationCount { get; private set; }

        public string? LastPath { get; private set; }

        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> ResolveTenantAsync(
            string domainName,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke public resolver.");

        public Task<HttpResponseMessage> ListDomainsAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke list domains.");

        public Task<HttpResponseMessage> GetDomainAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastPath = $"/api/tenants/{tenantId}/domains/{domainId}";
            LastCorrelationId = correlationId;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new DomainResponse(
                    domainId,
                    tenantId,
                    "persisted.clinicos.local",
                    "persisted.clinicos.local",
                    "Custom",
                    "Pending",
                    true,
                    "pending",
                    "cname.clinicos.local",
                    null,
                    DateTimeOffset.UtcNow,
                    null))
            });
        }

        public Task<HttpResponseMessage> RegisterDomainAsync(
            Guid tenantId,
            HttpContent content,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke register domain.");

        public Task<HttpResponseMessage> VerifyDomainAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke verify domain.");

        public Task<HttpResponseMessage> GetVerifyStatusAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke verify status.");

        public Task<HttpResponseMessage> GetSslStatusAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke ssl status.");

        public Task<HttpResponseMessage> PublishAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("This test does not invoke publish.");
    }
}
