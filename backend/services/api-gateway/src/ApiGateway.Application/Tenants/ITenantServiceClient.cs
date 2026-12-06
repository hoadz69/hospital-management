using ClinicSaaS.Contracts.Tenancy;

namespace ApiGateway.Application.Tenants;

/// <summary>
/// Port HTTP client để API Gateway forward tenant management requests sang Tenant Service.
/// </summary>
public interface ITenantServiceClient
{
    /// <summary>
    /// Gửi request tạo tenant sang Tenant Service.
    /// </summary>
    /// <param name="request">Payload tạo tenant từ Owner Super Admin.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service để gateway giữ status/body tương thích.</returns>
    Task<HttpResponseMessage> CreateTenantAsync(
        CreateTenantRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gửi request liệt kê tenant sang Tenant Service.
    /// </summary>
    /// <param name="status">Filter trạng thái tenant nếu caller truyền.</param>
    /// <param name="search">Từ khóa tìm kiếm nếu caller truyền.</param>
    /// <param name="limit">Số bản ghi tối đa nếu caller truyền.</param>
    /// <param name="offset">Vị trí bắt đầu trang nếu caller truyền.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service để gateway giữ status/body tương thích.</returns>
    Task<HttpResponseMessage> ListTenantsAsync(
        string? status,
        string? search,
        int? limit,
        int? offset,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gửi request đọc chi tiết tenant sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Định danh tenant cần đọc.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service để gateway giữ status/body tương thích.</returns>
    Task<HttpResponseMessage> GetTenantByIdAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đọc trạng thái công khai của một tenant sang Tenant Service.
    /// </summary>
    Task<HttpResponseMessage> GetPublicTenantStatusAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gửi request đổi trạng thái tenant sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Định danh tenant cần cập nhật.</param>
    /// <param name="request">Payload chứa trạng thái mới.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service để gateway giữ status/body tương thích.</returns>
    Task<HttpResponseMessage> UpdateTenantStatusAsync(
        Guid tenantId,
        UpdateTenantStatusRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request doc DNS/SSL state cua cac domain thuoc tenant sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Tenant dang duoc Owner Admin mo detail.</param>
    /// <param name="correlationId">Correlation id can propagate sang Tenant Service neu co.</param>
    /// <param name="cancellationToken">Token huy request forwarding.</param>
    /// <returns>HTTP response goc tu Tenant Service.</returns>
    Task<HttpResponseMessage> ListTenantDomainDnsSslStatesAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request retry DNS cho mot domain sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can retry DNS.</param>
    /// <param name="correlationId">Correlation id can propagate sang Tenant Service neu co.</param>
    /// <param name="cancellationToken">Token huy request forwarding.</param>
    /// <returns>HTTP response goc tu Tenant Service.</returns>
    Task<HttpResponseMessage> RetryTenantDomainDnsAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request doc SSL state cua mot domain sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can doc SSL state.</param>
    /// <param name="correlationId">Correlation id can propagate sang Tenant Service neu co.</param>
    /// <param name="cancellationToken">Token huy request forwarding.</param>
    /// <returns>HTTP response goc tu Tenant Service.</returns>
    Task<HttpResponseMessage> GetTenantDomainSslStatusAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request queue SSL pending state cua mot domain sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Tenant so huu domain.</param>
    /// <param name="domainId">Domain can request SSL issuance.</param>
    /// <param name="correlationId">Correlation id can propagate sang Tenant Service neu co.</param>
    /// <param name="cancellationToken">Token huy request forwarding.</param>
    /// <returns>HTTP response goc tu Tenant Service.</returns>
    Task<HttpResponseMessage> RequestTenantDomainSslIssuanceAsync(
        Guid tenantId,
        Guid domainId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đọc owner plan catalog sang Tenant Service.
    /// </summary>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> ListOwnerPlansAsync(string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đọc owner module matrix sang Tenant Service.
    /// </summary>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> ListOwnerModulesAsync(string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đọc owner tenant-plan assignments sang Tenant Service.
    /// </summary>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> ListOwnerTenantPlanAssignmentsAsync(string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward request bulk-change owner tenant plan sang Tenant Service.
    /// </summary>
    /// <param name="request">Payload bulk-change do Owner Admin gửi lên.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> BulkChangeOwnerTenantPlansAsync(
        BulkChangeTenantPlanRequest request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request truy vấn nhật ký kiểm toán platform và cross-tenant sang Tenant Service.
    /// </summary>
    /// <param name="severity">Bộ lọc mức độ nghiêm trọng (`info`, `warning`, `critical` hoặc `all`).</param>
    /// <param name="action">Bộ lọc mã hành động nếu có.</param>
    /// <param name="tenant">Bộ lọc theo tenant id, slug hoặc tên nếu có.</param>
    /// <param name="search">Từ khóa tìm kiếm theo actor, tóm tắt, correlation id nếu có.</param>
    /// <param name="limit">Số lượng bản ghi tối đa trên mỗi trang.</param>
    /// <param name="offset">Vị trí bắt đầu phân trang.</param>
    /// <param name="ownerRole">Header `X-Owner-Role` cần forward sang Tenant Service.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> ListOwnerAuditLogsAsync(
        string? severity,
        string? action,
        string? tenant,
        string? search,
        int? limit,
        int? offset,
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đọc cấu hình vận hành nền tảng sang Tenant Service.
    /// </summary>
    /// <param name="ownerRole">Header `X-Owner-Role` cần forward sang Tenant Service.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> GetOwnerPlatformSettingsAsync(
        string? ownerRole,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request cập nhật cấu hình vận hành nền tảng sang Tenant Service.
    /// </summary>
    /// <param name="request">Payload cấu hình nền tảng kèm lý do kiểm toán bắt buộc.</param>
    /// <param name="ownerRole">Header `X-Owner-Role` cần forward sang Tenant Service.</param>
    /// <param name="ownerActor">Định danh actor Owner Super Admin thực hiện thay đổi để ghi audit.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> UpdateOwnerPlatformSettingsAsync(
        UpdateOwnerPlatformSettingsRequest request,
        string? ownerRole,
        string? ownerActor,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request đọc cấu hình System Settings của một tenant phòng khám sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Định danh tenant cần đọc cấu hình.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> GetTenantSystemSettingsAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward request cập nhật cấu hình System Settings của một tenant phòng khám sang Tenant Service.
    /// </summary>
    /// <param name="tenantId">Định danh tenant cần lưu cấu hình.</param>
    /// <param name="request">Payload cấu hình System Settings không chứa secret.</param>
    /// <param name="correlationId">Correlation id cần propagate sang Tenant Service nếu có.</param>
    /// <param name="cancellationToken">Token hủy request forwarding.</param>
    /// <returns>HTTP response gốc từ Tenant Service.</returns>
    Task<HttpResponseMessage> UpdateTenantSystemSettingsAsync(
        Guid tenantId,
        UpsertTenantSystemSettingsRequest request,
        string? correlationId,
        CancellationToken cancellationToken);
}
