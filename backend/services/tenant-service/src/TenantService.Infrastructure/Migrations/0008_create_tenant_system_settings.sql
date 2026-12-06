-- Migration 0008: Tạo bảng cấu hình hệ thống phòng khám theo từng tenant (platform.tenant_system_settings).
-- Mọi câu lệnh đều idempotent để runner apply-migrations.ps1 có thể chạy lại an toàn.
-- Tuyệt đối không lưu API key, webhook secret, token hay mật khẩu thô trong bảng này.

CREATE SCHEMA IF NOT EXISTS platform;

CREATE TABLE IF NOT EXISTS platform.tenant_system_settings (
    -- Tenant sở hữu cấu hình hệ thống; khóa chính one-to-one với platform.tenants.
    tenant_id uuid PRIMARY KEY REFERENCES platform.tenants (id) ON DELETE CASCADE,

    -- Thông tin hành chính cơ bản của phòng khám (clinicName, hotline, contactEmail, address, taxCode, licenseNumber).
    clinic_info_json jsonb NOT NULL DEFAULT '{}'::jsonb,

    -- Cấu hình giờ làm việc theo tuần ({ id, label, hours, enabled }).
    working_hours_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Cấu hình lịch nghỉ lễ và trực lễ ({ id, label, dateRange, staffing, enabled }).
    holiday_calendar_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Bật/tắt các kênh tích hợp thông báo (Zalo OA, SMS, Email SMTP — không chứa secret).
    integrations_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Bật/tắt các cổng thanh toán phòng khám (Cash, VietQR, VNPay, MoMo — không chứa secret).
    payment_providers_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Cấu hình tracking phân tích công khai (gaMeasurementId, fbPixelId, consentBannerEnabled, anonymizeIp).
    analytics_tracker_json jsonb NOT NULL DEFAULT '{}'::jsonb,

    -- Danh sách chính sách bảo mật cấp phòng khám (2FA, session timeout, audit log export lock).
    security_policies_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Actor thực hiện lần cập nhật cấu hình gần nhất.
    updated_by text NULL,

    -- Lý do kiểm toán của lần cập nhật cấu hình gần nhất.
    last_audit_reason text NULL,

    -- Thời điểm khởi tạo bản ghi theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),

    -- Thời điểm cập nhật bản ghi gần nhất theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now()
);

-- Seed cấu hình mặc định cho tenant chính nếu tenant tồn tại trong platform.tenants.
INSERT INTO platform.tenant_system_settings (
    tenant_id,
    clinic_info_json,
    working_hours_json,
    holiday_calendar_json,
    integrations_json,
    payment_providers_json,
    analytics_tracker_json,
    security_policies_json,
    updated_by,
    last_audit_reason
)
SELECT
    t.id,
    jsonb_build_object(
        'clinicName', COALESCE(NULLIF(p.clinic_name, ''), t.display_name),
        'taxCode', '0314123456',
        'licenseNumber', 'GP-KCB-00124',
        'address', COALESCE(NULLIF(p.address_line, ''), '256 Trần Hưng Đạo, Phường Cô Giang, Q1, TP.HCM'),
        'hotline', COALESCE(NULLIF(p.phone_number, ''), '1900-6368'),
        'contactEmail', COALESCE(NULLIF(p.contact_email, ''), 'contact@clinicos.vn')
    ),
    '[
      {"id":"weekday","label":"Thứ 2 - Thứ 6","hours":"07:00 - 20:00","enabled":true},
      {"id":"saturday","label":"Thứ 7","hours":"07:00 - 17:00","enabled":true},
      {"id":"sunday","label":"Chủ nhật","hours":"08:00 - 12:00","enabled":true},
      {"id":"emergency","label":"Cấp cứu","hours":"24/7","enabled":true}
    ]'::jsonb,
    '[
      {"id":"tet","label":"Tết Nguyên đán","dateRange":"08/02 - 14/02","staffing":"Luân phiên theo khoa","enabled":true},
      {"id":"liberation-day","label":"30/04 - 01/05","dateRange":"30/04 - 01/05","staffing":"Trực cấp cứu","enabled":true},
      {"id":"national-day","label":"Quốc khánh","dateRange":"02/09","staffing":"Nghỉ khám thường","enabled":false}
    ]'::jsonb,
    '[
      {"id":"zalo-oa","label":"Zalo Official Account","channel":"Zalo OA","helper":"Chỉ bật/tắt kênh tích hợp; không lưu OA secret trong system settings.","enabled":false},
      {"id":"sms-gateway","label":"SMS Gateway","channel":"SMS","helper":"Chỉ bật/tắt kênh gửi SMS; credential quản lý ở vault/runtime.","enabled":false},
      {"id":"email-delivery","label":"Transactional Email","channel":"Email","helper":"Worker gửi email thông báo theo cấu hình SMTP của hệ thống.","enabled":true}
    ]'::jsonb,
    '[
      {"id":"cash","label":"Tiền mặt tại quầy","provider":"Cash","helper":"Thu trực tiếp tại quầy lễ tân phòng khám.","enabled":true},
      {"id":"vietqr","label":"VietQR Chuyển khoản","provider":"VietQR","helper":"Hiển thị mã QR thanh toán tĩnh tại quầy thu ngân.","enabled":true},
      {"id":"vnpay","label":"VNPay","provider":"VNPay","helper":"Chỉ bật/tắt cổng; không lưu merchant secret trong settings.","enabled":false},
      {"id":"momo","label":"MoMo Business","provider":"MoMo","helper":"Chỉ bật/tắt cổng; đối soát thực hiện qua Billing Service.","enabled":false}
    ]'::jsonb,
    '{"gaMeasurementId":"G-CLINIC01","fbPixelId":"","consentBannerEnabled":true,"anonymizeIp":true,"publishValidationRequired":false}'::jsonb,
    '[
      {"id":"require-2fa","label":"Bắt buộc 2FA cho Clinic Admin","description":"Yêu cầu xác thực 2 bước cho tài khoản quản trị phòng khám.","enabled":false},
      {"id":"session-timeout","label":"Tự động đăng xuất sau 30 phút không hoạt động","description":"Giới hạn thời gian phiên làm việc tại quầy tiếp đón.","enabled":true},
      {"id":"audit-log-export-lock","label":"Khóa export audit log không có lý do","description":"Bắt buộc nhập auditReason trước khi xuất nhật ký hệ thống.","enabled":true}
    ]'::jsonb,
    'system.bootstrap',
    'Khởi tạo cấu hình mặc định phòng khám (provider-free, không secret).'
