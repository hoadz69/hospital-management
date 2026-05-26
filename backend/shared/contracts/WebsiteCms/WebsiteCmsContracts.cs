namespace ClinicSaaS.Contracts.WebsiteCms;

/// <summary>
/// Request cập nhật settings website cho một tenant.
/// </summary>
/// <param name="ThemeKey">Khóa theme/template style đang active.</param>
/// <param name="LogoUrl">URL logo hiển thị trên public website.</param>
/// <param name="FaviconUrl">URL favicon nếu có.</param>
/// <param name="BrandColors">Bảng màu brand dùng cho theme.</param>
/// <param name="ContactInfo">Thông tin liên hệ public của phòng khám.</param>
/// <param name="SocialLinks">Danh sách social link public.</param>
/// <param name="SeoMeta">Metadata SEO mặc định.</param>
/// <param name="CustomDomain">Domain public đang chọn nếu có.</param>
/// <param name="HomepageModules">Danh sách module trang chủ cần lưu thứ tự và trạng thái hiển thị.</param>
/// <param name="NavigationItems">Danh sách menu navigation cần lưu thứ tự, cấp lồng và vị trí hiển thị.</param>
public sealed record UpsertWebsiteSettingsRequest(
    string ThemeKey,
    string? LogoUrl,
    string? FaviconUrl,
    IReadOnlyDictionary<string, string> BrandColors,
    WebsiteContactInfo ContactInfo,
    IReadOnlyDictionary<string, string> SocialLinks,
    WebsiteSeoMeta SeoMeta,
    string? CustomDomain,
    IReadOnlyList<WebsiteHomepageModule>? HomepageModules = null,
    IReadOnlyList<WebsiteNavigationItem>? NavigationItems = null);

/// <summary>
/// Response settings website của một tenant.
/// </summary>
/// <param name="TenantId">Tenant sở hữu settings.</param>
/// <param name="ThemeKey">Khóa theme/template style đang active.</param>
/// <param name="LogoUrl">URL logo hiển thị trên public website.</param>
/// <param name="FaviconUrl">URL favicon nếu có.</param>
/// <param name="BrandColors">Bảng màu brand dùng cho theme.</param>
/// <param name="ContactInfo">Thông tin liên hệ public của phòng khám.</param>
/// <param name="SocialLinks">Danh sách social link public.</param>
/// <param name="SeoMeta">Metadata SEO mặc định.</param>
/// <param name="CustomDomain">Domain public đang chọn nếu có.</param>
/// <param name="UpdatedAtUtc">Thời điểm settings được cập nhật dummy.</param>
/// <param name="HomepageModules">Danh sách module trang chủ theo thứ tự hiển thị đã lưu.</param>
/// <param name="NavigationItems">Danh sách menu navigation theo thứ tự, cấp lồng và vị trí hiển thị đã lưu.</param>
public sealed record WebsiteSettingsResponse(
    Guid TenantId,
    string ThemeKey,
    string? LogoUrl,
    string? FaviconUrl,
    IReadOnlyDictionary<string, string> BrandColors,
    WebsiteContactInfo ContactInfo,
    IReadOnlyDictionary<string, string> SocialLinks,
    WebsiteSeoMeta SeoMeta,
    string? CustomDomain,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<WebsiteHomepageModule>? HomepageModules = null,
    IReadOnlyList<WebsiteNavigationItem>? NavigationItems = null);

/// <summary>
/// Response sau khi Website CMS lưu file logo public của tenant.
/// </summary>
/// <param name="TenantId">Tenant sở hữu logo đã upload.</param>
/// <param name="StoredFileName">Tên file an toàn được lưu dưới thư mục logo của tenant.</param>
/// <param name="LogoUrl">URL public tương đối dùng trong settings và public website.</param>
/// <param name="ContentType">Content-Type đã validate của logo.</param>
/// <param name="SizeBytes">Kích thước file logo theo byte.</param>
/// <param name="Sha256">Checksum SHA-256 dạng hex thường để smoke/read-back không cần log file bytes.</param>
public sealed record WebsiteLogoAssetResponse(
    Guid TenantId,
    string StoredFileName,
    string LogoUrl,
    string ContentType,
    long SizeBytes,
    string Sha256);

/// <summary>
/// Thông tin liên hệ public của phòng khám.
/// </summary>
/// <param name="Phone">Số điện thoại public placeholder.</param>
/// <param name="Email">Email public placeholder.</param>
/// <param name="Address">Địa chỉ public placeholder.</param>
/// <param name="MapUrl">URL bản đồ nếu có.</param>
public sealed record WebsiteContactInfo(string? Phone, string? Email, string? Address, string? MapUrl);

