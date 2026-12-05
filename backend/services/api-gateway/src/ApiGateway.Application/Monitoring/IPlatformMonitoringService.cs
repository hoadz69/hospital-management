using ClinicSaaS.Contracts.Monitoring;

namespace ApiGateway.Application.Monitoring;

/// <summary>
/// Port ứng dụng tổng hợp trạng thái sức khỏe toàn bộ 13 microservices và metadata hạ tầng cho Owner Admin.
/// </summary>
public interface IPlatformMonitoringService
{
    /// <summary>
    /// Kiểm tra đồng thời endpoint `/health` của các microservices downstream và tổng hợp báo cáo giám sát.
    /// </summary>
    /// <param name="group">Bộ lọc nhóm service (`all`, `gateway`, `core`, `clinical`, `commerce`).</param>
    /// <param name="status">Bộ lọc trạng thái (`all`, `healthy`, `degraded`, `offline`).</param>
    /// <param name="search">Từ khóa tìm kiếm theo tên service, tên hiển thị, nhóm hoặc ghi chú.</param>
    /// <param name="cancellationToken">Token hủy thao tác tổng hợp từ caller.</param>
    /// <returns>Báo cáo trạng thái sức khỏe tổng hợp của các microservices và thành phần hạ tầng.</returns>
    Task<OwnerMonitoringHealthResponse> GetHealthAsync(
        string? group,
        string? status,
        string? search,
        CancellationToken cancellationToken);
}
