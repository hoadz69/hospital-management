namespace ApiGateway.Application.Customer;

/// <summary>
/// Port HTTP client de API Gateway forward Customer tenant-scoped requests sang CustomerService.
/// </summary>
public interface ICustomerServiceClient
{
    /// <summary>
    /// Forward GET danh sach benh nhan cua tenant.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> ListPatientsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiet mot benh nhan.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID benh nhan.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> GetPatientAsync(Guid tenantId, Guid patientId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST tao moi benh nhan.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> CreatePatientAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat thong tin cot loi cua mot benh nhan.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID benh nhan can cap nhat.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> UpdatePatientAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat nhom thong tin bao hiem cua mot benh nhan.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID benh nhan can cap nhat bao hiem.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> UpdatePatientInsuranceAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat lien he khan chinh cua mot benh nhan.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID benh nhan can cap nhat lien he khan.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> UpdatePatientEmergencyContactAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cap nhat tien su va di ung cua mot benh nhan.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID benh nhan can cap nhat tien su/di ung.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token huy request.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> UpdatePatientMedicalBackgroundAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken);
}
