namespace ClinicSaaS.Contracts.Tenancy;

/// <summary>
/// Một bản ghi nhật ký kiểm toán platform hoặc cross-tenant trả về cho Owner Super Admin.
/// </summary>
/// <param name="Id">Định danh duy nhất của bản ghi audit log.</param>
/// <param name="OccurredAtUtc">Thời điểm phát sinh sự kiện theo chuẩn UTC.</param>
/// <param name="Action">Mã hành động chuẩn hóa dùng để lọc và phân loại sự kiện.</param>
/// <param name="ActionLabel">Nhãn hành động tiếng Việt hiển thị trên giao diện Owner Admin.</param>
/// <param name="Severity">Mức độ nghiêm trọng của sự kiện: `info`, `warning` hoặc `critical`.</param>
/// <param name="TenantId">Định danh tenant liên quan nếu có; `null` khi sự kiện thuộc phạm vi platform.</param>
/// <param name="TenantSlug">Slug của tenant hoặc `platform` đối với thay đổi cấp hệ thống.</param>
/// <param name="TenantName">Tên hiển thị của tenant hoặc `Platform`.</param>
/// <param name="Actor">Định danh người thực hiện thao tác (email, user id hoặc actor hệ thống).</param>
/// <param name="ActorRole">Vai trò của người thực hiện tại thời điểm ghi nhận sự kiện.</param>
/// <param name="CorrelationId">Mã truy vết yêu cầu liên kết qua các service nếu có.</param>
/// <param name="RetentionPolicy">Chính sách lưu trữ áp dụng cho bản ghi, ví dụ `90d-linear` hoặc `6y-hipaa`.</param>
/// <param name="Summary">Mô tả ngắn gọn nội dung sự kiện phục vụ tra cứu nhanh.</param>
/// <param name="Payload">Dữ liệu chi tiết đã được làm sạch/che thông tin nhạy cảm trước khi trả về.</param>
public sealed record OwnerAuditLogEntryResponse(
    string Id,
    DateTimeOffset OccurredAtUtc,
    string Action,
    string ActionLabel,
    string Severity,
    string? TenantId,
    string TenantSlug,
    string TenantName,
    string Actor,
    string ActorRole,
    string? CorrelationId,
    string RetentionPolicy,
    string Summary,
    IReadOnlyDictionary<string, object?> Payload);

/// <summary>
/// Response danh sách nhật ký kiểm toán có phân trang và số liệu tổng hợp theo bộ lọc cho Owner Admin.
/// </summary>
/// <param name="Items">Danh sách bản ghi audit log trong trang hiện tại.</param>
/// <param name="Total">Tổng số bản ghi khớp bộ lọc hiện tại trên toàn tập dữ liệu.</param>
/// <param name="Limit">Số bản ghi tối đa trên mỗi trang truy vấn.</param>
/// <param name="Offset">Vị trí bắt đầu phân trang.</param>
/// <param name="CriticalCount">Số lượng sự kiện mức `critical` trong tập kết quả khớp bộ lọc.</param>
/// <param name="PiiAccessCount">Số lượng sự kiện liên quan đến truy cập hoặc xử lý dữ liệu PII trong tập kết quả khớp bộ lọc.</param>
/// <param name="Source">Nguồn dữ liệu trả về để FE hiển thị trạng thái kết nối API.</param>
public sealed record OwnerAuditLogListResponse(
    IReadOnlyList<OwnerAuditLogEntryResponse> Items,
    int Total,
    int Limit,
    int Offset,
    int CriticalCount,
    int PiiAccessCount,
    string Source);

/// <summary>
/// Cấu hình bật/tắt một cổng thanh toán hoặc worker thông báo ở cấp nền tảng (không chứa secret).
/// </summary>
/// <param name="Id">Mã định danh ổn định của provider hoặc worker.</param>
/// <param name="Name">Tên hiển thị của provider hoặc worker.</param>
/// <param name="Channel">Kênh vận hành tương ứng (ví dụ `QR / Bank`, `Email SMTP`, `Realtime`).</param>
/// <param name="Enabled">Trạng thái bật hoặc tắt ở cấp toàn nền tảng.</param>
/// <param name="ModeNote">Ghi chú chế độ hoạt động hiện tại, không chứa khóa bí mật hay token.</param>
public sealed record PlatformToggleIntegrationDto(
    string Id,
    string Name,
    string Channel,
    bool Enabled,
    string ModeNote);

