using ClinicSaaS.Contracts.WebsiteCms;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using WebsiteCmsService.Application.Website;

namespace WebsiteCmsService.Infrastructure.Persistence;

/// <summary>
/// MongoDB repository luu Website CMS content theo tenant.
/// </summary>
public sealed class MongoWebsiteCmsRepository : IWebsiteCmsRepository
{
    private const string SettingsCollectionName = "website_settings";
    private const string SlidersCollectionName = "website_sliders";
    private const string PagesCollectionName = "website_pages";
    private const string PublishHistoryCollectionName = "website_publish_history";
    private const string PublishRollbackRequestsCollectionName = "website_publish_rollback_requests";
    private const string PublishExportRequestsCollectionName = "website_publish_export_requests";

    private readonly IMongoCollection<WebsiteSettingsDocument> _settings;
    private readonly IMongoCollection<WebsiteSliderDocument> _sliders;
    private readonly IMongoCollection<WebsitePageDocument> _pages;
    private readonly IMongoCollection<WebsitePublishHistoryDocument> _publishHistory;
    private readonly IMongoCollection<WebsitePublishRollbackRequestDocument> _publishRollbackRequests;
    private readonly IMongoCollection<WebsitePublishHistoryExportRequestDocument> _publishExportRequests;

    public MongoWebsiteCmsRepository(IMongoDatabase database)
    {
        _settings = database.GetCollection<WebsiteSettingsDocument>(SettingsCollectionName);
        _sliders = database.GetCollection<WebsiteSliderDocument>(SlidersCollectionName);
        _pages = database.GetCollection<WebsitePageDocument>(PagesCollectionName);
        _publishHistory = database.GetCollection<WebsitePublishHistoryDocument>(PublishHistoryCollectionName);
        _publishRollbackRequests = database.GetCollection<WebsitePublishRollbackRequestDocument>(PublishRollbackRequestsCollectionName);
        _publishExportRequests = database.GetCollection<WebsitePublishHistoryExportRequestDocument>(PublishExportRequestsCollectionName);
    }

    public async Task<WebsiteSettingsResponse?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var document = await _settings
            .Find(document => document.TenantId == ToTenantKey(tenantId))
            .FirstOrDefaultAsync(cancellationToken);

