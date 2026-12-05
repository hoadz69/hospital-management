namespace ClinicSaaS.Contracts.Templates;

/// <summary>
/// Request áp template cho website tenant theo một trong ba mode đã chốt.
/// </summary>
/// <param name="TemplateKey">Khóa template trong registry toàn platform.</param>
/// <param name="Mode">Mode apply: `full`, `style-only` hoặc `content-only`.</param>
/// <param name="RequestedBy">Actor/user thực hiện apply, dùng cho audit sau này.</param>
public sealed record ApplyTemplateRequest(string TemplateKey, string Mode, string? RequestedBy);

/// <summary>
/// Request Owner Super Admin áp template cho tenant trong luồng onboarding hoặc vận hành platform.
/// </summary>
/// <param name="TemplateKey">Khóa template trong registry toàn platform.</param>
/// <param name="Mode">Mode apply: `full`, `style-only` hoặc `content-only`.</param>
/// <param name="Reason">Lý do audit bắt buộc khi Owner áp template cho tenant.</param>
/// <param name="RequestedBy">Actor Owner Super Admin tạo yêu cầu apply template.</param>
public sealed record OwnerApplyTemplateRequest(
    string TemplateKey,
    string Mode,
    string Reason,
    string RequestedBy);

/// <summary>
/// Response tóm tắt template trong thư viện global.
/// </summary>
/// <param name="TemplateKey">Khóa template ổn định cho API/FE.</param>
/// <param name="Name">Tên template hiển thị.</param>
/// <param name="Specialty">Chuyên khoa/phân khúc phù hợp.</param>
/// <param name="PreviewImageUrl">URL ảnh preview placeholder.</param>
/// <param name="SupportedModes">Các mode apply được hỗ trợ.</param>
public sealed record TemplateSummaryResponse(
    string TemplateKey,
    string Name,
    string Specialty,
    string PreviewImageUrl,
    IReadOnlyList<string> SupportedModes);

/// <summary>
/// Response chi tiết template để FE preview trước khi apply.
/// </summary>
/// <param name="TemplateKey">Khóa template ổn định cho API/FE.</param>
/// <param name="Name">Tên template hiển thị.</param>
/// <param name="Specialty">Chuyên khoa/phân khúc phù hợp.</param>
/// <param name="Description">Mô tả ngắn cho dialog chọn template.</param>
/// <param name="PreviewImageUrl">URL ảnh preview placeholder.</param>
/// <param name="SupportedModes">Các mode apply được hỗ trợ.</param>
/// <param name="DefaultModules">Các module homepage mặc định của template.</param>
/// <param name="ThemeTokens">Token style mẫu của template.</param>
public sealed record TemplateDetailResponse(
    string TemplateKey,
    string Name,
    string Specialty,
    string Description,
    string PreviewImageUrl,
    IReadOnlyList<string> SupportedModes,
    IReadOnlyList<string> DefaultModules,
    IReadOnlyDictionary<string, string> ThemeTokens);

/// <summary>
/// Response danh sách template registry toàn platform.
/// </summary>
/// <param name="Items">Các template hiện có trong registry dummy.</param>
public sealed record TemplateListResponse(IReadOnlyList<TemplateSummaryResponse> Items);

/// <summary>
/// Response sau khi áp template cho tenant.
/// </summary>
/// <param name="TenantId">Tenant nhận template.</param>
/// <param name="TemplateKey">Template đã được chọn.</param>
/// <param name="Mode">Mode apply đã dùng.</param>
/// <param name="AppliedAtUtc">Thời điểm apply theo UTC.</param>
/// <param name="AppliedBy">Actor/user thực hiện apply nếu có.</param>
/// <param name="Status">Trạng thái apply, ví dụ `applied` khi Template Service đã persist.</param>
public sealed record TemplateApplyResponse(
    Guid TenantId,
    string TemplateKey,
    string Mode,
    DateTimeOffset AppliedAtUtc,
    string? AppliedBy,
    string Status);

