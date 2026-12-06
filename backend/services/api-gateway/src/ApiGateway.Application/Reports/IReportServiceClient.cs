namespace ApiGateway.Application.Reports;

/// <summary>
/// HTTP client port để API Gateway forward report tenant routes sang Report Service.
/// </summary>
public interface IReportServiceClient
{
    /// <summary>
    /// Forward GET danh sách report export request của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc export audit.</param>
    /// <param name="limit">Số dòng tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Report Service.</returns>
    Task<HttpResponseMessage> ListReportExportRequestsAsync(
        Guid tenantId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết report export request của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu export audit.</param>
    /// <param name="exportRequestId">ID export request cần đọc chi tiết.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Report Service.</returns>
    Task<HttpResponseMessage> GetReportExportRequestAsync(
        Guid tenantId,
        Guid exportRequestId,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST ghi nhận report export request theo tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu export request.</param>
    /// <param name="body">Request body cần relay sang Report Service.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Report Service.</returns>
    Task<HttpResponseMessage> RegisterReportExportRequestAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET tổng hợp KPI, timeline lịch hẹn hôm nay và bệnh nhân mới cho Dashboard Clinic Admin.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu dữ liệu dashboard.</param>
    /// <param name="correlationId">Correlation id cần truyền tiếp nếu có.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HTTP response nguyên bản từ Report Service.</returns>
    Task<HttpResponseMessage> GetDashboardOverviewAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken);
}
