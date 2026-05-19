using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.WebsiteCms;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using WebsiteCmsService.Api.Endpoints;
using WebsiteCmsService.Application.Website;
using Xunit;

namespace WebsiteCmsService.Tests;

/// <summary>
/// Contract test cho route Website CMS Service tai HTTP boundary.
/// </summary>
public sealed class WebsiteCmsEndpointMetadataTests
{
    [Fact]
    public void MapWebsiteCmsEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddScoped<IWebsiteCmsRepository, InMemoryWebsiteCmsRepository>();
        builder.Services.AddScoped<WebsiteCmsHandler>();
        var app = builder.Build();

        app.MapWebsiteCmsEndpoints();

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
    public async Task WebsiteCmsSettingsRoute_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/website/settings");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_TenantHeaderMismatch_ReturnsForbidden()
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    public static TheoryData<string, HttpMethod, string> WebsiteCmsNonSettingsGuardCases()
    {
        return new TheoryData<string, HttpMethod, string>
        {
            { "ListSliders", HttpMethod.Get, "/sliders" },
            { "CreateSlider", HttpMethod.Post, "/sliders" },
            { "UpdateSlider", HttpMethod.Put, $"/sliders/{Guid.Parse("11111111-2222-4333-8444-555555555555")}" },
            { "DeleteSlider", HttpMethod.Delete, $"/sliders/{Guid.Parse("11111111-2222-4333-8444-555555555555")}" },
            { "ListPages", HttpMethod.Get, "/pages" },
            { "GetPage", HttpMethod.Get, "/pages/home" },
            { "UpsertPage", HttpMethod.Put, "/pages/home" },
            { "PublishWebsite", HttpMethod.Post, "/publish" },
            { "GetPublishHistory", HttpMethod.Get, "/publish-history" }
        };
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsGuardCases))]
    public async Task WebsiteCmsNonSettingsRoute_MissingTenantHeader_ReturnsBadRequest(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix)
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{tenantId}/website{routeSuffix}");
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsGuardCases))]
    public async Task WebsiteCmsNonSettingsRoute_TenantHeaderMismatch_ReturnsForbidden(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix)
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{routeTenantId}/website{routeSuffix}");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsGuardCases))]
    public async Task WebsiteCmsNonSettingsRoute_WrongClinicRoleHeader_ReturnsForbidden(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix)
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{tenantId}/website{routeSuffix}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_ValidTenantHeader_ReturnsTenantSettings()
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<WebsiteSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
    }

    private static JsonContent? BuildWebsiteCmsRequestContent(string operation)
    {
        return operation switch
        {
            "CreateSlider" or "UpdateSlider" => JsonContent.Create(new UpsertSliderRequest(
                "Homepage hero",
                "Clinic website hero",
                "/assets/hero.webp",
                "Book now",
                "/booking",
                1,
                true)),
            "UpsertPage" => JsonContent.Create(new UpsertWebsitePageRequest(
                [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Clinic" })],
                "draft")),
            _ => null
        };
    }

    private static async Task<ServiceFixture> CreateServiceFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddScoped<IWebsiteCmsRepository, InMemoryWebsiteCmsRepository>();
        builder.Services.AddScoped<WebsiteCmsHandler>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<WebsiteCmsService.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<WebsiteCmsService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapWebsiteCmsEndpoints();

        await app.StartAsync();

        return new ServiceFixture(app, app.GetTestClient());
    }

    private sealed class InMemoryWebsiteCmsRepository : IWebsiteCmsRepository
    {
        public Task<WebsiteSettingsResponse?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<WebsiteSettingsResponse?>(new WebsiteSettingsResponse(
                tenantId,
                "default",
                null,
                null,
                new Dictionary<string, string>(),
                new WebsiteContactInfo(null, null, null, null),
                new Dictionary<string, string>(),
                new WebsiteSeoMeta("Clinic", "Clinic website", []),
                null,
                DateTimeOffset.UtcNow));

        public Task<WebsiteSettingsResponse> UpsertSettingsAsync(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<IReadOnlyList<SliderResponse>> ListSlidersAsync(Guid tenantId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<SliderResponse> UpsertSliderAsync(
            Guid tenantId,
            Guid? slideId,
            UpsertSliderRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<SliderResponse?> GetSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<SliderResponse?> DisableSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<IReadOnlyList<WebsitePageResponse>> ListPagesAsync(Guid tenantId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<WebsitePageResponse?> GetPageAsync(Guid tenantId, string pageKey, CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<WebsitePageResponse> UpsertPageAsync(
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<WebsitePublishResponse> PublishAsync(Guid tenantId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<IReadOnlyList<WebsitePublishHistoryItem>> GetPublishHistoryAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");
    }

    private sealed record ServiceFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