        return document?.ToResponse();
    }

    public async Task<WebsiteSettingsResponse> UpsertSettingsAsync(
        Guid tenantId,
        UpsertWebsiteSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var existingDocument = request.HomepageModules is null || request.NavigationItems is null
            ? await _settings.Find(item => item.TenantId == ToTenantKey(tenantId)).FirstOrDefaultAsync(cancellationToken)
            : null;
        var document = WebsiteSettingsDocument.FromRequest(
            tenantId,
            request,
            DateTime.UtcNow,
            existingDocument?.HomepageModules,
            existingDocument?.NavigationItems);
        await _settings.ReplaceOneAsync(
            item => item.Id == document.Id,
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

        return document.ToResponse();
    }

    public async Task<IReadOnlyList<SliderResponse>> ListSlidersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var documents = await _sliders
            .Find(document => document.TenantId == ToTenantKey(tenantId))
            .SortBy(document => document.Order)
            .ThenBy(document => document.Title)
            .ToListAsync(cancellationToken);

        return documents.Select(document => document.ToResponse()).ToArray();
    }

    public async Task<SliderResponse> UpsertSliderAsync(
        Guid tenantId,
        Guid? slideId,
        UpsertSliderRequest request,
        CancellationToken cancellationToken)
    {
        var resolvedSlideId = slideId ?? Guid.NewGuid();
        var document = WebsiteSliderDocument.FromRequest(tenantId, resolvedSlideId, request, DateTime.UtcNow);
        await _sliders.ReplaceOneAsync(
            item => item.Id == document.Id && item.TenantId == document.TenantId,
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

        return document.ToResponse();
    }

    public async Task<SliderResponse?> GetSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
    {
        var document = await _sliders
            .Find(item => item.Id == ToSliderId(tenantId, slideId) && item.TenantId == ToTenantKey(tenantId))
            .FirstOrDefaultAsync(cancellationToken);

        return document?.ToResponse();
    }

    public async Task<SliderResponse?> DisableSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
    {
        var update = Builders<WebsiteSliderDocument>.Update
            .Set(document => document.IsEnabled, false)
            .Set(document => document.UpdatedAtUtc, DateTime.UtcNow);
        var document = await _sliders.FindOneAndUpdateAsync(
            item => item.Id == ToSliderId(tenantId, slideId) && item.TenantId == ToTenantKey(tenantId),
            update,
            new FindOneAndUpdateOptions<WebsiteSliderDocument> { ReturnDocument = ReturnDocument.After },
            cancellationToken);

        return document?.ToResponse();
    }

    public async Task<IReadOnlyList<WebsitePageResponse>> ListPagesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var documents = await _pages
            .Find(document => document.TenantId == ToTenantKey(tenantId))
            .SortBy(document => document.PageKey)
            .ToListAsync(cancellationToken);

        return documents.Select(document => document.ToResponse()).ToArray();
    }

    public async Task<WebsitePageResponse?> GetPageAsync(Guid tenantId, string pageKey, CancellationToken cancellationToken)
    {
        var document = await _pages
            .Find(item => item.Id == ToPageId(tenantId, pageKey) && item.TenantId == ToTenantKey(tenantId))
            .FirstOrDefaultAsync(cancellationToken);

        return document?.ToResponse();
    }

    public async Task<WebsitePageResponse> UpsertPageAsync(
        Guid tenantId,
        string pageKey,
        UpsertWebsitePageRequest request,
        CancellationToken cancellationToken)
    {
        var document = WebsitePageDocument.FromRequest(tenantId, pageKey, request, DateTime.UtcNow);
        await _pages.ReplaceOneAsync(
            item => item.Id == document.Id && item.TenantId == document.TenantId,
            document,
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

        return document.ToResponse();
    }

    public async Task<WebsitePublishResponse> PublishAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var version = $"site-{now:yyyyMMddHHmmss}";
        var tenantKey = ToTenantKey(tenantId);
        var homePageId = ToPageId(tenantId, "home");

        var existingHomePage = await _pages
            .Find(document => document.Id == homePageId && document.TenantId == tenantKey)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingHomePage is null)
        {
            var defaultHomeDocument = new WebsitePageDocument
            {
                Id = homePageId,
                TenantId = tenantKey,
                PageKey = "home",
                Sections = WebsiteCmsHandler.BuildDefaultHomeSections()
                    .Select(WebsitePageSectionDocument.FromContract)
                    .ToList(),
                PublishStatus = "published",
                LastModifiedAtUtc = now
            };
            await _pages.ReplaceOneAsync(
                item => item.Id == defaultHomeDocument.Id && item.TenantId == tenantKey,
                defaultHomeDocument,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken);
        }
        else
        {
            var pageUpdate = Builders<WebsitePageDocument>.Update
                .Set(document => document.PublishStatus, "published")
                .Set(document => document.LastModifiedAtUtc, now);
            await _pages.UpdateOneAsync(
                document => document.Id == homePageId && document.TenantId == tenantKey,
                pageUpdate,
                cancellationToken: cancellationToken);
        }

        var settingsSnapshot = await _settings
            .Find(document => document.TenantId == tenantKey)
            .FirstOrDefaultAsync(cancellationToken);
        var sliderSnapshots = await _sliders
            .Find(document => document.TenantId == tenantKey)
            .SortBy(document => document.Order)
            .ThenBy(document => document.Title)
            .ToListAsync(cancellationToken);
        var pageSnapshots = await _pages
            .Find(document => document.TenantId == tenantKey)
            .SortBy(document => document.PageKey)
            .ToListAsync(cancellationToken);
        var document = new WebsitePublishHistoryDocument
        {
            Id = ToPublishHistoryId(tenantId, version),
            TenantId = tenantKey,
            Version = version,
            Status = "published",
            PublishedAtUtc = now,
            PublishedBy = "clinic-admin",
            SettingsSnapshot = settingsSnapshot,
            SliderSnapshots = sliderSnapshots,
            PageSnapshots = pageSnapshots
        };
        await _publishHistory.InsertOneAsync(document, cancellationToken: cancellationToken);

        return new WebsitePublishResponse(tenantId, document.Status, document.Version, ToOffset(document.PublishedAtUtc));
    }

    public async Task<IReadOnlyList<WebsitePublishHistoryItem>> GetPublishHistoryAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var documents = await _publishHistory
            .Find(document => document.TenantId == ToTenantKey(tenantId))
            .SortByDescending(document => document.PublishedAtUtc)
            .Limit(20)
            .ToListAsync(cancellationToken);

        return documents
            .Select((document, index) => new WebsitePublishHistoryItem(
                document.Version,
                document.Status,
                ToOffset(document.PublishedAtUtc),
                document.PublishedBy,
                index > 0 && HasRestorableSnapshot(document)))
            .ToArray();
    }

    public async Task<WebsitePublishDiffResponse?> GetPublishDiffAsync(
        Guid tenantId,
        string version,
        CancellationToken cancellationToken)
    {
        var tenantKey = ToTenantKey(tenantId);
        var normalizedVersion = version.Trim();
        var target = await _publishHistory
            .Find(document => document.TenantId == tenantKey && document.Version == normalizedVersion)
            .FirstOrDefaultAsync(cancellationToken);

        if (target is null)
        {
            return null;
        }

        var previous = await _publishHistory
            .Find(document => document.TenantId == tenantKey && document.PublishedAtUtc < target.PublishedAtUtc)
            .SortByDescending(document => document.PublishedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var previousVersion = previous?.Version ?? "no-previous-version";
        return new WebsitePublishDiffResponse(
            target.Version,
            previousVersion,
            [
                new WebsitePublishDiffRow("version", "Version", previous?.Version ?? "Chưa có snapshot trước", target.Version),
                new WebsitePublishDiffRow("status", "Publish status", previous?.Status ?? "Chưa publish", target.Status),
                new WebsitePublishDiffRow("published_at", "Published at", FormatPublishTime(previous), FormatPublishTime(target)),
                new WebsitePublishDiffRow("published_by", "Published by", previous?.PublishedBy ?? "Chưa có actor", target.PublishedBy ?? "Website CMS"),
                new WebsitePublishDiffRow("snapshot_inventory", "Snapshot inventory", FormatSnapshotInventory(previous), FormatSnapshotInventory(target)),
                new WebsitePublishDiffRow("settings_snapshot", "Settings snapshot", FormatSettingsSnapshot(previous), FormatSettingsSnapshot(target)),
                new WebsitePublishDiffRow("brand_assets_snapshot", "Brand assets", FormatBrandAssetsSnapshot(previous), FormatBrandAssetsSnapshot(target)),
                new WebsitePublishDiffRow("seo_meta_snapshot", "SEO metadata", FormatSeoMetaSnapshot(previous), FormatSeoMetaSnapshot(target)),
                new WebsitePublishDiffRow("brand_colors_snapshot", "Brand colors", FormatBrandColorsSnapshot(previous), FormatBrandColorsSnapshot(target)),
                new WebsitePublishDiffRow("contact_info_snapshot", "Contact info", FormatContactInfoSnapshot(previous), FormatContactInfoSnapshot(target)),
                new WebsitePublishDiffRow("social_links_snapshot", "Social links", FormatSocialLinksSnapshot(previous), FormatSocialLinksSnapshot(target)),
                new WebsitePublishDiffRow("homepage_modules_snapshot", "Homepage modules", FormatHomepageModulesSnapshot(previous), FormatHomepageModulesSnapshot(target)),
                new WebsitePublishDiffRow("navigation_items_snapshot", "Navigation items", FormatNavigationItemsSnapshot(previous), FormatNavigationItemsSnapshot(target)),
                new WebsitePublishDiffRow("pages_snapshot", "Pages snapshot", FormatPagesSnapshot(previous), FormatPagesSnapshot(target)),
                new WebsitePublishDiffRow("page_sections_snapshot", "Page sections", FormatPageSectionsSnapshot(previous), FormatPageSectionsSnapshot(target)),
                new WebsitePublishDiffRow("sliders_snapshot", "Sliders snapshot", FormatSlidersSnapshot(previous), FormatSlidersSnapshot(target)),
                new WebsitePublishDiffRow("slider_media_snapshot", "Slider media", FormatSliderMediaSnapshot(previous), FormatSliderMediaSnapshot(target)),
                new WebsitePublishDiffRow("slider_order_snapshot", "Slider order", FormatSliderOrderSnapshot(previous), FormatSliderOrderSnapshot(target)),
                new WebsitePublishDiffRow("restore_eligibility_snapshot", "Restore eligibility", FormatRestoreEligibilitySnapshot(previous), FormatRestoreEligibilitySnapshot(target))
            ]);
    }

    public async Task<WebsitePublishRollbackResponse?> RequestPublishRollbackAsync(
        Guid tenantId,
        string version,
        WebsitePublishRollbackRequest request,
        CancellationToken cancellationToken)
    {
        var tenantKey = ToTenantKey(tenantId);
        var normalizedVersion = version.Trim();
        var targetExists = await _publishHistory
            .Find(document => document.TenantId == tenantKey && document.Version == normalizedVersion)
            .AnyAsync(cancellationToken);

        if (!targetExists)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var document = new WebsitePublishRollbackRequestDocument
        {
            Id = Guid.NewGuid().ToString("D"),
            TenantId = tenantKey,
            SourceVersion = normalizedVersion,
            Status = "queued",
            RequestedBy = request.RequestedBy.Trim(),
            AuditReason = request.AuditReason.Trim(),
            CreatedAtUtc = now
        };

        await _publishRollbackRequests.InsertOneAsync(document, cancellationToken: cancellationToken);
        return document.ToResponse();
    }

    public async Task<IReadOnlyList<WebsitePublishRollbackResponse>> ListPublishRollbackRequestsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        var tenantKey = ToTenantKey(tenantId);
        var documents = await _publishRollbackRequests
            .Find(document => document.TenantId == tenantKey)
            .SortByDescending(document => document.CreatedAtUtc)
            .Limit(limit)
            .ToListAsync(cancellationToken);

        return documents.Select(document => document.ToResponse()).ToArray();
    }

    public async Task<WebsitePublishRestoreResponse?> RestorePublishSnapshotAsync(
        Guid tenantId,
        string version,
        WebsitePublishRestoreRequest request,
        CancellationToken cancellationToken)
    {
        var tenantKey = ToTenantKey(tenantId);
        var normalizedVersion = version.Trim();
        var target = await _publishHistory
            .Find(document => document.TenantId == tenantKey && document.Version == normalizedVersion)
            .FirstOrDefaultAsync(cancellationToken);

        if (target is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var requestDocument = WebsitePublishRollbackRequestDocument.FromRestoreRequest(
            tenantId,
            normalizedVersion,
            request,
            HasRestorableSnapshot(target) ? "completed" : "snapshot_missing",
            now);

        if (!HasRestorableSnapshot(target))
        {
            await _publishRollbackRequests.InsertOneAsync(requestDocument, cancellationToken: cancellationToken);
            return requestDocument.ToRestoreResponse(false, 0, 0);
        }

        using var session = await _publishHistory.Database.Client.StartSessionAsync(cancellationToken: cancellationToken);
        session.StartTransaction();
        try
        {
            if (target.SettingsSnapshot is not null)
            {
                await _settings.ReplaceOneAsync(
                    session,
                    item => item.Id == target.SettingsSnapshot.Id && item.TenantId == tenantKey,
                    target.SettingsSnapshot,
                    new ReplaceOptions { IsUpsert = true },
                    cancellationToken);
            }

            await _sliders.DeleteManyAsync(
                session,
                Builders<WebsiteSliderDocument>.Filter.Eq(item => item.TenantId, tenantKey),
                cancellationToken: cancellationToken);
            if (target.SliderSnapshots.Count > 0)
            {
                await _sliders.InsertManyAsync(session, target.SliderSnapshots, cancellationToken: cancellationToken);
            }

            await _pages.DeleteManyAsync(
                session,
                Builders<WebsitePageDocument>.Filter.Eq(item => item.TenantId, tenantKey),
                cancellationToken: cancellationToken);
            if (target.PageSnapshots.Count > 0)
            {
                await _pages.InsertManyAsync(session, target.PageSnapshots, cancellationToken: cancellationToken);
            }

            await _publishRollbackRequests.InsertOneAsync(session, requestDocument, cancellationToken: cancellationToken);
            await session.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await session.AbortTransactionAsync(cancellationToken);
            throw;
        }

        return requestDocument.ToRestoreResponse(
            target.SettingsSnapshot is not null,
            target.PageSnapshots.Count,
            target.SliderSnapshots.Count);
    }

    public async Task<WebsitePublishHistoryExportResponse> RecordPublishHistoryExportAsync(
        Guid tenantId,
        WebsitePublishHistoryExportRequest request,
        CancellationToken cancellationToken)
    {
        var tenantKey = ToTenantKey(tenantId);
        var itemCount = (int)await _publishHistory
            .CountDocumentsAsync(document => document.TenantId == tenantKey, cancellationToken: cancellationToken);
        var document = WebsitePublishHistoryExportRequestDocument.FromRequest(tenantId, request, itemCount, DateTime.UtcNow);

        await _publishExportRequests.InsertOneAsync(document, cancellationToken: cancellationToken);
        return document.ToResponse();
    }

    public async Task<IReadOnlyList<WebsitePublishHistoryExportResponse>> ListPublishHistoryExportsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        var tenantKey = ToTenantKey(tenantId);
        var documents = await _publishExportRequests
            .Find(document => document.TenantId == tenantKey)
            .SortByDescending(document => document.CreatedAtUtc)
            .Limit(limit)
            .ToListAsync(cancellationToken);

        return documents.Select(document => document.ToResponse()).ToArray();
    }

    private static string ToTenantKey(Guid tenantId) => tenantId.ToString("D");

    private static string ToSliderId(Guid tenantId, Guid slideId) => $"{ToTenantKey(tenantId)}:slider:{slideId:D}";

    private static string ToPageId(Guid tenantId, string pageKey) => $"{ToTenantKey(tenantId)}:page:{pageKey.Trim().ToLowerInvariant()}";

    private static string ToPublishHistoryId(Guid tenantId, string version) => $"{ToTenantKey(tenantId)}:publish:{version}";

    private static DateTimeOffset ToOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static string FormatPublishTime(WebsitePublishHistoryDocument? document)
    {
        return document is null
            ? "Chưa có thời điểm"
            : $"{DateTime.SpecifyKind(document.PublishedAtUtc, DateTimeKind.Utc):yyyy-MM-dd HH:mm:ss} UTC";
    }

    private static string FormatSnapshotInventory(WebsitePublishHistoryDocument? document)
    {
        if (document is null)
        {
            return "settings:0, pages:0, sliders:0";
        }

        var settingsCount = document.SettingsSnapshot is null ? 0 : 1;
        return $"settings:{settingsCount}, pages:{document.PageSnapshots.Count}, sliders:{document.SliderSnapshots.Count}";
    }

    private static string FormatSettingsSnapshot(WebsitePublishHistoryDocument? document)
    {
        var snapshot = document?.SettingsSnapshot;
        if (snapshot is null)
        {
            return "Chưa có settings snapshot";
        }

        var logoState = string.IsNullOrWhiteSpace(snapshot.LogoUrl) ? "không logo" : "có logo";
        var domainState = string.IsNullOrWhiteSpace(snapshot.CustomDomain) ? "không custom domain" : snapshot.CustomDomain;
        return $"{snapshot.ThemeKey}; {logoState}; {domainState}";
    }

    private static string FormatBrandAssetsSnapshot(WebsitePublishHistoryDocument? document)
    {
        var snapshot = document?.SettingsSnapshot;
        if (snapshot is null)
        {
            return "Chưa có brand asset snapshot";
        }

        var logoState = string.IsNullOrWhiteSpace(snapshot.LogoUrl) ? "logo:none" : "logo:set";
        var faviconState = string.IsNullOrWhiteSpace(snapshot.FaviconUrl) ? "favicon:none" : "favicon:set";
        var ogImageState = string.IsNullOrWhiteSpace(snapshot.SeoMeta.OgImageUrl) ? "og:none" : "og:set";
        return $"{logoState}; {faviconState}; {ogImageState}";
    }

    private static string FormatSeoMetaSnapshot(WebsitePublishHistoryDocument? document)
    {
        var seoMeta = document?.SettingsSnapshot?.SeoMeta;
        if (seoMeta is null)
        {
            return "Chưa có SEO snapshot";
        }

        var titleState = string.IsNullOrWhiteSpace(seoMeta.Title) ? "title:none" : $"title:{seoMeta.Title.Trim()}";
        var descriptionState = string.IsNullOrWhiteSpace(seoMeta.Description) ? "description:none" : "description:set";
        return $"{titleState}; {descriptionState}; keywords:{seoMeta.Keywords.Count}";
    }

    private static string FormatBrandColorsSnapshot(WebsitePublishHistoryDocument? document)
    {
        var colors = document?.SettingsSnapshot?.BrandColors ?? [];
        if (colors.Count == 0)
        {
            return "0 color";
        }

        var colorKeys = colors
            .Keys
            .Order(StringComparer.OrdinalIgnoreCase)
            .Take(5);
        return $"{colors.Count} color ({string.Join(", ", colorKeys)})";
    }

    private static string FormatContactInfoSnapshot(WebsitePublishHistoryDocument? document)
    {
        var contact = document?.SettingsSnapshot?.ContactInfo;
        if (contact is null)
        {
            return "Chưa có contact snapshot";
        }

        var fields = new[]
        {
            string.IsNullOrWhiteSpace(contact.Phone) ? null : "phone",
            string.IsNullOrWhiteSpace(contact.Email) ? null : "email",
            string.IsNullOrWhiteSpace(contact.Address) ? null : "address",
            string.IsNullOrWhiteSpace(contact.MapUrl) ? null : "map"
        }.Where(field => field is not null);
        return string.Join(", ", fields) is { Length: > 0 } summary ? summary : "0 contact field";
    }

    private static string FormatSocialLinksSnapshot(WebsitePublishHistoryDocument? document)
    {
        var links = document?.SettingsSnapshot?.SocialLinks ?? [];
        if (links.Count == 0)
        {
            return "0 social link";
        }

        var linkKeys = links
            .Keys
            .Order(StringComparer.OrdinalIgnoreCase)
            .Take(5);
        return $"{links.Count} social link ({string.Join(", ", linkKeys)})";
    }

    private static string FormatHomepageModulesSnapshot(WebsitePublishHistoryDocument? document)
    {
        var modules = document?.SettingsSnapshot?.HomepageModules ?? [];
        if (modules.Count == 0)
        {
            return "0 module";
        }

        var enabledCount = modules.Count(module => module.IsEnabled);
        var orderedKeys = modules
            .OrderBy(module => module.Order)
            .Take(5)
            .Select(module => $"{module.ModuleKey}:{(module.IsEnabled ? "on" : "off")}");
        return $"{enabledCount}/{modules.Count} module enabled ({string.Join(", ", orderedKeys)})";
    }

    private static string FormatNavigationItemsSnapshot(WebsitePublishHistoryDocument? document)
    {
        var items = document?.SettingsSnapshot?.NavigationItems ?? [];
        if (items.Count == 0)
        {
            return "0 navigation item";
        }

        var navCount = items.Count(item => item.ShowInNav);
        var footerCount = items.Count(item => item.ShowInFooter);
        var hiddenCount = items.Count(item => item.IsHidden);
        return $"{navCount} nav, {footerCount} footer, {hiddenCount} hidden of {items.Count} item";
    }

    private static string FormatPagesSnapshot(WebsitePublishHistoryDocument? document)
    {
        var pages = document?.PageSnapshots ?? [];
        if (pages.Count == 0)
        {
            return "0 page";
        }

        var statuses = pages
            .GroupBy(page => string.IsNullOrWhiteSpace(page.PublishStatus) ? "unknown" : page.PublishStatus.Trim())
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Key}:{group.Count()}");
        return $"{pages.Count} page ({string.Join(", ", statuses)})";
    }

    private static string FormatPageSectionsSnapshot(WebsitePublishHistoryDocument? document)
    {
        var pages = document?.PageSnapshots ?? [];
        var sections = pages
            .SelectMany(page => page.Sections)
            .ToArray();
        if (sections.Length == 0)
        {
            return "0 section";
        }

        var componentTypes = sections
            .GroupBy(section => string.IsNullOrWhiteSpace(section.ComponentType) ? "unknown" : section.ComponentType.Trim())
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.Ordinal)
            .Take(5)
            .Select(group => $"{group.Key}:{group.Count()}");
        return $"{sections.Length} section across {pages.Count} page ({string.Join(", ", componentTypes)})";
    }

    private static string FormatSlidersSnapshot(WebsitePublishHistoryDocument? document)
    {
        var sliders = document?.SliderSnapshots ?? [];
        if (sliders.Count == 0)
        {
            return "0 slider";
        }

        var enabledCount = sliders.Count(slider => slider.IsEnabled);
        return $"{enabledCount}/{sliders.Count} slider enabled";
    }

    private static string FormatSliderMediaSnapshot(WebsitePublishHistoryDocument? document)
    {
        var sliders = document?.SliderSnapshots ?? [];
        if (sliders.Count == 0)
        {
            return "0 slider media";
        }

        var imageCount = sliders.Count(slider => !string.IsNullOrWhiteSpace(slider.ImageUrl));
        var ctaCount = sliders.Count(slider =>
            !string.IsNullOrWhiteSpace(slider.CtaText) || !string.IsNullOrWhiteSpace(slider.CtaUrl));
        return $"{imageCount}/{sliders.Count} image set; {ctaCount}/{sliders.Count} CTA set";
    }

    private static string FormatSliderOrderSnapshot(WebsitePublishHistoryDocument? document)
    {
        var sliders = document?.SliderSnapshots ?? [];
        if (sliders.Count == 0)
        {
            return "0 slider order";
        }

        var orderedSlides = sliders
            .OrderBy(slider => slider.Order)
            .Take(5)
            .Select(slider => $"{slider.Order}:{slider.Title.Trim()}");
        return string.Join(", ", orderedSlides);
    }

    private static string FormatRestoreEligibilitySnapshot(WebsitePublishHistoryDocument? document)
    {
        if (document is null)
        {
            return "not restorable: missing publish history";
        }

        return HasRestorableSnapshot(document)
            ? $"restorable: settings:{(document.SettingsSnapshot is null ? 0 : 1)}, pages:{document.PageSnapshots.Count}, sliders:{document.SliderSnapshots.Count}"
            : "not restorable: missing settings/pages/sliders snapshot";
    }

    private static bool HasRestorableSnapshot(WebsitePublishHistoryDocument document)
    {
        return document.SettingsSnapshot is not null
            || document.PageSnapshots.Count > 0
            || document.SliderSnapshots.Count > 0;
    }

    private sealed class WebsiteSettingsDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        [BsonElement("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [BsonElement("theme_key")]
        public string ThemeKey { get; set; } = string.Empty;

        [BsonElement("logo_url")]
        public string? LogoUrl { get; set; }

        [BsonElement("favicon_url")]
        public string? FaviconUrl { get; set; }

        [BsonElement("brand_colors")]
        public Dictionary<string, string> BrandColors { get; set; } = [];

        [BsonElement("contact_info")]
        public WebsiteContactInfoDocument ContactInfo { get; set; } = new();

        [BsonElement("social_links")]
        public Dictionary<string, string> SocialLinks { get; set; } = [];

        [BsonElement("seo_meta")]
        public WebsiteSeoMetaDocument SeoMeta { get; set; } = new();

        [BsonElement("custom_domain")]
        public string? CustomDomain { get; set; }

        [BsonElement("homepage_modules")]
        public List<WebsiteHomepageModuleDocument> HomepageModules { get; set; } = [];

        [BsonElement("navigation_items")]
        public List<WebsiteNavigationItemDocument> NavigationItems { get; set; } = [];

        [BsonElement("updated_at_utc")]
        public DateTime UpdatedAtUtc { get; set; }

        public static WebsiteSettingsDocument FromRequest(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            DateTime now,
            IReadOnlyList<WebsiteHomepageModuleDocument>? existingHomepageModules = null,
            IReadOnlyList<WebsiteNavigationItemDocument>? existingNavigationItems = null)
        {
            return new WebsiteSettingsDocument
            {
                Id = $"{ToTenantKey(tenantId)}:settings",
                TenantId = ToTenantKey(tenantId),
                ThemeKey = request.ThemeKey.Trim(),
                LogoUrl = request.LogoUrl,
                FaviconUrl = request.FaviconUrl,
                BrandColors = request.BrandColors.ToDictionary(),
                ContactInfo = WebsiteContactInfoDocument.FromContract(request.ContactInfo),
                SocialLinks = request.SocialLinks.ToDictionary(),
                SeoMeta = WebsiteSeoMetaDocument.FromContract(request.SeoMeta),
                CustomDomain = request.CustomDomain,
                HomepageModules = request.HomepageModules is null
                    ? existingHomepageModules?.Select(WebsiteHomepageModuleDocument.Copy).ToList() ?? []
                    : request.HomepageModules
                        .OrderBy(module => module.Order)
                        .Select(WebsiteHomepageModuleDocument.FromContract)
                        .ToList(),
                NavigationItems = request.NavigationItems is null
                    ? existingNavigationItems?.Select(WebsiteNavigationItemDocument.Copy).ToList() ?? []
                    : request.NavigationItems
                        .OrderBy(item => item.Order)
                        .Select(WebsiteNavigationItemDocument.FromContract)
                        .ToList(),
                UpdatedAtUtc = now
            };
        }

        public WebsiteSettingsResponse ToResponse()
        {
            return new WebsiteSettingsResponse(
                Guid.Parse(TenantId),
                ThemeKey,
                LogoUrl,
                FaviconUrl,
                BrandColors,
                ContactInfo.ToContract(),
                SocialLinks,
                SeoMeta.ToContract(),
                CustomDomain,
                ToOffset(UpdatedAtUtc),
                HomepageModules
                    .OrderBy(module => module.Order)
                    .Select(module => module.ToContract())
                    .ToArray(),
                NavigationItems
                    .OrderBy(item => item.Order)
                    .Select(item => item.ToContract())
                    .ToArray());
        }
    }

    private sealed class WebsiteHomepageModuleDocument
    {
        [BsonElement("module_key")]
        public string ModuleKey { get; set; } = string.Empty;

        [BsonElement("label")]
        public string Label { get; set; } = string.Empty;

        [BsonElement("order")]
        public int Order { get; set; }

        [BsonElement("is_enabled")]
        public bool IsEnabled { get; set; }

        public WebsiteHomepageModule ToContract()
        {
            return new WebsiteHomepageModule(ModuleKey, Label, Order, IsEnabled);
        }

        public static WebsiteHomepageModuleDocument Copy(WebsiteHomepageModuleDocument module)
        {
            return new WebsiteHomepageModuleDocument
            {
                ModuleKey = module.ModuleKey,
                Label = module.Label,
                Order = module.Order,
                IsEnabled = module.IsEnabled
            };
        }

        public static WebsiteHomepageModuleDocument FromContract(WebsiteHomepageModule module)
        {
            return new WebsiteHomepageModuleDocument
            {
                ModuleKey = module.ModuleKey.Trim(),
                Label = module.Label.Trim(),
                Order = module.Order,
                IsEnabled = module.IsEnabled
            };
        }
    }

    private sealed class WebsiteNavigationItemDocument
    {
        [BsonElement("item_key")]
        public string ItemKey { get; set; } = string.Empty;

        [BsonElement("label")]
        public string Label { get; set; } = string.Empty;

        [BsonElement("order")]
        public int Order { get; set; }

        [BsonElement("level")]
        public int Level { get; set; }

        [BsonElement("show_in_nav")]
        public bool ShowInNav { get; set; }

        [BsonElement("show_in_footer")]
        public bool ShowInFooter { get; set; }

        [BsonElement("is_hidden")]
        public bool IsHidden { get; set; }

        public WebsiteNavigationItem ToContract()
        {
            return new WebsiteNavigationItem(ItemKey, Label, Order, Level, ShowInNav, ShowInFooter, IsHidden);
        }

        public static WebsiteNavigationItemDocument Copy(WebsiteNavigationItemDocument item)
        {
            return new WebsiteNavigationItemDocument
            {
                ItemKey = item.ItemKey,
                Label = item.Label,
                Order = item.Order,
                Level = item.Level,
                ShowInNav = item.ShowInNav,
                ShowInFooter = item.ShowInFooter,
                IsHidden = item.IsHidden
            };
        }

        public static WebsiteNavigationItemDocument FromContract(WebsiteNavigationItem item)
        {
            return new WebsiteNavigationItemDocument
            {
                ItemKey = item.ItemKey.Trim(),
                Label = item.Label.Trim(),
                Order = item.Order,
                Level = item.Level,
                ShowInNav = item.ShowInNav,
                ShowInFooter = item.ShowInFooter,
                IsHidden = item.IsHidden
            };
        }
    }

    private sealed class WebsiteSliderDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        [BsonElement("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [BsonElement("slide_id")]
        public string SlideId { get; set; } = string.Empty;

        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("subtitle")]
        public string? Subtitle { get; set; }

        [BsonElement("image_url")]
        public string ImageUrl { get; set; } = string.Empty;

        [BsonElement("cta_text")]
        public string? CtaText { get; set; }

        [BsonElement("cta_url")]
        public string? CtaUrl { get; set; }

        [BsonElement("order")]
        public int Order { get; set; }

        [BsonElement("is_enabled")]
        public bool IsEnabled { get; set; }

        [BsonElement("updated_at_utc")]
        public DateTime UpdatedAtUtc { get; set; }

        public static WebsiteSliderDocument FromRequest(Guid tenantId, Guid slideId, UpsertSliderRequest request, DateTime now)
        {
            return new WebsiteSliderDocument
            {
                Id = ToSliderId(tenantId, slideId),
                TenantId = ToTenantKey(tenantId),
                SlideId = slideId.ToString("D"),
                Title = request.Title.Trim(),
                Subtitle = request.Subtitle,
                ImageUrl = request.ImageUrl,
                CtaText = request.CtaText,
                CtaUrl = request.CtaUrl,
                Order = request.Order,
                IsEnabled = request.IsEnabled,
                UpdatedAtUtc = now
            };
        }

        public SliderResponse ToResponse()
        {
            return new SliderResponse(
                Guid.Parse(SlideId),
                Guid.Parse(TenantId),
                Title,
                Subtitle,
                ImageUrl,
                CtaText,
                CtaUrl,
                Order,
                IsEnabled);
        }
    }

    private sealed class WebsitePageDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        [BsonElement("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [BsonElement("page_key")]
        public string PageKey { get; set; } = string.Empty;

        [BsonElement("sections")]
        public List<WebsitePageSectionDocument> Sections { get; set; } = [];

        [BsonElement("publish_status")]
        public string PublishStatus { get; set; } = "draft";

        [BsonElement("last_modified_at_utc")]
        public DateTime LastModifiedAtUtc { get; set; }

        public static WebsitePageDocument FromRequest(Guid tenantId, string pageKey, UpsertWebsitePageRequest request, DateTime now)
        {
            var normalizedPageKey = pageKey.Trim().ToLowerInvariant();
            return new WebsitePageDocument
            {
                Id = ToPageId(tenantId, normalizedPageKey),
                TenantId = ToTenantKey(tenantId),
                PageKey = normalizedPageKey,
                Sections = request.Sections.Select(WebsitePageSectionDocument.FromContract).ToList(),
                PublishStatus = request.PublishStatus,
                LastModifiedAtUtc = now
            };
        }

        public WebsitePageResponse ToResponse()
        {
            return new WebsitePageResponse(
                Guid.Parse(TenantId),
                PageKey,
                Sections.Select(section => section.ToContract()).ToArray(),
                PublishStatus,
                ToOffset(LastModifiedAtUtc));
        }
    }

    private sealed class WebsitePublishHistoryDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        [BsonElement("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [BsonElement("version")]
        public string Version { get; set; } = string.Empty;

        [BsonElement("status")]
        public string Status { get; set; } = string.Empty;

        [BsonElement("published_at_utc")]
        public DateTime PublishedAtUtc { get; set; }

        [BsonElement("published_by")]
        public string? PublishedBy { get; set; }

        [BsonElement("settings_snapshot")]
        public WebsiteSettingsDocument? SettingsSnapshot { get; set; }

        [BsonElement("slider_snapshots")]
        public List<WebsiteSliderDocument> SliderSnapshots { get; set; } = [];

        [BsonElement("page_snapshots")]
        public List<WebsitePageDocument> PageSnapshots { get; set; } = [];
    }

    private sealed class WebsitePublishRollbackRequestDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        [BsonElement("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [BsonElement("source_version")]
        public string SourceVersion { get; set; } = string.Empty;

        [BsonElement("status")]
        public string Status { get; set; } = "queued";

        [BsonElement("requested_by")]
        public string RequestedBy { get; set; } = string.Empty;

        [BsonElement("audit_reason")]
        public string AuditReason { get; set; } = string.Empty;

        [BsonElement("created_at_utc")]
        public DateTime CreatedAtUtc { get; set; }

        public WebsitePublishRollbackResponse ToResponse()
        {
            return new WebsitePublishRollbackResponse(
                Guid.Parse(Id),
                Guid.Parse(TenantId),
                SourceVersion,
                Status,
                RequestedBy,
                AuditReason,
                ToOffset(CreatedAtUtc));
        }

        public WebsitePublishRestoreResponse ToRestoreResponse(
            bool restoredSettings,
            int restoredPages,
            int restoredSliders)
        {
            return new WebsitePublishRestoreResponse(
                Guid.Parse(Id),
                Guid.Parse(TenantId),
                SourceVersion,
                Status,
                restoredSettings,
                restoredPages,
                restoredSliders,
                RequestedBy,
                AuditReason,
                ToOffset(CreatedAtUtc));
        }

        public static WebsitePublishRollbackRequestDocument FromRestoreRequest(
            Guid tenantId,
            string sourceVersion,
            WebsitePublishRestoreRequest request,
            string status,
            DateTime now)
        {
            return new WebsitePublishRollbackRequestDocument
            {
                Id = Guid.NewGuid().ToString("D"),
                TenantId = ToTenantKey(tenantId),
                SourceVersion = sourceVersion,
                Status = status,
                RequestedBy = request.RequestedBy.Trim(),
                AuditReason = request.AuditReason.Trim(),
                CreatedAtUtc = now
            };
        }
    }

    private sealed class WebsitePublishHistoryExportRequestDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        [BsonElement("tenant_id")]
        public string TenantId { get; set; } = string.Empty;

        [BsonElement("status")]
        public string Status { get; set; } = "recorded";

        [BsonElement("format")]
        public string Format { get; set; } = "csv";

        [BsonElement("item_count")]
        public int ItemCount { get; set; }

        [BsonElement("requested_by")]
        public string RequestedBy { get; set; } = string.Empty;

        [BsonElement("audit_reason")]
        public string AuditReason { get; set; } = string.Empty;

        [BsonElement("created_at_utc")]
        public DateTime CreatedAtUtc { get; set; }

        public WebsitePublishHistoryExportResponse ToResponse()
        {
            return new WebsitePublishHistoryExportResponse(
                Guid.Parse(Id),
                Guid.Parse(TenantId),
                Status,
                Format,
                ItemCount,
                RequestedBy,
                AuditReason,
                ToOffset(CreatedAtUtc));
        }

        public static WebsitePublishHistoryExportRequestDocument FromRequest(
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            int itemCount,
            DateTime now)
        {
            return new WebsitePublishHistoryExportRequestDocument
            {
                Id = Guid.NewGuid().ToString("D"),
                TenantId = ToTenantKey(tenantId),
                Status = "recorded",
                Format = request.Format.Trim().ToLowerInvariant(),
                ItemCount = itemCount,
                RequestedBy = request.RequestedBy.Trim(),
                AuditReason = request.AuditReason.Trim(),
                CreatedAtUtc = now
            };
        }
    }

    private sealed class WebsiteContactInfoDocument
    {
        [BsonElement("phone")]
        public string? Phone { get; set; }

        [BsonElement("email")]
        public string? Email { get; set; }

        [BsonElement("address")]
        public string? Address { get; set; }

        [BsonElement("map_url")]
        public string? MapUrl { get; set; }

        public static WebsiteContactInfoDocument FromContract(WebsiteContactInfo value)
        {
            return new WebsiteContactInfoDocument
            {
                Phone = value.Phone,
                Email = value.Email,
                Address = value.Address,
                MapUrl = value.MapUrl
            };
        }

        public WebsiteContactInfo ToContract() => new(Phone, Email, Address, MapUrl);
    }

    private sealed class WebsiteSeoMetaDocument
    {
        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("keywords")]
        public List<string> Keywords { get; set; } = [];

        [BsonElement("og_image_url")]
        public string? OgImageUrl { get; set; }

        public static WebsiteSeoMetaDocument FromContract(WebsiteSeoMeta value)
        {
            return new WebsiteSeoMetaDocument
            {
                Title = value.Title,
                Description = value.Description,
                Keywords = value.Keywords.ToList(),
                OgImageUrl = value.OgImageUrl
            };
        }

        public WebsiteSeoMeta ToContract() => new(Title, Description, Keywords, OgImageUrl);
    }

    private sealed class WebsitePageSectionDocument
    {
        [BsonElement("section_key")]
        public string SectionKey { get; set; } = string.Empty;

        [BsonElement("component_type")]
        public string ComponentType { get; set; } = string.Empty;

        [BsonElement("content")]
        public Dictionary<string, string> Content { get; set; } = [];

        public static WebsitePageSectionDocument FromContract(WebsitePageSection value)
        {
            return new WebsitePageSectionDocument
            {
                SectionKey = value.SectionKey,
                ComponentType = value.ComponentType,
                Content = value.Content.ToDictionary()
            };
        }

        public WebsitePageSection ToContract() => new(SectionKey, ComponentType, Content);
    }
}
