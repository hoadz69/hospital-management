using ClinicSaaS.Contracts.Templates;

namespace ApiGateway.Application.Templates;

/// <summary>
/// Port HTTP client để API Gateway forward Owner template requests sang Template Service.
/// </summary>
public interface ITemplateServiceClient
{
    /// <summary>
    /// Forward yêu cầu đọc danh mục Global Template Library cấp Owner sang Template Service.
    /// </summary>
    /// <param name="search">Từ khóa tìm kiếm theo key, tên hoặc chuyên khoa nếu có.</param>
    /// <param name="specialty">Bộ lọc chuyên khoa hoặc `all` nếu có.</param>
    /// <param name="ownerRole">Header role Owner cần forward để Template Service kiểm tra.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service.</returns>
    Task<HttpResponseMessage> ListOwnerTemplatesAsync(
        string? search,
        string? specialty,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward yêu cầu đọc registry template toàn platform sang Template Service.
    /// </summary>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service.</returns>
    Task<HttpResponseMessage> ListTemplatesAsync(string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward yêu cầu đọc chi tiết một template sang Template Service.
    /// </summary>
    /// <param name="templateKey">Khóa template cần đọc.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service.</returns>
    Task<HttpResponseMessage> GetTemplateAsync(string templateKey, string? correlationId, CancellationToken cancellationToken);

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

    /// <summary>
    /// Forward yêu cầu Clinic Admin apply template trong tenant của họ sang Template Service.
    /// </summary>
    /// <param name="tenantId">Tenant nhận template.</param>
    /// <param name="request">Payload apply template của Clinic Admin.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service.</returns>
    Task<HttpResponseMessage> ApplyTemplateAsync(
        Guid tenantId,
        ApplyTemplateRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward yêu cầu đọc active template tenant sang Template Service.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc active template.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service.</returns>
    Task<HttpResponseMessage> GetActiveTemplateAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward yêu cầu preview diff template tenant sang Template Service.
    /// </summary>
    /// <param name="tenantId">Tenant cần preview diff.</param>
    /// <param name="request">Payload template/mode cần preview.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HTTP response gốc từ Template Service.</returns>
    Task<HttpResponseMessage> PreviewDiffAsync(
        Guid tenantId,
        ApplyTemplateRequest request,
        string? correlationId,
        CancellationToken cancellationToken);
}
