using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Reports;

namespace ReportService.Application.Reports;

/// <summary>
/// Use case ghi nhận và đọc audit request khi Clinic Admin export report.
/// </summary>
public sealed class ReportExportHandler
{
    private static readonly HashSet<string> AllowedReportKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "overview",
        "appointments",
        "services",
        "doctors",
        "revenue",
        "customers"
    };

    private static readonly HashSet<string> AllowedRangeKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "week",
        "month",
        "quarter",
        "custom"
    };

    private static readonly HashSet<string> AllowedFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "csv"
    };

    private readonly IReportExportRepository _repository;

    /// <summary>
    /// Tạo handler với repository report export tenant-scoped.
    /// </summary>
    /// <param name="repository">Repository persistence cho report export request.</param>
    public ReportExportHandler(IReportExportRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Ghi nhận report export request provider-free sau khi validate input từ UI.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu thao tác export.</param>
    /// <param name="request">Request export từ API layer.</param>
    /// <param name="actorId">Actor thao tác lấy từ user context nếu có.</param>
    /// <param name="correlationId">Correlation id của request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Export request đã lưu hoặc lỗi validation.</returns>
    public async Task<Result<ReportExportResponse>> RegisterExportRequestAsync(
        Guid tenantId,
        ReportExportRequest request,
        string? actorId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AuditReason))
        {
            return Result<ReportExportResponse>.Failure(ReportErrors.AuditReasonRequired);
        }

        var reportKey = Normalize(request.ReportKey);
        if (reportKey is null || !AllowedReportKeys.Contains(reportKey))
        {
            return Result<ReportExportResponse>.Failure(ReportErrors.InvalidReportKey);
        }

        var rangeKey = Normalize(request.RangeKey);
        if (rangeKey is null || !AllowedRangeKeys.Contains(rangeKey))
        {
            return Result<ReportExportResponse>.Failure(ReportErrors.InvalidRangeKey);
        }

        var format = Normalize(request.Format);
        if (format is null || !AllowedFormats.Contains(format))
        {
            return Result<ReportExportResponse>.Failure(ReportErrors.InvalidFormat);
        }

        var fileName = request.FileName.Trim();
        if (fileName.Length is 0 or > 240 || !fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return Result<ReportExportResponse>.Failure(ReportErrors.InvalidFileName);
        }

        var metricCount = Math.Clamp(request.MetricCount, 0, 1000);
        var requestedBy = string.IsNullOrWhiteSpace(request.RequestedBy)
            ? actorId
            : request.RequestedBy.Trim();
        var createdAtUtc = DateTimeOffset.UtcNow;
        var exportRequest = new ReportExportResponse(
            Guid.NewGuid(),
            tenantId,
            reportKey,
            rangeKey,
            format,
            fileName,
            metricCount,
            "recorded-provider-free",
            requestedBy,
            request.AuditReason.Trim(),
            createdAtUtc,
            "read-model");

        var saved = await _repository.RegisterExportRequestAsync(exportRequest, correlationId, cancellationToken);
        return Result<ReportExportResponse>.Success(saved);
    }

    /// <summary>
    /// Đọc lịch sử report export request gần nhất của tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc export history.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả danh sách export request đã tenant-scope.</returns>
    public async Task<Result<ReportExportListResponse>> ListExportRequestsAsync(
        Guid tenantId,
        int limit,
        CancellationToken cancellationToken)
    {
        var clampedLimit = Math.Clamp(limit, 1, 25);
        var queryResult = await _repository.ListExportRequestsAsync(tenantId, clampedLimit, cancellationToken);
        return Result<ReportExportListResponse>.Success(
            new ReportExportListResponse(queryResult.Items, queryResult.Total));
    }

    /// <summary>
    /// Đọc chi tiết một report export audit row trong tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu export request.</param>
    /// <param name="exportRequestId">ID export request cần đọc.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Export request đã tenant-scope hoặc lỗi validation/not-found.</returns>
    public async Task<Result<ReportExportResponse>> GetExportRequestAsync(
        Guid tenantId,
        Guid exportRequestId,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            validationErrors["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (exportRequestId == Guid.Empty)
        {
            validationErrors["exportRequestId"] = ["Report export request id must be a non-empty GUID."];
        }

        if (validationErrors.Count > 0)
        {
            return Result<ReportExportResponse>.Failure(ReportErrors.Validation(validationErrors));
        }

        var exportRequest = await _repository.GetExportRequestAsync(tenantId, exportRequestId, cancellationToken);
        return exportRequest is null
            ? Result<ReportExportResponse>.Failure(ReportErrors.NotFound)
            : Result<ReportExportResponse>.Success(exportRequest);
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
    }
}

/// <summary>
/// Lỗi nghiệp vụ ổn định của Report Service Application layer.
/// </summary>
public static class ReportErrors
{
    /// <summary>
    /// Request export thiếu lý do audit bắt buộc.
    /// </summary>
    public static Error AuditReasonRequired { get; } = new(
        "reports.audit_reason_required",
        "Audit reason is required when exporting reports.");

    /// <summary>
    /// Report key không thuộc whitelist report hiện hỗ trợ.
    /// </summary>
    public static Error InvalidReportKey { get; } = new(
        "reports.invalid_report_key",
        "Report key is not supported.");

    /// <summary>
    /// Range key không thuộc whitelist range hiện hỗ trợ.
    /// </summary>
    public static Error InvalidRangeKey { get; } = new(
        "reports.invalid_range_key",
        "Report range is not supported.");

    /// <summary>
    /// Format export không thuộc whitelist hiện hỗ trợ.
    /// </summary>
    public static Error InvalidFormat { get; } = new(
        "reports.invalid_format",
        "Report export format is not supported.");

    /// <summary>
    /// Tên file export không hợp lệ hoặc không phải CSV.
    /// </summary>
    public static Error InvalidFileName { get; } = new(
        "reports.invalid_file_name",
        "Report export file name must be a CSV file name.");

    /// <summary>
    /// Export request không tồn tại trong tenant hiện tại.
    /// </summary>
    public static Error NotFound { get; } = new(
        "reports.not_found",
        "Report export request was not found for this tenant.");

    /// <summary>
    /// Tạo lỗi validation có chi tiết field cho Report Service.
    /// </summary>
    /// <param name="details">Chi tiết lỗi theo từng field request.</param>
    /// <returns>Lỗi validation chuẩn của Report Service.</returns>
    public static Error Validation(IReadOnlyDictionary<string, string[]> details) => new(
        "reports.validation",
        "Report request is invalid.",
        details);
}