/// <summary>
/// Metadata SEO mặc định của public website.
/// </summary>
/// <param name="Title">Tiêu đề SEO mặc định.</param>
/// <param name="Description">Mô tả SEO mặc định.</param>
/// <param name="Keywords">Từ khóa SEO dạng danh sách.</param>
/// <param name="OgImageUrl">URL ảnh Open Graph dùng khi chia sẻ public website, nếu có.</param>
public sealed record WebsiteSeoMeta(
    string Title,
    string Description,
    IReadOnlyList<string> Keywords,
    string? OgImageUrl = null);

/// <summary>
/// Cấu hình một module homepage trong Website CMS settings.
/// </summary>
/// <param name="ModuleKey">Khóa ổn định để UI và public website nhận diện module.</param>
/// <param name="Label">Tên hiển thị của module trong Clinic Admin.</param>
/// <param name="Order">Thứ tự hiển thị module trên trang chủ.</param>
/// <param name="IsEnabled">Cho biết module có được hiển thị trên public website không.</param>
public sealed record WebsiteHomepageModule(
    string ModuleKey,
    string Label,
    int Order,
    bool IsEnabled);

/// <summary>
/// Cấu hình một dòng navigation trong Website CMS settings.
/// </summary>
/// <param name="ItemKey">Khóa ổn định để UI và public website nhận diện menu item.</param>
/// <param name="Label">Tên hiển thị của menu item.</param>
/// <param name="Order">Thứ tự hiển thị trong navigation tree.</param>
/// <param name="Level">Cấp lồng menu, 0 là cấp gốc.</param>
/// <param name="ShowInNav">Cho biết item có hiển thị ở navigation chính không.</param>
/// <param name="ShowInFooter">Cho biết item có hiển thị ở footer không.</param>
/// <param name="IsHidden">Cho biết item có bị ẩn khỏi public surface không.</param>
public sealed record WebsiteNavigationItem(
    string ItemKey,
    string Label,
    int Order,
    int Level,
    bool ShowInNav,
    bool ShowInFooter,
    bool IsHidden);

/// <summary>
/// Request tạo hoặc cập nhật một slide homepage.
/// </summary>
/// <param name="Title">Tiêu đề slide.</param>
/// <param name="Subtitle">Mô tả phụ của slide.</param>
/// <param name="ImageUrl">URL ảnh slide.</param>
/// <param name="CtaText">Text CTA nếu có.</param>
/// <param name="CtaUrl">URL CTA nếu có.</param>
/// <param name="Order">Thứ tự hiển thị.</param>
/// <param name="IsEnabled">Cho biết slide có đang bật không.</param>
public sealed record UpsertSliderRequest(
    string Title,
    string? Subtitle,
    string ImageUrl,
    string? CtaText,
    string? CtaUrl,
    int Order,
    bool IsEnabled);

/// <summary>
/// Response slide homepage của tenant.
/// </summary>
/// <param name="Id">Định danh slide.</param>
/// <param name="TenantId">Tenant sở hữu slide.</param>
/// <param name="Title">Tiêu đề slide.</param>
/// <param name="Subtitle">Mô tả phụ của slide.</param>
/// <param name="ImageUrl">URL ảnh slide.</param>
/// <param name="CtaText">Text CTA nếu có.</param>
/// <param name="CtaUrl">URL CTA nếu có.</param>
/// <param name="Order">Thứ tự hiển thị.</param>
/// <param name="IsEnabled">Cho biết slide có đang bật không.</param>
public sealed record SliderResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Subtitle,
    string ImageUrl,
    string? CtaText,
    string? CtaUrl,
    int Order,
    bool IsEnabled);

/// <summary>
/// Response danh sách slide homepage.
/// </summary>
/// <param name="Items">Các slide của tenant.</param>
public sealed record SliderListResponse(IReadOnlyList<SliderResponse> Items);

/// <summary>
/// Request cập nhật nội dung một page CMS.
/// </summary>
/// <param name="Sections">Danh sách section JSON-like đã được client chuẩn hóa.</param>
/// <param name="PublishStatus">Trạng thái draft/published/conflict mong muốn.</param>
public sealed record UpsertWebsitePageRequest(
    IReadOnlyList<WebsitePageSection> Sections,
    string PublishStatus);

