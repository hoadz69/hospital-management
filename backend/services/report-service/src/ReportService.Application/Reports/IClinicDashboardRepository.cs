using ClinicSaaS.Contracts.Reports;

namespace ReportService.Application.Reports;

/// <summary>
/// Repository đọc dữ liệu KPI tổng quan, timeline lịch hẹn hôm nay và bệnh nhân mới cho Dashboard Clinic Admin.
/// </summary>
public interface IClinicDashboardRepository
{
    /// <summary>
    /// Tổng hợp snapshot dashboard trong ngày theo phạm vi tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu dữ liệu dashboard.</param>
    /// <param name="date">Ngày cần thống kê theo UTC.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Snapshot tổng hợp dashboard của tenant.</returns>
    Task<DashboardOverviewResponse> GetOverviewAsync(
        Guid tenantId,
        DateOnly date,
        CancellationToken cancellationToken);
}
