using System.Collections.Concurrent;
using ClinicSaaS.Contracts.Reports;

namespace ReportService.Application.Reports;

/// <summary>
/// Stub repository trong bộ nhớ dùng cho unit test và test host khi chưa kết nối PostgreSQL thật.
/// </summary>
public sealed class InMemoryClinicDashboardRepository : IClinicDashboardRepository
{
    private readonly ConcurrentDictionary<Guid, DashboardOverviewResponse> _snapshots = new();
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khởi tạo stub repository dashboard với clock hệ thống mặc định.
    /// </summary>
    public InMemoryClinicDashboardRepository()
        : this(TimeProvider.System)
    {
    }

    /// <summary>
    /// Khởi tạo stub repository dashboard với <see cref="TimeProvider"/> tùy chọn cho unit test.
    /// </summary>
    /// <param name="timeProvider">Clock dùng để gắn dấu thời gian snapshot.</param>
    public InMemoryClinicDashboardRepository(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Gắn snapshot dashboard cho một tenant cụ thể trong test.
    /// </summary>
    /// <param name="snapshot">Snapshot dashboard cần lưu theo tenant.</param>
    public void Seed(DashboardOverviewResponse snapshot)
    {
        _snapshots[snapshot.TenantId] = snapshot;
    }

    /// <inheritdoc />
    public Task<DashboardOverviewResponse> GetOverviewAsync(
        Guid tenantId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        if (_snapshots.TryGetValue(tenantId, out var existing))
        {
            return Task.FromResult(existing with
            {
                Date = date,
                GeneratedAtUtc = _timeProvider.GetUtcNow()
            });
        }

        var empty = new DashboardOverviewResponse(
            tenantId,
            date,
            new DashboardKpiSummaryDto(0, 0, 0, 0.0, 0, 0, 0),
            [],
            [],
            "in-memory-stub",
            _timeProvider.GetUtcNow());

        return Task.FromResult(empty);
    }
}
