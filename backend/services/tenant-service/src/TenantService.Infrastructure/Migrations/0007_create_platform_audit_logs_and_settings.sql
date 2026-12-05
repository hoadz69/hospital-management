-- Migration 0007: Tạo bảng nhật ký kiểm toán platform (platform_audit_logs) và cấu hình vận hành nền tảng (platform_settings).
-- Mọi câu lệnh đều idempotent để runner apply-migrations.ps1 có thể chạy lại an toàn.
-- Rollback thủ công nếu cần: DROP TABLE IF EXISTS platform.platform_audit_logs; DROP TABLE IF EXISTS platform.platform_settings; (sau khi đã backup dữ liệu kiểm toán).

CREATE SCHEMA IF NOT EXISTS platform;

-- Bảng lưu nhật ký kiểm toán cấp platform và cross-tenant cho Owner Super Admin.
-- Payload lưu trong sanitized_payload_json đã được làm sạch trước khi ghi, không chứa secret hay token thô.
CREATE TABLE IF NOT EXISTS platform.platform_audit_logs (
    -- Định danh duy nhất của bản ghi nhật ký kiểm toán.
    id uuid NOT NULL,

    -- Thời điểm phát sinh sự kiện nghiệp vụ theo chuẩn UTC.
    occurred_at_utc timestamptz NOT NULL,

    -- Mã hành động chuẩn hóa dùng để lọc và nhóm sự kiện (ví dụ: platform.settings_updated).
    action text NOT NULL,

    -- Nhãn hành động tiếng Việt hiển thị trên giao diện Owner Admin.
    action_label text NOT NULL,

    -- Mức độ nghiêm trọng của sự kiện: info, warning hoặc critical.
    severity text NOT NULL,

    -- Định danh tenant liên quan nếu có; NULL khi sự kiện thuộc phạm vi toàn platform.
    tenant_id uuid NULL,

    -- Slug của tenant hoặc 'platform' đối với thay đổi cấp nền tảng.
    tenant_slug text NOT NULL DEFAULT 'platform',

    -- Tên hiển thị của tenant hoặc 'Platform'.
    tenant_name text NOT NULL DEFAULT 'Platform',

    -- Định danh người thực hiện thao tác (email, user id hoặc actor hệ thống).
    actor text NOT NULL,

    -- Vai trò của người thực hiện tại thời điểm phát sinh sự kiện.
    actor_role text NOT NULL,

    -- Mã truy vết yêu cầu liên kết qua các microservices nếu có.
    correlation_id text NULL,

    -- Chính sách lưu trữ áp dụng cho bản ghi: 90d-linear hoặc 6y-hipaa.
    retention_policy text NOT NULL DEFAULT '90d-linear',

    -- Tóm tắt ngắn gọn nội dung sự kiện phục vụ tra cứu nhanh.
    summary text NOT NULL,

    -- Dữ liệu chi tiết dạng JSONB đã làm sạch bí mật và thông tin nhạy cảm.
    sanitized_payload_json jsonb NOT NULL DEFAULT '{}'::jsonb,

    -- Thời điểm bản ghi được chèn vào bảng theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),

    -- Khóa chính của bảng nhật ký kiểm toán platform.
    CONSTRAINT pk_platform_audit_logs PRIMARY KEY (id),

    -- Giới hạn mức độ nghiêm trọng theo bộ giá trị chuẩn của Owner Audit Log API.
    CONSTRAINT ck_platform_audit_logs_severity
        CHECK (severity IN ('info', 'warning', 'critical')),

    -- Giới hạn chính sách lưu trữ theo quy định vận hành nền tảng và HIPAA.
    CONSTRAINT ck_platform_audit_logs_retention
        CHECK (retention_policy IN ('90d-linear', '6y-hipaa'))
);

-- Query path chính: phân trang nhật ký kiểm toán mới nhất theo thời gian giảm dần.
CREATE INDEX IF NOT EXISTS idx_platform_audit_logs_occurred_at
    ON platform.platform_audit_logs (occurred_at_utc DESC);

-- Query path lọc kết hợp theo mức độ nghiêm trọng, mã hành động và thứ tự thời gian mới nhất.
CREATE INDEX IF NOT EXISTS idx_platform_audit_logs_severity_action_occurred_at
    ON platform.platform_audit_logs (severity, action, occurred_at_utc DESC);

