-- =============================================================================
-- Clinic SaaS - Chuẩn hóa dữ liệu tiếng Việt có dấu chuẩn UTF-8 cho PostgreSQL
-- Idempotent: Có thể chạy lại nhiều lần mà không tạo trùng dữ liệu hay lỗi FK.
-- Lưu ý encoding: Luôn chạy với PGCLIENTENCODING=UTF8 / SET client_encoding = 'UTF8'.
-- =============================================================================

SET client_encoding = 'UTF8';

BEGIN;

-- -----------------------------------------------------------------------------
-- 1. Chuẩn hóa gói dịch vụ (platform.plans) & danh mục module (platform.modules)
-- -----------------------------------------------------------------------------
UPDATE platform.plans
SET description = 'Cho phòng khám nhỏ, tối đa 2 bác sĩ',
    updated_at_utc = now()
WHERE plan_code = 'starter';

UPDATE platform.plans
SET description = 'Phổ biến nhất cho phòng khám 3–10 bác sĩ',
    updated_at_utc = now()
WHERE plan_code = 'growth';

UPDATE platform.plans
SET description = 'Phòng khám lớn, đa chi nhánh và vận hành nâng cao',
    updated_at_utc = now()
WHERE plan_code = 'premium';

UPDATE platform.modules SET name = 'Website phòng khám', category = 'Website', description = 'Cổng thông tin công khai, chuẩn SEO và tùy biến thương hiệu.', updated_at_utc = now() WHERE module_code = 'public-website';
UPDATE platform.modules SET name = 'Đặt lịch trực tuyến', category = 'Lịch hẹn', description = 'Đặt lịch khám nhanh 3 bước theo chuyên khoa, bác sĩ và khung giờ.', updated_at_utc = now() WHERE module_code = 'booking-online';
UPDATE platform.modules SET name = 'Lịch làm việc bác sĩ', category = 'Vận hành', description = 'Quản lý ca trực, phân công dịch vụ và lịch nghỉ đội ngũ y bác sĩ.', updated_at_utc = now() WHERE module_code = 'doctor-schedule';
UPDATE platform.modules SET name = 'Hồ sơ bệnh nhân', category = 'Bệnh nhân', description = 'Quản lý danh bạ bệnh nhân, lịch sử thăm khám, bảo hiểm và dị ứng.', updated_at_utc = now() WHERE module_code = 'patient-records';
UPDATE platform.modules SET name = 'Bệnh án APSO & Kê đơn điện tử', category = 'Bệnh án', description = 'Ghi nhận bệnh án điện tử chuẩn APSO, ký số và kê đơn thuốc an toàn.', updated_at_utc = now() WHERE module_code = 'apso-eprescribe';
UPDATE platform.modules SET name = 'Tên miền riêng', category = 'Tên miền', description = 'Gắn tên miền thương hiệu riêng và xác thực DNS tự động.', updated_at_utc = now() WHERE module_code = 'custom-domain';
UPDATE platform.modules SET name = 'Chứng chỉ SSL tự động', category = 'Tên miền', description = 'Cấp phát và gia hạn chứng chỉ bảo mật HTTPS tự động.', updated_at_utc = now() WHERE module_code = 'ssl-auto-renew';
UPDATE platform.modules SET name = 'Khám tư vấn từ xa', category = 'Chăm sóc', description = 'Hỗ trợ tư vấn trực tuyến và theo dõi sức khỏe sau thăm khám.', updated_at_utc = now() WHERE module_code = 'telehealth';
UPDATE platform.modules SET name = 'Báo cáo & Phân tích', category = 'Thống kê', description = 'Theo dõi doanh thu, tỷ lệ lấp đầy lịch khám và hiệu suất phòng khám.', updated_at_utc = now() WHERE module_code = 'reports-analytics';
UPDATE platform.modules SET name = 'Đa chi nhánh', category = 'Vận hành', description = 'Quản lý tập trung nhiều cơ sở khám chữa bệnh trên một nền tảng.', updated_at_utc = now() WHERE module_code = 'multi-branch';
UPDATE platform.modules SET name = 'Kết nối API mở rộng', category = 'Nền tảng', description = 'Tích hợp hệ thống xét nghiệm LIS, chẩn đoán hình ảnh và kế toán.', updated_at_utc = now() WHERE module_code = 'api-access';
UPDATE platform.modules SET name = 'Hỗ trợ ưu tiên 24/7', category = 'Hỗ trợ', description = 'Đội ngũ kỹ thuật chuyên trách đồng hành vận hành phòng khám.', updated_at_utc = now() WHERE module_code = 'priority-support';

-- Chuẩn hóa nhãn hiển thị hạn mức gói (platform.plan_module_entitlements)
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

-- -----------------------------------------------------------------------------
-- 2. Chuẩn hóa tên & hồ sơ phòng khám cho tenant active và các tenant chính
-- -----------------------------------------------------------------------------
UPDATE platform.tenants
SET display_name = 'Phòng khám Đa khoa An Tâm',
    plan_code = 'growth',
    plan_display_name = 'Growth',
    updated_at_utc = now()
WHERE id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE platform.tenant_profiles
SET clinic_name = 'Phòng khám Đa khoa An Tâm',
    contact_email = 'lienhe@antamclinic.vn',
    phone_number = '1900 6868',
    address_line = '128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
    specialty = 'Đa khoa · Nội Tổng Quát · Tim Mạch · Nhi Khoa · Da Liễu · Nha Khoa'
WHERE tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE platform.tenant_system_settings
SET clinic_info_json = jsonb_build_object(
        'clinicName', 'Phòng khám Đa khoa An Tâm',
        'hotline', '1900 6868',
        'contactEmail', 'lienhe@antamclinic.vn',
        'address', '128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
        'taxCode', '0314123456',
        'licenseNumber', 'GP-KCB-00124/SYT-HCM'
    ),
    integrations_json = '[
        {"id": "zalo-oa", "label": "Zalo Official Account", "helper": "Bật hoặc tắt kênh gửi thông báo chăm sóc bệnh nhân qua Zalo OA.", "channel": "Zalo OA", "enabled": false},
        {"id": "sms-gateway", "label": "Cổng tin nhắn SMS", "helper": "Bật hoặc tắt kênh gửi tin nhắn nhắc lịch khám qua SMS.", "channel": "SMS", "enabled": false},
        {"id": "email-delivery", "label": "Email thông báo tự động", "helper": "Hệ thống tự động gửi email xác nhận lịch hẹn và kết quả khám.", "channel": "Email", "enabled": true}
    ]'::jsonb,
    security_policies_json = '[
        {"id": "require-2fa", "label": "Bắt buộc xác thực 2 bước (2FA) cho Quản trị viên", "enabled": false, "description": "Yêu cầu mã xác thực hai lớp khi đăng nhập tài khoản quản trị phòng khám."},
        {"id": "session-timeout", "label": "Tự động đăng xuất sau 30 phút không hoạt động", "enabled": true, "description": "Giới hạn thời gian phiên làm việc tại quầy tiếp đón để bảo vệ dữ liệu bệnh nhân."},
        {"id": "audit-log-export-lock", "label": "Yêu cầu lý do khi xuất nhật ký hệ thống", "enabled": true, "description": "Bắt buộc ghi rõ mục đích kiểm tra trước khi xuất tệp nhật ký vận hành."}
    ]'::jsonb,
    last_audit_reason = 'Chuẩn hóa cấu hình vận hành tiếng Việt cho Phòng khám Đa khoa An Tâm.',
    updated_at_utc = now()
WHERE tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE platform.platform_settings
SET payment_providers_json = '[
        {"id": "pay-vnpay", "name": "VNPay", "channel": "QR / Ngân hàng", "enabled": false, "modeNote": "Chưa kích hoạt trên nền tảng"},
        {"id": "pay-momo", "name": "MoMo", "channel": "Ví điện tử", "enabled": false, "modeNote": "Chưa kích hoạt trên nền tảng"},
        {"id": "pay-vietqr", "name": "VietQR", "channel": "QR / Chuyển khoản", "enabled": true, "modeNote": "Chế độ chuyển khoản tĩnh chuẩn VietQR"},
        {"id": "pay-stripe", "name": "Stripe", "channel": "Thẻ quốc tế", "enabled": false, "modeNote": "Chưa kích hoạt trên nền tảng"}
    ]'::jsonb,
    notification_workers_json = '[
        {"id": "notif-email", "name": "Email SMTP", "channel": "Email", "enabled": true, "modeNote": "Hệ thống gửi email nội bộ sẵn sàng xử lý hàng đợi"},
        {"id": "notif-sms", "name": "Cổng tin nhắn SMS", "channel": "SMS", "enabled": false, "modeNote": "Chưa kích hoạt cổng SMS ngoài"},
        {"id": "notif-zns", "name": "Zalo ZNS", "channel": "ZNS", "enabled": false, "modeNote": "Chưa kích hoạt mẫu tin nhắn Zalo ZNS"},
        {"id": "notif-realtime", "name": "Cập nhật thời gian thực", "channel": "Thời gian thực", "enabled": true, "modeNote": "Đẩy thông báo tức thời tới các quầy tiếp đón"}
    ]'::jsonb,
    last_audit_reason = 'Chuẩn hóa cấu hình mặc định nền tảng tiếng Việt.',
    updated_at_utc = now()
WHERE settings_key = 'default';

