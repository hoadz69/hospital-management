using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using BillingService.Application.Billing;
using Microsoft.Extensions.Options;

namespace BillingService.Infrastructure.Billing;

/// <summary>
/// HTTP provider client gửi refund request tới payment provider khi worker được bật bằng cấu hình runtime.
/// </summary>
public sealed class HttpBillingRefundProviderClient : IBillingRefundProviderClient
{
    private static readonly string[] ReferenceProperties =
    [
        "providerReference",
        "refundReference",
        "refundId",
        "id",
        "reference"
    ];

    private readonly HttpClient _httpClient;
    private readonly BillingRefundProviderWorkerOptions _options;

    /// <summary>
    /// Khởi tạo HTTP refund provider client.
    /// </summary>
    /// <param name="httpClient">HttpClient do DI cấu hình timeout.</param>
    /// <param name="options">Options chứa endpoint và API key env name.</param>
    public HttpBillingRefundProviderClient(
        HttpClient httpClient,
        IOptions<BillingRefundProviderWorkerOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<BillingRefundProviderResult> RefundAsync(
        BillingRefundProviderWorkItem item,
        CancellationToken cancellationToken)
    {
        if (!_options.HasUsableHttpProviderConfiguration())
        {
            return BillingRefundProviderResult.Failure(
                "billing_refund_provider.http_config_missing",
                "Billing refund HTTP provider configuration is missing or invalid.");
        }

        JsonNode? providerPayload;
        try
        {
            providerPayload = JsonNode.Parse(item.ProviderPayloadJson);
        }
        catch (JsonException)
        {
            return BillingRefundProviderResult.Failure(
                "billing_refund_provider.payload_invalid",
                "Billing refund provider payload is not valid JSON.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, _options.ResolveRefundEndpoint())
        {
            Content = JsonContent.Create(new JsonObject
            {
                ["outboxId"] = JsonValue.Create(item.OutboxId),
                ["tenantId"] = JsonValue.Create(item.TenantId),
                ["operationId"] = JsonValue.Create(item.OperationId),
                ["refundLedgerId"] = JsonValue.Create(item.RefundLedgerId),
                ["invoiceId"] = JsonValue.Create(item.InvoiceId),
                ["attemptCount"] = JsonValue.Create(item.AttemptCount),
                ["providerPayload"] = providerPayload
            })
        };

        AddApiKeyHeader(request);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return BillingRefundProviderResult.Failure(
                $"billing_refund_provider.http_{(int)response.StatusCode}",
                "Billing refund provider returned a non-success HTTP status.");
        }

        var providerReference = await ResolveProviderReferenceAsync(response, cancellationToken);
        return BillingRefundProviderResult.Success(providerReference ?? $"http:{item.OutboxId:N}");
    }

    private void AddApiKeyHeader(HttpRequestMessage request)
    {
        var apiKey = string.IsNullOrWhiteSpace(_options.ApiKeyEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(_options.ApiKeyEnvironmentVariable);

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
                    && jsonValue.TryGetValue<string>(out var reference))
                {
                    if (!string.IsNullOrWhiteSpace(reference))
                    {
                        return reference.Trim();
                    }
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
