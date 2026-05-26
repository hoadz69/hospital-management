using ClinicSaaS.Contracts.WebsiteCms;

namespace ApiGateway.Application.WebsiteCms;

/// <summary>
/// Port HTTP client de API Gateway forward Website CMS tenant-scoped requests sang WebsiteCmsService.
/// </summary>
public interface IWebsiteCmsServiceClient
{
    Task<HttpResponseMessage> GetWebsiteSettingsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(Guid tenantId, UpsertWebsiteSettingsRequest request, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> UploadLogoAsync(Guid tenantId, HttpContent content, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> CreateSliderAsync(Guid tenantId, UpsertSliderRequest request, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> UpdateSliderAsync(Guid tenantId, Guid slideId, UpsertSliderRequest request, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> DeleteSliderAsync(Guid tenantId, Guid slideId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> GetPageAsync(Guid tenantId, string pageKey, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> UpsertPageAsync(Guid tenantId, string pageKey, UpsertWebsitePageRequest request, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> RecordPublishHistoryExportAsync(
        Guid tenantId,
        WebsitePublishHistoryExportRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<HttpResponseMessage> ListPublishHistoryExportsAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<HttpResponseMessage> GetPublishDiffAsync(Guid tenantId, string version, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> RequestPublishRollbackAsync(
        Guid tenantId,
        string version,
        WebsitePublishRollbackRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<HttpResponseMessage> ListPublishRollbackRequestsAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    Task<HttpResponseMessage> RestorePublishSnapshotAsync(
        Guid tenantId,
        string version,
        WebsitePublishRestoreRequest request,
        string? correlationId,
        CancellationToken cancellationToken);
}