-- Chuẩn hóa toàn bộ 26 phòng khám còn lại để danh sách phòng khám (:5175/clinics) sạch 100% dữ liệu smoke
UPDATE platform.tenants SET display_name = 'Hệ thống Phòng khám Minh Đức', updated_at_utc = now() WHERE id = 'cc15c50c-0b84-495b-9878-a76367a2b1db';
UPDATE platform.tenant_profiles SET clinic_name = 'Hệ thống Phòng khám Minh Đức', contact_email = 'lienhe@minhducclinic.vn', phone_number = '028 3822 6688', address_line = '42 Điện Biên Phủ, Quận Bình Thạnh, TP. Hồ Chí Minh', specialty = 'Đa khoa · Nội soi tiêu hóa' WHERE tenant_id = 'cc15c50c-0b84-495b-9878-a76367a2b1db';

UPDATE platform.tenants SET display_name = 'Phòng khám Chuyên khoa Tâm An', updated_at_utc = now() WHERE id = 'c1a3e9e3-983b-4525-959c-7d4382fb2e5f';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Chuyên khoa Tâm An', contact_email = 'cskh@tamanclinic.vn', phone_number = '028 3910 4567', address_line = '215 Phan Xích Long, Quận Phú Nhuận, TP. Hồ Chí Minh', specialty = 'Tim mạch · Nội tiết' WHERE tenant_id = 'c1a3e9e3-983b-4525-959c-7d4382fb2e5f';

UPDATE platform.tenants SET display_name = 'Phòng khám Nhi & Gia đình Hạnh Phúc', updated_at_utc = now() WHERE id = '0365516d-8f45-43a4-9096-bad9c3ec55b5';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Nhi & Gia đình Hạnh Phúc', contact_email = 'info@nhihanhphuc.vn', phone_number = '028 3775 2299', address_line = '92 Nguyễn Đức Cảnh, Quận 7, TP. Hồ Chí Minh', specialty = 'Nhi khoa · Dinh dưỡng' WHERE tenant_id = '0365516d-8f45-43a4-9096-bad9c3ec55b5';

UPDATE platform.tenants SET display_name = 'Phòng khám Tim mạch Việt Khang', updated_at_utc = now() WHERE id = 'a6176a88-aeaa-4506-91cf-8e9398c9f7e4';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Tim mạch Việt Khang', contact_email = 'hotro@vietkhangheart.vn', phone_number = '024 3942 8899', address_line = '68 Trần Quốc Toản, Quận Hoàn Kiếm, Hà Nội', specialty = 'Tim mạch · Chẩn đoán hình ảnh' WHERE tenant_id = 'a6176a88-aeaa-4506-91cf-8e9398c9f7e4';

UPDATE platform.tenants SET display_name = 'Phòng khám Nha khoa Nụ Cười Việt', updated_at_utc = now() WHERE id = '6b588400-d435-4851-a598-e48e8dec791e';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Nha khoa Nụ Cười Việt', contact_email = 'lienhe@nucuoivietdental.vn', phone_number = '028 3866 9911', address_line = '312 Ba Tháng Hai, Quận 10, TP. Hồ Chí Minh', specialty = 'Răng Hàm Mặt · Chỉnh nha' WHERE tenant_id = '6b588400-d435-4851-a598-e48e8dec791e';

UPDATE platform.tenants SET display_name = 'Phòng khám Da liễu Thanh Xuân', updated_at_utc = now() WHERE id = 'f9b42fff-0b9f-4c2b-9428-7b1107662fee';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Da liễu Thanh Xuân', contact_email = 'cskh@dalieuthanhxuan.vn', phone_number = '024 3556 7788', address_line = '105 Nguyễn Trãi, Quận Thanh Xuân, Hà Nội', specialty = 'Da liễu · Chăm sóc da chuyên sâu' WHERE tenant_id = 'f9b42fff-0b9f-4c2b-9428-7b1107662fee';

UPDATE platform.tenants SET display_name = 'Phòng khám Đa khoa Sài Gòn Care', updated_at_utc = now() WHERE id = '62597f4c-6fdc-447b-a051-41785dbe7b3d';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Đa khoa Sài Gòn Care', contact_email = 'lienhe@saigoncare.vn', phone_number = '028 3844 1122', address_line = '180 Nguyễn Văn Trỗi, Quận Phú Nhuận, TP. Hồ Chí Minh', specialty = 'Đa khoa · Tầm soát sức khỏe' WHERE tenant_id = '62597f4c-6fdc-447b-a051-41785dbe7b3d';

UPDATE platform.tenants SET display_name = 'Phòng khám Y học Gia đình Phương Đông', updated_at_utc = now() WHERE id = 'a6c46995-03c6-4931-b764-12052a373d45';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Y học Gia đình Phương Đông', contact_email = 'cskh@phuongdongclinic.vn', phone_number = '024 3789 5566', address_line = '54 Cầu Giấy, Quận Cầu Giấy, Hà Nội', specialty = 'Y học gia đình · Nội tổng quát' WHERE tenant_id = 'a6c46995-03c6-4931-b764-12052a373d45';

UPDATE platform.tenants SET display_name = 'Phòng khám Nội tổng quát Bình Minh', updated_at_utc = now() WHERE id = '67a42b7b-74cc-4882-9592-e762064c32a9';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Nội tổng quát Bình Minh', contact_email = 'lienhe@binhminhclinic.vn', phone_number = '0236 388 9922', address_line = '76 Nguyễn Văn Linh, Quận Hải Châu, Đà Nẵng', specialty = 'Nội tổng quát · Xét nghiệm' WHERE tenant_id = '67a42b7b-74cc-4882-9592-e762064c32a9';

-- 17 phòng khám trạng thái Draft / Suspended cũng chuẩn hóa 100% tiếng Việt có dấu
UPDATE platform.tenants SET display_name = 'Phòng khám Đa khoa Gia Định', updated_at_utc = now() WHERE id = 'c9e54fcf-ed47-4a31-ac24-3839e224fb35';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Đa khoa Gia Định', contact_email = 'lienhe@giadinhclinic.vn', phone_number = '028 3510 2233', address_line = '118 Nơ Trang Long, Quận Bình Thạnh, TP. Hồ Chí Minh', specialty = 'Đa khoa' WHERE tenant_id = 'c9e54fcf-ed47-4a31-ac24-3839e224fb35';

UPDATE platform.tenants SET display_name = 'Phòng khám Nội Nhi An Khang', updated_at_utc = now() WHERE id = 'e3025d3a-e4a9-4234-af57-db38f2a1ed15';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Nội Nhi An Khang', contact_email = 'cskh@ankhangnhi.vn', phone_number = '028 3811 4455', address_line = '29 Cộng Hòa, Quận Tân Bình, TP. Hồ Chí Minh', specialty = 'Nội khoa · Nhi khoa' WHERE tenant_id = 'e3025d3a-e4a9-4234-af57-db38f2a1ed15';

UPDATE platform.tenants SET display_name = 'Phòng khám Chuyên khoa Mắt Ánh Sáng', updated_at_utc = now() WHERE id = '6bd5131e-50ab-44f0-bbe0-da50859f3d88';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Chuyên khoa Mắt Ánh Sáng', contact_email = 'lienhe@matanhsang.vn', phone_number = '028 3930 1188', address_line = '64 Điện Biên Phủ, Quận 3, TP. Hồ Chí Minh', specialty = 'Nhãn khoa' WHERE tenant_id = '6bd5131e-50ab-44f0-bbe0-da50859f3d88';

UPDATE platform.tenants SET display_name = 'Phòng khám Tai Mũi Họng Tân Bình', updated_at_utc = now() WHERE id = '9dbce498-9bf8-4812-8be3-468cbaa37503';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Tai Mũi Họng Tân Bình', contact_email = 'info@tmhtanbinh.vn', phone_number = '028 3842 6677', address_line = '210 Hoàng Văn Thụ, Quận Tân Bình, TP. Hồ Chí Minh', specialty = 'Tai Mũi Họng' WHERE tenant_id = '9dbce498-9bf8-4812-8be3-468cbaa37503';

UPDATE platform.tenants SET display_name = 'Phòng khám Sản Phụ khoa Hồng Phúc', updated_at_utc = now() WHERE id = '16f62d65-f096-41b5-a933-5f5f1463fb60';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Sản Phụ khoa Hồng Phúc', contact_email = 'lienhe@hongphucclinic.vn', phone_number = '028 3925 3344', address_line = '155 Nguyễn Thị Minh Khai, Quận 1, TP. Hồ Chí Minh', specialty = 'Sản Phụ khoa' WHERE tenant_id = '16f62d65-f096-41b5-a933-5f5f1463fb60';

UPDATE platform.tenants SET display_name = 'Phòng khám Cơ Xương Khớp Sài Gòn', updated_at_utc = now() WHERE id = 'a609dbce-4c2b-4583-a849-5f10b6257fc4';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Cơ Xương Khớp Sài Gòn', contact_email = 'cskh@cxksaigon.vn', phone_number = '028 3862 5500', address_line = '88 Sư Vạn Hạnh, Quận 10, TP. Hồ Chí Minh', specialty = 'Cơ Xương Khớp · Phục hồi chức năng' WHERE tenant_id = 'a609dbce-4c2b-4583-a849-5f10b6257fc4';

