using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApiGateway.Application.Billing;
using ClinicSaaS.Contracts.Billing;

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

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListClinicInvoicesAsync(
        Guid tenantId,
        string? status,
        string? search,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = BuildQueryString(
            ("status", status),
            ("search", search),
            ("limit", limit?.ToString()));
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/clinic-billing/invoices{query}");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> GetClinicInvoiceAsync(
        Guid tenantId,
        Guid invoiceId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> CreateClinicInvoiceAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/clinic-billing/invoices")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> ListClinicPaymentsAsync(
        Guid tenantId,
        string? status,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = BuildQueryString(
            ("status", status),
            ("limit", limit?.ToString()));
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/clinic-billing/payments{query}");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> CollectClinicPaymentAsync(
        Guid tenantId,
        Guid invoiceId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/clinic-billing/invoices/{invoiceId}/payments")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> RequestClinicPaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-requests")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> CompleteClinicPaymentRefundAsync(
        Guid tenantId,
        Guid paymentId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/clinic-billing/payments/{paymentId}/refund-complete")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HttpResponseMessage> GetClinicBillingRevenueAsync(
        Guid tenantId,
        string? range,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = BuildQueryString(("range", range));
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/clinic-billing/revenue{query}");
        AddTenantHeaders(request, tenantId, correlationId);

        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static void AddTenantHeaders(HttpRequestMessage request, Guid tenantId, string? correlationId)
    {
        request.Headers.TryAddWithoutValidation("X-Tenant-Id", tenantId.ToString());
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
        }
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
