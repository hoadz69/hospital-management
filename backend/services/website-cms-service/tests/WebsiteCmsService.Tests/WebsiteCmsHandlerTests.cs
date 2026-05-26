using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.WebsiteCms;
using WebsiteCmsService.Application.Website;
using Xunit;

namespace WebsiteCmsService.Tests;

/// <summary>
/// Unit test cho Website CMS handler khi doc/ghi noi dung tenant-scoped qua repository.
/// </summary>
public sealed class WebsiteCmsHandlerTests
{
    [Fact]
    public async Task UpsertSettings_ThenGetSettings_ReturnsPersistedSettings()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsiteSettingsRequest(
            "dental-premium",
            "/assets/tenant/logo.svg",
            "/assets/tenant/favicon.ico",
            new Dictionary<string, string> { ["primary"] = "#125E6A" },
            new WebsiteContactInfo("1900-1234", "care@clinic.local", "12 Clinic Street", null),
            new Dictionary<string, string> { ["facebook"] = "https://social.example/clinic" },
            new WebsiteSeoMeta(
                "Aurora Dental",
                "Cham soc nha khoa theo tenant.",
                ["dental", "clinic"],
                "/assets/tenant/og-image.jpg"),
            "aurora.clinicos.local");

        var upsert = await handler.UpsertSettingsAsync(tenantId, request, CancellationToken.None);
        var get = await handler.GetSettingsAsync(tenantId, CancellationToken.None);

