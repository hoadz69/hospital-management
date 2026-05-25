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

    private readonly IMongoCollection<WebsiteSettingsDocument> _settings;
    private readonly IMongoCollection<WebsiteSliderDocument> _sliders;
    private readonly IMongoCollection<WebsitePageDocument> _pages;
    private readonly IMongoCollection<WebsitePublishHistoryDocument> _publishHistory;
    private readonly IMongoCollection<WebsitePublishRollbackRequestDocument> _publishRollbackRequests;

    public MongoWebsiteCmsRepository(IMongoDatabase database)
    {
        _settings = database.GetCollection<WebsiteSettingsDocument>(SettingsCollectionName);
        _sliders = database.GetCollection<WebsiteSliderDocument>(SlidersCollectionName);
        _pages = database.GetCollection<WebsitePageDocument>(PagesCollectionName);
        _publishHistory = database.GetCollection<WebsitePublishHistoryDocument>(PublishHistoryCollectionName);
        _publishRollbackRequests = database.GetCollection<WebsitePublishRollbackRequestDocument>(PublishRollbackRequestsCollectionName);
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
        var document = WebsiteSettingsDocument.FromRequest(tenantId, request, DateTime.UtcNow);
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
        var document = new WebsitePublishHistoryDocument
        {
            Id = ToPublishHistoryId(tenantId, version),
            TenantId = ToTenantKey(tenantId),
            Version = version,
            Status = "published",
            PublishedAtUtc = now,
            PublishedBy = "clinic-admin"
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
            .Select(document => new WebsitePublishHistoryItem(
                document.Version,
                document.Status,
                ToOffset(document.PublishedAtUtc),
                document.PublishedBy))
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
                new WebsitePublishDiffRow("published_by", "Published by", previous?.PublishedBy ?? "Chưa có actor", target.PublishedBy ?? "Website CMS")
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

        [BsonElement("updated_at_utc")]
        public DateTime UpdatedAtUtc { get; set; }

        public static WebsiteSettingsDocument FromRequest(Guid tenantId, UpsertWebsiteSettingsRequest request, DateTime now)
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
                ToOffset(UpdatedAtUtc));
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