UPDATE platform.tenants SET display_name = 'Phòng khám Nội tiết Hòa Bình', updated_at_utc = now() WHERE id = '4ada6d76-ad48-4df7-9490-128b4e5dfcf1';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Nội tiết Hòa Bình', contact_email = 'lienhe@noitiethoabinh.vn', phone_number = '024 3852 1199', address_line = '120 Thái Hà, Quận Đống Đa, Hà Nội', specialty = 'Nội tiết · Đái tháo đường' WHERE tenant_id = '4ada6d76-ad48-4df7-9490-128b4e5dfcf1';

UPDATE platform.tenants SET display_name = 'Phòng khám Y học Cổ truyền Tuệ Tĩnh', updated_at_utc = now() WHERE id = '39eab4f3-381e-4cfd-a894-39cb69ba0396';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Y học Cổ truyền Tuệ Tĩnh', contact_email = 'info@yhcttuetinh.vn', phone_number = '024 3733 8822', address_line = '45 Kim Mã, Quận Ba Đình, Hà Nội', specialty = 'Y học cổ truyền · Châm cứu' WHERE tenant_id = '39eab4f3-381e-4cfd-a894-39cb69ba0396';

UPDATE platform.tenants SET display_name = 'Phòng khám Thần kinh & Giấc ngủ Việt Mỹ', updated_at_utc = now() WHERE id = '8cd19768-366f-4dd8-b7f9-4fd199d3b644';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Thần kinh & Giấc ngủ Việt Mỹ', contact_email = 'lienhe@thankinhvietmy.vn', phone_number = '028 3899 7744', address_line = '72 Võ Văn Tần, Quận 3, TP. Hồ Chí Minh', specialty = 'Thần kinh' WHERE tenant_id = '8cd19768-366f-4dd8-b7f9-4fd199d3b644';

UPDATE platform.tenants SET display_name = 'Phòng khám Mẹ & Bé Hồng Ngọc', updated_at_utc = now() WHERE id = 'a2615dba-d1c1-4240-aa07-a2f3bb1719ce';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Mẹ & Bé Hồng Ngọc', contact_email = 'cskh@mebehongngoc.vn', phone_number = '024 3927 5568', address_line = '55 Yên Ninh, Quận Ba Đình, Hà Nội', specialty = 'Nhi khoa · Sản khoa' WHERE tenant_id = 'a2615dba-d1c1-4240-aa07-a2f3bb1719ce';

UPDATE platform.tenants SET display_name = 'Phòng khám Đa khoa Phú Mỹ Hưng', updated_at_utc = now() WHERE id = 'c87c10b4-1359-409e-95ce-60cd7526a2ec';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Đa khoa Phú Mỹ Hưng', contact_email = 'lienhe@phumyhungclinic.vn', phone_number = '028 5412 6688', address_line = '102 Tôn Dật Tiên, Quận 7, TP. Hồ Chí Minh', specialty = 'Đa khoa quốc tế' WHERE tenant_id = 'c87c10b4-1359-409e-95ce-60cd7526a2ec';

UPDATE platform.tenants SET display_name = 'Phòng khám Răng Hàm Mặt Hoàng Gia', updated_at_utc = now() WHERE id = '1828b119-45f9-4ec9-b57f-00833a5324f5';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Răng Hàm Mặt Hoàng Gia', contact_email = 'info@nhakhoahoanggia.vn', phone_number = '028 3829 3311', address_line = '36 Lý Tự Trọng, Quận 1, TP. Hồ Chí Minh', specialty = 'Răng Hàm Mặt' WHERE tenant_id = '1828b119-45f9-4ec9-b57f-00833a5324f5';

UPDATE platform.tenants SET display_name = 'Phòng khám Hô hấp & Dị ứng An Bình', updated_at_utc = now() WHERE id = '8317fafa-a393-45ec-9c6d-cacef3796a62';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Hô hấp & Dị ứng An Bình', contact_email = 'lienhe@hohapanbinh.vn', phone_number = '028 3855 4499', address_line = '146 An Dương Vương, Quận 5, TP. Hồ Chí Minh', specialty = 'Hô hấp · Dị ứng' WHERE tenant_id = '8317fafa-a393-45ec-9c6d-cacef3796a62';

UPDATE platform.tenants SET display_name = 'Phòng khám Tiêu hóa & Gan mật Đại An', updated_at_utc = now() WHERE id = '051a6be3-ae0e-4104-b919-e25e3b1d5c52';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Tiêu hóa & Gan mật Đại An', contact_email = 'cskh@tieuhaodaian.vn', phone_number = '024 3622 9900', address_line = '98 Giải Phóng, Quận Hai Bà Trưng, Hà Nội', specialty = 'Tiêu hóa · Gan mật' WHERE tenant_id = '051a6be3-ae0e-4104-b919-e25e3b1d5c52';

UPDATE platform.tenants SET display_name = 'Phòng khám Phục hồi Chức năng Sống Khỏe', updated_at_utc = now() WHERE id = '87ed44d4-86d3-497c-8c99-71d8a004de80';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Phục hồi Chức năng Sống Khỏe', contact_email = 'lienhe@songkhoeclinic.vn', phone_number = '028 3890 1234', address_line = '19 Lê Quang Định, Quận Bình Thạnh, TP. Hồ Chí Minh', specialty = 'Vật lý trị liệu' WHERE tenant_id = '87ed44d4-86d3-497c-8c99-71d8a004de80';

UPDATE platform.tenants SET display_name = 'Phòng khám Dinh dưỡng Trẻ em Việt', updated_at_utc = now() WHERE id = '20d2b46f-ed5b-496f-be6b-79ec6f1a75f1';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Dinh dưỡng Trẻ em Việt', contact_email = 'info@dinhduongtreemviet.vn', phone_number = '024 3771 8866', address_line = '82 Láng Hạ, Quận Đống Đa, Hà Nội', specialty = 'Dinh dưỡng · Nhi khoa' WHERE tenant_id = '20d2b46f-ed5b-496f-be6b-79ec6f1a75f1';

UPDATE platform.tenants SET display_name = 'Phòng khám Khám Sức khỏe Doanh nghiệp Việt', updated_at_utc = now() WHERE id = '4ce09843-5d16-4622-9a9c-0d09001c951e';
UPDATE platform.tenant_profiles SET clinic_name = 'Phòng khám Khám Sức khỏe Doanh nghiệp Việt', contact_email = 'lienhe@kskdoanhnghiep.vn', phone_number = '028 3824 5577', address_line = '240 Pasteur, Quận 3, TP. Hồ Chí Minh', specialty = 'Khám tổng quát doanh nghiệp' WHERE tenant_id = '4ce09843-5d16-4622-9a9c-0d09001c951e';

-- Chuẩn hóa tên miền & thông điệp DNS/SSL tiếng Việt có dấu (platform.tenant_domains)
UPDATE platform.tenant_domains
SET domain_name = 'antam.clinicos.vn',
    normalized_domain_name = 'antam.clinicos.vn',
    dns_records = '[{"host": "antam.clinicos.vn", "status": "verified", "message": "Đã xác thực bản ghi DNS thành công.", "recordType": "CNAME", "actualValue": "edge.clinicos.vn", "expectedValue": "edge.clinicos.vn"}]'::jsonb,
    ssl_issuer = 'Let''s Encrypt (Tự động)',
    status_message = 'Chứng chỉ bảo mật HTTPS đã được cấp phát và đang hoạt động ổn định.',
    expires_at_utc = TIMESTAMPTZ '2027-03-06 00:00:00+00',
    ssl_renewal_due_at_utc = TIMESTAMPTZ '2027-02-20 00:00:00+00'
