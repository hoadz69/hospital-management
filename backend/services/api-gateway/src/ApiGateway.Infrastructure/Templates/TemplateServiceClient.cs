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

    private readonly HttpClient _httpClient;

    public TemplateServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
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

    private static void AddOptionalHeader(HttpRequestMessage message, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }
    }
}
