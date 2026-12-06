namespace ClinicSaaS.Contracts.Tenancy;

/// <summary>
/// Thông tin hành chính cơ bản của phòng khám (không chứa secret hoặc thông tin nhạy cảm).
/// </summary>
/// <param name="ClinicName">Tên hiển thị của phòng khám.</param>
/// <param name="TaxCode">Mã số thuế hoặc mã số doanh nghiệp của phòng khám.</param>
/// <param name="LicenseNumber">Số giấy phép hoạt động khám chữa bệnh nếu có.</param>
/// <param name="Address">Địa chỉ chính của phòng khám.</param>
/// <param name="Hotline">Số tổng đài hoặc hotline liên hệ.</param>
/// <param name="ContactEmail">Email liên hệ công khai của phòng khám.</param>
public sealed record ClinicInfoSettingsDto(
    string ClinicName,
    string TaxCode,
    string LicenseNumber,
    string Address,
    string Hotline,
    string ContactEmail);

/// <summary>
/// Cấu hình giờ làm việc theo từng ngày hoặc nhóm ngày trong tuần của phòng khám.
/// </summary>
/// <param name="Id">Khóa định danh dòng lịch làm việc, ví dụ weekday hoặc monday.</param>
/// <param name="Label">Nhãn hiển thị ngày hoặc nhóm ngày.</param>
/// <param name="Hours">Khung giờ hoạt động, ví dụ 07:00 - 20:00.</param>
/// <param name="Enabled">Cho biết khung giờ này có đang mở tiếp nhận khám hay không.</param>
public sealed record WorkingHoursDayDto(
    string Id,
    string Label,
    string Hours,
    bool Enabled);

/// <summary>
/// Một mục lịch nghỉ lễ hoặc trực lễ của phòng khám.
/// </summary>
/// <param name="Id">Khóa định danh ngày lễ.</param>
/// <param name="Label">Tên ngày lễ hoặc kỳ nghỉ.</param>
/// <param name="DateRange">Khoảng ngày áp dụng hiển thị cho quản trị viên.</param>
/// <param name="Staffing">Chế độ trực nhân sự trong kỳ nghỉ.</param>
/// <param name="Enabled">Cho biết lịch nghỉ lễ này có đang được kích hoạt hay không.</param>
public sealed record HolidayCalendarEntryDto(
    string Id,
    string Label,
    string DateRange,
    string Staffing,
    bool Enabled);

/// <summary>
/// Cấu hình bật/tắt kênh tích hợp gửi tin nhắn (Zalo OA, SMS, Email) — chỉ lưu metadata trạng thái, không lưu secret/token.
/// </summary>
/// <param name="Id">Mã định danh kênh tích hợp, ví dụ zalo-oa.</param>
/// <param name="Label">Tên hiển thị của nhà cung cấp tích hợp.</param>
/// <param name="Channel">Tên kênh gửi thông báo.</param>
/// <param name="Helper">Ghi chú vận hành an toàn cho quản trị viên.</param>
/// <param name="Enabled">Cho biết tích hợp có đang bật trên tenant hay không.</param>
public sealed record IntegrationToggleDto(
    string Id,
    string Label,
    string Channel,
    string Helper,
    bool Enabled);

/// <summary>
/// Cấu hình bật/tắt cổng thanh toán hỗ trợ tại phòng khám (Cash, VietQR, VNPay, MoMo) — không chứa merchant key hoặc webhook secret.
/// </summary>
/// <param name="Id">Mã định danh cổng thanh toán, ví dụ vnpay.</param>
/// <param name="Label">Tên hiển thị cổng thanh toán.</param>
/// <param name="Provider">Tên nhà cung cấp thanh toán.</param>
/// <param name="Helper">Mô tả phạm vi vận hành an toàn.</param>
/// <param name="Enabled">Cho biết cổng thanh toán có đang được bật cho phòng khám hay không.</param>
public sealed record PaymentProviderToggleDto(
    string Id,
    string Label,
    string Provider,
    string Helper,
    bool Enabled);

/// <summary>
/// Cấu hình theo dõi phân tích website công khai của phòng khám (chỉ lưu tracking ID công khai và cờ kiểm duyệt).
/// </summary>
/// <param name="GaMeasurementId">Mã Google Analytics Measurement ID công khai, ví dụ G-XXXXXXX.</param>
/// <param name="FbPixelId">Mã Facebook/Meta Pixel ID công khai nếu có.</param>
/// <param name="ConsentBannerEnabled">Cho biết có yêu cầu banner đồng ý cookie/tracking trước khi ghi nhận hay không.</param>
/// <param name="AnonymizeIp">Cho biết có ẩn danh địa chỉ IP người truy cập hay không.</param>
/// <param name="PublishValidationRequired">Cho biết có yêu cầu rà soát trước khi publish script tracking hay không.</param>
public sealed record AnalyticsTrackerSettingsDto(
    string GaMeasurementId,
    string FbPixelId,
    bool ConsentBannerEnabled,
    bool AnonymizeIp,
    bool PublishValidationRequired = false);

