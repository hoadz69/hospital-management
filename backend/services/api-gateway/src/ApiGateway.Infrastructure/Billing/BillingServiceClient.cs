using ApiGateway.Application.Billing;
using ClinicSaaS.Contracts.Billing;
using System.Net.Http.Json;

namespace ApiGateway.Infrastructure.Billing;

/// <summary>
/// HTTP client forward-only tu API Gateway sang BillingService.
/// </summary>
public sealed class BillingServiceClient : IBillingServiceClient
{
    private readonly HttpClient _httpClient;

    public BillingServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> GetTenantBillingAsync(
        Guid tenantId,
        string? paymentStatus,
        string? paymentMethod,
        string? paymentWindow,
        string? paymentAmountBand,
        string? invoiceStatus,
        string? invoiceDueState,
        string? invoiceIssuedWindow,
        string? invoiceAmountBand,
        string? planChangeToPlan,
        string? planChangeFromPlan,
        string? planChangeReason,
        string? planChangeDirection,
        string? planChangeWindow,
        string? usageMetric,
        string? usageLimitState,
        string? usageUnit,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = BuildQueryString(
            ("paymentStatus", paymentStatus),
            ("paymentMethod", paymentMethod),
            ("paymentWindow", paymentWindow),
            ("paymentAmountBand", paymentAmountBand),
            ("invoiceStatus", invoiceStatus),
            ("invoiceDueState", invoiceDueState),
            ("invoiceIssuedWindow", invoiceIssuedWindow),
            ("invoiceAmountBand", invoiceAmountBand),
            ("planChangeToPlan", planChangeToPlan),
            ("planChangeFromPlan", planChangeFromPlan),
            ("planChangeReason", planChangeReason),
            ("planChangeDirection", planChangeDirection),
            ("planChangeWindow", planChangeWindow),
            ("usageMetric", usageMetric),
            ("usageLimitState", usageLimitState),
            ("usageUnit", usageUnit));
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing{query}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetTenantBillingInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetTenantBillingPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/payments/{paymentId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetTenantBillingPlanChangeAsync(
        Guid tenantId,
        Guid planChangeId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/plan-changes/{planChangeId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetTenantBillingUsageAsync(
        Guid tenantId,
        Guid usageId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/usage/{usageId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreateBillingOperationAsync(
        Guid tenantId,
        string operationType,
        TenantBillingOperationRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var path = $"/api/owner/tenants/{tenantId}/billing/{ToOperationPath(operationType)}";
        var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(request)
        };
        AddForwardHeaders(message, ownerRole, correlationId);

        return await _httpClient.SendAsync(message, cancellationToken);
    }

    public async Task<HttpResponseMessage> ListBillingOperationsAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? operationType,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var path = $"/api/owner/tenants/{tenantId}/billing/operation-requests{BuildQueryString(
            ("limit", limit?.ToString()),
            ("status", status),
            ("operationType", operationType))}";
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingOperationSummaryAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/operation-requests/summary");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingOperationAsync(
        Guid tenantId,
        Guid operationId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingOperationMetadataAsync(
        Guid tenantId,
        Guid operationId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/metadata");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CancelBillingOperationAsync(
        Guid tenantId,
        Guid operationId,
        TenantBillingOperationCancelRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/cancel")
        {
            Content = JsonContent.Create(request)
        };
        AddForwardHeaders(message, ownerRole, correlationId);

        return await _httpClient.SendAsync(message, cancellationToken);
    }

    public async Task<HttpResponseMessage> RetryBillingOperationAsync(
        Guid tenantId,
        Guid operationId,
        TenantBillingOperationRetryRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/retry")
        {
            Content = JsonContent.Create(request)
        };
        AddForwardHeaders(message, ownerRole, correlationId);

        return await _httpClient.SendAsync(message, cancellationToken);
    }

    public async Task<HttpResponseMessage> ListBillingRefundLedgerAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var path = $"/api/owner/tenants/{tenantId}/billing/refund-ledger{BuildQueryString(
            ("limit", limit?.ToString()),
            ("status", status))}";
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingRefundLedgerSummaryAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/refund-ledger/summary");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingRefundLedgerAsync(
        Guid tenantId,
        Guid refundLedgerId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/refund-ledger/{refundLedgerId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> ListBillingRefundProviderOutboxAsync(
        Guid tenantId,
        int? limit,
        string? status,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = new List<string>();
        if (limit is not null)
        {
            query.Add($"limit={limit.Value}");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query.Add($"status={Uri.EscapeDataString(status)}");
        }

        var path = query.Count == 0
            ? $"/api/owner/tenants/{tenantId}/billing/refund-provider-outbox"
            : $"/api/owner/tenants/{tenantId}/billing/refund-provider-outbox?{string.Join("&", query)}";
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingRefundProviderOutboxSummaryAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/summary");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetBillingRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}");
        AddForwardHeaders(request, ownerRole, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> RetryBillingRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        TenantBillingRefundProviderOutboxRetryRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}/retry")
        {
            Content = JsonContent.Create(request)
        };
        AddForwardHeaders(message, ownerRole, correlationId);

        return await _httpClient.SendAsync(message, cancellationToken);
    }

    public async Task<HttpResponseMessage> CancelBillingRefundProviderOutboxAsync(
        Guid tenantId,
        Guid outboxId,
        TenantBillingRefundProviderOutboxCancelRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}/cancel")
        {
            Content = JsonContent.Create(request)
        };
        AddForwardHeaders(message, ownerRole, correlationId);

        return await _httpClient.SendAsync(message, cancellationToken);
    }

    private static void AddForwardHeaders(HttpRequestMessage request, string? ownerRole, string? correlationId)
    {
        if (!string.IsNullOrWhiteSpace(ownerRole))
            request.Headers.TryAddWithoutValidation("X-Owner-Role", ownerRole);
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
    }

    private static string BuildQueryString(params (string Name, string? Value)[] values)
    {
        var query = values
            .Where(item => !string.IsNullOrWhiteSpace(item.Value))
            .Select(item => $"{Uri.EscapeDataString(item.Name)}={Uri.EscapeDataString(item.Value!)}")
            .ToArray();

        return query.Length == 0 ? string.Empty : $"?{string.Join("&", query)}";
    }

    private static string ToOperationPath(string operationType)
    {
        return operationType switch
        {
            "export" => "export-requests",
            "reminder" => "reminder-requests",
            "refund" => "refund-requests",
            "plan-change" => "plan-change-requests",
            "suspension-review" => "suspension-requests",
            _ => throw new ArgumentOutOfRangeException(nameof(operationType), operationType, "Unsupported billing operation type.")
        };
    }
}
