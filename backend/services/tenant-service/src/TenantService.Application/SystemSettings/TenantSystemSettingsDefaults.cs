using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.SystemSettings;

/// <summary>
/// Giá trị mặc định an toàn (provider-free, không chứa secret) cho System Settings của tenant phòng khám.
/// </summary>
public static class TenantSystemSettingsDefaults
{
    /// <summary>
    /// Tạo thông tin hành chính mặc định kết hợp với dữ liệu tenant/profile hiện có.
    /// </summary>
    public static ClinicInfoSettingsDto CreateClinicInfo(
        string? clinicName = null,
        string? contactEmail = null,
        string? phoneNumber = null,
        string? addressLine = null)
    {
        return new ClinicInfoSettingsDto(
            ClinicName: string.IsNullOrWhiteSpace(clinicName) ? "Phòng khám Đa khoa ClinicOS" : clinicName.Trim(),
            TaxCode: "0314123456",
            LicenseNumber: "GP-KCB-00124",
            Address: string.IsNullOrWhiteSpace(addressLine) ? "256 Trần Hưng Đạo, Phường Cô Giang, Q1, TP.HCM" : addressLine.Trim(),
            Hotline: string.IsNullOrWhiteSpace(phoneNumber) ? "1900-6368" : phoneNumber.Trim(),
            ContactEmail: string.IsNullOrWhiteSpace(contactEmail) ? "contact@clinicos.vn" : contactEmail.Trim());
    }

    /// <summary>
    /// Tạo lịch giờ làm việc mặc định trong tuần.
    /// </summary>
    public static IReadOnlyList<WorkingHoursDayDto> CreateWorkingHours() =>
    [
        new("weekday", "Thứ 2 - Thứ 6", "07:00 - 20:00", true),
        new("saturday", "Thứ 7", "07:00 - 17:00", true),
        new("sunday", "Chủ nhật", "08:00 - 12:00", true),
        new("emergency", "Cấp cứu", "24/7", true)
    ];

    /// <summary>
    /// Tạo lịch nghỉ lễ mặc định.
    /// </summary>
    public static IReadOnlyList<HolidayCalendarEntryDto> CreateHolidayCalendar() =>
    [
        new("tet", "Tết Nguyên đán", "08/02 - 14/02", "Luân phiên theo khoa", true),
        new("liberation-day", "30/04 - 01/05", "30/04 - 01/05", "Trực cấp cứu", true),
        new("national-day", "Quốc khánh", "02/09", "Nghỉ khám thường", false)
    ];

    /// <summary>
    /// Tạo danh sách kênh tích hợp gửi thông báo mặc định (chỉ trạng thái bật/tắt, không chứa secret).
    /// </summary>
    public static IReadOnlyList<IntegrationToggleDto> CreateIntegrations() =>
    [
        new("zalo-oa", "Zalo Official Account", "Zalo OA", "Chỉ bật/tắt kênh tích hợp; không lưu OA secret trong system settings.", false),
        new("sms-gateway", "SMS Gateway", "SMS", "Chỉ bật/tắt kênh gửi SMS; credential quản lý ở vault/runtime.", false),
        new("email-delivery", "Transactional Email", "Email", "Worker gửi email thông báo theo cấu hình SMTP của hệ thống.", true)
    ];

    /// <summary>
    /// Tạo danh sách cổng thanh toán mặc định (chỉ trạng thái bật/tắt, không chứa secret).
    /// </summary>
    public static IReadOnlyList<PaymentProviderToggleDto> CreatePaymentProviders() =>
    [
        new("cash", "Tiền mặt tại quầy", "Cash", "Thu trực tiếp tại quầy lễ tân phòng khám.", true),
        new("vietqr", "VietQR Chuyển khoản", "VietQR", "Hiển thị mã QR thanh toán tĩnh tại quầy thu ngân.", true),
        new("vnpay", "VNPay", "VNPay", "Chỉ bật/tắt cổng; không lưu merchant secret trong settings.", false),
        new("momo", "MoMo Business", "MoMo", "Chỉ bật/tắt cổng; đối soát thực hiện qua Billing Service.", false)
    ];

    /// <summary>
    /// Tạo cấu hình analytics tracker mặc định.
    /// </summary>
    public static AnalyticsTrackerSettingsDto CreateAnalyticsTracker() =>
        new("G-CLINIC01", string.Empty, ConsentBannerEnabled: true, AnonymizeIp: true, PublishValidationRequired: false);

    /// <summary>
    /// Tạo danh sách chính sách bảo mật mặc định của phòng khám.
    /// </summary>
    public static IReadOnlyList<SecurityPolicyToggleDto> CreateSecurityPolicies() =>
    [
        new("require-2fa", "Bắt buộc 2FA cho Clinic Admin", "Yêu cầu xác thực 2 bước cho tài khoản quản trị phòng khám.", false),
        new("session-timeout", "Tự động đăng xuất sau 30 phút không hoạt động", "Giới hạn thời gian phiên làm việc tại quầy tiếp đón.", true),
        new("audit-log-export-lock", "Khóa export audit log không có lý do", "Bắt buộc nhập auditReason trước khi xuất nhật ký hệ thống.", true)
    ];
}