-- Query path lọc nhật ký kiểm toán theo tenant cụ thể sắp xếp mới nhất trước.
CREATE INDEX IF NOT EXISTS idx_platform_audit_logs_tenant_id_occurred_at
    ON platform.platform_audit_logs (tenant_id, occurred_at_utc DESC);

-- Bảng singleton lưu cấu hình vận hành nền tảng cho Owner Super Admin (chỉ có 1 dòng 'default').
-- Tuyệt đối không lưu API key, secret, password hay connection string trong bảng này.
CREATE TABLE IF NOT EXISTS platform.platform_settings (
    -- Khóa singleton định danh cấu hình nền tảng, luôn là 'default'.
    settings_key text NOT NULL,

    -- Hậu tố subdomain mặc định khi cấp phát phòng khám mới (ví dụ: clinicos.vn).
    default_subdomain_suffix text NOT NULL,

    -- Hostname đích dùng cho bản ghi CNAME của custom domain phòng khám.
    cname_target text NOT NULL,

    -- Tiền tố bản ghi DNS TXT dùng xác minh quyền sở hữu domain.
    txt_verify_prefix text NOT NULL,

    -- Bật/tắt cấp phát chứng chỉ SSL tự động cho domain đã xác minh.
    auto_ssl_enabled boolean NOT NULL DEFAULT true,

    -- Số ngày lưu trữ nhật ký vận hành tuyến tính (từ 30 đến 365 ngày).
    linear_audit_days integer NOT NULL,

    -- Số năm lưu trữ hồ sơ kiểm toán dài hạn theo chuẩn HIPAA (từ 6 đến 10 năm).
    hipaa_archive_years integer NOT NULL,

    -- Bật/tắt che trường PII trong payload nhật ký kiểm toán khi trả ra API đọc.
    mask_pii_payload boolean NOT NULL DEFAULT true,

    -- Bật/tắt yêu cầu nhập lý do kiểm toán bắt buộc khi Owner thao tác nhạy cảm.
    require_audit_reason boolean NOT NULL DEFAULT true,

    -- Danh sách trạng thái bật/tắt cổng thanh toán toàn nền tảng (provider-free, không chứa secret).
    payment_providers_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Danh sách trạng thái bật/tắt worker thông báo toàn nền tảng (không chứa secret).
    notification_workers_json jsonb NOT NULL DEFAULT '[]'::jsonb,

    -- Actor thực hiện lần cập nhật cấu hình nền tảng gần nhất nếu có.
    updated_by text NULL,

    -- Lý do kiểm toán của lần cập nhật cấu hình nền tảng gần nhất nếu có.
    last_audit_reason text NULL,

    -- Thời điểm tạo dòng cấu hình theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),

    -- Thời điểm cập nhật cấu hình gần nhất theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),

    -- Khóa chính singleton của bảng cấu hình nền tảng.
    CONSTRAINT pk_platform_settings PRIMARY KEY (settings_key),

    -- Đảm bảo chỉ tồn tại duy nhất một dòng cấu hình mặc định 'default'.
    CONSTRAINT ck_platform_settings_singleton
        CHECK (settings_key = 'default'),

    -- Đảm bảo số ngày lưu trữ nhật ký tuyến tính nằm trong khoảng 30..365 ngày.
    CONSTRAINT ck_platform_settings_linear_audit_days
        CHECK (linear_audit_days BETWEEN 30 AND 365),

    -- Đảm bảo số năm lưu trữ HIPAA nằm trong khoảng 6..10 năm.
    CONSTRAINT ck_platform_settings_hipaa_archive_years
        CHECK (hipaa_archive_years BETWEEN 6 AND 10)
);

