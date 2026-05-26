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
            [
                new WebsiteHomepageModule("intro", "Giới thiệu phòng khám", 1, true),
                new WebsiteHomepageModule("services", "Dịch vụ nổi bật", 2, true),
                new WebsiteHomepageModule("doctors", "Bác sĩ phụ trách", 3, true),
                new WebsiteHomepageModule("articles", "Bài viết sức khỏe", 4, false)
            ],
            [
                new WebsiteNavigationItem("home", "Home", 1, 0, true, false, false),
                new WebsiteNavigationItem("services", "Services", 2, 0, true, false, false),
                new WebsiteNavigationItem("doctors", "Doctors", 3, 0, true, false, false),
                new WebsiteNavigationItem("about", "About", 4, 0, true, false, false),
                new WebsiteNavigationItem("blog", "Blog", 5, 0, false, true, false),
                new WebsiteNavigationItem("privacy", "Privacy policy", 6, 0, false, false, true)
            ]);
    }

    private static WebsitePageResponse BuildDefaultPage(Guid tenantId, string pageKey)
    {
        return new WebsitePageResponse(
            tenantId,
            pageKey,
            [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Demo Clinic" })],
            "draft",
            DateTimeOffset.UtcNow);
    }

    private static bool IsAllowedPage(string pageKey)
    {
        return AllowedPageKeys.Contains(pageKey.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    private static string NormalizePageKey(string pageKey) => pageKey.Trim().ToLowerInvariant();
}