        Assert.True(upsert.IsSuccess);
        Assert.True(get.IsSuccess);
        Assert.Equal("dental-premium", get.Value!.ThemeKey);
        Assert.Equal("aurora.clinicos.local", get.Value.CustomDomain);
        Assert.Equal("#125E6A", get.Value.BrandColors["primary"]);
        Assert.Equal("/assets/tenant/og-image.jpg", get.Value.SeoMeta.OgImageUrl);
    }

    [Fact]
    public async Task UpsertSettings_BrandColorsIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsiteSettingsRequest(
            "dental-premium",
            null,
            null,
            null!,
            new WebsiteContactInfo("1900-1234", "care@clinic.local", "12 Clinic Street", null),
            new Dictionary<string, string>(),
            new WebsiteSeoMeta("Aurora Dental", "Cham soc nha khoa theo tenant.", ["dental", "clinic"]),
            null);

        var result = await handler.UpsertSettingsAsync(tenantId, request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("brandColors", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertSettings_RequestIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);

        var result = await handler.UpsertSettingsAsync(tenantId, null!, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("request", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertSettings_ContactInfoIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsiteSettingsRequest(
            "dental-premium",
            null,
            null,
            new Dictionary<string, string> { ["primary"] = "#125E6A" },
            null!,
            new Dictionary<string, string>(),
            new WebsiteSeoMeta("Aurora Dental", "Cham soc nha khoa theo tenant.", ["dental", "clinic"]),
            null);

        var result = await handler.UpsertSettingsAsync(tenantId, request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("contactInfo", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertSettings_SeoMetaIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsiteSettingsRequest(
            "dental-premium",
            null,
            null,
            new Dictionary<string, string> { ["primary"] = "#125E6A" },
            new WebsiteContactInfo("1900-1234", "care@clinic.local", "12 Clinic Street", null),
            new Dictionary<string, string>(),
            null!,
            null);

        var result = await handler.UpsertSettingsAsync(tenantId, request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("seoMeta", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertSlider_ThenListSliders_ReturnsTenantSliderInDisplayOrder()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);

        var result = await handler.UpsertSliderAsync(
            tenantId,
            null,
            new UpsertSliderRequest("Dat lich nhanh", "Mo ta", "/hero.webp", "Dat lich", "/booking", 2, true),
            CancellationToken.None);
        var list = await handler.ListSlidersAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True(list.IsSuccess);
        Assert.Single(list.Value!.Items);
        Assert.Equal(result.Value!.Id, list.Value.Items[0].Id);
        Assert.Equal(2, list.Value.Items[0].Order);
    }

    [Fact]
    public async Task UpsertSlider_NegativeOrder_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);

        var result = await handler.UpsertSliderAsync(
            tenantId,
            null,
            new UpsertSliderRequest("Dat lich nhanh", "Mo ta", "/hero.webp", "Dat lich", "/booking", -1, true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("order", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertSlider_RequestIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);

        var result = await handler.UpsertSliderAsync(tenantId, null, null!, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("request", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertPage_ThenGetPage_ReturnsPersistedSections()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsitePageRequest(
            [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Aurora Dental" })],
            "draft");

        var upsert = await handler.UpsertPageAsync(tenantId, "home", request, CancellationToken.None);
        var get = await handler.GetPageAsync(tenantId, "home", CancellationToken.None);

        Assert.True(upsert.IsSuccess);
        Assert.True(get.IsSuccess);
        Assert.Equal("home", get.Value!.PageKey);
        Assert.Equal("Aurora Dental", get.Value.Sections[0].Content["title"]);
    }

    [Fact]
    public async Task UpsertPage_PageKeyHasOuterWhitespace_NormalizesPageKey()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsitePageRequest(
            [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Aurora Dental" })],
            "draft");

        var result = await handler.UpsertPageAsync(tenantId, " Home ", request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("home", result.Value!.PageKey);
    }

    [Fact]
    public async Task UpsertPage_SectionsIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);
        var request = new UpsertWebsitePageRequest(null!, "draft");

        var result = await handler.UpsertPageAsync(tenantId, "home", request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("sections", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task UpsertPage_RequestIsNull_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);

        var result = await handler.UpsertPageAsync(tenantId, "home", null!, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.validation", result.Error.Code);
        Assert.Contains("request", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task Publish_RecordsVersionInPublishHistory()
    {
        var tenantId = Guid.NewGuid();
        var handler = CreateHandler(tenantId);

        var publish = await handler.PublishAsync(tenantId, CancellationToken.None);
        var history = await handler.GetPublishHistoryAsync(tenantId, CancellationToken.None);

        Assert.True(publish.IsSuccess);
        Assert.True(history.IsSuccess);
        Assert.Contains(history.Value!.Items, item => item.Version == publish.Value!.Version);
    }

    [Fact]
    public async Task GetSettings_TenantContextMismatch_ReturnsForbiddenError()
    {
        var routeTenantId = Guid.NewGuid();
        var contextTenantId = Guid.NewGuid();
        var handler = CreateHandler(contextTenantId);

        var result = await handler.GetSettingsAsync(routeTenantId, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("website_cms.tenant_mismatch", result.Error.Code);
    }

    private static WebsiteCmsHandler CreateHandler(Guid tenantId)
    {
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));

        return new WebsiteCmsHandler(accessor, new InMemoryWebsiteCmsRepository());
    }

    private sealed class InMemoryWebsiteCmsRepository : IWebsiteCmsRepository
    {
        private readonly Dictionary<Guid, WebsiteSettingsResponse> _settings = [];
        private readonly Dictionary<Guid, Dictionary<Guid, SliderResponse>> _sliders = [];
        private readonly Dictionary<Guid, Dictionary<string, WebsitePageResponse>> _pages = [];
        private readonly Dictionary<Guid, List<WebsitePublishHistoryItem>> _history = [];
        private readonly Dictionary<Guid, List<WebsitePublishRollbackResponse>> _rollbackRequests = [];
        private readonly Dictionary<Guid, List<WebsitePublishHistoryExportResponse>> _exportRequests = [];

        public Task<WebsiteSettingsResponse?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult(_settings.GetValueOrDefault(tenantId));

        public Task<WebsiteSettingsResponse> UpsertSettingsAsync(Guid tenantId, UpsertWebsiteSettingsRequest request, CancellationToken cancellationToken)
        {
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
                DateTimeOffset.UtcNow);
            _settings[tenantId] = response;
            return Task.FromResult(response);
        }

        public Task<IReadOnlyList<SliderResponse>> ListSlidersAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            var items = _sliders.GetValueOrDefault(tenantId)?.Values.OrderBy(item => item.Order).ToArray() ?? [];
            return Task.FromResult<IReadOnlyList<SliderResponse>>(items);
        }

        public Task<SliderResponse> UpsertSliderAsync(Guid tenantId, Guid? slideId, UpsertSliderRequest request, CancellationToken cancellationToken)
        {
            var id = slideId ?? Guid.NewGuid();
            var response = new SliderResponse(id, tenantId, request.Title, request.Subtitle, request.ImageUrl, request.CtaText, request.CtaUrl, request.Order, request.IsEnabled);
            if (!_sliders.TryGetValue(tenantId, out var tenantSliders))
            {
                tenantSliders = [];
                _sliders[tenantId] = tenantSliders;
            }

            tenantSliders[id] = response;
            return Task.FromResult(response);
        }

        public Task<SliderResponse?> GetSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
            => Task.FromResult(_sliders.GetValueOrDefault(tenantId)?.GetValueOrDefault(slideId));

        public Task<SliderResponse?> DisableSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
        {
            var slider = _sliders.GetValueOrDefault(tenantId)?.GetValueOrDefault(slideId);
            if (slider is null)
            {
                return Task.FromResult<SliderResponse?>(null);
            }

            var disabled = slider with { IsEnabled = false };
            _sliders[tenantId][slideId] = disabled;
            return Task.FromResult<SliderResponse?>(disabled);
        }

        public Task<IReadOnlyList<WebsitePageResponse>> ListPagesAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            var items = _pages.GetValueOrDefault(tenantId)?.Values.OrderBy(item => item.PageKey).ToArray() ?? [];
            return Task.FromResult<IReadOnlyList<WebsitePageResponse>>(items);
        }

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
            var response = new WebsitePublishResponse(tenantId, "published", $"site-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}", DateTimeOffset.UtcNow);
            if (!_history.TryGetValue(tenantId, out var tenantHistory))
            {
                tenantHistory = [];
                _history[tenantId] = tenantHistory;
            }

            tenantHistory.Add(new WebsitePublishHistoryItem(response.Version, response.Status, response.PublishedAtUtc, "clinic-admin", true));
            return Task.FromResult(response);
        }

        public Task<IReadOnlyList<WebsitePublishHistoryItem>> GetPublishHistoryAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            var items = _history.GetValueOrDefault(tenantId)?.ToArray() ?? [];
            return Task.FromResult<IReadOnlyList<WebsitePublishHistoryItem>>(items);
        }

        public Task<WebsitePublishDiffResponse?> GetPublishDiffAsync(
            Guid tenantId,
            string version,
            CancellationToken cancellationToken)
        {
            var items = _history.GetValueOrDefault(tenantId)?.ToArray() ?? [];
            var targetIndex = Array.FindIndex(items, item => string.Equals(item.Version, version, StringComparison.Ordinal));
            if (targetIndex < 0)
            {
                return Task.FromResult<WebsitePublishDiffResponse?>(null);
            }

            var target = items[targetIndex];
            var previous = targetIndex + 1 < items.Length ? items[targetIndex + 1] : null;
            return Task.FromResult<WebsitePublishDiffResponse?>(new WebsitePublishDiffResponse(
                target.Version,
                previous?.Version ?? "no-previous-version",
                [
                    new WebsitePublishDiffRow("version", "Version", previous?.Version ?? "Chưa có snapshot trước", target.Version)
                ]));
        }

        public Task<WebsitePublishRollbackResponse?> RequestPublishRollbackAsync(
            Guid tenantId,
            string version,
            WebsitePublishRollbackRequest request,
            CancellationToken cancellationToken)
        {
            var exists = _history.GetValueOrDefault(tenantId)?.Any(
                item => string.Equals(item.Version, version, StringComparison.Ordinal)) == true;

            if (!exists)
            {
                return Task.FromResult<WebsitePublishRollbackResponse?>(null);
            }

            var response = new WebsitePublishRollbackResponse(
                    Guid.NewGuid(),
                    tenantId,
                    version,
                    "queued",
                    request.RequestedBy,
                    request.AuditReason,
                    DateTimeOffset.UtcNow);
            if (!_rollbackRequests.TryGetValue(tenantId, out var tenantRequests))
            {
                tenantRequests = [];
                _rollbackRequests[tenantId] = tenantRequests;
            }

            tenantRequests.Insert(0, response);
            return Task.FromResult<WebsitePublishRollbackResponse?>(response);
        }

        public Task<IReadOnlyList<WebsitePublishRollbackResponse>> ListPublishRollbackRequestsAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
        {
            var items = _rollbackRequests.GetValueOrDefault(tenantId)?.Take(limit).ToArray() ?? [];
            return Task.FromResult<IReadOnlyList<WebsitePublishRollbackResponse>>(items);
        }

        public Task<WebsitePublishRestoreResponse?> RestorePublishSnapshotAsync(
            Guid tenantId,
            string version,
            WebsitePublishRestoreRequest request,
            CancellationToken cancellationToken)
        {
            var exists = _history.GetValueOrDefault(tenantId)?.Any(
                item => string.Equals(item.Version, version, StringComparison.Ordinal)) == true;

            return Task.FromResult<WebsitePublishRestoreResponse?>(exists
                ? new WebsitePublishRestoreResponse(
                    Guid.NewGuid(),
                    tenantId,
                    version,
                    "completed",
                    true,
                    _pages.GetValueOrDefault(tenantId)?.Count ?? 0,
                    _sliders.GetValueOrDefault(tenantId)?.Count ?? 0,
                    request.RequestedBy,
                    request.AuditReason,
                    DateTimeOffset.UtcNow)
                : null);
        }

        public Task<WebsitePublishHistoryExportResponse> RecordPublishHistoryExportAsync(
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            CancellationToken cancellationToken)
        {
            var response = new WebsitePublishHistoryExportResponse(
                Guid.NewGuid(),
                tenantId,
                "recorded",
                request.Format,
                _history.GetValueOrDefault(tenantId)?.Count ?? 0,
                request.RequestedBy,
                request.AuditReason,
                DateTimeOffset.UtcNow);
            if (!_exportRequests.TryGetValue(tenantId, out var tenantRequests))
            {
                tenantRequests = [];
                _exportRequests[tenantId] = tenantRequests;
            }

            tenantRequests.Insert(0, response);
            return Task.FromResult(response);
        }

        public Task<IReadOnlyList<WebsitePublishHistoryExportResponse>> ListPublishHistoryExportsAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
        {
            var items = _exportRequests.GetValueOrDefault(tenantId)?.Take(limit).ToArray() ?? [];
            return Task.FromResult<IReadOnlyList<WebsitePublishHistoryExportResponse>>(items);
        }
    }
}
