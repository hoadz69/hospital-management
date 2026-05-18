using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Tenants;
using ApiGateway.Application.WebsiteCms;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Contracts.WebsiteCms;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Contract test cho metadata route Website CMS tenant-scoped tai API Gateway.
/// </summary>
public sealed class WebsiteCmsGatewayEndpointMetadataTests
{
    /// <summary>
    /// Xac nhan cac route Website CMS co tenant scope, ClinicAdmin role va permission doc/ghi dung.
    /// </summary>
    [Fact]
    public void MapPhase4ContractEndpoints_RegistersWebsiteCmsRoutesWithExpectedSecurityMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddSingleton<ITenantServiceClient, ThrowingTenantServiceClient>();
        builder.Services.AddSingleton<IWebsiteCmsServiceClient, ThrowingWebsiteCmsServiceClient>();
        var app = builder.Build();

        app.MapPhase4ContractEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route, string Permission)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/website/settings", PermissionCodes.WebsiteCmsRead),
            ("PUT", "/api/tenants/{tenantId:guid}/website/settings", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/sliders", PermissionCodes.WebsiteCmsRead),
            ("POST", "/api/tenants/{tenantId:guid}/website/sliders", PermissionCodes.WebsiteCmsWrite),
            ("PUT", "/api/tenants/{tenantId:guid}/website/sliders/{slideId:guid}", PermissionCodes.WebsiteCmsWrite),
            ("DELETE", "/api/tenants/{tenantId:guid}/website/sliders/{slideId:guid}", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/pages", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/pages/{pageKey}", PermissionCodes.WebsiteCmsRead),
            ("PUT", "/api/tenants/{tenantId:guid}/website/pages/{pageKey}", PermissionCodes.WebsiteCmsWrite),
            ("POST", "/api/tenants/{tenantId:guid}/website/publish", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history", PermissionCodes.WebsiteCmsRead)
        };

        foreach (var (method, route, permission) in expectedRoutes)
        {
            var endpoint = Assert.Single(
                endpoints,
                candidate => candidate.RoutePattern.RawText == route
                    && candidate.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true);
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var permissionMetadata = endpoint.Metadata.GetMetadata<RequiredPermissionMetadata>();
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();

            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.ClinicAdmin, roleMetadata.Roles);
            Assert.NotNull(permissionMetadata);
            Assert.Contains(permission, permissionMetadata.Permissions);
            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Tenant, scopeMetadata.Scope);
        }
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_MissingTenantHeader_ReturnsBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/website/settings");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_ValidTenantHeader_ForwardsToWebsiteCmsService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-http");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<WebsiteSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.WebsiteCmsClient.InvocationCount);
        Assert.Equal(tenantId, fixture.WebsiteCmsClient.LastTenantId);
        Assert.Equal("corr-http", fixture.WebsiteCmsClient.LastCorrelationId);
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var websiteCmsClient = new RecordingWebsiteCmsServiceClient();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<ITenantServiceClient, ThrowingTenantServiceClient>();
        builder.Services.AddSingleton(websiteCmsClient);
        builder.Services.AddSingleton<IWebsiteCmsServiceClient>(provider =>
            provider.GetRequiredService<RecordingWebsiteCmsServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapPhase4ContractEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), websiteCmsClient);
    }

    private sealed class ThrowingTenantServiceClient : ITenantServiceClient
    {
        public Task<HttpResponseMessage> CreateTenantAsync(
            CreateTenantRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListTenantsAsync(
            string? status,
            string? search,
            int? limit,
            int? offset,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> GetTenantByIdAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> UpdateTenantStatusAsync(
            Guid tenantId,
            UpdateTenantStatusRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListTenantDomainDnsSslStatesAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> RetryTenantDomainDnsAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> GetTenantDomainSslStatusAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerPlansAsync(string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerModulesAsync(string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerTenantPlanAssignmentsAsync(
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> BulkChangeOwnerTenantPlansAsync(
            BulkChangeTenantPlanRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");
    }

    private sealed class ThrowingWebsiteCmsServiceClient : IWebsiteCmsServiceClient
    {
        public Task<HttpResponseMessage> GetWebsiteSettingsAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> CreateSliderAsync(
            Guid tenantId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UpdateSliderAsync(
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> DeleteSliderAsync(
            Guid tenantId,
            Guid slideId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> GetPageAsync(
            Guid tenantId,
            string pageKey,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UpsertPageAsync(
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");
    }

    private sealed class RecordingWebsiteCmsServiceClient : IWebsiteCmsServiceClient
    {
        public int InvocationCount { get; private set; }

        public Guid? LastTenantId { get; private set; }

        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> GetWebsiteSettingsAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            LastCorrelationId = correlationId;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new WebsiteSettingsResponse(
                    tenantId,
                    "default",
                    null,
                    null,
                    new Dictionary<string, string>(),
                    new WebsiteContactInfo(null, null, null, null),
                    new Dictionary<string, string>(),
                    new WebsiteSeoMeta("Clinic", "Clinic website", []),
                    null,
                    DateTimeOffset.UtcNow))
            });
        }

        public Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> CreateSliderAsync(
            Guid tenantId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> UpdateSliderAsync(
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> DeleteSliderAsync(
            Guid tenantId,
            Guid slideId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> GetPageAsync(
            Guid tenantId,
            string pageKey,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> UpsertPageAsync(
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingWebsiteCmsServiceClient WebsiteCmsClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
