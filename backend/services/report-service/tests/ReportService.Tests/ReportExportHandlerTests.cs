using ClinicSaaS.Contracts.Reports;
using ReportService.Application.Reports;
using Xunit;

namespace ReportService.Tests;

/// <summary>
/// Unit test cho ReportExportHandler kiểm tra validation tạo/đọc/danh sách và cô lập dữ liệu theo tenant.
/// </summary>
public sealed class ReportExportHandlerTests
{
    /// <summary>
    /// Xác nhận RegisterExportRequestAsync chuẩn hóa dữ liệu hợp lệ và lưu bản ghi gắn đúng tenantId.
    /// </summary>
    /// <returns>Task hoàn tất sau khi xác minh kết quả lưu export request.</returns>
    [Fact]
    public async Task RegisterExportRequestAsync_ValidRequest_NormalizesAndPersistsWithTenantScope()
    {
        var tenantId = Guid.NewGuid();
        var repository = new InMemoryReportExportRepository();
        var handler = new ReportExportHandler(repository);
        var request = new ReportExportRequest(
            ReportKey: " APPOINTMENTS ",
            RangeKey: " MONTH ",
            Format: " CSV ",
            FileName: " clinic-appointments-2026-05.csv ",
            MetricCount: 1500,
            RequestedBy: null,
            AuditReason: "  Tong hop bao cao thang  ");

        var result = await handler.RegisterExportRequestAsync(
            tenantId,
            request,
            actorId: "clinic-admin-01",
            correlationId: "corr-report-01",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("appointments", result.Value.ReportKey);
        Assert.Equal("month", result.Value.RangeKey);
        Assert.Equal("csv", result.Value.Format);
        Assert.Equal("clinic-appointments-2026-05.csv", result.Value.FileName);
        Assert.Equal(1000, result.Value.MetricCount);
        Assert.Equal("clinic-admin-01", result.Value.RequestedBy);
        Assert.Equal("Tong hop bao cao thang", result.Value.AuditReason);
        Assert.Equal("recorded-provider-free", result.Value.Status);
        Assert.Equal("corr-report-01", repository.LastCorrelationId);
    }

    /// <summary>
    /// Xác nhận RegisterExportRequestAsync từ chối input sai và không ghi xuống repository.
    /// </summary>
    /// <param name="reportKey">Report key đầu vào cần kiểm tra.</param>
    /// <param name="rangeKey">Range key đầu vào cần kiểm tra.</param>
    /// <param name="format">Định dạng export đầu vào cần kiểm tra.</param>
    /// <param name="fileName">Tên file export đầu vào cần kiểm tra.</param>
    /// <param name="auditReason">Lý do audit đầu vào cần kiểm tra.</param>
    /// <param name="expectedErrorCode">Mã lỗi nghiệp vụ kỳ vọng trả về.</param>
    /// <returns>Task hoàn tất sau khi xác minh lỗi validation.</returns>
    [Theory]
    [InlineData("overview", "month", "csv", "report.csv", " ", "reports.audit_reason_required")]
    [InlineData("unknown-tab", "month", "csv", "report.csv", "Audit ok", "reports.invalid_report_key")]
    [InlineData("overview", "decade", "csv", "report.csv", "Audit ok", "reports.invalid_range_key")]
    [InlineData("overview", "month", "xlsx", "report.csv", "Audit ok", "reports.invalid_format")]
    [InlineData("overview", "month", "csv", "report.pdf", "Audit ok", "reports.invalid_file_name")]
    public async Task RegisterExportRequestAsync_InvalidInput_ReturnsExpectedErrorWithoutPersisting(
        string reportKey,
        string rangeKey,
        string format,
        string fileName,
        string auditReason,
        string expectedErrorCode)
    {
        var repository = new InMemoryReportExportRepository();
        var handler = new ReportExportHandler(repository);
        var request = new ReportExportRequest(reportKey, rangeKey, format, fileName, 12, "admin", auditReason);

        var result = await handler.RegisterExportRequestAsync(
            Guid.NewGuid(),
            request,
            actorId: "admin",
            correlationId: "corr-invalid",
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedErrorCode, result.Error.Code);
        Assert.Equal(0, repository.Count);
    }

    /// <summary>
    /// Xác nhận ListExportRequestsAsync giới hạn limit trong khoảng 1..25 và chỉ trả dữ liệu thuộc tenant hiện tại.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra tenant isolation và limit clamp.</returns>
    [Fact]
    public async Task ListExportRequestsAsync_ClampsLimitAndIsolatesByTenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var repository = new InMemoryReportExportRepository();
        var handler = new ReportExportHandler(repository);

        await handler.RegisterExportRequestAsync(
            tenantA,
            new ReportExportRequest("overview", "week", "csv", "tenant-a.csv", 5, "admin-a", "Export A"),
            "admin-a",
            null,
            CancellationToken.None);
        await handler.RegisterExportRequestAsync(
            tenantB,
            new ReportExportRequest("revenue", "month", "csv", "tenant-b.csv", 8, "admin-b", "Export B"),
            "admin-b",
            null,
            CancellationToken.None);

        var listResult = await handler.ListExportRequestsAsync(tenantA, limit: 999, CancellationToken.None);

        Assert.True(listResult.IsSuccess);
        Assert.Equal(25, repository.LastLimit);
        var item = Assert.Single(listResult.Value!.Items);
        Assert.Equal(tenantA, item.TenantId);
        Assert.Equal("tenant-a.csv", item.FileName);
        Assert.Equal(1, listResult.Value.Total);
    }

