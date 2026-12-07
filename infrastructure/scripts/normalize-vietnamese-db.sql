-- =============================================================================
-- Clinic SaaS - Chuẩn hóa dữ liệu tiếng Việt có dấu UTF-8 trên PostgreSQL
-- Phạm vi:   CHỈ áp dụng cho danh mục nền tảng & tenant duy nhất
--            Phòng Khám Chuyên Khoa Mắt Ánh Sáng (e1e00001-2026-4000-8000-000000000001).
--            Toàn bộ dữ liệu 27 phòng khám cũ đã được loại bỏ hoàn toàn để tránh ghi đè ngược.
-- Khởi tạo:  Để dọn sạch và khởi tạo đầy đủ từ đầu, chạy infrastructure/scripts/seed-dev-data.ps1
--            (thực thi infrastructure/scripts/bootstrap-eye-clinic.sql).
-- Đặc tính:  UTF-8, 1 transaction, idempotent, không chứa secret/IP/connection string thật.
-- =============================================================================

SET client_encoding = 'UTF8';

BEGIN;

-- -----------------------------------------------------------------------------
-- 1. Chuẩn hóa danh mục gói dịch vụ, module & cài đặt nền tảng tiếng Việt có dấu
-- -----------------------------------------------------------------------------
UPDATE platform.plans
SET description = 'Dành cho phòng khám quy mô nhỏ, tối đa 2 bác sĩ',
    updated_at_utc = now()
WHERE plan_code = 'starter';

UPDATE platform.plans
SET description = 'Phổ biến nhất cho phòng khám chuyên khoa từ 3–10 bác sĩ',
    updated_at_utc = now()
WHERE plan_code = 'growth';

UPDATE platform.plans
SET description = 'Hệ thống phòng khám chuyên sâu, đa chi nhánh và vận hành nâng cao',
    updated_at_utc = now()
WHERE plan_code = 'premium';

UPDATE platform.modules SET name = 'Website phòng khám', category = 'Website', description = 'Cổng thông tin công khai chuẩn SEO, giao diện chuyên khoa và tùy biến thương hiệu.', updated_at_utc = now() WHERE module_code = 'public-website';
UPDATE platform.modules SET name = 'Đặt lịch trực tuyến', category = 'Lịch hẹn', description = 'Đặt lịch khám nhanh 3 bước theo dịch vụ, bác sĩ và khung giờ thực tế.', updated_at_utc = now() WHERE module_code = 'booking-online';
UPDATE platform.modules SET name = 'Lịch làm việc bác sĩ', category = 'Vận hành', description = 'Quản lý ca trực, phân công dịch vụ và lịch làm việc đội ngũ chuyên môn.', updated_at_utc = now() WHERE module_code = 'doctor-schedule';
UPDATE platform.modules SET name = 'Hồ sơ bệnh nhân', category = 'Bệnh nhân', description = 'Quản lý danh bạ bệnh nhân, lịch sử thăm khám, bảo hiểm và tiền sử dị ứng.', updated_at_utc = now() WHERE module_code = 'patient-records';
UPDATE platform.modules SET name = 'Bệnh án APSO & Kê đơn điện tử', category = 'Bệnh án', description = 'Ghi nhận bệnh án điện tử chuẩn APSO, ký xác nhận và kê đơn thuốc chuẩn xác.', updated_at_utc = now() WHERE module_code = 'apso-eprescribe';
UPDATE platform.modules SET name = 'Tên miền riêng', category = 'Tên miền', description = 'Gắn tên miền thương hiệu riêng và kiểm tra bản ghi DNS tự động.', updated_at_utc = now() WHERE module_code = 'custom-domain';
UPDATE platform.modules SET name = 'Chứng chỉ SSL tự động', category = 'Tên miền', description = 'Cấp phát và gia hạn chứng chỉ bảo mật HTTPS tự động.', updated_at_utc = now() WHERE module_code = 'ssl-auto-renew';
UPDATE platform.modules SET name = 'Tư vấn từ xa', category = 'Chăm sóc', description = 'Hỗ trợ tư vấn theo dõi sau khám và chăm sóc bệnh nhân trực tuyến.', updated_at_utc = now() WHERE module_code = 'telehealth';
UPDATE platform.modules SET name = 'Báo cáo & Phân tích', category = 'Thống kê', description = 'Theo dõi doanh thu, công suất lịch khám và hiệu quả vận hành phòng khám.', updated_at_utc = now() WHERE module_code = 'reports-analytics';
UPDATE platform.modules SET name = 'Đa chi nhánh', category = 'Vận hành', description = 'Quản lý tập trung nhiều cơ sở khám chữa bệnh trên một nền tảng.', updated_at_utc = now() WHERE module_code = 'multi-branch';
UPDATE platform.modules SET name = 'Kết nối API mở rộng', category = 'Nền tảng', description = 'Tích hợp máy chẩn đoán hình ảnh, hệ thống xét nghiệm và phần mềm kế toán.', updated_at_utc = now() WHERE module_code = 'api-access';
UPDATE platform.modules SET name = 'Hỗ trợ ưu tiên 24/7', category = 'Hỗ trợ', description = 'Đội ngũ kỹ thuật chuyên trách đồng hành vận hành phòng khám.', updated_at_utc = now() WHERE module_code = 'priority-support';

