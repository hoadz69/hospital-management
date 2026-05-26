using ClinicSaaS.Contracts.Reports;

namespace ReportService.Application.Reports;

/// <summary>
/// Port persistence cho report export request tenant-scoped.
/// </summary>
public interface IReportExportRepository
{
    /// <summary>
    /// Ghi nhận export request provider-free.
    /// </summary>
    /// <param name="request">Export request đã validate.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Export request đã lưu để trả về API caller.</returns>
    Task<ReportExportResponse> RegisterExportRequestAsync(
        ReportExportResponse request,
        string? correlationId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc các export request gần nhất của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu export request.</param>
    /// <param name="limit">Số dòng tối đa cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Danh sách export request và tổng số dòng theo tenant.</returns>
    Task<ReportExportQueryResult> ListExportRequestsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc một export request theo tenant scope để Clinic Admin xem chi tiết audit.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu export request.</param>
    /// <param name="exportRequestId">ID export request cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Export request nếu tồn tại trong tenant; null nếu không tìm thấy.</returns>
    Task<ReportExportResponse?> GetExportRequestAsync(
        Guid tenantId,
        Guid exportRequestId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Kết quả đọc report export request từ repository.
/// </summary>
/// <param name="Items">Các export request đã map sang shared contract.</param>
/// <param name="Total">Tổng số export request của tenant hiện tại.</param>
public sealed record ReportExportQueryResult(
    IReadOnlyList<ReportExportResponse> Items,
    int Total);