    /// <summary>
    /// Xác nhận GetExportRequestAsync chặn tenantId hoặc exportRequestId rỗng bằng lỗi validation.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra lỗi validation chi tiết.</returns>
    [Fact]
    public async Task GetExportRequestAsync_EmptyTenantOrExportId_ReturnsValidationError()
    {
        var repository = new InMemoryReportExportRepository();
        var handler = new ReportExportHandler(repository);

        var result = await handler.GetExportRequestAsync(Guid.Empty, Guid.Empty, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("reports.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("tenantId", result.Error.Details!.Keys);
        Assert.Contains("exportRequestId", result.Error.Details.Keys);
    }

    /// <summary>
    /// Xác nhận GetExportRequestAsync cô lập chéo tenant: tenant B không đọc được export của tenant A.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra cả trường hợp cross-tenant và same-tenant.</returns>
    [Fact]
    public async Task GetExportRequestAsync_CrossTenantLookup_ReturnsNotFoundWhileOwnerTenantSucceeds()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var repository = new InMemoryReportExportRepository();
        var handler = new ReportExportHandler(repository);

        var created = await handler.RegisterExportRequestAsync(
            tenantA,
            new ReportExportRequest("doctors", "quarter", "csv", "doctors-q2.csv", 10, "admin-a", "Audit Q2"),
            "admin-a",
            "corr-q2",
            CancellationToken.None);

        Assert.True(created.IsSuccess);
        var exportId = created.Value!.Id;

        var crossTenantResult = await handler.GetExportRequestAsync(tenantB, exportId, CancellationToken.None);
        Assert.False(crossTenantResult.IsSuccess);
        Assert.Equal("reports.not_found", crossTenantResult.Error.Code);

        var ownerResult = await handler.GetExportRequestAsync(tenantA, exportId, CancellationToken.None);
        Assert.True(ownerResult.IsSuccess);
        Assert.Equal(exportId, ownerResult.Value!.Id);
        Assert.Equal(tenantA, ownerResult.Value.TenantId);
    }

    private sealed class InMemoryReportExportRepository : IReportExportRepository
    {
        private readonly List<ReportExportResponse> _items = [];

        public int Count => _items.Count;
        public int LastLimit { get; private set; }
        public string? LastCorrelationId { get; private set; }

        public Task<ReportExportResponse> RegisterExportRequestAsync(
            ReportExportResponse request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            LastCorrelationId = correlationId;
            _items.Add(request);
            return Task.FromResult(request);
        }

        public Task<ReportExportQueryResult> ListExportRequestsAsync(
            Guid tenantId,
            int limit,
            CancellationToken cancellationToken)
        {
            LastLimit = limit;
            var scoped = _items.Where(item => item.TenantId == tenantId).ToArray();
            return Task.FromResult(new ReportExportQueryResult(scoped.Take(limit).ToArray(), scoped.Length));
        }

        public Task<ReportExportResponse?> GetExportRequestAsync(
            Guid tenantId,
            Guid exportRequestId,
            CancellationToken cancellationToken)
        {
            var found = _items.FirstOrDefault(item =>
                item.TenantId == tenantId && item.Id == exportRequestId);
            return Task.FromResult(found);
        }
    }
}
