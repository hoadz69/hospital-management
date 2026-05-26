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
    public void MongoPublishDiff_IncludesHomepageModuleAndNavigationSnapshotRows()
    {
        var source = File.ReadAllText(FindRepoFile(
            "backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs"));

        Assert.Contains("\"homepage_modules_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"navigation_items_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"brand_assets_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"seo_meta_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"brand_colors_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"contact_info_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"social_links_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"page_sections_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"slider_media_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"slider_order_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"restore_eligibility_snapshot\"", source, StringComparison.Ordinal);
        Assert.Contains("\"snapshot_inventory\"", source, StringComparison.Ordinal);
        Assert.Contains("FormatHomepageModulesSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatNavigationItemsSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatBrandAssetsSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatSeoMetaSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatBrandColorsSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatContactInfoSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatSocialLinksSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatPageSectionsSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatSliderMediaSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatSliderOrderSnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatRestoreEligibilitySnapshot", source, StringComparison.Ordinal);
        Assert.Contains("FormatSnapshotInventory", source, StringComparison.Ordinal);
    }

    [Fact]
    public void MapWebsiteCmsEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddScoped<IWebsiteCmsRepository, InMemoryWebsiteCmsRepository>();
        builder.Services.AddScoped<WebsiteCmsHandler>();
        builder.Services.AddScoped<WebsiteLogoAssetHandler>();
        builder.Services.AddSingleton<IWebsiteLogoAssetStorage, InMemoryWebsiteLogoAssetStorage>();
        var app = builder.Build();

        app.MapWebsiteCmsEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route, string Permission)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/website/settings", PermissionCodes.WebsiteCmsRead),
            ("PUT", "/api/tenants/{tenantId:guid}/website/settings", PermissionCodes.WebsiteCmsWrite),
            ("POST", "/api/tenants/{tenantId:guid}/website/assets/logos", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/sliders", PermissionCodes.WebsiteCmsRead),
            ("POST", "/api/tenants/{tenantId:guid}/website/sliders", PermissionCodes.WebsiteCmsWrite),
            ("PUT", "/api/tenants/{tenantId:guid}/website/sliders/{slideId:guid}", PermissionCodes.WebsiteCmsWrite),
            ("DELETE", "/api/tenants/{tenantId:guid}/website/sliders/{slideId:guid}", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/pages", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/pages/{pageKey}", PermissionCodes.WebsiteCmsRead),
            ("PUT", "/api/tenants/{tenantId:guid}/website/pages/{pageKey}", PermissionCodes.WebsiteCmsWrite),
            ("POST", "/api/tenants/{tenantId:guid}/website/publish", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history/export-requests", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history/{version}/diff", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history/rollback-requests", PermissionCodes.WebsiteCmsRead),
            ("POST", "/api/tenants/{tenantId:guid}/website/publish-history/{version}/rollback-requests", PermissionCodes.WebsiteCmsWrite)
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
            { "UploadLogo", HttpMethod.Post, "/assets/logos" },
            { "CreateSlider", HttpMethod.Post, "/sliders" },
            { "UpdateSlider", HttpMethod.Put, $"/sliders/{Guid.Parse("11111111-2222-4333-8444-555555555555")}" },
            { "DeleteSlider", HttpMethod.Delete, $"/sliders/{Guid.Parse("11111111-2222-4333-8444-555555555555")}" },
            { "ListPages", HttpMethod.Get, "/pages" },
            { "GetPage", HttpMethod.Get, "/pages/home" },
            { "UpsertPage", HttpMethod.Put, "/pages/home" },
            { "PublishWebsite", HttpMethod.Post, "/publish" },
            { "GetPublishHistory", HttpMethod.Get, "/publish-history" },
            { "RecordPublishHistoryExport", HttpMethod.Post, "/publish-history/export-requests" },
            { "ListPublishHistoryExports", HttpMethod.Get, "/publish-history/export-requests?limit=5" },
            { "GetPublishDiff", HttpMethod.Get, "/publish-history/v1/diff" },
            { "RequestPublishRollback", HttpMethod.Post, "/publish-history/v1/rollback-requests" },
            { "ListPublishRollbackRequests", HttpMethod.Get, "/publish-history/rollback-requests?limit=5" },
            { "RestorePublishSnapshot", HttpMethod.Post, "/publish-history/v1/restore" }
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

    [Fact]
    public async Task WebsiteLogoAssetRoute_PublicRead_ReturnsBytesWithoutTenantHeader()
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/assets/tenants/{tenantId}/logos/logo.png");
        var body = await response.Content.ReadAsByteArrayAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal([1, 2, 3], body);
    }

    [Fact]
    public async Task WebsiteLogoUploadRoute_MissingFile_ReturnsValidationProblem()
    {
        await using var fixture = await CreateServiceFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/website/assets/logos");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        var content = new MultipartFormDataContent();
        content.Add(new StringContent("not-a-file"), "metadata");
        request.Content = content;

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static HttpContent? BuildWebsiteCmsRequestContent(string operation)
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
            "UploadLogo" => BuildLogoContent(),
            "UpsertPage" => JsonContent.Create(new UpsertWebsitePageRequest(
                [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Clinic" })],
                "draft")),
            "RecordPublishHistoryExport" => JsonContent.Create(new WebsitePublishHistoryExportRequest(
                "clinic-admin-ui",
                "publish-history.export.from.test",
                "csv")),
            "RequestPublishRollback" => JsonContent.Create(new WebsitePublishRollbackRequest(
                "clinic-admin-ui",
                "rollback.requested.from.test")),
            "RestorePublishSnapshot" => JsonContent.Create(new WebsitePublishRestoreRequest(
                "clinic-admin-ui",
                "restore.requested.from.test")),
            _ => null
        };
    }

    private static MultipartFormDataContent BuildLogoContent()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/p9sAAAAASUVORK5CYII="));
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "logo.png");
        return content;
    }

    private static async Task<ServiceFixture> CreateServiceFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddScoped<IWebsiteCmsRepository, InMemoryWebsiteCmsRepository>();
        builder.Services.AddScoped<WebsiteCmsHandler>();
        builder.Services.AddScoped<WebsiteLogoAssetHandler>();
        builder.Services.AddSingleton<IWebsiteLogoAssetStorage, InMemoryWebsiteLogoAssetStorage>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<WebsiteCmsService.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<WebsiteCmsService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapWebsiteCmsEndpoints();

        await app.StartAsync();

        return new ServiceFixture(app, app.GetTestClient());
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidatePath = Path.Combine(
                directory.FullName,
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidatePath))
            {
                return candidatePath;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Cannot find repository file '{relativePath}'.");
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

        public Task<WebsitePublishDiffResponse?> GetPublishDiffAsync(
            Guid tenantId,
            string version,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<WebsitePublishRollbackResponse?> RequestPublishRollbackAsync(
            Guid tenantId,
            string version,
            WebsitePublishRollbackRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<IReadOnlyList<WebsitePublishRollbackResponse>> ListPublishRollbackRequestsAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<WebsitePublishRestoreResponse?> RestorePublishSnapshotAsync(
            Guid tenantId,
            string version,
            WebsitePublishRestoreRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<WebsitePublishHistoryExportResponse> RecordPublishHistoryExportAsync(
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");

        public Task<IReadOnlyList<WebsitePublishHistoryExportResponse>> ListPublishHistoryExportsAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Endpoint metadata test only invokes settings read.");
    }

    private sealed class InMemoryWebsiteLogoAssetStorage : IWebsiteLogoAssetStorage
    {
        public Task<WebsiteLogoAssetResponse> StoreLogoAsync(
            WebsiteLogoAssetUpload upload,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new WebsiteLogoAssetResponse(
                upload.TenantId,
                "logo.png",
                $"/assets/tenants/{upload.TenantId:D}/logos/logo.png",
                upload.ContentType,
                upload.SizeBytes,
                "sha256"));
        }

        public Task<WebsiteLogoAssetReadResult?> OpenLogoAsync(
            Guid tenantId,
            string storedFileName,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<WebsiteLogoAssetReadResult?>(
                new WebsiteLogoAssetReadResult(
                    "image/png",
                    new MemoryStream([1, 2, 3])));
        }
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