/// <summary>
/// Response page CMS của tenant.
/// </summary>
/// <param name="TenantId">Tenant sở hữu page.</param>
/// <param name="PageKey">Khóa page, ví dụ `home`, `about`, `services`.</param>
/// <param name="Sections">Danh sách section JSON-like đã được client chuẩn hóa.</param>
/// <param name="PublishStatus">Trạng thái draft/published/conflict.</param>
/// <param name="LastModifiedAtUtc">Thời điểm cập nhật dummy gần nhất.</param>
public sealed record WebsitePageResponse(
    Guid TenantId,
    string PageKey,
    IReadOnlyList<WebsitePageSection> Sections,
    string PublishStatus,
    DateTimeOffset LastModifiedAtUtc);

/// <summary>
/// Section nội dung CMS dạng contract trung lập để FE builder ghép sau.
/// </summary>
/// <param name="SectionKey">Khóa section trong page.</param>
/// <param name="ComponentType">Loại component render public website.</param>
/// <param name="Content">Payload key-value placeholder của section.</param>
public sealed record WebsitePageSection(
    string SectionKey,
    string ComponentType,
    IReadOnlyDictionary<string, string> Content);

/// <summary>
/// Response danh sách page CMS của tenant.
/// </summary>
/// <param name="Items">Các page của tenant.</param>
public sealed record WebsitePageListResponse(IReadOnlyList<WebsitePageResponse> Items);

/// <summary>
/// Response publish website dummy.
/// </summary>
/// <param name="TenantId">Tenant được publish.</param>
/// <param name="Status">Trạng thái publish dummy.</param>
/// <param name="Version">Version publish placeholder.</param>
/// <param name="PublishedAtUtc">Thời điểm publish dummy.</param>
public sealed record WebsitePublishResponse(
    Guid TenantId,
    string Status,
    string Version,
    DateTimeOffset PublishedAtUtc);

/// <summary>
/// Response một lần publish trong lịch sử.
/// </summary>
/// <param name="Version">Version publish placeholder.</param>
/// <param name="Status">Trạng thái lần publish.</param>
/// <param name="PublishedAtUtc">Thời điểm publish.</param>
/// <param name="PublishedBy">Actor/user publish nếu có.</param>
/// <param name="CanRestore">Cho biết snapshot này có được phép dùng làm nguồn restore hay không.</param>
public sealed record WebsitePublishHistoryItem(
    string Version,
    string Status,
    DateTimeOffset PublishedAtUtc,
    string? PublishedBy,
    bool CanRestore);

/// <summary>
/// Response lịch sử publish website.
/// </summary>
/// <param name="Items">Các lần publish gần nhất.</param>
public sealed record WebsitePublishHistoryResponse(IReadOnlyList<WebsitePublishHistoryItem> Items);

/// <summary>
/// Một dòng diff read-only giữa hai publish snapshot của Website CMS.
/// </summary>
/// <param name="Key">Khóa kỹ thuật ổn định của dòng diff.</param>
/// <param name="Label">Nhãn hiển thị cho người quản trị phòng khám.</param>
/// <param name="Before">Giá trị từ snapshot trước đó hoặc trạng thái chưa có bản trước.</param>
/// <param name="After">Giá trị từ snapshot đang được xem.</param>
public sealed record WebsitePublishDiffRow(
    string Key,
    string Label,
    string Before,
    string After);

/// <summary>
/// Response diff read-only cho một publish snapshot của tenant.
/// </summary>
/// <param name="Version">Version publish đang được xem diff.</param>
/// <param name="ComparedToVersion">Version được dùng làm mốc so sánh, hoặc trạng thái không có bản trước.</param>
/// <param name="Rows">Các dòng diff metadata an toàn để UI hiển thị.</param>
public sealed record WebsitePublishDiffResponse(
    string Version,
    string ComparedToVersion,
    IReadOnlyList<WebsitePublishDiffRow> Rows);

/// <summary>
/// Request ghi nhận ý định rollback một publish snapshot, chưa thực hiện restore thật.
/// </summary>
/// <param name="RequestedBy">Người hoặc hệ thống yêu cầu rollback để phục vụ audit.</param>
/// <param name="AuditReason">Lý do nghiệp vụ khi yêu cầu rollback.</param>
public sealed record WebsitePublishRollbackRequest(
    string RequestedBy,
    string AuditReason);

