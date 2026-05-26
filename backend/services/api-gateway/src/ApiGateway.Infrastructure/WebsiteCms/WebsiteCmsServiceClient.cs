using System.Net.Http.Json;
using ApiGateway.Application.WebsiteCms;
using ClinicSaaS.Contracts.WebsiteCms;

namespace ApiGateway.Infrastructure.WebsiteCms;

/// <summary>
/// HTTP client implementation dung de API Gateway forward Website CMS APIs sang WebsiteCmsService.
/// </summary>
public sealed class WebsiteCmsServiceClient : IWebsiteCmsServiceClient
{
    private const string CorrelationIdHeaderName = "X-Correlation-Id";
    private const string TenantHeaderName = "X-Tenant-Id";

    private readonly HttpClient _httpClient;

    public WebsiteCmsServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public Task<HttpResponseMessage> GetWebsiteSettingsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/website/settings", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(
        Guid tenantId,
        UpsertWebsiteSettingsRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Put,
            $"/api/tenants/{tenantId}/website/settings",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    public Task<HttpResponseMessage> UploadLogoAsync(
        Guid tenantId,
        HttpContent content,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/website/assets/logos",
            tenantId,
            correlationId,
            cancellationToken,
            content);

    public Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/website/sliders", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> CreateSliderAsync(
        Guid tenantId,
        UpsertSliderRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/website/sliders",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    public Task<HttpResponseMessage> UpdateSliderAsync(
        Guid tenantId,
        Guid slideId,
        UpsertSliderRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Put,
            $"/api/tenants/{tenantId}/website/sliders/{slideId}",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    public Task<HttpResponseMessage> DeleteSliderAsync(Guid tenantId, Guid slideId, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Delete, $"/api/tenants/{tenantId}/website/sliders/{slideId}", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/website/pages", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetPageAsync(Guid tenantId, string pageKey, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/website/pages/{Uri.EscapeDataString(pageKey)}", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> UpsertPageAsync(
        Guid tenantId,
        string pageKey,
        UpsertWebsitePageRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Put,
            $"/api/tenants/{tenantId}/website/pages/{Uri.EscapeDataString(pageKey)}",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    public Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Post, $"/api/tenants/{tenantId}/website/publish", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        => SendTenantScopedAsync(HttpMethod.Get, $"/api/tenants/{tenantId}/website/publish-history", tenantId, correlationId, cancellationToken);

    public Task<HttpResponseMessage> RecordPublishHistoryExportAsync(
        Guid tenantId,
        WebsitePublishHistoryExportRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/website/publish-history/export-requests",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    public Task<HttpResponseMessage> ListPublishHistoryExportsAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/website/publish-history/export-requests?limit={limit.GetValueOrDefault(5)}",
            tenantId,
            correlationId,
            cancellationToken);

    public Task<HttpResponseMessage> GetPublishDiffAsync(
        Guid tenantId,
        string version,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/website/publish-history/{Uri.EscapeDataString(version)}/diff",
            tenantId,
            correlationId,
            cancellationToken);

    public Task<HttpResponseMessage> RequestPublishRollbackAsync(
        Guid tenantId,
        string version,
        WebsitePublishRollbackRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/website/publish-history/{Uri.EscapeDataString(version)}/rollback-requests",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    public Task<HttpResponseMessage> ListPublishRollbackRequestsAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/website/publish-history/rollback-requests?limit={limit.GetValueOrDefault(5)}",
            tenantId,
            correlationId,
            cancellationToken);

    public Task<HttpResponseMessage> RestorePublishSnapshotAsync(
        Guid tenantId,
        string version,
        WebsitePublishRestoreRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/website/publish-history/{Uri.EscapeDataString(version)}/restore",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));

    private Task<HttpResponseMessage> SendTenantScopedAsync(
        HttpMethod method,
        string path,
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken,
        HttpContent? content = null)
    {
        var message = new HttpRequestMessage(method, path)
        {
            Content = content
        };
        AddCorrelationId(message, correlationId);
        message.Headers.TryAddWithoutValidation(TenantHeaderName, tenantId.ToString());

        return _httpClient.SendAsync(message, cancellationToken);
    }

    private static void AddCorrelationId(HttpRequestMessage message, string? correlationId)
    {
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            message.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
        }
    }
}