/// <summary>
/// Response cấu hình vận hành nền tảng hiện tại dành cho Owner Super Admin.
/// </summary>
/// <param name="DefaultSubdomainSuffix">Hậu tố subdomain mặc định khi khởi tạo tenant mới.</param>
/// <param name="CnameTarget">Hostname đích dùng để trỏ bản ghi CNAME cho custom domain.</param>
/// <param name="TxtVerifyPrefix">Tiền tố bản ghi DNS TXT dùng xác minh quyền sở hữu domain.</param>
/// <param name="AutoSslEnabled">Cho biết tính năng cấp phát chứng chỉ SSL tự động có đang bật hay không.</param>
/// <param name="LinearAuditDays">Số ngày lưu trữ nhật ký vận hành tuyến tính (30 đến 365 ngày).</param>
/// <param name="HipaaArchiveYears">Số năm lưu trữ hồ sơ kiểm toán dài hạn theo chuẩn HIPAA (6 đến 10 năm).</param>
/// <param name="MaskPiiPayload">Cho biết có che trường PII trong payload nhật ký kiểm toán hay không.</param>
/// <param name="RequireAuditReason">Cho biết có bắt buộc nhập lý do kiểm toán khi thao tác cấp Owner hay không.</param>
/// <param name="PaymentProviders">Danh sách cấu hình bật/tắt các cổng thanh toán toàn nền tảng.</param>
/// <param name="NotificationWorkers">Danh sách cấu hình bật/tắt các worker gửi thông báo toàn nền tảng.</param>
/// <param name="UpdatedAtUtc">Thời điểm cấu hình được cập nhật gần nhất theo UTC.</param>
/// <param name="UpdatedBy">Actor thực hiện lần cập nhật cấu hình gần nhất nếu có.</param>
/// <param name="LastAuditReason">Lý do kiểm toán của lần cập nhật cấu hình gần nhất nếu có.</param>
/// <param name="Source">Nguồn dữ liệu trả về để FE hiển thị trạng thái kết nối API.</param>
public sealed record OwnerPlatformSettingsResponse(
    string DefaultSubdomainSuffix,
    string CnameTarget,
    string TxtVerifyPrefix,
    bool AutoSslEnabled,
    int LinearAuditDays,
    int HipaaArchiveYears,
    bool MaskPiiPayload,
    bool RequireAuditReason,
    IReadOnlyList<PlatformToggleIntegrationDto> PaymentProviders,
    IReadOnlyList<PlatformToggleIntegrationDto> NotificationWorkers,
    DateTimeOffset UpdatedAtUtc,
    string? UpdatedBy,
    string? LastAuditReason,
    string Source);

/// <summary>
/// Request cập nhật cấu hình vận hành nền tảng từ Owner Super Admin kèm lý do audit bắt buộc.
/// </summary>
/// <param name="DefaultSubdomainSuffix">Hậu tố subdomain mặc định mới cho tenant mới.</param>
/// <param name="CnameTarget">Hostname đích mới cho bản ghi CNAME custom domain.</param>
/// <param name="TxtVerifyPrefix">Tiền tố mới cho bản ghi DNS TXT xác minh domain.</param>
/// <param name="AutoSslEnabled">Bật hoặc tắt tính năng cấp SSL tự động.</param>
/// <param name="LinearAuditDays">Số ngày lưu trữ audit log tuyến tính (30 đến 365 ngày).</param>
/// <param name="HipaaArchiveYears">Số năm lưu trữ dài hạn theo chuẩn HIPAA (6 đến 10 năm).</param>
/// <param name="MaskPiiPayload">Bật hoặc tắt cơ chế che PII trong payload audit log.</param>
/// <param name="RequireAuditReason">Bật hoặc tắt yêu cầu nhập lý do audit khi thực hiện thao tác Owner.</param>
/// <param name="PaymentProviders">Danh sách trạng thái cổng thanh toán toàn nền tảng cần lưu.</param>
/// <param name="NotificationWorkers">Danh sách trạng thái worker thông báo toàn nền tảng cần lưu.</param>
/// <param name="AuditReason">Lý do kiểm toán bắt buộc giải trình cho thay đổi cấu hình nền tảng.</param>
public sealed record UpdateOwnerPlatformSettingsRequest(
    string DefaultSubdomainSuffix,
    string CnameTarget,
    string TxtVerifyPrefix,
    bool AutoSslEnabled,
    int LinearAuditDays,
    int HipaaArchiveYears,
    bool MaskPiiPayload,
    bool RequireAuditReason,
    IReadOnlyList<PlatformToggleIntegrationDto> PaymentProviders,
    IReadOnlyList<PlatformToggleIntegrationDto> NotificationWorkers,
    string AuditReason);
