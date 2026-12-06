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
    /// <param name="query">Tu khoa search theo ten, so dien thoai, email hoac ma benh nhan.</param>
    /// <param name="status">Trang thai benh nhan can filter neu caller truyen.</param>
    /// <param name="lastVisit">Nhom lan kham gan nhat neu caller can loc recent/stale/none.</param>
    /// <returns>HttpResponseMessage tu CustomerService.</returns>
    Task<HttpResponseMessage> ListPatientsAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken,
        string? query = null,
        string? status = null,
        string? lastVisit = null);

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
    /// Forward GET read-model audit đọc hồ sơ PII của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc audit.</param>
    /// <param name="limit">Số dòng audit tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> ListPatientProfileAccessesAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST ghi audit đọc hồ sơ PII của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân có hồ sơ được đọc.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> RegisterPatientProfileAccessAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken);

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

    /// <summary>
    /// Forward GET read-model audit hành động patient portal của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc audit.</param>
    /// <param name="limit">Số dòng audit tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> ListPatientPortalActionsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST ghi audit hành động bệnh nhân trên patient portal.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân gắn với hành động portal.</param>
    /// <param name="body">Request body JSON stream.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> RegisterPatientPortalActionAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách kết quả xét nghiệm của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="limit">Số dòng kết quả tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> ListPatientLabResultsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết một kết quả xét nghiệm của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đọc.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> GetPatientLabResultAsync(Guid tenantId, Guid patientId, Guid labResultId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT đánh dấu một kết quả xét nghiệm đã đọc.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đánh dấu đã đọc.</param>
    /// <param name="body">Request body JSON stream chứa audit reason.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> MarkPatientLabResultReadAsync(Guid tenantId, Guid patientId, Guid labResultId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách thread tin nhắn của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="limit">Số thread tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> ListPatientMessageThreadsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết một thread tin nhắn của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn cần đọc.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> GetPatientMessageThreadAsync(Guid tenantId, Guid patientId, Guid threadId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT đánh dấu một thread tin nhắn đã đọc.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="threadId">ID thread tin nhắn cần đánh dấu đã đọc.</param>
    /// <param name="body">Request body JSON stream chứa audit reason.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> MarkPatientMessageThreadReadAsync(Guid tenantId, Guid patientId, Guid threadId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST gửi một tin nhắn vào thread patient portal hiện có.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân gửi tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn nhận nội dung mới.</param>
    /// <param name="body">Request body JSON stream chứa nội dung tin nhắn và audit reason.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> SendPatientMessageAsync(Guid tenantId, Guid patientId, Guid threadId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách hồ sơ khám bệnh APSO của tenant (có thể lọc theo patientId và limit).
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="patientId">ID bệnh nhân cần lọc nếu có.</param>
    /// <param name="limit">Số hồ sơ tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> ListClinicalRecordsAsync(Guid tenantId, string? patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết một hồ sơ khám bệnh APSO kèm đơn thuốc và tệp đính kèm.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cần đọc.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> GetClinicalRecordAsync(Guid tenantId, Guid recordId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST tạo mới một hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="body">Request body JSON stream chứa dữ liệu hồ sơ khám bệnh.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> CreateClinicalRecordAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward PUT cập nhật nội dung APSO của một hồ sơ khám bệnh.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cần cập nhật.</param>
    /// <param name="body">Request body JSON stream chứa nội dung cập nhật.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> UpdateClinicalRecordAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST ký xác nhận hoàn tất hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cần ký.</param>
    /// <param name="body">Request body JSON stream chứa thông tin người ký và audit reason.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> SignClinicalRecordAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST kê đơn thuốc điện tử (e-Prescribe) gắn với hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cha.</param>
    /// <param name="body">Request body JSON stream chứa thông tin đơn thuốc.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> CreateClinicalPrescriptionAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST lưu metadata tệp đính kèm cận lâm sàng cho hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">ID tenant.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cha.</param>
    /// <param name="body">Request body JSON stream chứa metadata tệp đính kèm.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ CustomerService.</returns>
    Task<HttpResponseMessage> CreateClinicalRecordAttachmentAsync(Guid tenantId, Guid recordId, Stream body, string? correlationId, CancellationToken cancellationToken);
}