WHERE id = 'f061b8a2-541e-492c-bcb2-949a9fc98e32'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE platform.tenant_domains SET domain_name = 'giadinh.clinicos.vn', normalized_domain_name = 'giadinh.clinicos.vn' WHERE id = '1ba5cab9-9b6d-4730-9961-ae4ee8287610';
UPDATE platform.tenant_domains SET domain_name = 'ankhangnhi.clinicos.vn', normalized_domain_name = 'ankhangnhi.clinicos.vn' WHERE id = '7d2e8775-f573-4b67-9118-6f83e296b5fb';
UPDATE platform.tenant_domains SET domain_name = 'saigoncare.clinicos.vn', normalized_domain_name = 'saigoncare.clinicos.vn' WHERE id = 'dcf66d5e-5afb-41b8-8f01-7e9e2f699e4d';
UPDATE platform.tenant_domains SET domain_name = 'phuongdong.clinicos.vn', normalized_domain_name = 'phuongdong.clinicos.vn' WHERE id = 'a5c8b7d6-4623-464d-b618-fbb52f63f6f9';
UPDATE platform.tenant_domains SET domain_name = 'binhminh.clinicos.vn', normalized_domain_name = 'binhminh.clinicos.vn' WHERE id = '894eaff5-a9d0-4a43-b69f-d23beee81c88';
UPDATE platform.tenant_domains SET domain_name = 'matanhsang.clinicos.vn', normalized_domain_name = 'matanhsang.clinicos.vn' WHERE id = 'a1c6f84f-fda2-432e-aab3-3d2e7413e6d5';
UPDATE platform.tenant_domains SET domain_name = 'tmhtanbinh.clinicos.vn', normalized_domain_name = 'tmhtanbinh.clinicos.vn' WHERE id = '3f578256-3d22-4683-b6e8-a749883050bd';
UPDATE platform.tenant_domains SET domain_name = 'hongphuc.clinicos.vn', normalized_domain_name = 'hongphuc.clinicos.vn' WHERE id = 'eafe0dc4-fe49-4a0e-8947-75f6626d9d10';
UPDATE platform.tenant_domains SET domain_name = 'cxksaigon.clinicos.vn', normalized_domain_name = 'cxksaigon.clinicos.vn' WHERE id = '918760c1-fda8-46c8-9034-7c02ee2ffcc5';
UPDATE platform.tenant_domains SET domain_name = 'noitiethoabinh.clinicos.vn', normalized_domain_name = 'noitiethoabinh.clinicos.vn' WHERE id = 'e977870a-b31f-4014-b5ea-f0617cf8902d';
UPDATE platform.tenant_domains SET domain_name = 'dalieuthanhxuan.clinicos.vn', normalized_domain_name = 'dalieuthanhxuan.clinicos.vn' WHERE id = '45b48414-5143-4874-89ed-821a86eb853b';
UPDATE platform.tenant_domains SET domain_name = 'yhcttuetinh.clinicos.vn', normalized_domain_name = 'yhcttuetinh.clinicos.vn' WHERE id = 'ea83a9e3-ee32-437a-b43c-da34073cb8f6';
UPDATE platform.tenant_domains SET domain_name = 'thankinhvietmy.clinicos.vn', normalized_domain_name = 'thankinhvietmy.clinicos.vn' WHERE id = 'c1a730e2-1810-4876-8729-bf2977609eb1';
UPDATE platform.tenant_domains SET domain_name = 'mebehongngoc.clinicos.vn', normalized_domain_name = 'mebehongngoc.clinicos.vn' WHERE id = 'f738001d-2fd2-47eb-8d5f-4f983730fc6e';
UPDATE platform.tenant_domains SET domain_name = 'phumyhung.clinicos.vn', normalized_domain_name = 'phumyhung.clinicos.vn' WHERE id = '0d180117-9c9f-4a40-b506-e50a65c43677';
UPDATE platform.tenant_domains SET domain_name = 'nhakhoahoanggia.clinicos.vn', normalized_domain_name = 'nhakhoahoanggia.clinicos.vn' WHERE id = 'e2b37ee1-ca4e-4697-8ad0-7f2af582e12b';
UPDATE platform.tenant_domains SET domain_name = 'nucuoiviet.clinicos.vn', normalized_domain_name = 'nucuoiviet.clinicos.vn' WHERE id = '8ddb4ad3-935a-4b90-a50a-e797d466ee30';
UPDATE platform.tenant_domains SET domain_name = 'hohapanbinh.vn', normalized_domain_name = 'hohapanbinh.vn' WHERE id = 'dbea47c9-c8e6-42ff-8eef-c7729b77122f';
UPDATE platform.tenant_domains SET domain_name = 'hohapanbinh.clinicos.vn', normalized_domain_name = 'hohapanbinh.clinicos.vn' WHERE id = 'ac5af56b-aa5d-48e7-b1a6-f201c5c3dba1';
UPDATE platform.tenant_domains SET domain_name = 'tieuhaodaian.clinicos.vn', normalized_domain_name = 'tieuhaodaian.clinicos.vn' WHERE id = '01c0970b-ad22-4c0e-899f-47a79259c6a6';
UPDATE platform.tenant_domains SET domain_name = 'vietkhangheart.clinicos.vn', normalized_domain_name = 'vietkhangheart.clinicos.vn' WHERE id = '4c2bfea8-7be2-400a-b4bd-1da2b5350791';
UPDATE platform.tenant_domains SET domain_name = 'songkhoe.clinicos.vn', normalized_domain_name = 'songkhoe.clinicos.vn' WHERE id = '3c10203a-0b69-49f0-98a8-66264ff3cdce';
UPDATE platform.tenant_domains SET domain_name = 'dinhduongtreem.clinicos.vn', normalized_domain_name = 'dinhduongtreem.clinicos.vn' WHERE id = 'b2282a58-c6b7-4643-a104-578f76cbcf66';
UPDATE platform.tenant_domains SET domain_name = 'kskdoanhnghiep.clinicos.vn', normalized_domain_name = 'kskdoanhnghiep.clinicos.vn' WHERE id = '43a7fd68-2b0b-49a0-b351-657519aa1071';
UPDATE platform.tenant_domains SET domain_name = 'nhihanhphuc.clinicos.vn', normalized_domain_name = 'nhihanhphuc.clinicos.vn' WHERE id = 'c4d362bb-f977-4bfa-8d71-c71441ec035c';
UPDATE platform.tenant_domains SET domain_name = 'taman.clinicos.vn', normalized_domain_name = 'taman.clinicos.vn' WHERE id = '52534cce-e1ee-482c-aa9c-d23c54dcd22a';
UPDATE platform.tenant_domains SET domain_name = 'minhduc.clinicos.vn', normalized_domain_name = 'minhduc.clinicos.vn' WHERE id = '4ab77386-8f51-43f2-b83c-983449cfa31b';

UPDATE platform.tenant_domains SET status_message = 'Đang chờ lan truyền bản ghi DNS và cấp phát chứng chỉ SSL.' WHERE status_message = 'Domain is waiting for DNS propagation and SSL provisioning.';
UPDATE platform.tenant_domains SET status_message = 'Chưa cấu hình nhà cung cấp cấp phát chứng chỉ SSL tự động.' WHERE status_message = 'SSL issuer provider is not configured.';
UPDATE platform.tenant_domains SET status_message = 'Chưa tìm thấy bản ghi DNS hợp lệ, vui lòng kiểm tra lại cấu hình.' WHERE status_message = 'DNS provider lookup failed safely.';
UPDATE platform.tenant_domains SET status_message = 'Đã tiếp nhận yêu cầu kiểm tra lại DNS, hệ thống sẽ tự động xác thực.' WHERE status_message = 'DNS retry accepted. Next automated check scheduled.';
UPDATE platform.tenant_domains SET status_message = 'Bản ghi DNS chưa hoàn tất xác thực.' WHERE status_message = 'Smoke DNS not verified.';
UPDATE platform.tenant_domains SET status_message = 'Đã xác thực DNS, đang chờ cấp phát lại chứng chỉ SSL.' WHERE status_message = 'DNS verified for stale dead-letter smoke.';

-- Cập nhật lại host/message tiếng Việt trong dns_records của các tên miền còn lại (nếu có chuỗi Smoke)
UPDATE platform.tenant_domains
SET dns_records = jsonb_build_array(
    jsonb_build_object(
        'host', domain_name,
        'recordType', 'CNAME',
        'expectedValue', 'edge.clinicos.vn',
        'actualValue', CASE WHEN dns_status = 'verified' THEN 'edge.clinicos.vn' ELSE '' END,
        'status', dns_status,
        'message', CASE
            WHEN dns_status = 'verified' THEN 'Đã xác thực bản ghi DNS thành công.'
            WHEN dns_status = 'propagating' THEN 'Bản ghi DNS đang trong quá trình lan truyền.'
            WHEN dns_status = 'failed' THEN 'Chưa tìm thấy bản ghi CNAME trỏ về edge.clinicos.vn.'
            ELSE 'Đang chờ phòng khám trỏ bản ghi CNAME về edge.clinicos.vn.'
        END
    )
)
WHERE id <> 'f061b8a2-541e-492c-bcb2-949a9fc98e32';

-- -----------------------------------------------------------------------------
-- 3. Chuẩn hóa & làm giàu dịch vụ khám (catalog.clinic_services)
--    Category dùng đúng enum ServiceCategory của hệ thống:
--    general, specialist, dental, dermatology, nutrition, rehabilitation, laboratory, imaging
-- -----------------------------------------------------------------------------
UPDATE catalog.clinic_services
SET name = 'Khám tổng quát chuyên sâu',
    category = 'general',
    description = 'Khám lâm sàng toàn diện, đánh giá chỉ số sinh hiệu và tư vấn tầm soát sức khỏe cùng bác sĩ chuyên khoa Nội.',
    duration_minutes = 30,
    price = 350000.00,
    currency = 'VND',
    status = 'active',
    updated_at = now()
WHERE id = '3885ae55-1b2a-4ac9-907c-0f808719fab6'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE catalog.clinic_services
SET name = 'Siêu âm & Tư vấn Tim mạch',
    category = 'specialist',
    description = 'Đo điện tâm đồ 12 chuyển đạo, siêu âm Doppler tim mạch và xây dựng phác đồ theo dõi huyết áp cá nhân hóa.',
    duration_minutes = 45,
    price = 550000.00,
    currency = 'VND',
    status = 'active',
    updated_at = now()
WHERE id = 'b0c605e6-d99b-4bbc-9ee5-8213efee7d35'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