FROM platform.tenants t
LEFT JOIN platform.tenant_profiles p ON p.tenant_id = t.id
WHERE t.id = 'b73f1d08-c105-4171-8e56-9b133c437de6'
ON CONFLICT (tenant_id) DO NOTHING;

COMMENT ON TABLE platform.tenant_system_settings IS 'Lưu cấu hình hệ thống phòng khám theo từng tenant (provider-free, tuyệt đối không chứa secret).';
COMMENT ON COLUMN platform.tenant_system_settings.tenant_id IS 'Tenant sở hữu cấu hình hệ thống.';
COMMENT ON COLUMN platform.tenant_system_settings.clinic_info_json IS 'Thông tin hành chính cơ bản của phòng khám dạng JSONB.';
COMMENT ON COLUMN platform.tenant_system_settings.working_hours_json IS 'Lịch giờ làm việc theo tuần dạng JSONB.';
COMMENT ON COLUMN platform.tenant_system_settings.holiday_calendar_json IS 'Lịch nghỉ lễ và trực lễ dạng JSONB.';
COMMENT ON COLUMN platform.tenant_system_settings.integrations_json IS 'Trạng thái bật/tắt kênh tích hợp gửi tin nhắn (không chứa secret).';
COMMENT ON COLUMN platform.tenant_system_settings.payment_providers_json IS 'Trạng thái bật/tắt cổng thanh toán tại phòng khám (không chứa secret).';
COMMENT ON COLUMN platform.tenant_system_settings.analytics_tracker_json IS 'Cấu hình mã theo dõi phân tích website công khai dạng JSONB.';
COMMENT ON COLUMN platform.tenant_system_settings.security_policies_json IS 'Chính sách bảo mật và xác thực cấp phòng khám dạng JSONB.';
COMMENT ON COLUMN platform.tenant_system_settings.updated_by IS 'Actor cập nhật cấu hình gần nhất.';
COMMENT ON COLUMN platform.tenant_system_settings.last_audit_reason IS 'Lý do kiểm toán của lần cập nhật gần nhất.';
COMMENT ON COLUMN platform.tenant_system_settings.created_at_utc IS 'Thời điểm tạo cấu hình theo UTC.';
COMMENT ON COLUMN platform.tenant_system_settings.updated_at_utc IS 'Thời điểm cập nhật cấu hình gần nhất theo UTC.';