/// <summary>
/// Response template active hiện tại của tenant.
/// </summary>
/// <param name="TenantId">Tenant đang được truy vấn.</param>
/// <param name="TemplateKey">Template active hiện tại của tenant.</param>
/// <param name="Mode">Mode apply gần nhất.</param>
/// <param name="AppliedAtUtc">Thời điểm apply gần nhất.</param>
public sealed record ActiveTemplateResponse(
    Guid TenantId,
    string TemplateKey,
    string Mode,
    DateTimeOffset AppliedAtUtc);

/// <summary>
/// Response diff preview trước khi apply template.
/// </summary>
/// <param name="TenantId">Tenant đang preview diff.</param>
/// <param name="TemplateKey">Template dùng để so sánh.</param>
/// <param name="Mode">Mode apply dự kiến.</param>
/// <param name="ChangedAreas">Các vùng CMS/style/content dự kiến bị thay đổi.</param>
public sealed record TemplateDiffResponse(
    Guid TenantId,
    string TemplateKey,
    string Mode,
    IReadOnlyList<string> ChangedAreas);

/// <summary>
/// Mục template trong thư viện Global Template Library dành cho Owner Super Admin, kèm thống kê số tenant đang sử dụng.
/// </summary>
/// <param name="TemplateKey">Khóa định danh template ổn định trong thư viện toàn platform.</param>
/// <param name="Name">Tên hiển thị của template.</param>
/// <param name="Specialty">Chuyên khoa hoặc phân khúc phòng khám phù hợp.</param>
/// <param name="Tagline">Câu mô tả ngắn nêu bật phong cách và giá trị của template.</param>
/// <param name="PrimaryColor">Mã màu chủ đạo (hex) của bộ giao diện.</param>
/// <param name="AccentColor">Mã màu nhấn (hex) của bộ giao diện.</param>
/// <param name="SurfaceTint">Mã màu nền dịu (hex) dùng làm thẻ hoặc vùng nổi bật.</param>
/// <param name="DefaultModules">Danh sách mã module tenant mặc định đi kèm template.</param>
/// <param name="ActiveTenantCount">Số lượng tenant đang áp dụng template này trên toàn hệ thống.</param>
/// <param name="Version">Phiên bản phát hành hiện tại của template.</param>
/// <param name="Featured">Cho biết template có được gắn nhãn nổi bật trong thư viện hay không.</param>
/// <param name="SupportedModes">Danh sách mode apply mà template hỗ trợ (`full`, `style-only`, `content-only`).</param>
/// <param name="Sections">Danh sách các section bố cục chính của trang chủ template.</param>
/// <param name="PreviewImageUrl">Đường dẫn ảnh xem trước của template.</param>
public sealed record OwnerTemplateLibraryItemResponse(
    string TemplateKey,
    string Name,
    string Specialty,
    string Tagline,
    string PrimaryColor,
    string AccentColor,
    string SurfaceTint,
    IReadOnlyList<string> DefaultModules,
    int ActiveTenantCount,
    string Version,
    bool Featured,
    IReadOnlyList<string> SupportedModes,
    IReadOnlyList<string> Sections,
    string PreviewImageUrl);

/// <summary>
/// Response danh sách Global Template Library và tổng hợp số tenant đang dùng template cho Owner Admin.
/// </summary>
/// <param name="Items">Danh sách template đáp ứng bộ lọc hiện tại.</param>
/// <param name="TotalTemplates">Tổng số template có trong thư viện toàn platform.</param>
/// <param name="TotalActiveTenants">Tổng số lượt tenant đang kích hoạt template trên toàn platform.</param>
/// <param name="Source">Nguồn dữ liệu trả về để hiển thị trạng thái kết nối ở FE.</param>
public sealed record OwnerTemplateListResponse(
    IReadOnlyList<OwnerTemplateLibraryItemResponse> Items,
    int TotalTemplates,
    int TotalActiveTenants,
    string Source);