INSERT INTO catalog.clinic_services (
    id, tenant_id, name, category, description, duration_minutes, price, currency, status, created_at, updated_at
)
VALUES
    (
        '7a100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Khám Nhi khoa & Tư vấn phát triển',
        'specialist',
        'Thăm khám hô hấp, tiêu hóa, đánh giá tăng trưởng thể chất và tư vấn tiêm chủng, dinh dưỡng theo từng giai đoạn cho trẻ.',
        30,
        320000.00,
        'VND',
        'active',
        now() - interval '10 days',
        now()
    ),
    (
        '7a100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Khám Da liễu & Soi da chuyên sâu',
        'dermatology',
        'Phân tích cấu trúc da đa tầng, điều trị viêm da cơ địa, mụn trứng cá và tư vấn phác đồ chăm sóc phục hồi da chuẩn y khoa.',
        30,
        380000.00,
        'VND',
        'active',
        now() - interval '9 days',
        now()
    ),
    (
        '7a100003-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Khám Nha khoa tổng quát & Cạo vôi răng',
        'dental',
        'Kiểm tra sức khỏe răng miệng toàn diện, lấy cao răng bằng sóng siêu âm êm ái và đánh bóng men răng an toàn.',
        40,
        400000.00,
        'VND',
        'active',
        now() - interval '8 days',
        now()
    ),
    (
        '7a100004-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Gói xét nghiệm sinh hóa & Mỡ máu toàn diện',
        'laboratory',
        'Định lượng công thức máu, đường huyết lúc đói, HbA1c, bộ mỡ máu, chức năng gan thận với kết quả trả trong ngày trên Sổ khám bệnh.',
        20,
        950000.00,
        'VND',
        'active',
        now() - interval '7 days',
        now()
    ),
    (
        '7a100005-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Siêu âm ổ bụng tổng quát & Tuyến giáp',
        'imaging',
        'Siêu âm màu độ phân giải cao tầm soát gan, mật, tụy, thận và tuyến giáp do bác sĩ Chẩn đoán hình ảnh trực tiếp thực hiện.',
        30,
        450000.00,
        'VND',
        'active',
        now() - interval '6 days',
        now()
    ),
    (
        '7a100006-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Tư vấn dinh dưỡng & Kiểm soát bệnh mạn tính',
        'nutrition',
        'Xây dựng thực đơn cá nhân hóa hỗ trợ kiểm soát tăng huyết áp, đái tháo đường và rối loạn chuyển hóa bền vững.',
        35,
        300000.00,
        'VND',
        'active',
        now() - interval '5 days',
        now()
    )
ON CONFLICT (id) DO UPDATE
SET name = EXCLUDED.name,
    category = EXCLUDED.category,
    description = EXCLUDED.description,
    duration_minutes = EXCLUDED.duration_minutes,
    price = EXCLUDED.price,
    currency = EXCLUDED.currency,
    status = EXCLUDED.status,
    updated_at = now();

-- -----------------------------------------------------------------------------
-- 4. Chuẩn hóa & bổ sung đội ngũ bác sĩ (catalog.staff_members)
-- -----------------------------------------------------------------------------
UPDATE catalog.staff_members
SET full_name = 'BS.CKII Nguyễn Minh Khoa',
    role = 'doctor',
    specialization = 'Nội Tổng Quát',
    phone = '0901 234 567',
    email = 'bs.khoa@antamclinic.vn',
    status = 'active',
    updated_at = now()
WHERE id = '6bab2a2c-8a80-43a5-ad10-e47a2f9a8b8d'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE catalog.staff_members
SET full_name = 'ThS.BS Trần Bảo Ngọc',
    role = 'doctor',
    specialization = 'Tim Mạch',
    phone = '0902 345 678',
    email = 'bs.ngoc@antamclinic.vn',
    status = 'active',
    updated_at = now()
WHERE id = '2e43c2dd-6e8b-4aab-af03-8a70e867b19b'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

-- Chuẩn hóa bác sĩ không dấu ở tenant f9b42fff-...
UPDATE catalog.staff_members
SET full_name = 'BS.CKI Hoàng Minh Trần',
    specialization = 'Nội Tổng Quát',
    updated_at = now()
WHERE id = '8e4923f1-ae32-4a1c-9f91-c607e1572c0b';

UPDATE catalog.staff_members
SET full_name = 'ThS.BS Nguyễn Thùy Linh',
    specialization = 'Tim Mạch',
    updated_at = now()
WHERE id = 'feeb8aab-5c5a-4a72-a4b1-979d72fa9574';

INSERT INTO catalog.staff_members (
    id, tenant_id, full_name, role, specialization, phone, email, avatar_url, status, created_at, updated_at
)
VALUES
    (
        '7b100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'BS.CKI Lê Thảo Nhi',
        'doctor',
        'Nhi Khoa',
        '0903 456 789',
        'bs.nhi@antamclinic.vn',
        '',
        'active',
        now() - interval '10 days',
        now()
    ),
    (
        '7b100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'ThS.BS Phạm Gia Hân',
        'doctor',
        'Da Liễu',
        '0904 567 890',
        'bs.han@antamclinic.vn',
        '',
        'active',
        now() - interval '9 days',
        now()
    ),
    (
        '7b100003-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'BS.CKI Đặng Quốc Huy',
        'doctor',
        'Răng Hàm Mặt',
        '0905 678 901',
        'bs.huy@antamclinic.vn',
        '',
        'active',
        now() - interval '8 days',
        now()
    ),
    (
        '7b100004-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'BS.CKI Võ Thanh Tùng',
        'doctor',
        'Chẩn Đoán Hình Ảnh',
        '0906 789 012',
        'bs.tung@antamclinic.vn',
        '',
        'active',
        now() - interval '7 days',
        now()
    )
ON CONFLICT (id) DO UPDATE
SET full_name = EXCLUDED.full_name,
    role = EXCLUDED.role,
    specialization = EXCLUDED.specialization,
    phone = EXCLUDED.phone,
    email = EXCLUDED.email,
    status = EXCLUDED.status,
    updated_at = now();

-- -----------------------------------------------------------------------------
-- 5. Gắn bác sĩ phụ trách từng dịch vụ (catalog.staff_service_assignments)
--    và tạo lịch làm việc tiêu chuẩn Thứ 2 – Thứ 7 (catalog.staff_work_schedules)
-- -----------------------------------------------------------------------------
INSERT INTO catalog.staff_service_assignments (tenant_id, staff_id, service_id, created_at, updated_at)
VALUES
    -- BS.CKII Nguyễn Minh Khoa -> Khám tổng quát, Xét nghiệm, Tư vấn dinh dưỡng
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '6bab2a2c-8a80-43a5-ad10-e47a2f9a8b8d', '3885ae55-1b2a-4ac9-907c-0f808719fab6', now(), now()),
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '6bab2a2c-8a80-43a5-ad10-e47a2f9a8b8d', '7a100004-b73f-4171-8e56-9b133c437de6', now(), now()),
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '6bab2a2c-8a80-43a5-ad10-e47a2f9a8b8d', '7a100006-b73f-4171-8e56-9b133c437de6', now(), now()),
    -- ThS.BS Trần Bảo Ngọc -> Siêu âm & Tư vấn Tim mạch, Khám tổng quát
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '2e43c2dd-6e8b-4aab-af03-8a70e867b19b', 'b0c605e6-d99b-4bbc-9ee5-8213efee7d35', now(), now()),
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '2e43c2dd-6e8b-4aab-af03-8a70e867b19b', '3885ae55-1b2a-4ac9-907c-0f808719fab6', now(), now()),
    -- BS.CKI Lê Thảo Nhi -> Khám Nhi khoa, Tư vấn dinh dưỡng
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '7b100001-b73f-4171-8e56-9b133c437de6', '7a100001-b73f-4171-8e56-9b133c437de6', now(), now()),
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '7b100001-b73f-4171-8e56-9b133c437de6', '7a100006-b73f-4171-8e56-9b133c437de6', now(), now()),
    -- ThS.BS Phạm Gia Hân -> Khám Da liễu
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '7b100002-b73f-4171-8e56-9b133c437de6', '7a100002-b73f-4171-8e56-9b133c437de6', now(), now()),
    -- BS.CKI Đặng Quốc Huy -> Khám Nha khoa
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '7b100003-b73f-4171-8e56-9b133c437de6', '7a100003-b73f-4171-8e56-9b133c437de6', now(), now()),
    -- BS.CKI Võ Thanh Tùng -> Siêu âm ổ bụng & Tuyến giáp, Xét nghiệm
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '7b100004-b73f-4171-8e56-9b133c437de6', '7a100005-b73f-4171-8e56-9b133c437de6', now(), now()),
    ('b73f1d08-c105-4171-8e56-9b133c437de6', '7b100004-b73f-4171-8e56-9b133c437de6', '7a100004-b73f-4171-8e56-9b133c437de6', now(), now())
ON CONFLICT (tenant_id, staff_id, service_id) DO NOTHING;

INSERT INTO catalog.staff_work_schedules (
    id, tenant_id, staff_id, day_of_week, start_time, end_time, is_available, created_at, updated_at
)
SELECT
    ('7c10' || lpad(s.ord::text, 4, '0') || '-b73f-4171-8e56-' || lpad((d.dow)::text, 12, '0'))::uuid,
    'b73f1d08-c105-4171-8e56-9b133c437de6'::uuid,
    s.staff_id,
    d.dow,
    CASE WHEN d.dow = 7 THEN '' ELSE '08:00' END,
    CASE WHEN d.dow = 6 THEN '12:00' WHEN d.dow = 7 THEN '' ELSE '17:30' END,
    (d.dow <= 6),
    now(),
    now()
FROM (
    VALUES
        (1, '6bab2a2c-8a80-43a5-ad10-e47a2f9a8b8d'::uuid),
        (2, '2e43c2dd-6e8b-4aab-af03-8a70e867b19b'::uuid),
        (3, '7b100001-b73f-4171-8e56-9b133c437de6'::uuid),
        (4, '7b100002-b73f-4171-8e56-9b133c437de6'::uuid),
        (5, '7b100003-b73f-4171-8e56-9b133c437de6'::uuid),
        (6, '7b100004-b73f-4171-8e56-9b133c437de6'::uuid)
) AS s(ord, staff_id)
CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7)) AS d(dow)
ON CONFLICT (tenant_id, staff_id, day_of_week) DO UPDATE
SET start_time = EXCLUDED.start_time,
    end_time = EXCLUDED.end_time,
    is_available = EXCLUDED.is_available,
    updated_at = now();

