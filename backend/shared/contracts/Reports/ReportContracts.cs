namespace ClinicSaaS.Contracts.Reports;

/// <summary>
/// Request ghi nhận một lần Clinic Admin export report trong phạm vi tenant.
/// </summary>
/// <param name="ReportKey">Tab report được export, ví dụ overview hoặc appointments.</param>
/// <param name="RangeKey">Khoảng thời gian report được export, ví dụ week hoặc month.</param>
/// <param name="Format">Định dạng export hiện tại, ví dụ csv.</param>
/// <param name="FileName">Tên file UI tạo ra cho thao tác export.</param>
/// <param name="MetricCount">Số KPI/metric có trong snapshot export.</param>
/// <param name="RequestedBy">Actor hiển thị từ UI nếu có.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi nhận export.</param>
public sealed record ReportExportRequest(
    string ReportKey,
    string RangeKey,
    string Format,
    string FileName,
    int MetricCount,
    string? RequestedBy,
    string AuditReason);

/// <summary>
/// Response sau khi Report Service ghi nhận export request provider-free.
/// </summary>
/// <param name="Id">Định danh export request dùng để audit và tra cứu sau này.</param>
/// <param name="TenantId">Tenant sở hữu thao tác export.</param>
/// <param name="ReportKey">Tab report đã được export.</param>
/// <param name="RangeKey">Khoảng thời gian report đã được export.</param>
/// <param name="Format">Định dạng export đã ghi nhận.</param>
/// <param name="FileName">Tên file export do UI tạo.</param>
/// <param name="MetricCount">Số metric trong snapshot export.</param>
/// <param name="Status">Trạng thái provider-free của request.</param>
/// <param name="RequestedBy">Actor đã yêu cầu export nếu có.</param>
/// <param name="AuditReason">Lý do audit đã ghi nhận.</param>
/// <param name="CreatedAtUtc">Thời điểm ghi nhận export theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model PostgreSQL.</param>
public sealed record ReportExportResponse(
    Guid Id,
    Guid TenantId,
    string ReportKey,
    string RangeKey,
    string Format,
    string FileName,
    int MetricCount,
    string Status,
    string? RequestedBy,
    string AuditReason,
    DateTimeOffset CreatedAtUtc,
    string Source);

/// <summary>
/// Response danh sách report export request gần nhất của một tenant.
/// </summary>
/// <param name="Items">Các export request đã tenant-scope.</param>
/// <param name="Total">Tổng số export request khớp tenant hiện tại.</param>
public sealed record ReportExportListResponse(
    IReadOnlyList<ReportExportResponse> Items,
    int Total);
