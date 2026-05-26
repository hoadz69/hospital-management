using ApiGateway.Application.Reports;

namespace ApiGateway.Infrastructure.Reports;

/// <summary>
/// Forward-only HTTP client gọi Report Service từ API Gateway.
/// </summary>
public sealed class ReportServiceClient : IReportServiceClient
{
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Tạo client với HttpClient đã gắn base URL Report Service.
    /// </summary>
    /// <param name="httpClient">HttpClient do DI cấu hình.</param>
    public ReportServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListReportExportRequestsAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/reports/export-requests{query}");
        AddCorrelation(request, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> GetReportExportRequestAsync(
        Guid tenantId,
        Guid exportRequestId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/reports/export-requests/{exportRequestId}");
        AddCorrelation(request, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> RegisterReportExportRequestAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/reports/export-requests")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new("application/json");
        AddCorrelation(request, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static void AddCorrelation(HttpRequestMessage request, string? correlationId)
    {
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
        }
    }
}