-- -----------------------------------------------------------------------------
-- 6. Chuẩn hóa danh bạ bệnh nhân (customer.patients) & tài khoản cổng bệnh nhân
-- -----------------------------------------------------------------------------
UPDATE customer.patients
SET full_name = 'Nguyễn Minh Anh',
    gender = 'female',
    date_of_birth = DATE '1992-03-04',
    phone = '0971 092 448',
    address = '45 Lê Văn Sỹ, Phường 13, Quận 3, TP. Hồ Chí Minh',
    status = 'active',
    last_visit = DATE '2026-12-06',
    total_visits = 3,
    insurance_provider = 'Bảo hiểm Y tế TP.HCM',
    insurance_policy_code = 'DN4792108456123',
    insurance_expires_at = DATE '2027-12-31',
    insurance_plan = 'Tuyến cơ sở · Hưởng 80%',
    insurance_verify_status = 'verified',
    emergency_contact_name = 'Nguyễn Hoàng Quân',
    emergency_contact_relationship = 'Chồng',
    emergency_contact_phone = '0908 112 233',
    medical_history_chronic = 'Tăng huyết áp độ 1 ổn định, rối loạn lipid máu nhẹ',
    medical_history_surgeries = 'Chưa từng phẫu thuật lớn',
    medical_history_family = 'Bố có tiền sử tăng huyết áp',
    allergy_drug = 'Chưa ghi nhận dị ứng thuốc',
    allergy_food = 'Nhạy cảm nhẹ với hải sản có vỏ',
    allergy_environmental = 'Dị ứng phấn hoa theo mùa',
    updated_at = now()
WHERE id = 'c56d473e-ce08-42fd-a18a-4e2ea2d11326'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE customer.patients
SET full_name = 'Trần Quốc Bảo',
    gender = 'male',
    date_of_birth = DATE '1988-07-19',
    phone = '0909 888 777',
    address = '210 Cách Mạng Tháng Tám, Phường 10, Quận 3, TP. Hồ Chí Minh',
    status = 'active',
    last_visit = DATE '2026-12-05',
    total_visits = 2,
    insurance_provider = 'Bảo Việt Healthcare',
    insurance_policy_code = 'BVH-2026-88421',
    insurance_expires_at = DATE '2027-06-30',
    insurance_plan = 'Gói Chăm sóc Toàn diện',
    insurance_verify_status = 'verified',
    emergency_contact_name = 'Trần Thị Mai',
    emergency_contact_relationship = 'Vợ',
    emergency_contact_phone = '0912 334 455',
    medical_history_chronic = 'Theo dõi mỡ máu định kỳ',
    allergy_drug = 'Không ghi nhận',
    updated_at = now()
WHERE id = '6e124825-9e55-4870-883a-8f6aed2d6bf8'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE customer.patients
SET full_name = 'Lê Thị Hồng Nhung',
    gender = 'female',
    date_of_birth = DATE '1995-11-12',
    phone = '0901 112 233',
    address = '88 Hai Bà Trưng, Phường Bến Nghé, Quận 1, TP. Hồ Chí Minh',
    status = 'active',
    last_visit = DATE '2026-12-06',
    total_visits = 1,
    insurance_provider = 'PVI Care',
    insurance_policy_code = 'PVI-2026-55109',
    insurance_expires_at = DATE '2027-09-30',
    insurance_plan = 'Nội trú & Ngoại trú',
    insurance_verify_status = 'verified',
    emergency_contact_name = 'Lê Minh Tuấn',
    emergency_contact_relationship = 'Anh trai',
    emergency_contact_phone = '0903 778 899',
    medical_history_chronic = 'Viêm mũi dị ứng thời tiết',
    allergy_drug = 'Không ghi nhận',
    updated_at = now()
WHERE id = '8d98413b-7632-4cc7-a889-8ea6efea9a70'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

UPDATE customer.patients
SET full_name = 'Phạm Văn Khải',
    gender = 'male',
    date_of_birth = DATE '1985-05-22',
    phone = '0909 554 321',
    address = '15 Trần Hưng Đạo, Phường Phạm Ngũ Lão, Quận 1, TP. Hồ Chí Minh',
    status = 'active',
    last_visit = DATE '2026-12-04',
    total_visits = 1,
    insurance_provider = 'Bảo hiểm Y tế TP.HCM',
    insurance_policy_code = 'GD4792001234987',
    insurance_expires_at = DATE '2027-12-31',
    insurance_plan = 'Hộ gia đình',
    insurance_verify_status = 'verified',
    emergency_contact_name = 'Phạm Thị Lan',
    emergency_contact_relationship = 'Vợ',
    emergency_contact_phone = '0907 221 199',
    updated_at = now()
WHERE id = '0a683d69-07eb-4d05-981c-2683983321ed'
  AND tenant_id = 'b73f1d08-c105-4171-8e56-9b133c437de6';

-- Đồng bộ tên bệnh nhân trong identity.patient_accounts
UPDATE identity.patient_accounts SET full_name = 'Phạm Văn Khải' WHERE id = 'b02745b4-7856-4bcf-b20e-70d278226602';
UPDATE identity.patient_accounts SET full_name = 'Trần Quốc Bảo' WHERE id = '6ce79466-691f-4cbe-84b1-90e46e00116d';
UPDATE identity.patient_accounts SET full_name = 'Lê Thị Hồng Nhung' WHERE id = '068a4c4a-e5e8-4b92-8d5d-c930e33e5ad0';

-- Đồng bộ tên bác sĩ trên bệnh án APSO & đơn thuốc khớp danh sách bác sĩ phòng khám
UPDATE customer.patient_clinical_records
SET doctor_name = 'BS.CKII Nguyễn Minh Khoa',
    signed_by = 'BS.CKII Nguyễn Minh Khoa',
    updated_at_utc = now()
WHERE id = '9d2e5c10-7b1a-4d30-9f11-100000000001';

UPDATE customer.patient_clinical_records
SET doctor_name = 'ThS.BS Trần Bảo Ngọc',
    updated_at_utc = now()
WHERE id = '9d2e5c10-7b1a-4d30-9f11-100000000002';

UPDATE customer.patient_clinical_records
SET doctor_name = 'BS.CKI Lê Thảo Nhi',
    updated_at_utc = now()
WHERE id = '9d2e5c10-7b1a-4d30-9f11-100000000003';

UPDATE customer.patient_prescriptions
SET prescribed_by = 'BS.CKII Nguyễn Minh Khoa',
    updated_at_utc = now()
WHERE id = '9d2e5c10-7b1a-4d30-9f11-200000000001';

UPDATE customer.patient_prescriptions
SET prescribed_by = 'ThS.BS Trần Bảo Ngọc',
    updated_at_utc = now()
WHERE id = '9d2e5c10-7b1a-4d30-9f11-200000000002';

-- -----------------------------------------------------------------------------
-- 7. Seed kết quả xét nghiệm (customer.patient_lab_results) & tin nhắn bệnh nhân
-- -----------------------------------------------------------------------------
INSERT INTO customer.patient_lab_results (
    id, tenant_id, patient_id, name, result_date, ordering_doctor, status, unread, values_json, notes, released_at_utc, created_at_utc, updated_at_utc
)
VALUES
    (
        '7d100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'c56d473e-ce08-42fd-a18a-4e2ea2d11326',
        'Gói xét nghiệm sinh hóa & Mỡ máu định kỳ',
        DATE '2026-12-04',
        'ThS.BS Trần Bảo Ngọc',
        'abnormal',
        true,
        '[
            {"label": "Glucose lúc đói", "value": "5.2 mmol/L", "reference": "3.9 - 6.1 mmol/L"},
            {"label": "Cholesterol toàn phần", "value": "5.4 mmol/L", "reference": "< 5.2 mmol/L"},
            {"label": "LDL-Cholesterol", "value": "3.1 mmol/L", "reference": "< 3.0 mmol/L"},
            {"label": "HDL-Cholesterol", "value": "1.4 mmol/L", "reference": "> 1.0 mmol/L"},
            {"label": "Creatinine huyết thanh", "value": "74 µmol/L", "reference": "53 - 97 µmol/L"}
        ]'::jsonb,
        'Chỉ số LDL-C có xu hướng cải thiện rõ so với tháng trước. Tiếp tục duy trì chế độ ăn ít chất béo bão hòa và uống thuốc theo đơn.',
        now() - interval '2 days',
        now() - interval '2 days',
        now()
    ),
    (
        '7d100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'c56d473e-ce08-42fd-a18a-4e2ea2d11326',
        'Tổng phân tích tế bào máu ngoại vi (CBC)',
        DATE '2026-11-29',
        'BS.CKII Nguyễn Minh Khoa',
        'normal',
        false,
        '[
            {"label": "Hồng cầu (RBC)", "value": "4.52 T/L", "reference": "4.0 - 5.2 T/L"},
            {"label": "Huyết sắc tố (HGB)", "value": "134 g/L", "reference": "120 - 160 g/L"},
            {"label": "Bạch cầu (WBC)", "value": "6.8 G/L", "reference": "4.0 - 10.0 G/L"},
            {"label": "Tiểu cầu (PLT)", "value": "245 G/L", "reference": "150 - 400 G/L"}
        ]'::jsonb,
        'Các chỉ số huyết học nằm hoàn toàn trong giới hạn bình thường.',
        now() - interval '7 days',
        now() - interval '7 days',
        now()
    ),
    (
        '7d100003-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        '6e124825-9e55-4870-883a-8f6aed2d6bf8',
        'Xét nghiệm chức năng gan, thận & HbA1c',
        DATE '2026-12-05',
        'BS.CKII Nguyễn Minh Khoa',
        'normal',
        true,
        '[
            {"label": "HbA1c", "value": "5.4%", "reference": "< 5.7%"},
            {"label": "AST (GOT)", "value": "24 U/L", "reference": "< 40 U/L"},
            {"label": "ALT (GPT)", "value": "28 U/L", "reference": "< 41 U/L"},
            {"label": "Axit Uric", "value": "340 µmol/L", "reference": "208 - 428 µmol/L"}
        ]'::jsonb,
        'Chức năng gan thận và kiểm soát đường huyết tốt. Khuyến nghị khám định kỳ sau 6 tháng.',
        now() - interval '1 day',
        now() - interval '1 day',
        now()
    )
