using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.WebsiteCms;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WebsiteCmsService.Api.Endpoints;
using WebsiteCmsService.Application.Website;
using Xunit;

namespace WebsiteCmsService.Tests;

/// <summary>
/// Unit tests và HTTP boundary tests cho Website Builder Shell Persistence &amp; Publish.
/// </summary>
public sealed class WebsiteBuilderShellTests
{
    [Fact]
    public async Task GetSettingsAsync_WhenNoneCustomizedYet_ReturnsOrderedNineDefaultHomepageModules()
    {
        var tenantId = Guid.NewGuid();
        var (handler, _) = CreateHandler(tenantId);

        var result = await handler.GetSettingsAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value!.HomepageModules);
        var keys = result.Value.HomepageModules!
            .OrderBy(module => module.Order)
            .Select(module => module.ModuleKey)
            .ToArray();
        Assert.Equal(
            ["hero", "services", "doctors", "stats", "testimonials", "booking-cta", "faq", "blog", "contact"],
            keys);
        Assert.All(result.Value.HomepageModules, module => Assert.True(module.IsEnabled));
    }

    [Fact]
    public async Task GetSettingsAsync_WhenPersistedSettingsHasEmptyHomepageModules_HydratesDefaults()
    {
        var tenantId = Guid.NewGuid();
        var (handler, repository) = CreateHandler(tenantId);
        await repository.UpsertSettingsAsync(
            tenantId,
            new UpsertWebsiteSettingsRequest(
                "dental-clean",
                null,
                null,
                new Dictionary<string, string> { ["primary"] = "#0E7C86" },
                new WebsiteContactInfo("1900-1234", "care@clinic.vn", "12 Nguyễn Huệ", null),
                new Dictionary<string, string>(),
                new WebsiteSeoMeta("Clinic", "Desc", ["clinic"]),
                null,
                HomepageModules: []),
            CancellationToken.None);

        var result = await handler.GetSettingsAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value!.HomepageModules);
        Assert.Equal(9, result.Value.HomepageModules!.Count);
        Assert.Equal("hero", result.Value.HomepageModules[0].ModuleKey);
        Assert.Equal("contact", result.Value.HomepageModules[^1].ModuleKey);
    }

    [Fact]
    public async Task UpsertSettingsAsync_PersistsCustomModuleOrderAndVisibility()
    {
        var tenantId = Guid.NewGuid();
        var (handler, _) = CreateHandler(tenantId);
        var modules = new WebsiteHomepageModule[]
        {
            new("services", "Dịch vụ nổi bật", 1, true),
            new("hero", "Hero & Giới thiệu", 2, true),
            new("faq", "Câu hỏi thường gặp", 3, false)
        };

        var upsert = await handler.UpsertSettingsAsync(
            tenantId,
            new UpsertWebsiteSettingsRequest(
                "dental-clean",
                null,
                null,
                new Dictionary<string, string> { ["primary"] = "#0E7C86" },
                new WebsiteContactInfo("1900-1234", "care@clinic.vn", "12 Nguyễn Huệ", null),
                new Dictionary<string, string>(),
                new WebsiteSeoMeta("Clinic", "Desc", ["clinic"]),
                null,
                HomepageModules: modules),
            CancellationToken.None);

        var get = await handler.GetSettingsAsync(tenantId, CancellationToken.None);

        Assert.True(upsert.IsSuccess);
        Assert.True(get.IsSuccess);
        Assert.Equal(3, get.Value!.HomepageModules!.Count);
        Assert.Equal("services", get.Value.HomepageModules[0].ModuleKey);
        Assert.Equal(1, get.Value.HomepageModules[0].Order);
        Assert.False(get.Value.HomepageModules[2].IsEnabled);
    }

    [Fact]
    public async Task GetHomePageAsync_WhenMissing_ReturnsDefaultSections_AndUpsertPersistsEditedFields()
    {
        var tenantId = Guid.NewGuid();
        var (handler, _) = CreateHandler(tenantId);

        var defaultHome = await handler.GetPageAsync(tenantId, "home", CancellationToken.None);

        Assert.True(defaultHome.IsSuccess);
        Assert.Equal("draft", defaultHome.Value!.PublishStatus);
        Assert.Equal(9, defaultHome.Value.Sections.Count);
        Assert.Contains(defaultHome.Value.Sections, section => section.SectionKey == "hero");
        Assert.Contains(defaultHome.Value.Sections, section => section.SectionKey == "booking-cta");

        var editedRequest = new UpsertWebsitePageRequest(
            [
                new WebsitePageSection(
                    "hero",
                    "HeroPrimary",
                    new Dictionary<string, string>
                    {
                        ["title"] = "Phòng khám Aurora Hà Đông",
                        ["layout"] = "centered",
                        ["isVisible"] = "true"
                    })
            ],
            "draft");

        var upsert = await handler.UpsertPageAsync(tenantId, "home", editedRequest, CancellationToken.None);
        var reloaded = await handler.GetPageAsync(tenantId, "home", CancellationToken.None);

        Assert.True(upsert.IsSuccess);
        Assert.True(reloaded.IsSuccess);
        Assert.Equal("Phòng khám Aurora Hà Đông", reloaded.Value!.Sections[0].Content["title"]);
        Assert.Equal("centered", reloaded.Value.Sections[0].Content["layout"]);
        Assert.Equal("true", reloaded.Value.Sections[0].Content["isVisible"]);
    }

    [Fact]
    public async Task PublishEndpoint_SetsHomePagePublishedAndRecordsHistorySnapshot()
    {
        var tenantId = Guid.NewGuid();
        await using var fixture = await CreateApiFixtureAsync();

        using var publishRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/website/publish");
        publishRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        publishRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var publishResponse = await fixture.Client.SendAsync(publishRequest);
        var published = await publishResponse.Content.ReadFromJsonAsync<WebsitePublishResponse>();

        Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
        Assert.NotNull(published);
        Assert.Equal("published", published!.Status);

        using var homeRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/pages/home");
        homeRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        homeRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var homeResponse = await fixture.Client.SendAsync(homeRequest);
        var homePage = await homeResponse.Content.ReadFromJsonAsync<WebsitePageResponse>();

        Assert.Equal(HttpStatusCode.OK, homeResponse.StatusCode);
        Assert.NotNull(homePage);
        Assert.Equal("published", homePage!.PublishStatus);

        using var historyRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/publish-history");
        historyRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        historyRequest.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var historyResponse = await fixture.Client.SendAsync(historyRequest);
        var history = await historyResponse.Content.ReadFromJsonAsync<WebsitePublishHistoryResponse>();

        Assert.Equal(HttpStatusCode.OK, historyResponse.StatusCode);
        Assert.NotNull(history);
        Assert.Contains(history!.Items, item => item.Version == published.Version && item.Status == "published");
    }

    [Fact]
    public void MongoWebsiteCmsRepository_PublishAsync_UpdatesHomePageToPublishedBeforeRecordingSnapshot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        string? repoFile = null;
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "backend", "services", "website-cms-service", "src",
                "WebsiteCmsService.Infrastructure", "Persistence", "MongoWebsiteCmsRepository.cs");
            if (File.Exists(candidate))
            {
                repoFile = candidate;
                break;
            }

            directory = directory.Parent;
        }

        Assert.NotNull(repoFile);
        var source = File.ReadAllText(repoFile!);
        var publishIndex = source.IndexOf("public async Task<WebsitePublishResponse> PublishAsync", StringComparison.Ordinal);
        Assert.True(publishIndex >= 0);
        var publishBody = source[publishIndex..];

        var updateIndex = publishBody.IndexOf("Set(document => document.PublishStatus, \"published\")", StringComparison.Ordinal);
        var snapshotIndex = publishBody.IndexOf("_publishHistory.InsertOneAsync", StringComparison.Ordinal);
        Assert.True(updateIndex >= 0);
        Assert.True(snapshotIndex > updateIndex);
    }

    private static (WebsiteCmsHandler Handler, BuilderInMemoryRepository Repository) CreateHandler(Guid tenantId)
    {
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "X-Tenant-Id"));
        var repository = new BuilderInMemoryRepository();
        return (new WebsiteCmsHandler(accessor, repository), repository);
    }

    private static async Task<ApiFixture> CreateApiFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var repository = new BuilderInMemoryRepository();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<IWebsiteCmsRepository>(repository);
        builder.Services.AddScoped<WebsiteCmsHandler>();
        builder.Services.AddScoped<WebsiteLogoAssetHandler>();
        builder.Services.AddSingleton<IWebsiteLogoAssetStorage, DummyLogoStorage>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<WebsiteCmsService.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<WebsiteCmsService.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapWebsiteCmsEndpoints();

        await app.StartAsync();
        return new ApiFixture(app, app.GetTestClient());
    }

    private sealed class BuilderInMemoryRepository : IWebsiteCmsRepository
    {
        private readonly Dictionary<Guid, WebsiteSettingsResponse> _settings = [];
        private readonly Dictionary<Guid, Dictionary<string, WebsitePageResponse>> _pages = [];
        private readonly Dictionary<Guid, List<WebsitePublishHistoryItem>> _history = [];

        public Task<WebsiteSettingsResponse?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(_settings.GetValueOrDefault(tenantId));

        public Task<WebsiteSettingsResponse> UpsertSettingsAsync(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            CancellationToken cancellationToken)
        {
            var existing = _settings.GetValueOrDefault(tenantId);
            var response = new WebsiteSettingsResponse(
                tenantId,
                request.ThemeKey,
                request.LogoUrl,
                request.FaviconUrl,
                request.BrandColors,
                request.ContactInfo,
                request.SocialLinks,
                request.SeoMeta,
                request.CustomDomain,
                DateTimeOffset.UtcNow,
                request.HomepageModules?.OrderBy(module => module.Order).ToArray() ?? existing?.HomepageModules,
                request.NavigationItems?.OrderBy(item => item.Order).ToArray() ?? existing?.NavigationItems);
            _settings[tenantId] = response;
            return Task.FromResult(response);
        }

        public Task<IReadOnlyList<SliderResponse>> ListSlidersAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<SliderResponse>>([]);

        public Task<SliderResponse> UpsertSliderAsync(Guid tenantId, Guid? slideId, UpsertSliderRequest request, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<SliderResponse?> GetSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
            => Task.FromResult<SliderResponse?>(null);

        public Task<SliderResponse?> DisableSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
            => Task.FromResult<SliderResponse?>(null);

        public Task<IReadOnlyList<WebsitePageResponse>> ListPagesAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<WebsitePageResponse>>(_pages.GetValueOrDefault(tenantId)?.Values.ToArray() ?? []);

        public Task<WebsitePageResponse?> GetPageAsync(Guid tenantId, string pageKey, CancellationToken cancellationToken)
            => Task.FromResult(_pages.GetValueOrDefault(tenantId)?.GetValueOrDefault(pageKey));

        public Task<WebsitePageResponse> UpsertPageAsync(Guid tenantId, string pageKey, UpsertWebsitePageRequest request, CancellationToken cancellationToken)
        {
            var response = new WebsitePageResponse(tenantId, pageKey, request.Sections, request.PublishStatus, DateTimeOffset.UtcNow);
            if (!_pages.TryGetValue(tenantId, out var tenantPages))
            {
                tenantPages = new Dictionary<string, WebsitePageResponse>(StringComparer.OrdinalIgnoreCase);
                _pages[tenantId] = tenantPages;
            }

            tenantPages[pageKey] = response;
            return Task.FromResult(response);
        }

        public Task<WebsitePublishResponse> PublishAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            if (!_pages.TryGetValue(tenantId, out var tenantPages))
            {
                tenantPages = new Dictionary<string, WebsitePageResponse>(StringComparer.OrdinalIgnoreCase);
                _pages[tenantId] = tenantPages;
            }

            var now = DateTimeOffset.UtcNow;
            tenantPages["home"] = tenantPages.TryGetValue("home", out var existingHome)
                ? existingHome with { PublishStatus = "published", LastModifiedAtUtc = now }
                : new WebsitePageResponse(tenantId, "home", WebsiteCmsHandler.BuildDefaultHomeSections(), "published", now);

            var version = $"site-{now:yyyyMMddHHmmss}";
            var response = new WebsitePublishResponse(tenantId, "published", version, now);
            if (!_history.TryGetValue(tenantId, out var tenantHistory))
            {
                tenantHistory = [];
                _history[tenantId] = tenantHistory;
            }

            tenantHistory.Insert(0, new WebsitePublishHistoryItem(version, "published", now, "clinic-admin", true));
            return Task.FromResult(response);
        }

        public Task<IReadOnlyList<WebsitePublishHistoryItem>> GetPublishHistoryAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<WebsitePublishHistoryItem>>(_history.GetValueOrDefault(tenantId)?.ToArray() ?? []);

        public Task<WebsitePublishDiffResponse?> GetPublishDiffAsync(Guid tenantId, string version, CancellationToken cancellationToken)
            => Task.FromResult<WebsitePublishDiffResponse?>(null);

        public Task<WebsitePublishRollbackResponse?> RequestPublishRollbackAsync(Guid tenantId, string version, WebsitePublishRollbackRequest request, CancellationToken cancellationToken)
            => Task.FromResult<WebsitePublishRollbackResponse?>(null);

        public Task<IReadOnlyList<WebsitePublishRollbackResponse>> ListPublishRollbackRequestsAsync(Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<WebsitePublishRollbackResponse>>([]);

        public Task<WebsitePublishRestoreResponse?> RestorePublishSnapshotAsync(Guid tenantId, string version, WebsitePublishRestoreRequest request, CancellationToken cancellationToken)
            => Task.FromResult<WebsitePublishRestoreResponse?>(null);

        public Task<WebsitePublishHistoryExportResponse> RecordPublishHistoryExportAsync(Guid tenantId, WebsitePublishHistoryExportRequest request, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<WebsitePublishHistoryExportResponse>> ListPublishHistoryExportsAsync(Guid tenantId, int limit, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<WebsitePublishHistoryExportResponse>>([]);
    }

    private sealed class DummyLogoStorage : IWebsiteLogoAssetStorage
    {
        public Task<WebsiteLogoAssetResponse> StoreLogoAsync(WebsiteLogoAssetUpload upload, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<WebsiteLogoAssetReadResult?> OpenLogoAsync(Guid tenantId, string storedFileName, CancellationToken cancellationToken)
            => Task.FromResult<WebsiteLogoAssetReadResult?>(null);
    }

    private sealed record ApiFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