-- Seed dòng cấu hình nền tảng mặc định theo chế độ provider-free và tuyệt đối không chứa secret.
INSERT INTO platform.platform_settings (
    settings_key,
    default_subdomain_suffix,
    cname_target,
    txt_verify_prefix,
    auto_ssl_enabled,
    linear_audit_days,
    hipaa_archive_years,
    mask_pii_payload,
    require_audit_reason,
    payment_providers_json,
    notification_workers_json,
    updated_by,
    last_audit_reason
)
VALUES (
    'default',
    'clinicos.vn',
    'edge.clinicos.vn',
    '_clinicos',
    true,
    90,
    6,
    true,
    true,
    '[
      {"id":"pay-vnpay","name":"VNPay","channel":"QR / Bank","enabled":false,"modeNote":"Chưa bật trên nền tảng (provider-free)"},
      {"id":"pay-momo","name":"MoMo","channel":"E-Wallet","enabled":false,"modeNote":"Chưa bật trên nền tảng (provider-free)"},
      {"id":"pay-vietqr","name":"VietQR","channel":"QR / Bank","enabled":true,"modeNote":"Chế độ chuyển khoản tĩnh chuẩn VietQR"},
      {"id":"pay-stripe","name":"Stripe","channel":"Card / International","enabled":false,"modeNote":"Chưa bật trên nền tảng (provider-free)"}
    ]'::jsonb,
    '[
      {"id":"notif-email","name":"Email SMTP","channel":"Email","enabled":true,"modeNote":"Worker nội bộ sẵn sàng nhận hàng đợi"},
      {"id":"notif-sms","name":"SMS Gateway","channel":"SMS","enabled":false,"modeNote":"Chưa kích hoạt cổng SMS ngoài"},
      {"id":"notif-zns","name":"Zalo ZNS","channel":"ZNS","enabled":false,"modeNote":"Chưa kích hoạt OA template ZNS"},
      {"id":"notif-realtime","name":"SignalR Realtime","channel":"Realtime","enabled":true,"modeNote":"Đẩy sự kiện tức thời qua Realtime Gateway"}
    ]'::jsonb,
    'system.bootstrap',
    'Khởi tạo cấu hình mặc định nền tảng (provider-free, không secret).'
)
ON CONFLICT (settings_key) DO NOTHING;

COMMENT ON TABLE platform.platform_audit_logs IS 'Lưu nhật ký kiểm toán cấp platform và cross-tenant phục vụ Owner Super Admin.';
COMMENT ON COLUMN platform.platform_audit_logs.id IS 'Định danh duy nhất của bản ghi nhật ký kiểm toán.';
COMMENT ON COLUMN platform.platform_audit_logs.occurred_at_utc IS 'Thời điểm phát sinh sự kiện theo UTC.';
COMMENT ON COLUMN platform.platform_audit_logs.action IS 'Mã hành động chuẩn hóa dùng để lọc và phân loại sự kiện.';
COMMENT ON COLUMN platform.platform_audit_logs.action_label IS 'Nhãn hành động tiếng Việt hiển thị trên Owner Admin.';
COMMENT ON COLUMN platform.platform_audit_logs.severity IS 'Mức độ nghiêm trọng: info, warning hoặc critical.';
COMMENT ON COLUMN platform.platform_audit_logs.tenant_id IS 'Định danh tenant liên quan nếu có; NULL với sự kiện cấp platform.';
COMMENT ON COLUMN platform.platform_audit_logs.tenant_slug IS 'Slug của tenant hoặc platform đối với thay đổi cấp hệ thống.';
COMMENT ON COLUMN platform.platform_audit_logs.tenant_name IS 'Tên hiển thị của tenant hoặc Platform.';
COMMENT ON COLUMN platform.platform_audit_logs.actor IS 'Người thực hiện thao tác (email, user id hoặc actor mặc định).';
COMMENT ON COLUMN platform.platform_audit_logs.actor_role IS 'Vai trò của actor tại thời điểm ghi nhật ký.';
COMMENT ON COLUMN platform.platform_audit_logs.correlation_id IS 'Mã truy vết yêu cầu liên kết giữa các microservices.';
COMMENT ON COLUMN platform.platform_audit_logs.retention_policy IS 'Chính sách lưu trữ: 90d-linear hoặc 6y-hipaa.';
COMMENT ON COLUMN platform.platform_audit_logs.summary IS 'Tóm tắt ngắn gọn nội dung sự kiện kiểm toán.';
COMMENT ON COLUMN platform.platform_audit_logs.sanitized_payload_json IS 'Payload JSONB đã được làm sạch bí mật và che PII theo cấu hình.';
COMMENT ON COLUMN platform.platform_audit_logs.created_at_utc IS 'Thời điểm tạo bản ghi kiểm toán theo UTC.';
COMMENT ON CONSTRAINT pk_platform_audit_logs ON platform.platform_audit_logs IS 'Khóa chính của bảng nhật ký kiểm toán platform.';
COMMENT ON CONSTRAINT ck_platform_audit_logs_severity ON platform.platform_audit_logs IS 'Giới hạn mức độ nghiêm trọng trong info, warning, critical.';
COMMENT ON CONSTRAINT ck_platform_audit_logs_retention ON platform.platform_audit_logs IS 'Giới hạn chính sách lưu trữ trong 90d-linear, 6y-hipaa.';
COMMENT ON INDEX platform.idx_platform_audit_logs_occurred_at IS 'Tăng tốc truy vấn danh sách audit log mới nhất theo thời gian.';
COMMENT ON INDEX platform.idx_platform_audit_logs_severity_action_occurred_at IS 'Tăng tốc lọc audit log theo severity và action.';
COMMENT ON INDEX platform.idx_platform_audit_logs_tenant_id_occurred_at IS 'Tăng tốc lọc audit log theo tenant cụ thể.';