ON CONFLICT (id) DO UPDATE
SET name = EXCLUDED.name,
    ordering_doctor = EXCLUDED.ordering_doctor,
    status = EXCLUDED.status,
    values_json = EXCLUDED.values_json,
    notes = EXCLUDED.notes,
    updated_at_utc = now();

INSERT INTO customer.patient_message_threads (
    id, tenant_id, patient_id, doctor_name, specialty, last_message, last_message_at_utc, unread_count, messages_json, created_at_utc, updated_at_utc
)
VALUES
    (
        '7e100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'c56d473e-ce08-42fd-a18a-4e2ea2d11326',
        'ThS.BS Trần Bảo Ngọc',
        'Tim Mạch',
        'Chị Minh Anh nhớ duy trì đo huyết áp buổi sáng trước khi uống thuốc và ghi lại để tái khám ngày 29/12 nhé.',
        now() - interval '3 hours',
        1,
        '[
            {
                "id": "msg-001",
                "sender": "patient",
                "body": "Chào bác sĩ Ngọc, em đã xem kết quả mỡ máu mới trên Sổ khám bệnh. Liều Atorvastatin tối nay em vẫn giữ nguyên phải không ạ?",
                "sentAtUtc": "2026-12-06T06:00:00Z",
                "attachmentName": null
            },
            {
                "id": "msg-002",
                "sender": "doctor",
                "body": "Chào chị Minh Anh, chỉ số LDL-C đã giảm tích cực rồi ạ. Chị giữ nguyên liều 10mg buổi tối, duy trì đo huyết áp buổi sáng và tái khám ngày 29/12 nhé.",
                "sentAtUtc": "2026-12-06T07:15:00Z",
                "attachmentName": null
            }
        ]'::jsonb,
        now() - interval '1 day',
        now()
    ),
    (
        '7e100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        '6e124825-9e55-4870-883a-8f6aed2d6bf8',
        'BS.CKII Nguyễn Minh Khoa',
        'Nội Tổng Quát',
        'Kết quả xét nghiệm gan thận và HbA1c của anh Bảo hoàn toàn bình thường. Anh yên tâm duy trì tập thể dục đều đặn nhé.',
        now() - interval '5 hours',
        1,
        '[
            {
                "id": "msg-101",
                "sender": "doctor",
                "body": "Kết quả xét nghiệm gan thận và HbA1c của anh Bảo hoàn toàn bình thường. Anh yên tâm duy trì tập thể dục đều đặn và ăn nhạt nhé.",
                "sentAtUtc": "2026-12-06T05:30:00Z",
                "attachmentName": "ket-qua-sinh-hoa-tran-quoc-bao.pdf"
            }
        ]'::jsonb,
        now() - interval '1 day',
        now()
    )
ON CONFLICT (id) DO UPDATE
SET doctor_name = EXCLUDED.doctor_name,
    specialty = EXCLUDED.specialty,
    last_message = EXCLUDED.last_message,
    messages_json = EXCLUDED.messages_json,
    updated_at_utc = now();

-- -----------------------------------------------------------------------------
-- 8. Seed lịch hẹn thực tế (booking.appointments & booking.patient_appointment_history)
-- -----------------------------------------------------------------------------
INSERT INTO booking.appointments (
    id, tenant_id, patient_name, patient_phone, service_id, service_name, staff_id, staff_name, date, start_time, end_time, status, source, notes, created_at, updated_at
)
VALUES
    (
        '7f100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Nguyễn Minh Anh',
        '0971 092 448',
        'b0c605e6-d99b-4bbc-9ee5-8213efee7d35',
        'Siêu âm & Tư vấn Tim mạch',
        '2e43c2dd-6e8b-4aab-af03-8a70e867b19b',
        'ThS.BS Trần Bảo Ngọc',
        DATE '2026-12-07',
        TIME '08:30:00',
        TIME '09:15:00',
        'confirmed',
        'online',
        'Tái khám định kỳ theo dõi huyết áp và đọc kết quả mỡ máu.',
        now() - interval '1 day',
        now()
    ),
    (
        '7f100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Trần Quốc Bảo',
        '0909 888 777',
        '3885ae55-1b2a-4ac9-907c-0f808719fab6',
        'Khám tổng quát chuyên sâu',
        '6bab2a2c-8a80-43a5-ad10-e47a2f9a8b8d',
        'BS.CKII Nguyễn Minh Khoa',
        DATE '2026-12-06',
        TIME '09:00:00',
        TIME '09:30:00',
        'waiting',
        'online',
        'Đã nhịn ăn sáng 8 tiếng để kiểm tra sinh hóa máu.',
        now() - interval '1 day',
        now()
    ),
    (
        '7f100003-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Lê Thị Hồng Nhung',
        '0901 112 233',
        '7a100002-b73f-4171-8e56-9b133c437de6',
        'Khám Da liễu & Soi da chuyên sâu',
        '7b100002-b73f-4171-8e56-9b133c437de6',
        'ThS.BS Phạm Gia Hân',
        DATE '2026-12-06',
        TIME '10:00:00',
        TIME '10:30:00',
        'in_progress',
        'online',
        'Khám da kích ứng thời tiết và tư vấn phục hồi hàng rào da.',
        now() - interval '6 hours',
        now()
    ),
    (
        '7f100004-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Phạm Văn Khải',
        '0909 554 321',
        '7a100005-b73f-4171-8e56-9b133c437de6',
        'Siêu âm ổ bụng tổng quát & Tuyến giáp',
        '7b100004-b73f-4171-8e56-9b133c437de6',
        'BS.CKI Võ Thanh Tùng',
        DATE '2026-12-07',
        TIME '14:00:00',
        TIME '14:30:00',
        'confirmed',
        'phone',
        'Đổi lịch chụp kiểm tra từ ngày 04/12 sang chiều mai.',
        now() - interval '12 hours',
        now()
    ),
    (
        '7f100005-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Bé Nguyễn Gia Huy',
        '0918 224 556',
        '7a100001-b73f-4171-8e56-9b133c437de6',
        'Khám Nhi khoa & Tư vấn phát triển',
        '7b100001-b73f-4171-8e56-9b133c437de6',
        'BS.CKI Lê Thảo Nhi',
        DATE '2026-12-06',
        TIME '15:00:00',
        TIME '15:30:00',
        'confirmed',
        'walk_in',
        'Khám sức khỏe định kỳ 24 tháng tuổi và tư vấn dinh dưỡng.',
        now() - interval '3 hours',
        now()
    ),
    (
        '7f100006-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Đỗ Thị Thanh Mai',
        '0904 889 123',
        '7a100003-b73f-4171-8e56-9b133c437de6',
        'Khám Nha khoa tổng quát & Cạo vôi răng',
        '7b100003-b73f-4171-8e56-9b133c437de6',
        'BS.CKI Đặng Quốc Huy',
        DATE '2026-12-05',
        TIME '16:00:00',
        TIME '16:40:00',
        'completed',
        'online',
        'Đã hoàn tất cạo vôi răng siêu âm và hướng dẫn chăm sóc nướu.',
        now() - interval '2 days',
        now() - interval '1 day'
    )
ON CONFLICT (id) DO UPDATE
SET patient_name = EXCLUDED.patient_name,
    service_name = EXCLUDED.service_name,
    staff_name = EXCLUDED.staff_name,
    status = EXCLUDED.status,
    notes = EXCLUDED.notes,
    updated_at = now();

