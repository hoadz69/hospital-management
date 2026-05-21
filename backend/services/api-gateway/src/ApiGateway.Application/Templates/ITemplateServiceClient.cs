using ClinicSaaS.Contracts.Templates;

namespace ApiGateway.Application.Templates;

/// <summary>
/// Port HTTP client để API Gateway forward Owner template requests sang Template Service.
/// </summary>
public interface ITemplateServiceClient
{
    /// <summary>
    /// Forward yêu cầu Owner Super Admin apply template cho một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant nhận template.</param>
    /// <param name="request">Payload Owner apply template đã được Gateway nhận.</param>
    /// <param name="ownerRole">Header role Owner cần forward để Template Service kiểm tra.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service để Gateway preserve status/body.</returns>
    Task<HttpResponseMessage> ApplyTemplateAsOwnerAsync(
        Guid tenantId,
        OwnerApplyTemplateRequest request,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);
}
