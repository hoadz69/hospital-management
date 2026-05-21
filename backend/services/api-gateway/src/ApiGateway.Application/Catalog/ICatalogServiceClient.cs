namespace ApiGateway.Application.Catalog;

/// <summary>
/// Port HTTP client de API Gateway forward Catalog tenant-scoped requests sang CatalogService.
/// </summary>
public interface ICatalogServiceClient
{
    /// <summary>
    /// Forward GET danh sach dich vu cua tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> ListServicesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiet mot dich vu.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="serviceId">ID dich vu.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> GetServiceAsync(Guid tenantId, Guid serviceId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST tao moi dich vu.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> CreateServiceAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat mot dich vu.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="serviceId">ID dich vu.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> UpdateServiceAsync(Guid tenantId, Guid serviceId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sach nhan su cua tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> ListStaffAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiet mot nhan su.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="staffId">ID nhan su.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> GetStaffAsync(Guid tenantId, Guid staffId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST tao moi nhan su.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> CreateStaffAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat mot nhan su.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="staffId">ID nhan su.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> UpdateStaffAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat lich lam viec va dich vu duoc gan cho nhan su.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="staffId">ID nhan su.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CatalogService.</returns>
    Task<HttpResponseMessage> UpdateStaffScheduleAsync(Guid tenantId, Guid staffId, Stream body, string? correlationId, CancellationToken cancellationToken);
}