INSERT INTO booking.patient_appointment_history (
    id, tenant_id, patient_id, appointment_date, start_time, end_time, doctor_name, doctor_initials, service_name, status, status_group, actions_json, notes, created_at_utc, updated_at_utc
)
VALUES
    (
        '8a100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'c56d473e-ce08-42fd-a18a-4e2ea2d11326',
        DATE '2026-12-07',
        TIME '08:30:00',
        TIME '09:15:00',
        'ThS.BS Trần Bảo Ngọc',
        'BN',
        'Siêu âm & Tư vấn Tim mạch',
        'Đã xác nhận',
        'upcoming',
        '["detail", "reschedule", "cancel"]'::jsonb,
        'Vui lòng mang theo sổ theo dõi huyết áp tại nhà.',
        now() - interval '1 day',
        now()
    ),
    (
        '8a100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'c56d473e-ce08-42fd-a18a-4e2ea2d11326',
        DATE '2026-11-29',
        TIME '09:00:00',
        TIME '09:30:00',
        'BS.CKII Nguyễn Minh Khoa',
        'MK',
        'Khám tổng quát chuyên sâu',
        'Đã hoàn thành',
        'done',
        '["detail", "rebook", "rate"]'::jsonb,
        'Đã phát hành hồ sơ bệnh án VIS-2026-0801 và đơn thuốc điện tử.',
        now() - interval '7 days',
        now()
    ),
    (
        '8a100003-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        '6e124825-9e55-4870-883a-8f6aed2d6bf8',
        DATE '2026-12-06',
        TIME '09:00:00',
        TIME '09:30:00',
        'BS.CKII Nguyễn Minh Khoa',
        'MK',
        'Khám tổng quát chuyên sâu',
        'Đang chờ khám',
        'upcoming',
        '["detail", "reschedule"]'::jsonb,
        'Nhịn ăn sáng tối thiểu 8 tiếng trước khi lấy máu.',
        now() - interval '1 day',
        now()
    ),
    (
        '8a100004-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        '6e124825-9e55-4870-883a-8f6aed2d6bf8',
        DATE '2026-12-05',
        TIME '08:00:00',
        TIME '08:20:00',
        'BS.CKII Nguyễn Minh Khoa',
        'MK',
        'Gói xét nghiệm sinh hóa & Mỡ máu toàn diện',
        'Đã hoàn thành',
        'done',
        '["detail", "rebook", "rate"]'::jsonb,
        'Kết quả xét nghiệm đã phát hành đầy đủ trên Sổ khám bệnh.',
        now() - interval '2 days',
        now()
    )
ON CONFLICT (id) DO UPDATE
SET doctor_name = EXCLUDED.doctor_name,
    service_name = EXCLUDED.service_name,
    status = EXCLUDED.status,
    notes = EXCLUDED.notes,
    updated_at_utc = now();

-- -----------------------------------------------------------------------------
-- 9. Liên kết patient_id cho hóa đơn bệnh nhân (billing.clinic_patient_invoices)
--    và seed read-model Owner Billing (billing.tenant_billing_summaries, invoices, payments, usage_snapshots)
-- -----------------------------------------------------------------------------
UPDATE billing.clinic_patient_invoices SET patient_id = 'c56d473e-ce08-42fd-a18a-4e2ea2d11326', updated_at_utc = now() WHERE id = '8c1a4b20-6f22-4b10-8a22-100000000001';
UPDATE billing.clinic_patient_invoices SET patient_id = '6e124825-9e55-4870-883a-8f6aed2d6bf8', updated_at_utc = now() WHERE id = '8c1a4b20-6f22-4b10-8a22-100000000002';
UPDATE billing.clinic_patient_invoices SET patient_id = '8d98413b-7632-4cc7-a889-8ea6efea9a70', updated_at_utc = now() WHERE id = '8c1a4b20-6f22-4b10-8a22-100000000003';
UPDATE billing.clinic_patient_invoices SET patient_id = '0a683d69-07eb-4d05-981c-2683983321ed', updated_at_utc = now() WHERE id = '8c1a4b20-6f22-4b10-8a22-100000000004';

-- Owner SaaS Billing read-model cho active tenant & các phòng khám chính (fix 404 trên :5175)
INSERT INTO billing.tenant_billing_summaries (
    tenant_id, plan_code, plan_name, mrr, outstanding, next_invoice_date, source, created_at_utc, updated_at_utc
)
VALUES
    ('b73f1d08-c105-4171-8e56-9b133c437de6', 'growth', 'Growth', 129.00, 0.00, DATE '2027-01-01', 'read-model', now() - interval '30 days', now()),
    ('cc15c50c-0b84-495b-9878-a76367a2b1db', 'premium', 'Premium', 299.00, 0.00, DATE '2027-01-01', 'read-model', now() - interval '60 days', now()),
    ('c1a3e9e3-983b-4525-959c-7d4382fb2e5f', 'starter', 'Starter', 49.00, 49.00, DATE '2027-01-01', 'read-model', now() - interval '45 days', now()),
    ('a6176a88-aeaa-4506-91cf-8e9398c9f7e4', 'growth', 'Growth', 129.00, 0.00, DATE '2027-01-01', 'read-model', now() - interval '40 days', now())
ON CONFLICT (tenant_id) DO UPDATE
SET plan_code = EXCLUDED.plan_code,
    plan_name = EXCLUDED.plan_name,
    mrr = EXCLUDED.mrr,
    outstanding = EXCLUDED.outstanding,
    next_invoice_date = EXCLUDED.next_invoice_date,
    updated_at_utc = now();

INSERT INTO billing.invoices (
    id, tenant_id, invoice_number, issued_date, due_date, amount, status, created_at_utc
)
VALUES
    ('8b100001-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', 'SAAS-2026-1101', DATE '2026-11-01', DATE '2026-11-10', 129.00, 'paid', now() - interval '35 days'),
    ('8b100002-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', 'SAAS-2026-1201', DATE '2026-12-01', DATE '2026-12-10', 129.00, 'paid', now() - interval '5 days'),
    ('8b100003-cc15-495b-9878-a76367a2b1db', 'cc15c50c-0b84-495b-9878-a76367a2b1db', 'SAAS-2026-1202', DATE '2026-12-01', DATE '2026-12-10', 299.00, 'paid', now() - interval '5 days'),
    ('8b100004-c1a3-4525-959c-7d4382fb2e5f', 'c1a3e9e3-983b-4525-959c-7d4382fb2e5f', 'SAAS-2026-1203', DATE '2026-12-01', DATE '2026-12-15', 49.00, 'open', now() - interval '5 days')
ON CONFLICT (tenant_id, invoice_number) DO UPDATE
SET amount = EXCLUDED.amount,
    status = EXCLUDED.status;

INSERT INTO billing.payments (
    id, tenant_id, paid_at_utc, amount, method, status
)
VALUES
    ('8c100001-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', now() - interval '32 days', 129.00, 'VietQR', 'succeeded'),
    ('8c100002-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', now() - interval '3 days', 129.00, 'VietQR', 'succeeded'),
    ('8c100003-cc15-495b-9878-a76367a2b1db', 'cc15c50c-0b84-495b-9878-a76367a2b1db', now() - interval '4 days', 299.00, 'BankTransfer', 'succeeded')
ON CONFLICT (id) DO NOTHING;

INSERT INTO billing.usage_snapshots (
    id, tenant_id, metric, used_value, limit_value, unit
)
VALUES
    ('8d100001-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', 'Bác sĩ hoạt động', 6, 10, 'bác sĩ'),
    ('8d100002-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', 'Lịch hẹn trong tháng', 142, 1000, 'lượt'),
    ('8d100003-b73f-4171-8e56-9b133c437de6', 'b73f1d08-c105-4171-8e56-9b133c437de6', 'Dung lượng hồ sơ EMR', 1.8, 25, 'GB')
ON CONFLICT (tenant_id, metric) DO UPDATE
SET used_value = EXCLUDED.used_value,
    limit_value = EXCLUDED.limit_value,
    unit = EXCLUDED.unit;

-- -----------------------------------------------------------------------------
-- 10. Seed thông báo vận hành tiếng Việt có dấu (notification.tenant_notifications)
-- -----------------------------------------------------------------------------
INSERT INTO notification.tenant_notifications (
    id, tenant_id, title, message, type, tone, icon, created_at_utc, read_at_utc, updated_at_utc
)
VALUES
    (
        '8e100001-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Lịch hẹn mới qua Website',
        'Bệnh nhân Nguyễn Minh Anh vừa đặt lịch Siêu âm & Tư vấn Tim mạch lúc 08:30 ngày 07/12 cùng ThS.BS Trần Bảo Ngọc.',
        'booking',
        'success',
        'calendar',
        now() - interval '2 hours',
        NULL,
        now()
    ),
    (
        '8e100002-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Đã ghi nhận thanh toán VietQR',
        'Hóa đơn INV-2026-0581 của bệnh nhân Nguyễn Minh Anh (600.000 ₫) đã khớp sao kê tự động.',
        'payment',
        'payment',
        'credit-card',
        now() - interval '5 hours',
        NULL,
        now()
    ),
    (
        '8e100003-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Kết quả xét nghiệm đã phát hành',
        'Kết quả Gói xét nghiệm sinh hóa & Mỡ máu của bệnh nhân Trần Quốc Bảo đã sẵn sàng trên Sổ khám bệnh.',
        'alert',
        'info',
        'flask',
        now() - interval '8 hours',
        now() - interval '6 hours',
        now()
    ),
    (
        '8e100004-b73f-4171-8e56-9b133c437de6',
        'b73f1d08-c105-4171-8e56-9b133c437de6',
        'Yêu cầu hoàn phí chờ kế toán duyệt',
        'Giao dịch PAY-2026-0193 (500.000 ₫) của bệnh nhân Phạm Văn Khải đang chờ xác nhận hoàn tiền.',
        'payment',
        'warning',
        'alert-circle',
        now() - interval '1 day',
        NULL,
        now()
    )
ON CONFLICT (id) DO UPDATE
SET title = EXCLUDED.title,
    message = EXCLUDED.message,
    type = EXCLUDED.type,
    tone = EXCLUDED.tone,
    icon = EXCLUDED.icon,
    updated_at_utc = now();

COMMIT;