COMMENT ON TABLE platform.platform_settings IS 'Lưu cấu hình vận hành nền tảng dạng singleton (settings_key = default) cho Owner Super Admin.';
COMMENT ON COLUMN platform.platform_settings.settings_key IS 'Khóa singleton cấu hình nền tảng, luôn bằng default.';
COMMENT ON COLUMN platform.platform_settings.default_subdomain_suffix IS 'Hậu tố subdomain mặc định khi cấp phát phòng khám mới.';
COMMENT ON COLUMN platform.platform_settings.cname_target IS 'Hostname đích cho bản ghi CNAME custom domain.';
COMMENT ON COLUMN platform.platform_settings.txt_verify_prefix IS 'Tiền tố bản ghi DNS TXT xác minh domain.';
COMMENT ON COLUMN platform.platform_settings.auto_ssl_enabled IS 'Cho biết cấp phát SSL tự động có đang bật hay không.';
COMMENT ON COLUMN platform.platform_settings.linear_audit_days IS 'Số ngày lưu trữ nhật ký vận hành tuyến tính (30..365).';
COMMENT ON COLUMN platform.platform_settings.hipaa_archive_years IS 'Số năm lưu trữ hồ sơ kiểm toán dài hạn chuẩn HIPAA (6..10).';
COMMENT ON COLUMN platform.platform_settings.mask_pii_payload IS 'Cho biết có che trường PII trong payload audit log khi đọc ra hay không.';
COMMENT ON COLUMN platform.platform_settings.require_audit_reason IS 'Cho biết có bắt buộc nhập lý do audit khi thực hiện thay đổi cấp Owner hay không.';
COMMENT ON COLUMN platform.platform_settings.payment_providers_json IS 'Trạng thái bật/tắt các cổng thanh toán toàn nền tảng (không chứa secret).';
COMMENT ON COLUMN platform.platform_settings.notification_workers_json IS 'Trạng thái bật/tắt các worker thông báo toàn nền tảng (không chứa secret).';
COMMENT ON COLUMN platform.platform_settings.updated_by IS 'Actor cập nhật cấu hình nền tảng gần nhất.';
COMMENT ON COLUMN platform.platform_settings.last_audit_reason IS 'Lý do kiểm toán của lần cập nhật cấu hình gần nhất.';
COMMENT ON COLUMN platform.platform_settings.created_at_utc IS 'Thời điểm tạo cấu hình nền tảng theo UTC.';
COMMENT ON COLUMN platform.platform_settings.updated_at_utc IS 'Thời điểm cập nhật cấu hình nền tảng gần nhất theo UTC.';
COMMENT ON CONSTRAINT pk_platform_settings ON platform.platform_settings IS 'Khóa chính singleton của bảng cấu hình nền tảng.';
COMMENT ON CONSTRAINT ck_platform_settings_singleton ON platform.platform_settings IS 'Đảm bảo bảng chỉ chứa một bản ghi cấu hình mặc định.';
COMMENT ON CONSTRAINT ck_platform_settings_linear_audit_days ON platform.platform_settings IS 'Giới hạn số ngày lưu trữ nhật ký tuyến tính trong khoảng 30..365.';
COMMENT ON CONSTRAINT ck_platform_settings_hipaa_archive_years ON platform.platform_settings IS 'Giới hạn số năm lưu trữ HIPAA trong khoảng 6..10.';
