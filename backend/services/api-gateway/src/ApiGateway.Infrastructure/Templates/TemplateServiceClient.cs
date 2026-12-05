using System.Net.Http.Json;
using ApiGateway.Application.Templates;
using ClinicSaaS.Contracts.Templates;

namespace ApiGateway.Infrastructure.Templates;

/// <summary>
/// HTTP client implementation dùng để API Gateway forward Owner template APIs sang Template Service.
/// </summary>
public sealed class TemplateServiceClient : ITemplateServiceClient
{
    private const string CorrelationIdHeaderName = "X-Correlation-Id";
    private const string OwnerRoleHeaderName = "X-Owner-Role";
    private const string TenantHeaderName = "X-Tenant-Id";

    private readonly HttpClient _httpClient;

    public TemplateServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public Task<HttpResponseMessage> ListOwnerTemplatesAsync(
        string? search,
        string? specialty,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query.Add($"search={Uri.EscapeDataString(search.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            query.Add($"specialty={Uri.EscapeDataString(specialty.Trim())}");
        }

        var path = query.Count == 0
            ? "/api/owner/templates"
            : $"/api/owner/templates?{string.Join("&", query)}";

        var message = new HttpRequestMessage(HttpMethod.Get, path);
        AddOptionalHeader(message, OwnerRoleHeaderName, ownerRole);
        AddOptionalHeader(message, CorrelationIdHeaderName, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    public Task<HttpResponseMessage> ListTemplatesAsync(string? correlationId, CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, "/api/templates/");
        AddOptionalHeader(message, CorrelationIdHeaderName, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    public Task<HttpResponseMessage> GetTemplateAsync(
        string templateKey,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, $"/api/templates/{Uri.EscapeDataString(templateKey)}");
        AddOptionalHeader(message, CorrelationIdHeaderName, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    public Task<HttpResponseMessage> ApplyTemplateAsOwnerAsync(
        Guid tenantId,
        OwnerApplyTemplateRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Post, $"/api/owner/tenants/{tenantId}/template/apply")
        {
            Content = JsonContent.Create(request)
        };
        AddOptionalHeader(message, OwnerRoleHeaderName, ownerRole);
        AddOptionalHeader(message, CorrelationIdHeaderName, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    public Task<HttpResponseMessage> ApplyTemplateAsync(
        Guid tenantId,
        ApplyTemplateRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/template/apply",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));
    }

    public Task<HttpResponseMessage> GetActiveTemplateAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendTenantScopedAsync(
            HttpMethod.Get,
            $"/api/tenants/{tenantId}/template/active",
            tenantId,
            correlationId,
            cancellationToken);
    }

    public Task<HttpResponseMessage> PreviewDiffAsync(
        Guid tenantId,
        ApplyTemplateRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        return SendTenantScopedAsync(
            HttpMethod.Post,
            $"/api/tenants/{tenantId}/template/preview-diff",
            tenantId,
            correlationId,
            cancellationToken,
            JsonContent.Create(request));
    }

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
        AddOptionalHeader(message, TenantHeaderName, tenantId.ToString());
        AddOptionalHeader(message, CorrelationIdHeaderName, correlationId);

        return _httpClient.SendAsync(message, cancellationToken);
    }

    private static void AddOptionalHeader(HttpRequestMessage message, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }
    }
}
