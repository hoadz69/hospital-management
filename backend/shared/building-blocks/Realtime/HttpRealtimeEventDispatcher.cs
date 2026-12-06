using System.Net.Http.Json;
using ClinicSaaS.Contracts.Realtime;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicSaaS.BuildingBlocks.Realtime;

/// <summary>
/// Dispatcher gửi sự kiện realtime qua HTTP POST nội bộ tới Realtime Gateway với timeout giới hạn 2 giây và cơ chế fail-safe không ném lỗi.
/// </summary>
public sealed class HttpRealtimeEventDispatcher : IRealtimeEventDispatcher
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly RealtimeDispatcherOptions _options;
    private readonly ILogger<HttpRealtimeEventDispatcher> _logger;

    /// <summary>
    /// Khởi tạo dispatcher gửi sự kiện realtime qua <see cref="IHttpClientFactory"/>.
    /// </summary>
    /// <param name="httpClientFactory">Factory tạo HttpClient đã cấu hình BaseAddress và Timeout.</param>
    /// <param name="options">Tùy chọn URL và khóa xác thực nội bộ của Realtime Gateway.</param>
    /// <param name="logger">Logger ghi cảnh báo khi gửi realtime thất bại hoặc quá hạn.</param>
    public HttpRealtimeEventDispatcher(
        IHttpClientFactory httpClientFactory,
        IOptions<RealtimeDispatcherOptions> options,
        ILogger<HttpRealtimeEventDispatcher> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task DispatchAsync(
        Guid tenantId,
        string eventName,
        object? payload = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty || !ClinicRealtimeEventNames.IsSupported(eventName))
        {
            _logger.LogWarning(
                "Skipped invalid realtime dispatch request. TenantId={TenantId}, EventName={EventName}",
                tenantId,
                eventName);
            return;
        }

        var normalizedEventName = eventName.Trim();
        var normalizedCorrelationId = string.IsNullOrWhiteSpace(correlationId)
            ? null
            : correlationId.Trim();

        try
        {
            var client = _httpClientFactory.CreateClient(RealtimeDispatcherOptions.HttpClientName);
            if (client.BaseAddress is null
                && !string.IsNullOrWhiteSpace(_options.BaseUrl)
                && Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var fallbackBaseUri))
            {
                client.BaseAddress = fallbackBaseUri;
            }

            if (client.BaseAddress is null)
            {
                _logger.LogWarning(
                    "Realtime gateway BaseAddress is not configured. TenantId={TenantId}, EventName={EventName}",
                    tenantId,
                    normalizedEventName);
                return;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, RealtimeDispatcherOptions.InternalPublishPath)
            {
                Content = JsonContent.Create(new PublishRealtimeEventRequest(
                    tenantId,
                    normalizedEventName,
                    payload,
                    normalizedCorrelationId,
                    DateTimeOffset.UtcNow))
            };

            if (!string.IsNullOrWhiteSpace(_options.InternalApiKey))
            {
                request.Headers.TryAddWithoutValidation(
                    RealtimeDispatcherOptions.InternalApiKeyHeaderName,
                    _options.InternalApiKey);
            }

            if (!string.IsNullOrWhiteSpace(normalizedCorrelationId))
            {
                request.Headers.TryAddWithoutValidation(
                    RealtimeDispatcherOptions.CorrelationIdHeaderName,
                    normalizedCorrelationId);
            }

            var effectiveTimeout = _options.Timeout > TimeSpan.Zero
                ? _options.Timeout
                : TimeSpan.FromSeconds(2);
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(effectiveTimeout);

            using var response = await client.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Realtime gateway returned non-success status {StatusCode} for TenantId={TenantId}, EventName={EventName}.",
                    (int)response.StatusCode,
                    tenantId,
                    normalizedEventName);
            }
        }
        catch (Exception ex)
        {
            // Bắt mọi lỗi HTTP/timeout để tuyệt đối không làm fail giao dịch DB chính của caller.
            _logger.LogWarning(
                ex,
                "Realtime event dispatch failed safely without failing caller transaction. TenantId={TenantId}, EventName={EventName}",
                tenantId,
                normalizedEventName);
        }
    }
}
