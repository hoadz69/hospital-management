using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.WebsiteCms;

namespace WebsiteCmsService.Application.Website;

/// <summary>
/// Handler Application cho Website CMS, bao ve tenant scope va uy quyen persistence qua repository.
/// </summary>
public sealed class WebsiteCmsHandler(
    ITenantContextAccessor tenantContextAccessor,
    IWebsiteCmsRepository repository)
{
    private static readonly string[] AllowedPageKeys = ["home", "about", "services", "doctors", "pricing", "contact", "faq", "blog"];

    public async Task<Result<WebsiteSettingsResponse>> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsiteSettingsResponse>.Failure(scopeError);
        }

        var settings = await repository.GetSettingsAsync(tenantId, cancellationToken)
            ?? BuildDefaultSettings(tenantId);

        if (settings.HomepageModules is null || settings.HomepageModules.Count == 0)
        {
            settings = settings with { HomepageModules = BuildDefaultHomepageModules() };
        }

        if (settings.NavigationItems is null || settings.NavigationItems.Count == 0)
        {
            settings = settings with { NavigationItems = BuildDefaultNavigationItems() };
        }

        return Result<WebsiteSettingsResponse>.Success(settings);
    }

    public async Task<Result<WebsiteSettingsResponse>> UpsertSettingsAsync(
        Guid tenantId,
        UpsertWebsiteSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsiteSettingsResponse>.Failure(scopeError);
        }

        if (request is null)
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("request", "Request body is required."));
        }

        if (string.IsNullOrWhiteSpace(request.ThemeKey))
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("themeKey", "Theme key is required."));
        }

        if (request.BrandColors is null)
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("brandColors", "Brand colors are required."));
        }

        if (request.ContactInfo is null)
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("contactInfo", "Contact info is required."));
        }

        if (request.SeoMeta is null)
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("seoMeta", "SEO metadata is required."));
        }

        if (request.HomepageModules?.Any(module =>
            string.IsNullOrWhiteSpace(module.ModuleKey)
            || string.IsNullOrWhiteSpace(module.Label)
            || module.Order < 0) == true)
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("homepageModules", "Homepage modules require key, label and non-negative order."));
        }

        if (request.NavigationItems?.Any(item =>
            string.IsNullOrWhiteSpace(item.ItemKey)
            || string.IsNullOrWhiteSpace(item.Label)
            || item.Order < 0
            || item.Level < 0) == true)
        {
            return Result<WebsiteSettingsResponse>.Failure(WebsiteCmsContractErrors.Validation("navigationItems", "Navigation items require key, label, non-negative order and level."));
        }

        var response = await repository.UpsertSettingsAsync(tenantId, request, cancellationToken);
        return Result<WebsiteSettingsResponse>.Success(response);
    }

    public async Task<Result<SliderListResponse>> ListSlidersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<SliderListResponse>.Failure(scopeError);
        }

        var sliders = await repository.ListSlidersAsync(tenantId, cancellationToken);
        return Result<SliderListResponse>.Success(new SliderListResponse(sliders));
    }

    public async Task<Result<SliderResponse>> UpsertSliderAsync(
        Guid tenantId,
        Guid? slideId,
        UpsertSliderRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<SliderResponse>.Failure(scopeError);
        }

        if (request is null)
        {
            return Result<SliderResponse>.Failure(WebsiteCmsContractErrors.Validation("request", "Request body is required."));
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return Result<SliderResponse>.Failure(WebsiteCmsContractErrors.Validation("title", "Slider title is required."));
        }

        if (string.IsNullOrWhiteSpace(request.ImageUrl))
        {
            return Result<SliderResponse>.Failure(WebsiteCmsContractErrors.Validation("imageUrl", "Slider imageUrl is required."));
        }

        if (request.Order < 0)
        {
            return Result<SliderResponse>.Failure(WebsiteCmsContractErrors.Validation("order", "Slider order must be zero or greater."));
        }

        var response = await repository.UpsertSliderAsync(tenantId, slideId, request, cancellationToken);
        return Result<SliderResponse>.Success(response);
    }

    public async Task<Result<SliderResponse>> DeleteSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<SliderResponse>.Failure(scopeError);
        }

        var response = await repository.DisableSliderAsync(tenantId, slideId, cancellationToken);
        return response is null
            ? Result<SliderResponse>.Failure(WebsiteCmsContractErrors.NotFound("Website slider"))
            : Result<SliderResponse>.Success(response);
    }

    public async Task<Result<WebsitePageListResponse>> ListPagesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePageListResponse>.Failure(scopeError);
        }

        var pages = await repository.ListPagesAsync(tenantId, cancellationToken);
        return Result<WebsitePageListResponse>.Success(new WebsitePageListResponse(pages));
    }

    public async Task<Result<WebsitePageResponse>> GetPageAsync(Guid tenantId, string pageKey, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePageResponse>.Failure(scopeError);
        }

        if (!IsAllowedPage(pageKey))
        {
            return Result<WebsitePageResponse>.Failure(WebsiteCmsContractErrors.NotFound("Website page"));
        }

        var normalizedPageKey = NormalizePageKey(pageKey);
        var page = await repository.GetPageAsync(tenantId, normalizedPageKey, cancellationToken)
            ?? BuildDefaultPage(tenantId, normalizedPageKey);

        if (string.Equals(normalizedPageKey, "home", StringComparison.Ordinal)
            && (page.Sections is null || page.Sections.Count == 0))
        {
            page = page with { Sections = BuildDefaultHomeSections() };
        }

        return Result<WebsitePageResponse>.Success(page);
    }

    public async Task<Result<WebsitePageResponse>> UpsertPageAsync(
        Guid tenantId,
        string pageKey,
        UpsertWebsitePageRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePageResponse>.Failure(scopeError);
        }

        if (!IsAllowedPage(pageKey))
        {
            return Result<WebsitePageResponse>.Failure(WebsiteCmsContractErrors.NotFound("Website page"));
        }

        if (request is null)
        {
            return Result<WebsitePageResponse>.Failure(WebsiteCmsContractErrors.Validation("request", "Request body is required."));
        }

        if (request.Sections is null || request.Sections.Count == 0)
        {
            return Result<WebsitePageResponse>.Failure(WebsiteCmsContractErrors.Validation("sections", "At least one section is required."));
        }

        if (request.Sections.Any(section =>
            section is null
            || string.IsNullOrWhiteSpace(section.SectionKey)
            || string.IsNullOrWhiteSpace(section.ComponentType)))
        {
            return Result<WebsitePageResponse>.Failure(WebsiteCmsContractErrors.Validation("sections", "Each page section requires a non-empty sectionKey and componentType."));
        }

        var response = await repository.UpsertPageAsync(tenantId, NormalizePageKey(pageKey), request, cancellationToken);
        return Result<WebsitePageResponse>.Success(response);
    }

    public async Task<Result<WebsitePublishResponse>> PublishAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishResponse>.Failure(scopeError);
        }

        var response = await repository.PublishAsync(tenantId, cancellationToken);
        return Result<WebsitePublishResponse>.Success(response);
    }

    public async Task<Result<WebsitePublishHistoryResponse>> GetPublishHistoryAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishHistoryResponse>.Failure(scopeError);
        }

        var history = await repository.GetPublishHistoryAsync(tenantId, cancellationToken);
        return Result<WebsitePublishHistoryResponse>.Success(new WebsitePublishHistoryResponse(history));
    }

    public async Task<Result<WebsitePublishDiffResponse>> GetPublishDiffAsync(
        Guid tenantId,
        string version,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishDiffResponse>.Failure(scopeError);
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            return Result<WebsitePublishDiffResponse>.Failure(WebsiteCmsContractErrors.Validation("version", "Publish version is required."));
        }

        var diff = await repository.GetPublishDiffAsync(tenantId, version.Trim(), cancellationToken);
        return diff is null
            ? Result<WebsitePublishDiffResponse>.Failure(WebsiteCmsContractErrors.NotFound("Website publish version"))
            : Result<WebsitePublishDiffResponse>.Success(diff);
    }

    public async Task<Result<WebsitePublishRollbackResponse>> RequestPublishRollbackAsync(
        Guid tenantId,
        string version,
        WebsitePublishRollbackRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishRollbackResponse>.Failure(scopeError);
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            return Result<WebsitePublishRollbackResponse>.Failure(WebsiteCmsContractErrors.Validation("version", "Publish version is required."));
        }

        if (request is null)
        {
            return Result<WebsitePublishRollbackResponse>.Failure(WebsiteCmsContractErrors.Validation("request", "Request body is required."));
        }

        if (string.IsNullOrWhiteSpace(request.RequestedBy))
        {
            return Result<WebsitePublishRollbackResponse>.Failure(WebsiteCmsContractErrors.Validation("requestedBy", "RequestedBy is required."));
        }

        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<WebsitePublishRollbackResponse>.Failure(WebsiteCmsContractErrors.Validation("auditReason", "Audit reason is required."));
        }

        var response = await repository.RequestPublishRollbackAsync(tenantId, version.Trim(), request, cancellationToken);
        return response is null
            ? Result<WebsitePublishRollbackResponse>.Failure(WebsiteCmsContractErrors.NotFound("Website publish version"))
            : Result<WebsitePublishRollbackResponse>.Success(response);
    }

    public async Task<Result<WebsitePublishRollbackHistoryResponse>> ListPublishRollbackRequestsAsync(
        Guid tenantId,
        int? limit,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishRollbackHistoryResponse>.Failure(scopeError);
        }

        var items = await repository.ListPublishRollbackRequestsAsync(tenantId, ClampHistoryLimit(limit), cancellationToken);
        return Result<WebsitePublishRollbackHistoryResponse>.Success(new WebsitePublishRollbackHistoryResponse(items));
    }

    public async Task<Result<WebsitePublishRestoreResponse>> RestorePublishSnapshotAsync(
        Guid tenantId,
        string version,
        WebsitePublishRestoreRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishRestoreResponse>.Failure(scopeError);
        }

        if (string.IsNullOrWhiteSpace(version))
        {
            return Result<WebsitePublishRestoreResponse>.Failure(WebsiteCmsContractErrors.Validation("version", "Publish version is required."));
        }

        if (request is null)
        {
            return Result<WebsitePublishRestoreResponse>.Failure(WebsiteCmsContractErrors.Validation("request", "Request body is required."));
        }

        if (string.IsNullOrWhiteSpace(request.RequestedBy))
        {
            return Result<WebsitePublishRestoreResponse>.Failure(WebsiteCmsContractErrors.Validation("requestedBy", "RequestedBy is required."));
        }

        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<WebsitePublishRestoreResponse>.Failure(WebsiteCmsContractErrors.Validation("auditReason", "Audit reason is required."));
        }

        var response = await repository.RestorePublishSnapshotAsync(tenantId, version.Trim(), request, cancellationToken);
        return response is null
            ? Result<WebsitePublishRestoreResponse>.Failure(WebsiteCmsContractErrors.NotFound("Website publish version"))
            : Result<WebsitePublishRestoreResponse>.Success(response);
    }

    public async Task<Result<WebsitePublishHistoryExportResponse>> RecordPublishHistoryExportAsync(
        Guid tenantId,
        WebsitePublishHistoryExportRequest request,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishHistoryExportResponse>.Failure(scopeError);
        }

        if (request is null)
        {
            return Result<WebsitePublishHistoryExportResponse>.Failure(WebsiteCmsContractErrors.Validation("request", "Request body is required."));
        }

        if (string.IsNullOrWhiteSpace(request.RequestedBy))
        {
            return Result<WebsitePublishHistoryExportResponse>.Failure(WebsiteCmsContractErrors.Validation("requestedBy", "RequestedBy is required."));
        }

        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<WebsitePublishHistoryExportResponse>.Failure(WebsiteCmsContractErrors.Validation("auditReason", "Audit reason is required."));
        }

        if (string.IsNullOrWhiteSpace(request.Format))
        {
            return Result<WebsitePublishHistoryExportResponse>.Failure(WebsiteCmsContractErrors.Validation("format", "Export format is required."));
        }

        var response = await repository.RecordPublishHistoryExportAsync(tenantId, request, cancellationToken);
        return Result<WebsitePublishHistoryExportResponse>.Success(response);
    }

    public async Task<Result<WebsitePublishHistoryExportListResponse>> ListPublishHistoryExportsAsync(
        Guid tenantId,
        int? limit,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsitePublishHistoryExportListResponse>.Failure(scopeError);
        }

        var items = await repository.ListPublishHistoryExportsAsync(tenantId, ClampHistoryLimit(limit), cancellationToken);
        return Result<WebsitePublishHistoryExportListResponse>.Success(new WebsitePublishHistoryExportListResponse(items));
    }

    private static int ClampHistoryLimit(int? limit)
    {
        return Math.Clamp(limit.GetValueOrDefault(5), 1, 25);
    }

    private Error? ValidateTenantScope(Guid tenantId)
    {
        return string.Equals(
            tenantContextAccessor.Current.TenantId,
            tenantId.ToString(),
            StringComparison.OrdinalIgnoreCase)
            ? null
            : WebsiteCmsContractErrors.TenantMismatch;
    }

    private static WebsiteSettingsResponse BuildDefaultSettings(Guid tenantId)
    {
        return new WebsiteSettingsResponse(
            tenantId,
            "dental",
            "/assets/demo/logo.svg",
            "/assets/demo/favicon.ico",
            new Dictionary<string, string>
            {
                ["primary"] = "#0E7C86",
                ["secondary"] = "#2563EB",
                ["surface"] = "#F8FAFC"
            },
            new WebsiteContactInfo("1900-0000", "hello@demo.clinicos.local", "123 Clinic Street", null),
            new Dictionary<string, string> { ["facebook"] = "https://social.example/clinic" },
            new WebsiteSeoMeta("Demo Clinic", "Website CMS default settings for Clinic SaaS.", ["clinic", "healthcare"]),
            "demo.clinicos.local",
            DateTimeOffset.UtcNow,
            BuildDefaultHomepageModules(),
            BuildDefaultNavigationItems());
    }

    /// <summary>
    /// Danh sách module trang chủ mặc định theo đúng thứ tự hiển thị chuẩn cho Website Builder và Public Web.
    /// </summary>
    public static IReadOnlyList<WebsiteHomepageModule> BuildDefaultHomepageModules() =>
    [
        new WebsiteHomepageModule("hero", "Hero & Giới thiệu", 1, true),
        new WebsiteHomepageModule("services", "Dịch vụ nổi bật", 2, true),
        new WebsiteHomepageModule("doctors", "Đội ngũ bác sĩ", 3, true),
        new WebsiteHomepageModule("stats", "Chỉ số nổi bật", 4, true),
        new WebsiteHomepageModule("testimonials", "Cảm nhận khách hàng", 5, true),
        new WebsiteHomepageModule("booking-cta", "Đặt lịch nhanh", 6, true),
        new WebsiteHomepageModule("faq", "Câu hỏi thường gặp", 7, true),
        new WebsiteHomepageModule("blog", "Bài viết sức khỏe", 8, true),
        new WebsiteHomepageModule("contact", "Liên hệ & Bản đồ", 9, true)
    ];

    /// <summary>
    /// Danh sách navigation item mặc định cho Website CMS.
    /// </summary>
    public static IReadOnlyList<WebsiteNavigationItem> BuildDefaultNavigationItems() =>
    [
        new WebsiteNavigationItem("home", "Home", 1, 0, true, false, false),
        new WebsiteNavigationItem("services", "Services", 2, 0, true, false, false),
        new WebsiteNavigationItem("doctors", "Doctors", 3, 0, true, false, false),
        new WebsiteNavigationItem("about", "About", 4, 0, true, false, false),
        new WebsiteNavigationItem("blog", "Blog", 5, 0, false, true, false),
        new WebsiteNavigationItem("privacy", "Privacy policy", 6, 0, false, false, true)
    ];

    /// <summary>
    /// Danh sách section mặc định của trang chủ <c>home</c> khi tenant chưa tùy biến nội dung.
    /// </summary>
    public static IReadOnlyList<WebsitePageSection> BuildDefaultHomeSections() =>
    [
        new WebsitePageSection(
            "hero",
            "HeroPrimary",
            new Dictionary<string, string>
            {
                ["title"] = "Chăm sóc sức khỏe chuẩn mực cho gia đình bạn",
                ["subtitle"] = "Đội ngũ bác sĩ chuyên khoa tận tâm, đặt lịch trực tuyến nhanh chóng và minh bạch.",
                ["ctaLabel"] = "Đặt lịch ngay",
                ["ctaUrl"] = "/booking",
                ["layout"] = "split-hero",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "services",
            "ServiceGrid",
            new Dictionary<string, string>
            {
                ["title"] = "Dịch vụ chuyên khoa nổi bật",
                ["subtitle"] = "Danh mục dịch vụ khám và điều trị được đồng bộ trực tiếp từ phòng khám.",
                ["layout"] = "grid-3",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "doctors",
            "DoctorShowcase",
            new Dictionary<string, string>
            {
                ["title"] = "Đội ngũ bác sĩ phụ trách",
                ["subtitle"] = "Bác sĩ giàu kinh nghiệm lâm sàng, đồng hành xuyên suốt cùng người bệnh.",
                ["layout"] = "grid-3",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "stats",
            "ClinicStatsBar",
            new Dictionary<string, string>
            {
                ["title"] = "Năng lực phục vụ thực tế",
                ["patientsServed"] = "2.400+",
                ["satisfactionRate"] = "98%",
                ["layout"] = "row-4",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "testimonials",
            "PatientTestimonials",
            new Dictionary<string, string>
            {
                ["title"] = "Cảm nhận từ bệnh nhân",
                ["subtitle"] = "Đánh giá thực tế sau trải nghiệm thăm khám tại phòng khám.",
                ["layout"] = "cards-3",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "booking-cta",
            "BookingCallout",
            new Dictionary<string, string>
            {
                ["title"] = "Sẵn sàng đặt lịch thăm khám?",
                ["subtitle"] = "Chọn bác sĩ và khung giờ phù hợp chỉ trong vài bước.",
                ["ctaLabel"] = "Đặt lịch khám",
                ["ctaUrl"] = "/booking",
                ["layout"] = "banner",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "faq",
            "FaqAccordion",
            new Dictionary<string, string>
            {
                ["title"] = "Câu hỏi thường gặp",
                ["subtitle"] = "Giải đáp quy trình đặt lịch, bảo hiểm và chuẩn bị trước khi khám.",
                ["layout"] = "accordion",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "blog",
            "HealthArticles",
            new Dictionary<string, string>
            {
                ["title"] = "Kiến thức sức khỏe & Tin tức",
                ["subtitle"] = "Cập nhật hướng dẫn chăm sóc sức khỏe từ đội ngũ chuyên môn.",
                ["layout"] = "grid-3",
                ["isVisible"] = "true"
            }),
        new WebsitePageSection(
            "contact",
            "ClinicContactMap",
            new Dictionary<string, string>
            {
                ["title"] = "Liên hệ & Chỉ đường",
                ["subtitle"] = "Hỗ trợ tư vấn lịch khám và tiếp nhận phản hồi bệnh nhân.",
                ["layout"] = "split-contact",
                ["isVisible"] = "true"
            })
    ];

    private static WebsitePageResponse BuildDefaultPage(Guid tenantId, string pageKey)
    {
        var sections = string.Equals(pageKey, "home", StringComparison.OrdinalIgnoreCase)
            ? BuildDefaultHomeSections()
            : [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Demo Clinic" })];

        return new WebsitePageResponse(
            tenantId,
            pageKey,
            sections,
            "draft",
            DateTimeOffset.UtcNow);
    }

    private static bool IsAllowedPage(string pageKey)
    {
        return AllowedPageKeys.Contains(pageKey.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    private static string NormalizePageKey(string pageKey) => pageKey.Trim().ToLowerInvariant();
}