/// <summary>
/// Response sau khi Website CMS ghi nhận rollback request provider-free.
/// </summary>
/// <param name="RequestId">Định danh request intent để tra cứu audit sau.</param>
/// <param name="TenantId">Tenant sở hữu publish history.</param>
/// <param name="SourceVersion">Version publish được yêu cầu rollback về.</param>
/// <param name="Status">Trạng thái request intent, chưa phải trạng thái restore thật.</param>
/// <param name="RequestedBy">Người hoặc hệ thống đã yêu cầu rollback.</param>
/// <param name="AuditReason">Lý do audit được lưu cùng request.</param>
/// <param name="CreatedAtUtc">Thời điểm Website CMS ghi nhận request.</param>
public sealed record WebsitePublishRollbackResponse(
    Guid RequestId,
    Guid TenantId,
    string SourceVersion,
    string Status,
    string RequestedBy,
    string AuditReason,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Response danh sách audit rollback/restore publish gần nhất của Website CMS.
/// </summary>
/// <param name="Items">Các rollback/restore request gần nhất trong tenant.</param>
public sealed record WebsitePublishRollbackHistoryResponse(IReadOnlyList<WebsitePublishRollbackResponse> Items);

/// <summary>
/// Request restore nội dung Website CMS từ một publish snapshot đã lưu.
/// </summary>
/// <param name="RequestedBy">Người hoặc hệ thống yêu cầu restore để phục vụ audit.</param>
/// <param name="AuditReason">Lý do nghiệp vụ khi restore snapshot.</param>
public sealed record WebsitePublishRestoreRequest(
    string RequestedBy,
    string AuditReason);

/// <summary>
/// Response sau khi Website CMS restore nội dung từ publish snapshot.
/// </summary>
/// <param name="RequestId">Định danh audit request dùng để đối soát restore.</param>
/// <param name="TenantId">Tenant sở hữu snapshot được restore.</param>
/// <param name="SourceVersion">Version publish được dùng làm nguồn restore.</param>
/// <param name="Status">Trạng thái restore, ví dụ completed hoặc snapshot_missing.</param>
/// <param name="RestoredSettings">Cho biết settings có được restore từ snapshot hay không.</param>
/// <param name="RestoredPages">Số page đã restore từ snapshot.</param>
/// <param name="RestoredSliders">Số slider đã restore từ snapshot.</param>
/// <param name="RequestedBy">Người hoặc hệ thống đã yêu cầu restore.</param>
/// <param name="AuditReason">Lý do audit được lưu cùng restore.</param>
/// <param name="RestoredAtUtc">Thời điểm Website CMS xử lý restore.</param>
public sealed record WebsitePublishRestoreResponse(
    Guid RequestId,
    Guid TenantId,
    string SourceVersion,
    string Status,
    bool RestoredSettings,
    int RestoredPages,
    int RestoredSliders,
    string RequestedBy,
    string AuditReason,
    DateTimeOffset RestoredAtUtc);

/// <summary>
/// Request ghi nhận audit khi người quản trị export publish history.
/// </summary>
/// <param name="RequestedBy">Người hoặc hệ thống yêu cầu export để phục vụ audit.</param>
/// <param name="AuditReason">Lý do nghiệp vụ khi export lịch sử publish.</param>
/// <param name="Format">Định dạng export mà UI tạo ra, ví dụ csv.</param>
public sealed record WebsitePublishHistoryExportRequest(
    string RequestedBy,
    string AuditReason,
    string Format);

/// <summary>
/// Response sau khi Website CMS ghi nhận export publish history audit intent.
/// </summary>
/// <param name="RequestId">Định danh audit request của thao tác export.</param>
/// <param name="TenantId">Tenant sở hữu publish history được export.</param>
/// <param name="Status">Trạng thái ghi nhận export audit.</param>
/// <param name="Format">Định dạng export đã ghi nhận.</param>
/// <param name="ItemCount">Số snapshot publish history hiện có tại thời điểm export.</param>
/// <param name="RequestedBy">Người hoặc hệ thống đã yêu cầu export.</param>
/// <param name="AuditReason">Lý do audit được lưu cùng request.</param>
/// <param name="CreatedAtUtc">Thời điểm Website CMS ghi nhận export audit.</param>
public sealed record WebsitePublishHistoryExportResponse(
    Guid RequestId,
    Guid TenantId,
    string Status,
    string Format,
    int ItemCount,
    string RequestedBy,
    string AuditReason,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Response danh sách audit export publish-history gần nhất của Website CMS.
/// </summary>
/// <param name="Items">Các export audit request gần nhất trong tenant.</param>
public sealed record WebsitePublishHistoryExportListResponse(IReadOnlyList<WebsitePublishHistoryExportResponse> Items);
