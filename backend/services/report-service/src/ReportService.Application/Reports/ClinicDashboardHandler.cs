using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Reports;

namespace ReportService.Application.Reports;

/// <summary>
/// Use case đọc tổng quan KPI, timeline lịch hẹn hôm nay và bệnh nhân mới của phòng khám theo tenant scope.
/// </summary>
public sealed class ClinicDashboardHandler
{
    private readonly IClinicDashboardRepository _repository;
    private readonly ITenantContextAccessor _tenantContextAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khởi tạo handler tổng hợp dashboard với clock hệ thống mặc định.
    /// </summary>
    /// <param name="repository">Repository truy vấn dữ liệu dashboard.</param>
    /// <param name="tenantContextAccessor">Accessor cung cấp tenant context hiện tại.</param>
    public ClinicDashboardHandler(
        IClinicDashboardRepository repository,
        ITenantContextAccessor tenantContextAccessor)
        : this(repository, tenantContextAccessor, TimeProvider.System)
    {
    }

    /// <summary>
    /// Khởi tạo handler tổng hợp dashboard với <see cref="TimeProvider"/> có thể kiểm soát trong unit test.
    /// </summary>
    /// <param name="repository">Repository truy vấn dữ liệu dashboard.</param>
    /// <param name="tenantContextAccessor">Accessor cung cấp tenant context hiện tại.</param>
    /// <param name="timeProvider">Clock UTC dùng để xác định ngày thống kê.</param>
    public ClinicDashboardHandler(
        IClinicDashboardRepository repository,
        ITenantContextAccessor tenantContextAccessor,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _tenantContextAccessor = tenantContextAccessor;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Đọc tổng quan dashboard của tenant cho ngày hiện tại (UTC) hoặc ngày chỉ định.
    /// </summary>
    /// <param name="tenantId">Tenant cần lấy dashboard overview.</param>
    /// <param name="date">Ngày thống kê tùy chọn; mặc định là ngày UTC hiện tại.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả chứa <see cref="DashboardOverviewResponse"/> hoặc lỗi validation/tenant mismatch.</returns>
    public async Task<Result<DashboardOverviewResponse>> GetOverviewAsync(
        Guid tenantId,
        DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<DashboardOverviewResponse>.Failure(ReportErrors.Validation(
                new Dictionary<string, string[]>
                {
                    ["tenantId"] = ["Tenant id must be a non-empty GUID."]
                }));
        }

        if (!string.Equals(
            _tenantContextAccessor.Current.TenantId,
            tenantId.ToString(),
            StringComparison.OrdinalIgnoreCase))
        {
            return Result<DashboardOverviewResponse>.Failure(new Error(
                "reports.tenant_mismatch",
                "Tenant context does not match the tenant route parameter."));
        }

        var targetDate = date ?? DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var overview = await _repository.GetOverviewAsync(tenantId, targetDate, cancellationToken);
        return Result<DashboardOverviewResponse>.Success(overview);
    }
}
