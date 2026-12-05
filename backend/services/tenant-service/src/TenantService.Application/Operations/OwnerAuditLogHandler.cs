using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.Operations;

/// <summary>
/// Handler Application xử lý truy vấn nhật ký kiểm toán platform và cross-tenant cho Owner Super Admin.
/// </summary>
public sealed class OwnerAuditLogHandler
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    private static readonly HashSet<string> AllowedSeverities = new(StringComparer.OrdinalIgnoreCase)
    {
        "info",
        "warning",
        "critical"
    };

    private readonly IOwnerAuditLogRepository _repository;

    /// <summary>
    /// Khởi tạo handler truy vấn audit log với repository persistence.
    /// </summary>
    /// <param name="repository">Repository Dapper/Npgsql đọc và ghi bảng <c>platform.platform_audit_logs</c>.</param>
    public OwnerAuditLogHandler(IOwnerAuditLogRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Validate bộ lọc phân trang và truy vấn danh sách audit log đã làm sạch PII/secret.
    /// </summary>
    /// <param name="severity">Mức độ nghiêm trọng (<c>all</c>, <c>info</c>, <c>warning</c>, <c>critical</c>).</param>
    /// <param name="action">Mã hành động cần lọc hoặc <c>all</c> để lấy tất cả.</param>
    /// <param name="tenant">Từ khóa lọc theo tenant id, slug hoặc tên phòng khám.</param>
    /// <param name="search">Từ khóa tìm kiếm trên tóm tắt, nhãn, actor hoặc correlation id.</param>
    /// <param name="limit">Số lượng bản ghi tối đa trên trang (mặc định 50, tối đa 200).</param>
    /// <param name="offset">Vị trí bắt đầu phân trang (mặc định 0).</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả chứa danh sách audit log đã làm sạch hoặc lỗi validation <c>audit_logs.validation</c>.</returns>
    public async Task<Result<OwnerAuditLogListResponse>> ListAsync(
        string? severity,
        string? action,
        string? tenant,
        string? search,
        int? limit,
        int? offset,
        CancellationToken cancellationToken)
    {
        var effectiveLimit = limit ?? DefaultLimit;
        var effectiveOffset = offset ?? 0;
        var details = new Dictionary<string, string[]>();

        if (effectiveLimit <= 0 || effectiveLimit > MaxLimit)
        {
            details["limit"] = [$"Limit must be between 1 and {MaxLimit}."];
        }

        if (effectiveOffset < 0)
        {
            details["offset"] = ["Offset must be greater than or equal to 0."];
        }

        var normalizedSeverity = NormalizeFilter(severity);
        if (normalizedSeverity is not null)
        {
            if (!AllowedSeverities.Contains(normalizedSeverity))
            {
                details["severity"] = ["Severity must be one of: all, info, warning, critical."];
            }
            else
            {
                normalizedSeverity = normalizedSeverity.ToLowerInvariant();
            }
        }

        if (details.Count > 0)
        {
            return Result<OwnerAuditLogListResponse>.Failure(
                new Error("audit_logs.validation", "Audit log query parameters are invalid.", details));
        }

        var query = new OwnerAuditLogQuery(
            normalizedSeverity,
            NormalizeFilter(action),
            NormalizeFilter(tenant),
            NormalizeSearch(search),
            effectiveLimit,
            effectiveOffset);

        var response = await _repository.ListAsync(query, cancellationToken);
        return Result<OwnerAuditLogListResponse>.Success(response);
    }

    private static string? NormalizeFilter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return string.Equals(trimmed, "all", StringComparison.OrdinalIgnoreCase)
            ? null
            : trimmed;
    }

    private static string? NormalizeSearch(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
