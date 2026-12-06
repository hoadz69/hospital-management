using ApiGateway.Application.Tenants;
using ClinicSaaS.Contracts.Tenancy;
using System.Net.Http.Json;

namespace ApiGateway.Infrastructure.Tenants;

/// <summary>
/// HTTP client implementation dùng để API Gateway forward tenant APIs sang Tenant Service.
/// </summary>
public sealed class TenantServiceClient : ITenantServiceClient, IOwnerTenantOnboardingServiceClient
{
    private const string CorrelationIdHeaderName = "X-Correlation-Id";
    private const string OwnerActorHeaderName = "X-Owner-Actor";
    private const string OwnerRoleHeaderName = "X-Owner-Role";
    private const string TenantHeaderName = "X-Tenant-Id";

    private readonly HttpClient _httpClient;

    /// <summary>
    /// Khởi tạo client với HttpClient đã được cấu hình base address trong DI.
    /// </summary>
    /// <param name="httpClient">HttpClient typed client trỏ tới Tenant Service.</param>
    public TenantServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Forward request tạo tenant tới Tenant Service.
    /// </summary>
    /// <param name="request">Payload tạo tenant từ Owner Super Admin.</param>
    /// <param name="correlationId">Correlation id cần propagate nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    public Task<HttpResponseMessage> CreateTenantAsync(
        CreateTenantRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/tenants")
        {
            Content = JsonContent.Create(request)
        };
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <summary>
    /// Forward request liệt kê tenant tới Tenant Service.
    /// </summary>
    /// <param name="status">Filter trạng thái tenant nếu caller truyền.</param>
    /// <param name="search">Từ khóa tìm kiếm nếu caller truyền.</param>
    /// <param name="limit">Số bản ghi tối đa nếu caller truyền.</param>
    /// <param name="offset">Vị trí bắt đầu trang nếu caller truyền.</param>
    /// <param name="correlationId">Correlation id cần propagate nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    public Task<HttpResponseMessage> ListTenantsAsync(
        string? status,
        string? search,
        int? limit,
        int? offset,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Get,
            BuildListTenantsPath(status, search, limit, offset));
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <summary>
    /// Forward request đọc chi tiết tenant tới Tenant Service.
    /// </summary>
    /// <param name="tenantId">Định danh tenant cần đọc.</param>
    /// <param name="correlationId">Correlation id cần propagate nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    public Task<HttpResponseMessage> GetTenantByIdAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}");
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> GetPublicTenantStatusAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, $"/api/public/tenants/{tenantId}/status");
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <summary>
    /// Forward request đổi trạng thái tenant tới Tenant Service.
    /// </summary>
    /// <param name="tenantId">Định danh tenant cần cập nhật.</param>
    /// <param name="request">Payload chứa trạng thái mới.</param>
    /// <param name="correlationId">Correlation id cần propagate nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    public Task<HttpResponseMessage> UpdateTenantStatusAsync(
        Guid tenantId,
        UpdateTenantStatusRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Patch, $"/api/tenants/{tenantId}/status")
        {
            Content = JsonContent.Create(request)
        };
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListTenantDomainDnsSslStatesAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/domains",
            tenantId,
            correlationId,
            cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> RetryTenantDomainDnsAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/domains/{domainId}/dns-retry",
            tenantId,
            correlationId,
            cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> GetTenantDomainSslStatusAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/domains/{domainId}/ssl-status",
            tenantId,
            correlationId,
            cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> RequestTenantDomainSslIssuanceAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/domains/{domainId}/ssl-request",
            tenantId,
            correlationId,
            cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListOwnerPlansAsync(string? correlationId, CancellationToken cancellationToken)
        => SendOwnerGetAsync("/api/owner/plans", correlationId, cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListOwnerModulesAsync(string? correlationId, CancellationToken cancellationToken)
        => SendOwnerGetAsync("/api/owner/modules", correlationId, cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListOwnerTenantPlanAssignmentsAsync(
        string? correlationId,
        CancellationToken cancellationToken)
        => SendOwnerGetAsync("/api/owner/tenant-plan-assignments", correlationId, cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> BulkChangeOwnerTenantPlansAsync(
        BulkChangeTenantPlanRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, "/api/owner/tenant-plan-assignments/bulk-change")
        {
            Content = JsonContent.Create(request)
        };
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListOwnerAuditLogsAsync(
        string? severity,
        string? action,
        string? tenant,
        string? search,
        int? limit,
        int? offset,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = new List<string>();
        AddQuery(query, nameof(severity), severity);
        AddQuery(query, nameof(action), action);
        AddQuery(query, nameof(tenant), tenant);
        AddQuery(query, nameof(search), search);
        AddQuery(query, nameof(limit), limit?.ToString());
        AddQuery(query, nameof(offset), offset?.ToString());

        var path = query.Count == 0
            ? "/api/owner/audit-logs"
            : $"/api/owner/audit-logs?{string.Join("&", query)}";

        var message = new HttpRequestMessage(HttpMethod.Get, path);
        AddOwnerRole(message, ownerRole);
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> GetOwnerPlatformSettingsAsync(
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/owner/platform-settings");
        AddOwnerRole(message, ownerRole);
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> UpdateOwnerPlatformSettingsAsync(
        UpdateOwnerPlatformSettingsRequest request,
        string? ownerRole,
        string? ownerActor,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Put, "/api/owner/platform-settings")
        {
            Content = JsonContent.Create(request)
        };
        AddOwnerRole(message, ownerRole);
        AddOwnerActor(message, ownerActor);
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> GetTenantSystemSettingsAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
        => SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/system-settings",
            tenantId,
            correlationId,
            cancellationToken);

    /// <inheritdoc />
    public Task<HttpResponseMessage> UpdateTenantSystemSettingsAsync(
        Guid tenantId,
        UpsertTenantSystemSettingsRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/tenants/{tenantId}/system-settings")
        {
            Content = JsonContent.Create(request)
        };
        AddCorrelationId(message, correlationId);
        message.Headers.TryAddWithoutValidation(TenantHeaderName, tenantId.ToString());

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> CreateOnboardingOperationAsync(
        Guid tenantId,
        string operationType,
        TenantOnboardingOperationRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/owner/tenants/{tenantId}/onboarding/{ToOnboardingOperationPath(operationType)}")
        {
            Content = JsonContent.Create(request)
        };
        AddOwnerRole(message, ownerRole);
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListOnboardingOperationsAsync(
        Guid tenantId,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/owner/tenants/{tenantId}/onboarding/operation-requests");
        AddOwnerRole(message, ownerRole);
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    private Task<HttpResponseMessage> SendOwnerGetAsync(
        string path,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, path);
        AddCorrelationId(message, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    private Task<HttpResponseMessage> SendTenantScopedAsync(
        HttpMethod method,
        string path,
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(method, path);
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

    private static void AddOwnerRole(HttpRequestMessage message, string? ownerRole)
    {
        if (!string.IsNullOrWhiteSpace(ownerRole))
        {
            message.Headers.TryAddWithoutValidation(OwnerRoleHeaderName, ownerRole);
        }
    }

    private static void AddOwnerActor(HttpRequestMessage message, string? ownerActor)
    {
        if (!string.IsNullOrWhiteSpace(ownerActor))
        {
            message.Headers.TryAddWithoutValidation(OwnerActorHeaderName, ownerActor);
        }
    }

    private static string ToOnboardingOperationPath(string operationType)
    {
        return operationType switch
        {
            "template-apply" => "template-apply-requests",
            "logo-upload" => "logo-upload-requests",
            "custom-domain" => "custom-domain-requests",
            "admin-invite" => "admin-invite-requests",
            _ => throw new ArgumentOutOfRangeException(nameof(operationType), operationType, "Unsupported onboarding operation type.")
        };
    }

    private static string BuildListTenantsPath(string? status, string? search, int? limit, int? offset)
    {
        var query = new List<string>();
        AddQuery(query, nameof(status), status);
        AddQuery(query, nameof(search), search);
        AddQuery(query, nameof(limit), limit?.ToString());
        AddQuery(query, nameof(offset), offset?.ToString());

        return query.Count == 0
            ? "/api/tenants"
            : $"/api/tenants?{string.Join("&", query)}";
    }

    private static void AddQuery(ICollection<string> query, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}");
        }
    }
}
