using ClinicSaaS.Contracts.WebsiteCms;

namespace WebsiteCmsService.Application.Website;

/// <summary>
/// Port persistence cho Website CMS tenant-scoped data.
/// </summary>
public interface IWebsiteCmsRepository
{
    Task<WebsiteSettingsResponse?> GetSettingsAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<WebsiteSettingsResponse> UpsertSettingsAsync(Guid tenantId, UpsertWebsiteSettingsRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<SliderResponse>> ListSlidersAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<SliderResponse> UpsertSliderAsync(Guid tenantId, Guid? slideId, UpsertSliderRequest request, CancellationToken cancellationToken);

    Task<SliderResponse?> GetSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken);

    Task<SliderResponse?> DisableSliderAsync(Guid tenantId, Guid slideId, CancellationToken cancellationToken);

    Task<IReadOnlyList<WebsitePageResponse>> ListPagesAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<WebsitePageResponse?> GetPageAsync(Guid tenantId, string pageKey, CancellationToken cancellationToken);

    Task<WebsitePageResponse> UpsertPageAsync(Guid tenantId, string pageKey, UpsertWebsitePageRequest request, CancellationToken cancellationToken);

    Task<WebsitePublishResponse> PublishAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<IReadOnlyList<WebsitePublishHistoryItem>> GetPublishHistoryAsync(Guid tenantId, CancellationToken cancellationToken);

    Task<WebsitePublishDiffResponse?> GetPublishDiffAsync(Guid tenantId, string version, CancellationToken cancellationToken);

    Task<WebsitePublishRollbackResponse?> RequestPublishRollbackAsync(
        Guid tenantId,
        string version,
        WebsitePublishRollbackRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<WebsitePublishRollbackResponse>> ListPublishRollbackRequestsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken);

    Task<WebsitePublishRestoreResponse?> RestorePublishSnapshotAsync(
        Guid tenantId,
        string version,
        WebsitePublishRestoreRequest request,
        CancellationToken cancellationToken);

    Task<WebsitePublishHistoryExportResponse> RecordPublishHistoryExportAsync(
        Guid tenantId,
        WebsitePublishHistoryExportRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<WebsitePublishHistoryExportResponse>> ListPublishHistoryExportsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken);
}