/// <summary>
/// Chính sách bảo mật và xác thực cấp phòng khám (2FA, ghi nhớ thiết bị, khóa export audit log).
/// </summary>
/// <param name="Id">Mã định danh chính sách bảo mật.</param>
/// <param name="Label">Tên chính sách hiển thị cho Clinic Admin.</param>
/// <param name="Description">Mô tả chi tiết phạm vi áp dụng của chính sách.</param>
/// <param name="Enabled">Cho biết chính sách bảo mật đang bật hay tắt.</param>
public sealed record SecurityPolicyToggleDto(
    string Id,
    string Label,
    string Description,
    bool Enabled);

/// <summary>
/// Response toàn bộ cấu hình System Settings của một tenant phòng khám (tuyệt đối không chứa secret).
/// </summary>
/// <param name="TenantId">Định danh tenant sở hữu cấu hình.</param>
/// <param name="ClinicInfo">Thông tin hành chính cơ bản của phòng khám.</param>
/// <param name="WorkingHours">Danh sách cấu hình giờ làm việc theo tuần.</param>
/// <param name="HolidayCalendar">Danh sách cấu hình lịch nghỉ lễ và trực lễ.</param>
/// <param name="Integrations">Danh sách bật/tắt kênh tích hợp gửi thông báo.</param>
/// <param name="PaymentProviders">Danh sách bật/tắt cổng thanh toán phòng khám.</param>
/// <param name="AnalyticsTracker">Cấu hình công cụ đo lường truy cập public website.</param>
/// <param name="SecurityPolicies">Danh sách chính sách bảo mật của phòng khám.</param>
/// <param name="AuditReason">Lý do cập nhật cấu hình gần nhất phục vụ audit.</param>
/// <param name="UpdatedBy">Người cập nhật cấu hình gần nhất.</param>
/// <param name="UpdatedAtUtc">Thời điểm cập nhật cấu hình gần nhất theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu trả về, ví dụ postgresql-live hoặc default-hydrated.</param>
public sealed record TenantSystemSettingsResponse(
    Guid TenantId,
    ClinicInfoSettingsDto ClinicInfo,
    IReadOnlyList<WorkingHoursDayDto> WorkingHours,
    IReadOnlyList<HolidayCalendarEntryDto> HolidayCalendar,
    IReadOnlyList<IntegrationToggleDto> Integrations,
    IReadOnlyList<PaymentProviderToggleDto> PaymentProviders,
    AnalyticsTrackerSettingsDto AnalyticsTracker,
    IReadOnlyList<SecurityPolicyToggleDto> SecurityPolicies,
    string? AuditReason,
    string? UpdatedBy,
    DateTimeOffset UpdatedAtUtc,
    string Source);

/// <summary>
/// Request cập nhật cấu hình System Settings của tenant phòng khám (không chấp nhận secret).
/// </summary>
/// <param name="ClinicInfo">Thông tin hành chính phòng khám cần lưu.</param>
/// <param name="WorkingHours">Danh sách cấu hình giờ làm việc cần lưu.</param>
/// <param name="HolidayCalendar">Danh sách cấu hình lịch nghỉ lễ cần lưu.</param>
/// <param name="Integrations">Danh sách cấu hình bật/tắt tích hợp thông báo cần lưu.</param>
/// <param name="PaymentProviders">Danh sách cấu hình bật/tắt cổng thanh toán cần lưu.</param>
/// <param name="AnalyticsTracker">Cấu hình phân tích truy cập website cần lưu.</param>
/// <param name="SecurityPolicies">Danh sách chính sách bảo mật cần lưu.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi lưu thay đổi cấu hình hệ thống.</param>
/// <param name="UpdatedBy">Tên hoặc mã người thực hiện cập nhật cấu hình.</param>
public sealed record UpsertTenantSystemSettingsRequest(
    ClinicInfoSettingsDto ClinicInfo,
    IReadOnlyList<WorkingHoursDayDto> WorkingHours,
    IReadOnlyList<HolidayCalendarEntryDto> HolidayCalendar,
    IReadOnlyList<IntegrationToggleDto> Integrations,
    IReadOnlyList<PaymentProviderToggleDto> PaymentProviders,
    AnalyticsTrackerSettingsDto AnalyticsTracker,
    IReadOnlyList<SecurityPolicyToggleDto> SecurityPolicies,
    string AuditReason,
    string? UpdatedBy);
