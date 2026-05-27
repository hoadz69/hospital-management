using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using NotificationService.Application.Notifications;

namespace NotificationService.Infrastructure.Delivery;

/// <summary>
/// HTTP provider client gửi SMS hoặc Zalo OA notification khi worker được bật bằng cấu hình runtime.
/// </summary>
public sealed class HttpNotificationDeliveryProviderClient : INotificationDeliveryProviderClient
{
    private static readonly string[] ReferenceProperties =
    [
        "providerReference",
        "messageId",
        "notificationId",
        "id",
        "reference"
    ];

    private readonly HttpClient _httpClient;
    private readonly NotificationDeliveryWorkerOptions _options;

    /// <summary>
    /// Khởi tạo HTTP notification provider client.
    /// </summary>
    /// <param name="httpClient">HttpClient do DI cấu hình timeout.</param>
    /// <param name="options">Options chứa endpoint SMS/Zalo và API key env name.</param>
    public HttpNotificationDeliveryProviderClient(
        HttpClient httpClient,
        IOptions<NotificationDeliveryWorkerOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<NotificationDeliveryProviderResult> DeliverAsync(
        NotificationDeliveryWorkItem item,
        CancellationToken cancellationToken)
    {
        if (string.Equals(item.Channel, "in-app", StringComparison.OrdinalIgnoreCase))
        {
            return NotificationDeliveryProviderResult.Success($"local-in-app:{item.OutboxId:N}");
        }

        var targetChannel = _options.IsSmsHttpProvider ? "sms" : "zalo-oa";
        if (!string.Equals(item.Channel, targetChannel, StringComparison.OrdinalIgnoreCase))
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.channel_unsupported",
                $"Notification delivery provider does not support channel '{item.Channel}'.");
        }

        if ((_options.IsSmsHttpProvider && !_options.HasUsableSmsHttpConfiguration())
            || (_options.IsZaloHttpProvider && !_options.HasUsableZaloHttpConfiguration()))
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.http_config_missing",
                "Notification delivery HTTP provider configuration is missing or invalid.");
        }

        JsonNode? providerPayload;
        try
        {
            providerPayload = JsonNode.Parse(item.ProviderPayloadJson);
        }
        catch (JsonException)
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.payload_invalid",
                "Notification delivery provider payload is not valid JSON.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.ResolveHttpProviderEndpoint())
        {
            Content = JsonContent.Create(new JsonObject
            {
                ["outboxId"] = JsonValue.Create(item.OutboxId),
                ["tenantId"] = JsonValue.Create(item.TenantId),
                ["sourceType"] = JsonValue.Create(item.SourceType),
                ["sourceId"] = JsonValue.Create(item.SourceId),
                ["eventId"] = JsonValue.Create(item.EventId),
                ["eventLabel"] = JsonValue.Create(item.EventLabel),
                ["channel"] = JsonValue.Create(item.Channel),
                ["providerPayload"] = providerPayload
            })
        };

        AddApiKeyHeader(request);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return NotificationDeliveryProviderResult.Failure(
                $"notification_delivery_provider.http_{(int)response.StatusCode}",
                "Notification delivery provider returned a non-success HTTP status.");
        }

        var providerReference = await ResolveProviderReferenceAsync(response, cancellationToken);
        return NotificationDeliveryProviderResult.Success(providerReference ?? $"{targetChannel}:http:{item.OutboxId:N}");
    }

    private void AddApiKeyHeader(HttpRequestMessage request)
    {
        var environmentVariable = _options.IsSmsHttpProvider
            ? _options.SmsApiKeyEnvironmentVariable
            : _options.ZaloApiKeyEnvironmentVariable;
        var apiKey = string.IsNullOrWhiteSpace(environmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(environmentVariable);

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.TryAddWithoutValidation(_options.ApiKeyHeaderName!, apiKey);
        }
    }

    private static async Task<string?> ResolveProviderReferenceAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength == 0)
        {
            return null;
        }

        try
        {
            var payload = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken);
            if (payload is null)
            {
                return null;
            }

            foreach (var propertyName in ReferenceProperties)
            {
                if (payload.TryGetPropertyValue(propertyName, out var value)
                    && value is JsonValue jsonValue
                    && jsonValue.TryGetValue<string>(out var reference)
                    && !string.IsNullOrWhiteSpace(reference))
                {
                    return reference.Trim();
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }
}