UPDATE platform.plan_module_entitlements SET display_value = 'Tối đa 3 trang', updated_at_utc = now() WHERE display_value = 'limit-3-pages';
UPDATE platform.plan_module_entitlements SET display_value = '100 lượt/tháng', updated_at_utc = now() WHERE display_value = '100/month';
UPDATE platform.plan_module_entitlements SET display_value = '1.000 lượt/tháng', updated_at_utc = now() WHERE display_value = '1000/month';
UPDATE platform.plan_module_entitlements SET display_value = 'Tối đa 50 ca/tháng', updated_at_utc = now() WHERE display_value = 'limit-50/m';
UPDATE platform.plan_module_entitlements SET display_value = 'Không giới hạn', updated_at_utc = now() WHERE display_value = 'unlimited';
UPDATE platform.plan_module_entitlements SET display_value = 'Cơ bản', updated_at_utc = now() WHERE display_value = 'basic';
UPDATE platform.plan_module_entitlements SET display_value = 'Nâng cao', updated_at_utc = now() WHERE display_value = 'advanced';
UPDATE platform.plan_module_entitlements SET display_value = 'Nâng cao & Xuất báo cáo', updated_at_utc = now() WHERE display_value = 'advanced + export';
UPDATE platform.plan_module_entitlements SET display_value = 'Hỗ trợ qua Email', updated_at_utc = now() WHERE display_value = 'email';
UPDATE platform.plan_module_entitlements SET display_value = 'Hotline & Email 24/7', updated_at_utc = now() WHERE display_value = 'phone+email 24/7';

UPDATE platform.platform_settings
SET payment_providers_json = '[
        {"id":"pay-vnpay","name":"VNPay","channel":"QR / Ngân hàng","enabled":false,"modeNote":"Chưa kích hoạt cổng thanh toán tự động"},
        {"id":"pay-momo","name":"MoMo","channel":"Ví điện tử","enabled":false,"modeNote":"Chưa kích hoạt ví điện tử tự động"},
        {"id":"pay-vietqr","name":"VietQR","channel":"QR / Chuyển khoản","enabled":true,"modeNote":"Chế độ chuyển khoản tĩnh chuẩn VietQR"},
        {"id":"pay-stripe","name":"Stripe","channel":"Thẻ quốc tế","enabled":false,"modeNote":"Chưa kích hoạt thẻ quốc tế"}
    ]'::jsonb,
    notification_workers_json = '[
        {"id":"notif-email","name":"Email SMTP","channel":"Email","enabled":true,"modeNote":"Hệ thống gửi email nội bộ sẵn sàng xử lý hàng đợi"},
        {"id":"notif-sms","name":"Cổng tin nhắn SMS","channel":"SMS","enabled":false,"modeNote":"Chưa kích hoạt cổng SMS ngoài"},
        {"id":"notif-zns","name":"Zalo ZNS","channel":"ZNS","enabled":false,"modeNote":"Chưa kích hoạt mẫu tin nhắn Zalo ZNS"},
        {"id":"notif-realtime","name":"Cập nhật thời gian thực","channel":"Thời gian thực","enabled":true,"modeNote":"Đẩy thông báo tức thời tới quầy tiếp đón"}
    ]'::jsonb,
    last_audit_reason = 'Chuẩn hóa cấu hình mặc định nền tảng tiếng Việt có dấu.',
    updated_at_utc = now()
WHERE settings_key = 'default';

-- -----------------------------------------------------------------------------
-- 2. Chuẩn hóa hồ sơ & cấu hình cho duy nhất Phòng Khám Chuyên Khoa Mắt Ánh Sáng
-- -----------------------------------------------------------------------------
UPDATE platform.tenants
SET slug = 'mat-anh-sang',
    display_name = 'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
    status = 'Active',
    plan_code = 'growth',
    plan_display_name = 'Growth',
    updated_at_utc = now()
WHERE id = 'e1e00001-2026-4000-8000-000000000001';

UPDATE platform.tenant_profiles
SET clinic_name = 'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
    contact_email = 'lienhe@thucphamthuytrang.site',
    phone_number = '1900 8668',
    address_line = '268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
    specialty = 'Nhãn khoa chuyên sâu · Khúc xạ · Phaco · Đáy mắt & Glaucoma · Nhãn nhi'
WHERE tenant_id = 'e1e00001-2026-4000-8000-000000000001';

UPDATE platform.tenant_system_settings
SET clinic_info_json = jsonb_build_object(
        'clinicName', 'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
        'legalName', 'Công ty TNHH Y Khoa Nhãn Khoa Ánh Sáng',
        'specialty', 'Nhãn khoa chuyên sâu · Khúc xạ · Phaco · Đáy mắt & Glaucoma · Nhãn nhi',
        'taxCode', '0318268899',
        'licenseNumber', '00892/HCM-GPHĐ',
        'address', '268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
        'hotline', '1900 8668',
        'contactEmail', 'lienhe@thucphamthuytrang.site'
    ),
    last_audit_reason = 'Chuẩn hóa tiếng Việt có dấu cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng.',
    updated_at_utc = now()
WHERE tenant_id = 'e1e00001-2026-4000-8000-000000000001';

UPDATE platform.tenant_domains
SET status_message = 'Tên miền chính đã xác thực DNS và chứng chỉ bảo mật HTTPS đang hoạt động ổn định.',
    ssl_issuer = 'Let''s Encrypt'
WHERE tenant_id = 'e1e00001-2026-4000-8000-000000000001'
  AND normalized_domain_name = 'thucphamthuytrang.site';

UPDATE platform.tenant_domains
SET status_message = 'Tên miền phụ mặc định đã được cấp chứng chỉ HTTPS và sẵn sàng định tuyến.',
    ssl_issuer = 'Let''s Encrypt'
WHERE tenant_id = 'e1e00001-2026-4000-8000-000000000001'
  AND normalized_domain_name = 'mat-anh-sang.clinicos.vn';

COMMIT;
