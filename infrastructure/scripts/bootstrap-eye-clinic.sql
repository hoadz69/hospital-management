-- =============================================================================
-- Clinic SaaS - Khởi tạo dữ liệu chuẩn Phòng Khám Chuyên Khoa Mắt Ánh Sáng
-- Tenant duy nhất: e1e00001-2026-4000-8000-000000000001 (mat-anh-sang)
-- Tên miền chính:  thucphamthuytrang.site | Phụ: mat-anh-sang.clinicos.vn
-- Đặc tính:        UTF-8, chạy trong 1 transaction (BEGIN ... COMMIT), idempotent.
--                  Dọn sạch toàn bộ dữ liệu phòng khám cũ và khởi tạo lại 1 phòng khám Mắt duy nhất.
--                  Tuyệt đối không chứa mật khẩu thô, khóa SSH, IP hay connection string thật.
-- =============================================================================

SET client_encoding = 'UTF8';

BEGIN;

-- -----------------------------------------------------------------------------
-- 1. Dọn sạch toàn bộ dữ liệu tenant & vận hành cũ trên 9 schema PostgreSQL
--    (Giữ nguyên các bảng danh mục platform.plans, platform.modules,
--     platform.plan_module_entitlements, platform.platform_settings và upsert lại bên dưới)
-- -----------------------------------------------------------------------------
TRUNCATE TABLE
    report.report_export_requests,
    notification.tenant_notification_delivery_outbox,
    notification.tenant_notification_test_probe_audit_logs,
    notification.tenant_notification_test_probes,
    notification.tenant_notification_preference_audit_logs,
    notification.tenant_notification_preferences,
    notification.tenant_notification_read_audit_logs,
    notification.tenant_notifications,
    billing.clinic_patient_payments,
    billing.clinic_patient_invoices,
    billing.refund_provider_outbox,
    billing.refund_ledger,
    billing.operation_requests,
    billing.usage_snapshots,
    billing.plan_changes,
    billing.payments,
    billing.invoices,
    billing.tenant_billing_summaries,
    customer.patient_record_attachments,
    customer.patient_prescriptions,
    customer.patient_clinical_records,
    customer.patient_profile_access_audit_logs,
    customer.patient_message_threads,
    customer.patient_lab_results,
    customer.patient_portal_action_audit_logs,
    customer.patient_sensitive_field_audit_logs,
    customer.patients,
    booking.appointment_status_audit_logs,
    booking.patient_appointment_rebook_requests,
    booking.patient_appointment_actions,
    booking.patient_appointment_history,
    booking.appointments,
    catalog.staff_schedule_audit_logs,
    catalog.staff_service_assignments,
    catalog.staff_work_schedules,
    catalog.staff_members,
    catalog.clinic_services,
    template.active_tenant_templates,
    identity.refresh_tokens,
    identity.patient_otp_challenges,
    identity.patient_accounts,
    identity.invite_delivery_outbox,
    identity.clinic_admin_invites,
    identity.password_setup_tokens,
    identity.user_roles,
    identity.users,
    platform.platform_audit_logs,
    platform.tenant_onboarding_operation_requests,
    platform.ssl_issuance_jobs,
    platform.tenant_plan_assignment_changes,
    platform.tenant_plan_assignments,
    platform.tenant_system_settings,
    platform.tenant_modules,
    platform.tenant_domains,
    platform.tenant_profiles,
    platform.tenants
RESTART IDENTITY CASCADE;

-- -----------------------------------------------------------------------------
-- 2. Chuẩn hóa danh mục gói dịch vụ, module & cấu hình nền tảng tiếng Việt có dấu
-- -----------------------------------------------------------------------------
INSERT INTO platform.plans (
    plan_code, name, description, price_monthly, currency_code, tone, is_popular, display_order, is_active, created_at_utc, updated_at_utc
)
VALUES
    ('starter', 'Starter', 'Dành cho phòng khám quy mô nhỏ, tối đa 2 bác sĩ', 49.00, 'USD', 'info', false, 10, true, now(), now()),
    ('growth', 'Growth', 'Phổ biến nhất cho phòng khám chuyên khoa từ 3–10 bác sĩ', 129.00, 'USD', 'neutral', true, 20, true, now(), now()),
    ('premium', 'Premium', 'Hệ thống phòng khám chuyên sâu, đa chi nhánh và vận hành nâng cao', 299.00, 'USD', 'warning', false, 30, true, now(), now())
ON CONFLICT (plan_code) DO UPDATE
SET name = EXCLUDED.name,
    description = EXCLUDED.description,
    price_monthly = EXCLUDED.price_monthly,
    currency_code = EXCLUDED.currency_code,
    tone = EXCLUDED.tone,
    is_popular = EXCLUDED.is_popular,
    display_order = EXCLUDED.display_order,
    is_active = EXCLUDED.is_active,
    updated_at_utc = now();

INSERT INTO platform.modules (
    module_code, name, category, description, display_order, is_active, created_at_utc, updated_at_utc
)
VALUES
    ('public-website', 'Website phòng khám', 'Website', 'Cổng thông tin công khai chuẩn SEO, giao diện chuyên khoa và tùy biến thương hiệu.', 10, true, now(), now()),
    ('booking-online', 'Đặt lịch trực tuyến', 'Lịch hẹn', 'Đặt lịch khám nhanh 3 bước theo dịch vụ, bác sĩ và khung giờ thực tế.', 20, true, now(), now()),
    ('doctor-schedule', 'Lịch làm việc bác sĩ', 'Vận hành', 'Quản lý ca trực, phân công dịch vụ và lịch làm việc đội ngũ chuyên môn.', 30, true, now(), now()),
    ('patient-records', 'Hồ sơ bệnh nhân', 'Bệnh nhân', 'Quản lý danh bạ bệnh nhân, lịch sử thăm khám, bảo hiểm và tiền sử dị ứng.', 40, true, now(), now()),
    ('apso-eprescribe', 'Bệnh án APSO & Kê đơn điện tử', 'Bệnh án', 'Ghi nhận bệnh án điện tử chuẩn APSO, ký xác nhận và kê đơn thuốc chuẩn xác.', 50, true, now(), now()),
    ('custom-domain', 'Tên miền riêng', 'Tên miền', 'Gắn tên miền thương hiệu riêng và kiểm tra bản ghi DNS tự động.', 60, true, now(), now()),
    ('ssl-auto-renew', 'Chứng chỉ SSL tự động', 'Tên miền', 'Cấp phát và gia hạn chứng chỉ bảo mật HTTPS tự động.', 70, true, now(), now()),
    ('telehealth', 'Tư vấn từ xa', 'Chăm sóc', 'Hỗ trợ tư vấn theo dõi sau khám và chăm sóc bệnh nhân trực tuyến.', 80, true, now(), now()),
    ('reports-analytics', 'Báo cáo & Phân tích', 'Thống kê', 'Theo dõi doanh thu, công suất lịch khám và hiệu quả vận hành phòng khám.', 90, true, now(), now()),
    ('multi-branch', 'Đa chi nhánh', 'Vận hành', 'Quản lý tập trung nhiều cơ sở khám chữa bệnh trên một nền tảng.', 100, true, now(), now()),
    ('api-access', 'Kết nối API mở rộng', 'Nền tảng', 'Tích hợp máy chẩn đoán hình ảnh, hệ thống xét nghiệm và phần mềm kế toán.', 110, true, now(), now()),
    ('priority-support', 'Hỗ trợ ưu tiên 24/7', 'Hỗ trợ', 'Đội ngũ kỹ thuật chuyên trách đồng hành vận hành phòng khám.', 120, true, now(), now())
ON CONFLICT (module_code) DO UPDATE
SET name = EXCLUDED.name,
    category = EXCLUDED.category,
    description = EXCLUDED.description,
    display_order = EXCLUDED.display_order,
    is_active = EXCLUDED.is_active,
    updated_at_utc = now();

INSERT INTO platform.plan_module_entitlements (
    plan_code, module_code, is_enabled, limit_value, display_value, created_at_utc, updated_at_utc
)
VALUES
    ('starter', 'public-website', true, '3', 'Tối đa 3 trang', now(), now()),
    ('growth', 'public-website', true, NULL, 'Không giới hạn', now(), now()),
    ('premium', 'public-website', true, NULL, 'Không giới hạn', now(), now()),
    ('starter', 'booking-online', true, '100', '100 lượt/tháng', now(), now()),
    ('growth', 'booking-online', true, '1000', '1.000 lượt/tháng', now(), now()),
    ('premium', 'booking-online', true, NULL, 'Không giới hạn', now(), now()),
    ('starter', 'doctor-schedule', true, NULL, 'Cơ bản', now(), now()),
    ('growth', 'doctor-schedule', true, NULL, 'Đầy đủ', now(), now()),
    ('premium', 'doctor-schedule', true, NULL, 'Đầy đủ', now(), now()),
    ('starter', 'patient-records', false, NULL, NULL, now(), now()),
    ('growth', 'patient-records', true, NULL, 'Không giới hạn', now(), now()),
    ('premium', 'patient-records', true, NULL, 'Không giới hạn', now(), now()),
    ('starter', 'apso-eprescribe', false, NULL, NULL, now(), now()),
    ('growth', 'apso-eprescribe', true, NULL, 'Tiêu chuẩn', now(), now()),
    ('premium', 'apso-eprescribe', true, NULL, 'Nâng cao', now(), now()),
    ('starter', 'custom-domain', false, NULL, NULL, now(), now()),
    ('growth', 'custom-domain', true, '1', '1 tên miền riêng', now(), now()),
    ('premium', 'custom-domain', true, NULL, 'Không giới hạn', now(), now()),
    ('starter', 'ssl-auto-renew', true, NULL, 'Tự động', now(), now()),
    ('growth', 'ssl-auto-renew', true, NULL, 'Tự động', now(), now()),
    ('premium', 'ssl-auto-renew', true, NULL, 'Tự động', now(), now()),
    ('starter', 'telehealth', false, NULL, NULL, now(), now()),
    ('growth', 'telehealth', true, '50', 'Tối đa 50 ca/tháng', now(), now()),
    ('premium', 'telehealth', true, NULL, 'Không giới hạn', now(), now()),
    ('starter', 'reports-analytics', true, NULL, 'Cơ bản', now(), now()),
    ('growth', 'reports-analytics', true, NULL, 'Nâng cao', now(), now()),
    ('premium', 'reports-analytics', true, NULL, 'Nâng cao & Xuất báo cáo', now(), now()),
    ('starter', 'multi-branch', false, NULL, NULL, now(), now()),
    ('growth', 'multi-branch', false, NULL, NULL, now(), now()),
    ('premium', 'multi-branch', true, NULL, 'Không giới hạn', now(), now()),
    ('starter', 'api-access', false, NULL, NULL, now(), now()),
    ('growth', 'api-access', false, NULL, NULL, now(), now()),
    ('premium', 'api-access', true, NULL, 'Đầy đủ', now(), now()),
    ('starter', 'priority-support', false, NULL, NULL, now(), now()),
    ('growth', 'priority-support', true, NULL, 'Hỗ trợ qua Email', now(), now()),
    ('premium', 'priority-support', true, NULL, 'Hotline & Email 24/7', now(), now())
ON CONFLICT (plan_code, module_code) DO UPDATE
SET is_enabled = EXCLUDED.is_enabled,
    limit_value = EXCLUDED.limit_value,
    display_value = EXCLUDED.display_value,
    updated_at_utc = now();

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
    last_audit_reason,
    created_at_utc,
    updated_at_utc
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
        {"id":"pay-vnpay","name":"VNPay","channel":"QR / Ngân hàng","enabled":false,"modeNote":"Chưa kích hoạt cổng thanh toán tự động"},
        {"id":"pay-momo","name":"MoMo","channel":"Ví điện tử","enabled":false,"modeNote":"Chưa kích hoạt ví điện tử tự động"},
        {"id":"pay-vietqr","name":"VietQR","channel":"QR / Chuyển khoản","enabled":true,"modeNote":"Chế độ chuyển khoản tĩnh chuẩn VietQR"},
        {"id":"pay-stripe","name":"Stripe","channel":"Thẻ quốc tế","enabled":false,"modeNote":"Chưa kích hoạt thẻ quốc tế"}
    ]'::jsonb,
    '[
        {"id":"notif-email","name":"Email SMTP","channel":"Email","enabled":true,"modeNote":"Hệ thống gửi email nội bộ sẵn sàng xử lý hàng đợi"},
        {"id":"notif-sms","name":"Cổng tin nhắn SMS","channel":"SMS","enabled":false,"modeNote":"Chưa kích hoạt cổng SMS ngoài"},
        {"id":"notif-zns","name":"Zalo ZNS","channel":"ZNS","enabled":false,"modeNote":"Chưa kích hoạt mẫu tin nhắn Zalo ZNS"},
        {"id":"notif-realtime","name":"Cập nhật thời gian thực","channel":"Thời gian thực","enabled":true,"modeNote":"Đẩy thông báo tức thời tới quầy tiếp đón"}
    ]'::jsonb,
    'admin@thucphamthuytrang.site',
    'Khởi tạo cấu hình nền tảng chuẩn hóa cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng.',
    now(),
    now()
)
ON CONFLICT (settings_key) DO UPDATE
SET default_subdomain_suffix = EXCLUDED.default_subdomain_suffix,
    cname_target = EXCLUDED.cname_target,
    txt_verify_prefix = EXCLUDED.txt_verify_prefix,
    auto_ssl_enabled = EXCLUDED.auto_ssl_enabled,
    linear_audit_days = EXCLUDED.linear_audit_days,
    hipaa_archive_years = EXCLUDED.hipaa_archive_years,
    mask_pii_payload = EXCLUDED.mask_pii_payload,
    require_audit_reason = EXCLUDED.require_audit_reason,
    payment_providers_json = EXCLUDED.payment_providers_json,
    notification_workers_json = EXCLUDED.notification_workers_json,
    updated_by = EXCLUDED.updated_by,
    last_audit_reason = EXCLUDED.last_audit_reason,
    updated_at_utc = now();

-- -----------------------------------------------------------------------------
-- 3. Khởi tạo Tenant duy nhất: Phòng Khám Chuyên Khoa Mắt Ánh Sáng
-- -----------------------------------------------------------------------------
INSERT INTO platform.tenants (
    id, slug, display_name, status, plan_code, plan_display_name,
    created_at_utc, updated_at_utc, activated_at_utc, suspended_at_utc, archived_at_utc
)
VALUES (
    'e1e00001-2026-4000-8000-000000000001',
    'mat-anh-sang',
    'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
    'Active',
    'growth',
    'Growth',
    TIMESTAMPTZ '2026-10-01T02:00:00Z',
    now(),
    TIMESTAMPTZ '2026-10-01T02:15:00Z',
    NULL,
    NULL
);

INSERT INTO platform.tenant_profiles (
    tenant_id, clinic_name, contact_email, phone_number, address_line, specialty
)
VALUES (
    'e1e00001-2026-4000-8000-000000000001',
    'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
    'lienhe@thucphamthuytrang.site',
    '1900 8668',
    '268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
    'Nhãn khoa chuyên sâu · Khúc xạ · Phaco · Đáy mắt & Glaucoma · Nhãn nhi'
);

INSERT INTO platform.tenant_domains (
    id, tenant_id, domain_name, normalized_domain_name, domain_type, status, is_primary,
    created_at_utc, verified_at_utc, dns_status, dns_records, last_checked_at_utc,
    retry_count, next_retry_at_utc, ssl_status, ssl_issuer, expires_at_utc, status_message,
    ssl_certificate_ref, ssl_fingerprint_sha256, ssl_not_before_utc, ssl_renewal_due_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8100-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'thucphamthuytrang.site',
        'thucphamthuytrang.site',
        'Custom',
        'Active',
        true,
        TIMESTAMPTZ '2026-11-09T21:45:00Z',
        TIMESTAMPTZ '2026-11-09T22:00:49Z',
        'verified',
        '[
            {"recordType":"CNAME","host":"thucphamthuytrang.site","expectedValue":"edge.clinicos.vn","actualValue":"edge.clinicos.vn","status":"verified","message":"Đã xác thực bản ghi tên miền chính thành công."},
            {"recordType":"TXT","host":"_clinicos.thucphamthuytrang.site","expectedValue":"clinicos-verify=mat-anh-sang","actualValue":"clinicos-verify=mat-anh-sang","status":"verified","message":"Đã xác minh quyền sở hữu tên miền."}
        ]'::jsonb,
        now(),
        0,
        NULL,
        'issued',
        'Let''s Encrypt',
        TIMESTAMPTZ '2027-02-07T22:00:48Z',
        'Tên miền chính đã xác thực DNS và chứng chỉ bảo mật HTTPS đang hoạt động ổn định.',
        'cert-store/thucphamthuytrang-site-20261109',
        'a4c8e1f09b2d47c3e6a18f50d2b94e7c1f3a6d8e9b0c2f4a7d1e3b5c8a9f0e12',
        TIMESTAMPTZ '2026-11-09T22:00:49Z',
        TIMESTAMPTZ '2027-01-24T22:00:48Z'
    ),
    (
        'e1e00001-2026-4000-8100-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'mat-anh-sang.clinicos.vn',
        'mat-anh-sang.clinicos.vn',
        'DefaultSubdomain',
        'Active',
        false,
        TIMESTAMPTZ '2026-10-01T02:00:00Z',
        TIMESTAMPTZ '2026-10-01T02:05:00Z',
        'verified',
        '[
            {"recordType":"CNAME","host":"mat-anh-sang.clinicos.vn","expectedValue":"edge.clinicos.vn","actualValue":"edge.clinicos.vn","status":"verified","message":"Tên miền phụ mặc định đã sẵn sàng."}
        ]'::jsonb,
        now(),
        0,
        NULL,
        'issued',
        'Let''s Encrypt',
        TIMESTAMPTZ '2027-02-07T22:00:48Z',
        'Tên miền phụ mặc định đã được cấp chứng chỉ HTTPS và sẵn sàng định tuyến.',
        'cert-store/mat-anh-sang-clinicos-vn-20261109',
        'b5d9f2e10c3e58d4f7b29e61e3c05f8d2a4b7e9f0c1d3a5b8e2f4c6d9b0a1f23',
        TIMESTAMPTZ '2026-11-09T22:00:49Z',
        TIMESTAMPTZ '2027-01-24T22:00:48Z'
    );

INSERT INTO platform.tenant_plan_assignments (
    id, tenant_id, current_plan_code, target_plan_code, effective_at, next_renewal_date,
    current_mrr, currency_code, status, audit_reason, assigned_by_user_id,
    assigned_at_utc, updated_at_utc, version
)
VALUES (
    'e1e00001-2026-4000-8000-000000000001',
    'e1e00001-2026-4000-8000-000000000001',
    'growth',
    'growth',
    'next_renewal',
    DATE '2027-01-01',
    129.00,
    'USD',
    'active',
    'Kích hoạt gói Growth cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng.',
    'admin@thucphamthuytrang.site',
    TIMESTAMPTZ '2026-10-01T02:15:00Z',
    now(),
    1
);

INSERT INTO platform.tenant_modules (
    tenant_id, module_code, is_enabled, source_plan_code, created_at_utc, updated_at_utc
)
VALUES
    ('e1e00001-2026-4000-8000-000000000001', 'public-website', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'booking-online', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'doctor-schedule', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'patient-records', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'apso-eprescribe', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'custom-domain', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'ssl-auto-renew', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'telehealth', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'reports-analytics', true, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'multi-branch', false, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'api-access', false, 'growth', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'priority-support', true, 'growth', now(), now());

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
    last_audit_reason,
    created_at_utc,
    updated_at_utc
)
VALUES (
    'e1e00001-2026-4000-8000-000000000001',
    jsonb_build_object(
        'clinicName', 'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
        'legalName', 'Công ty TNHH Y Khoa Nhãn Khoa Ánh Sáng',
        'specialty', 'Nhãn khoa chuyên sâu · Khúc xạ · Phaco · Đáy mắt & Glaucoma · Nhãn nhi',
        'taxCode', '0318268899',
        'licenseNumber', '00892/HCM-GPHĐ',
        'address', '268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
        'hotline', '1900 8668',
        'contactEmail', 'lienhe@thucphamthuytrang.site'
    ),
    '[
        {"id":"weekday","label":"Thứ 2 - Thứ 6","hours":"07:30 - 19:30","enabled":true},
        {"id":"saturday","label":"Thứ 7","hours":"07:30 - 17:00","enabled":true},
        {"id":"sunday","label":"Chủ nhật","hours":"08:00 - 12:00","enabled":true},
        {"id":"emergency","label":"Tư vấn chấn thương mắt khẩn cấp","hours":"Hotline 1900 8668","enabled":true}
    ]'::jsonb,
    '[
        {"id":"tet","label":"Tết Nguyên đán","dateRange":"29 Tết - Mùng 5","staffing":"Trực tư vấn hậu phẫu Phaco & khúc xạ","enabled":true},
        {"id":"liberation-day","label":"30/04 - 01/05","dateRange":"30/04 - 01/05","staffing":"Khám sáng 08:00 - 12:00","enabled":true},
        {"id":"national-day","label":"Quốc khánh 02/09","dateRange":"02/09","staffing":"Nghỉ khám thường, trực hotline","enabled":false}
    ]'::jsonb,
    '[
        {"id":"zalo-oa","label":"Zalo Official Account","channel":"Zalo OA","helper":"Gửi nhắc lịch tái khám khúc xạ và nhỏ thuốc sau phẫu thuật qua Zalo OA.","enabled":false},
        {"id":"sms-gateway","label":"Cổng tin nhắn SMS","channel":"SMS","helper":"Nhắn tin xác nhận lịch hẹn khám mắt qua cổng SMS.","enabled":false},
        {"id":"email-delivery","label":"Email thông báo tự động","channel":"Email","helper":"Tự động gửi xác nhận lịch hẹn và thông báo kết quả chụp OCT / Pentacam.","enabled":true}
    ]'::jsonb,
    '[
        {"id":"cash","label":"Tiền mặt tại quầy","provider":"Cash","helper":"Thu trực tiếp tại quầy lễ tân phòng khám.","enabled":true},
        {"id":"vietqr","label":"VietQR Chuyển khoản","provider":"VietQR","helper":"Quét mã VietQR đối soát tức thời tại quầy thu ngân.","enabled":true},
        {"id":"vnpay","label":"VNPay","provider":"VNPay","helper":"Thanh toán thẻ nội địa và QR ngân hàng qua cổng VNPay.","enabled":false},
        {"id":"momo","label":"MoMo Business","provider":"MoMo","helper":"Thanh toán ví điện tử MoMo tại quầy dịch vụ.","enabled":false}
    ]'::jsonb,
    '{"gaMeasurementId":"G-MATANHSANG","fbPixelId":"","consentBannerEnabled":true,"anonymizeIp":true,"publishValidationRequired":false}'::jsonb,
    '[
        {"id":"require-2fa","label":"Bắt buộc xác thực 2 bước (2FA) cho Quản trị viên","description":"Yêu cầu xác thực hai lớp cho tài khoản quản trị Phòng Khám Chuyên Khoa Mắt Ánh Sáng.","enabled":false},
        {"id":"session-timeout","label":"Tự động đăng xuất sau 30 phút không hoạt động","description":"Bảo vệ hồ sơ thị lực và ảnh đáy mắt bệnh nhân tại máy tính quầy tiếp đón.","enabled":true},
        {"id":"audit-log-export-lock","label":"Bắt buộc nhập lý do khi xuất nhật ký & báo cáo","description":"Ghi nhận đầy đủ mục đích kiểm tra khi xuất dữ liệu vận hành phòng khám.","enabled":true}
    ]'::jsonb,
    'quanly@thucphamthuytrang.site',
    'Khởi tạo cấu hình vận hành chính thức cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng.',
    now(),
    now()
);

INSERT INTO template.active_tenant_templates (
    tenant_id, template_key, mode, applied_by, reason, applied_at_utc, created_at_utc, updated_at_utc
)
VALUES (
    'e1e00001-2026-4000-8000-000000000001',
    'optic-care-v3',
    'full',
    'quanly@thucphamthuytrang.site',
    'Áp dụng giao diện chuyên khoa Nhãn khoa tông Xanh Ngọc Y Khoa (Medical Teal) cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng.',
    TIMESTAMPTZ '2026-11-09T22:15:00Z',
    now(),
    now()
);

-- -----------------------------------------------------------------------------
-- 4. Khởi tạo tài khoản quản trị & cổng bệnh nhân (Identity Service)
--    Định dạng hash khớp tuyệt đối IdentityService.Infrastructure.Auth.PasswordHashing:
--    pbkdf2_sha256$100000$<base64-salt-16B>$<base64-hash-32B>
-- -----------------------------------------------------------------------------
INSERT INTO identity.users (
    id, tenant_id, email, normalized_email, password_hash, status, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8200-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'admin@thucphamthuytrang.site',
        'admin@thucphamthuytrang.site',
        'pbkdf2_sha256$100000$4eAAASAmQACAAAAAAAAAAQ==$HkuI7UMG3TUUO43c9oL3T7l1ECZEoZZLr/u6V4A+axo=',
        'active',
        TIMESTAMPTZ '2026-10-01T02:00:00Z',
        now()
    ),
    (
        'e1e00001-2026-4000-8200-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'quanly@thucphamthuytrang.site',
        'quanly@thucphamthuytrang.site',
        'pbkdf2_sha256$100000$4eAAASAmQACAAAAAAAAAAg==$grqH6YgvrWBiRGODPyPDRT3UerlcoCkl1IDlvgbfEb0=',
        'active',
        TIMESTAMPTZ '2026-10-01T02:10:00Z',
        now()
    );

INSERT INTO identity.user_roles (
    user_id, tenant_id, role_name, created_at_utc
)
VALUES
    ('e1e00001-2026-4000-8200-000000000001', 'e1e00001-2026-4000-8000-000000000001', 'owner.super_admin', TIMESTAMPTZ '2026-10-01T02:00:00Z'),
    ('e1e00001-2026-4000-8200-000000000002', 'e1e00001-2026-4000-8000-000000000001', 'clinic.admin', TIMESTAMPTZ '2026-10-01T02:10:00Z');

-- -----------------------------------------------------------------------------
-- 5. Danh mục 8 dịch vụ Nhãn khoa chuyên sâu (catalog.clinic_services)
-- -----------------------------------------------------------------------------
INSERT INTO catalog.clinic_services (
    id, tenant_id, name, category, description, duration_minutes, price, currency, status, created_at, updated_at
)
VALUES
    (
        'e1e00001-2026-4000-8300-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'Khám mắt tổng quát & Đo khúc xạ chuyên sâu',
        'general',
        'Đo thị lực không kính và có kính, khúc xạ tự động kết hợp chủ quan, soi sinh hiển vi bán phần trước, đo nhãn áp sàng lọc và tư vấn đơn kính chuẩn y khoa.',
        30,
        250000.00,
        'VND',
        'active',
        now() - interval '30 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'Tầm soát tật khúc xạ học đường & Tư vấn kính áp tròng đêm Ortho-K',
        'specialist',
        'Đo khúc xạ liệt điều tiết, đo chiều dài trục nhãn cầu theo dõi tiến triển cận thị, chụp bản đồ giác mạc Pentacam và tư vấn phác đồ Ortho-K hoặc Atropine nồng độ thấp.',
        45,
        450000.00,
        'VND',
        'active',
        now() - interval '28 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'Chụp cắt lớp võng mạc & thị thần kinh OCT 3D',
        'imaging',
        'Chụp cắt lớp quang học độ phân giải cao vùng hoàng điểm và gai thị nhằm phát hiện sớm phù hoàng điểm đái tháo đường, thoái hóa hoàng điểm và tổn thương sợi thần kinh.',
        30,
        550000.00,
        'VND',
        'active',
        now() - interval '26 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'Tầm soát Glaucoma (Đo nhãn áp không tiếp xúc & Thị trường kế tự động)',
        'specialist',
        'Đo nhãn áp không tiếp xúc kết hợp Goldmann, soi góc tiền phòng, đo độ dày giác mạc trung tâm CCT và kiểm tra thị trường kế tự động Humphrey phát hiện sớm thiên đầu thống.',
        40,
        500000.00,
        'VND',
        'active',
        now() - interval '24 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'Điều trị khô mắt chuyên sâu bằng ánh sáng xung IPL',
        'specialist',
        'Đánh giá phim nước mắt (TBUT, soi tuyến Meibomius), chiếu ánh sáng xung cường độ cao IPL kết hợp vệ sinh bờ mi và nặn thông tuyến bã giúp cải thiện khô mắt mạn tính.',
        45,
        1200000.00,
        'VND',
        'active',
        now() - interval '22 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000006',
        'e1e00001-2026-4000-8000-000000000001',
        'Khám chuyên sâu tiền phẫu khúc xạ Femto LASIK / SMILE Pro',
        'specialist',
        'Quy trình 7 bước tiền phẫu khúc xạ gồm chụp bản đồ giác mạc mặt trước-sau, đo quang sai bậc cao, khảo sát đáy mắt giãn đồng tử và lập kế hoạch phẫu thuật cá nhân hóa.',
        60,
        900000.00,
        'VND',
        'active',
        now() - interval '20 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000007',
        'e1e00001-2026-4000-8000-000000000001',
        'Tiểu phẫu chắp, lẹo & mộng thịt ghép kết mạc tự thân',
        'specialist',
        'Thủ thuật vô khuẩn dưới kính hiển vi phẫu thuật nhãn khoa, bóc mộng thịt ghép kết mạc tự thân giúp giảm tỷ lệ tái phát tối đa và thẩm mỹ bề mặt nhãn cầu.',
        45,
        1800000.00,
        'VND',
        'active',
        now() - interval '18 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8300-000000000008',
        'e1e00001-2026-4000-8000-000000000001',
        'Khám & Tư vấn phẫu thuật đục thủy tinh thể Phaco đặt kính đa tiêu cự',
        'specialist',
        'Đánh giá mức độ đục thủy tinh thể, đo sinh trắc học nhãn cầu IOLMaster 700, tính công suất thủy tinh thể nhân tạo đơn tiêu/đa tiêu cự và tư vấn phác đồ phẫu thuật Phaco.',
        45,
        600000.00,
        'VND',
        'active',
        now() - interval '16 days',
        now()
    );

-- -----------------------------------------------------------------------------
-- 6. Đội ngũ 6 bác sĩ & chuyên viên Nhãn khoa (catalog.staff_members)
-- -----------------------------------------------------------------------------
INSERT INTO catalog.staff_members (
    id, tenant_id, full_name, role, specialization, phone, email, avatar_url, status, created_at, updated_at
)
VALUES
    (
        'e1e00001-2026-4000-8400-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        'doctor',
        'Giám đốc chuyên môn · Phẫu thuật Phaco & Khúc xạ',
        '0901 866 801',
        'bs.quang@thucphamthuytrang.site',
        NULL,
        'active',
        now() - interval '30 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8400-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'TS.BS Trần Thu Hà',
        'doctor',
        'Dịch kính võng mạc · Đáy mắt & Glaucoma',
        '0901 866 802',
        'bs.ha@thucphamthuytrang.site',
        NULL,
        'active',
        now() - interval '29 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8400-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'ThS.BS.CKI Lê Hoàng Nam',
        'doctor',
        'Phẫu thuật khúc xạ Femto LASIK / SMILE Pro & Giác mạc',
        '0901 866 803',
        'bs.nam@thucphamthuytrang.site',
        NULL,
        'active',
        now() - interval '28 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8400-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'BS.CKI Phạm Ngọc Mai',
        'doctor',
        'Nhãn nhi · Kiểm soát cận thị học đường & Ortho-K',
        '0901 866 804',
        'bs.mai@thucphamthuytrang.site',
        NULL,
        'active',
        now() - interval '27 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8400-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'ThS.BS Vũ Đức Minh',
        'doctor',
        'Bề mặt nhãn cầu · Khô mắt IPL & Tiểu phẫu mí mắt',
        '0901 866 805',
        'bs.minh@thucphamthuytrang.site',
        NULL,
        'active',
        now() - interval '26 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8400-000000000006',
        'e1e00001-2026-4000-8000-000000000001',
        'CN.KX Đặng Thanh Thảo',
        'technician',
        'Cử nhân Khúc xạ nhãn khoa · Chẩn đoán hình ảnh OCT & Pentacam',
        '0901 866 806',
        'kx.thao@thucphamthuytrang.site',
        NULL,
        'active',
        now() - interval '25 days',
        now()
    );

-- Phân công dịch vụ cho từng bác sĩ & cử nhân khúc xạ
INSERT INTO catalog.staff_service_assignments (tenant_id, staff_id, service_id, created_at, updated_at)
VALUES
    -- TTƯT.BS.CKII Nguyễn Minh Quang -> Khám tổng quát, Tiền phẫu LASIK/SMILE, Tiểu phẫu, Phaco
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000001', 'e1e00001-2026-4000-8300-000000000001', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000001', 'e1e00001-2026-4000-8300-000000000006', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000001', 'e1e00001-2026-4000-8300-000000000007', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000001', 'e1e00001-2026-4000-8300-000000000008', now(), now()),
    -- TS.BS Trần Thu Hà -> OCT 3D, Tầm soát Glaucoma, Khám mắt tổng quát, Phaco
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000002', 'e1e00001-2026-4000-8300-000000000001', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000002', 'e1e00001-2026-4000-8300-000000000003', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000002', 'e1e00001-2026-4000-8300-000000000004', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000002', 'e1e00001-2026-4000-8300-000000000008', now(), now()),
    -- ThS.BS.CKI Lê Hoàng Nam -> Khám mắt tổng quát, Tiền phẫu LASIK/SMILE Pro, Tiểu phẫu, Phaco
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000003', 'e1e00001-2026-4000-8300-000000000001', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000003', 'e1e00001-2026-4000-8300-000000000006', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000003', 'e1e00001-2026-4000-8300-000000000007', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000003', 'e1e00001-2026-4000-8300-000000000008', now(), now()),
    -- BS.CKI Phạm Ngọc Mai -> Khám mắt tổng quát, Khúc xạ học đường & Ortho-K
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000004', 'e1e00001-2026-4000-8300-000000000001', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000004', 'e1e00001-2026-4000-8300-000000000002', now(), now()),
    -- ThS.BS Vũ Đức Minh -> Khám mắt tổng quát, Điều trị khô mắt IPL, Tiểu phẫu chắp/lẹo/mộng thịt
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000005', 'e1e00001-2026-4000-8300-000000000001', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000005', 'e1e00001-2026-4000-8300-000000000005', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000005', 'e1e00001-2026-4000-8300-000000000007', now(), now()),
    -- CN.KX Đặng Thanh Thảo -> Đo khúc xạ, Ortho-K, Chụp OCT 3D, Tầm soát Glaucoma
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000006', 'e1e00001-2026-4000-8300-000000000001', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000006', 'e1e00001-2026-4000-8300-000000000002', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000006', 'e1e00001-2026-4000-8300-000000000003', now(), now()),
    ('e1e00001-2026-4000-8000-000000000001', 'e1e00001-2026-4000-8400-000000000006', 'e1e00001-2026-4000-8300-000000000004', now(), now());

-- Lịch làm việc Thứ 2 – Chủ nhật cho toàn bộ 6 nhân sự chuyên môn (day_of_week: 1=T2..7=CN)
INSERT INTO catalog.staff_work_schedules (
    id, tenant_id, staff_id, day_of_week, start_time, end_time, is_available, created_at, updated_at
)
SELECT
    ('e1e0' || lpad(s.ord::text, 4, '0') || '-2026-4000-8450-' || lpad(d.dow::text, 12, '0'))::uuid,
    'e1e00001-2026-4000-8000-000000000001'::uuid,
    s.staff_id,
    d.dow,
    CASE
        WHEN d.dow <= 5 THEN '07:30'
        WHEN d.dow = 6 THEN '07:30'
        WHEN d.dow = 7 AND s.sunday_duty THEN '08:00'
        ELSE ''
    END,
    CASE
        WHEN d.dow <= 5 THEN '17:30'
        WHEN d.dow = 6 THEN '16:30'
        WHEN d.dow = 7 AND s.sunday_duty THEN '12:00'
        ELSE ''
    END,
    (d.dow <= 6 OR s.sunday_duty),
    now(),
    now()
FROM (
    VALUES
        (1, 'e1e00001-2026-4000-8400-000000000001'::uuid, false),
        (2, 'e1e00001-2026-4000-8400-000000000002'::uuid, false),
        (3, 'e1e00001-2026-4000-8400-000000000003'::uuid, true),
        (4, 'e1e00001-2026-4000-8400-000000000004'::uuid, true),
        (5, 'e1e00001-2026-4000-8400-000000000005'::uuid, false),
        (6, 'e1e00001-2026-4000-8400-000000000006'::uuid, true)
) AS s(ord, staff_id, sunday_duty)
CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7)) AS d(dow);

-- -----------------------------------------------------------------------------
-- 7. Danh bạ 8 bệnh nhân Nhãn khoa (customer.patients) & 3 tài khoản cổng bệnh nhân
-- -----------------------------------------------------------------------------
INSERT INTO customer.patients (
    id, tenant_id, full_name, gender, date_of_birth, phone, email, address, status,
    last_visit, total_visits,
    insurance_provider, insurance_policy_code, insurance_expires_at, insurance_plan, insurance_verify_status,
    emergency_contact_name, emergency_contact_relationship, emergency_contact_phone,
    medical_history_chronic, medical_history_surgeries, medical_history_family,
    allergy_drug, allergy_food, allergy_environmental,
    created_at, updated_at
)
VALUES
    (
        'e1e00001-2026-4000-8500-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'Nguyễn Thị Thảo Vy',
        'female',
        DATE '1994-04-18',
        '0908 412 668',
        'thaovy.nguyen@thucphamthuytrang.site',
        '142 Võ Văn Tần, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
        'active',
        now() - interval '2 days',
        4,
        'Bảo Việt Healthcare',
        'BVH-HCM-2026-41028',
        DATE '2027-08-31',
        'Ngoại trú chuyên khoa · Đồng chi trả 20%',
        'verified',
        'Nguyễn Văn Khánh',
        'Anh trai',
        '0908 412 990',
        'Cận loạn thị hai mắt từ năm 14 tuổi, hội chứng khô mắt văn phòng',
        'Chưa từng phẫu thuật nhãn khoa',
        'Mẹ bị cận thị nhẹ',
        'Chưa ghi nhận dị ứng thuốc nhỏ mắt',
        'Không ghi nhận',
        'Nhạy cảm điều hòa khô và bụi mịn',
        now() - interval '60 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'Trần Minh Quân',
        'male',
        DATE '1958-09-12',
        '0913 789 234',
        'minhquan.tran@thucphamthuytrang.site',
        '58 Nguyễn Đình Chiểu, Phường Đa Kao, Quận 1, TP. Hồ Chí Minh',
        'active',
        now() - interval '3 days',
        3,
        'Bảo hiểm Y tế TP.HCM',
        'HT2792008845120',
        DATE '2027-12-31',
        'Hưu trí · Quyền lợi 95%',
        'verified',
        'Trần Minh Trí',
        'Con trai',
        '0913 789 555',
        'Đục thủy tinh thể nhân tuổi già mắt phải độ III, tăng huyết áp kiểm soát ổn định',
        'Chưa phẫu thuật mắt',
        'Anh trai đã mổ Phaco năm 2024',
        'Chưa ghi nhận dị ứng thuốc',
        'Không ghi nhận',
        'Không ghi nhận',
        now() - interval '50 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'Lê Hoàng Phúc',
        'male',
        DATE '1966-01-25',
        '0909 652 819',
        'hoangphuc.le@thucphamthuytrang.site',
        '315 Lý Thường Kiệt, Phường 15, Quận 11, TP. Hồ Chí Minh',
        'active',
        now() - interval '4 days',
        5,
        'PVI Care',
        'PVI-2026-77219',
        DATE '2027-10-31',
        'Chăm sóc toàn diện',
        'verified',
        'Lê Thị Hồng Hạnh',
        'Vợ',
        '0909 652 118',
        'Glaucoma góc mở nguyên phát hai mắt đang duy trì hạ nhãn áp',
        'Chưa phẫu thuật lọc nhãn cầu',
        'Bố có tiền sử thiên đầu thống',
        'Không dùng thuốc co đồng tử có chứa sulfonamide',
        'Không ghi nhận',
        'Không ghi nhận',
        now() - interval '90 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'Phạm Gia Hân',
        'female',
        DATE '2014-08-09',
        '0918 532 741',
        'phuhuynh.giahan@thucphamthuytrang.site',
        '86 Phan Xích Long, Phường 2, Quận Phú Nhuận, TP. Hồ Chí Minh',
        'active',
        now() - interval '1 day',
        4,
        'Bảo hiểm Y tế Học sinh',
        'HS4792109912345',
        DATE '2027-09-30',
        'Học sinh TP.HCM',
        'verified',
        'Phạm Ngọc Lan',
        'Mẹ',
        '0918 532 741',
        'Cận thị học đường tiến triển (-2.75D MP, -2.50D MT), đang đeo kính Ortho-K',
        'Không',
        'Bố cận -4.00D, mẹ cận -2.50D',
        'Chưa ghi nhận',
        'Không ghi nhận',
        'Viêm kết mạc dị ứng nhẹ khi giao mùa',
        now() - interval '45 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'Võ Thanh Hùng',
        'male',
        DATE '1961-11-03',
        '0903 918 402',
        'thanhhung.vo@thucphamthuytrang.site',
        '24 Nguyễn Tri Phương, Phường 6, Quận 5, TP. Hồ Chí Minh',
        'active',
        now() - interval '5 days',
        3,
        'Bảo hiểm Y tế TP.HCM',
        'DN4792007718321',
        DATE '2027-12-31',
        'Tuyến cơ sở · Hưởng 80%',
        'verified',
        'Võ Thị Thu Thủy',
        'Vợ',
        '0903 918 405',
        'Đái tháo đường type 2 (8 năm), tầm soát bệnh võng mạc đái tháo đường định kỳ 6 tháng',
        'Chưa tiêm nội nhãn hay laser võng mạc',
        'Mẹ có tiền sử đái tháo đường',
        'Chưa ghi nhận',
        'Không ghi nhận',
        'Không ghi nhận',
        now() - interval '40 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000006',
        'e1e00001-2026-4000-8000-000000000001',
        'Đặng Bảo Ngọc',
        'female',
        DATE '1998-06-21',
        '0938 221 709',
        'baongoc.dang@thucphamthuytrang.site',
        '195 Pasteur, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh',
        'active',
        now(),
        1,
        'PTI Care',
        'PTI-2026-66310',
        DATE '2027-07-31',
        'Gói Vàng Ngoại trú',
        'verified',
        'Đặng Quốc Thắng',
        'Bố',
        '0938 221 100',
        'Cận thị ổn định 2 năm (-4.50D MP, -4.25D MT), có nhu cầu phẫu thuật SMILE Pro',
        'Chưa từng phẫu thuật mắt',
        'Không ghi nhận bệnh lý giác mạc chóp',
        'Chưa ghi nhận',
        'Không ghi nhận',
        'Không ghi nhận',
        now() - interval '10 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000007',
        'e1e00001-2026-4000-8000-000000000001',
        'Huỳnh Quốc Dũng',
        'male',
        DATE '1979-02-14',
        '0907 345 612',
        'quocdung.huynh@thucphamthuytrang.site',
        '74 Hoàng Hoa Thám, Phường 12, Quận Tân Bình, TP. Hồ Chí Minh',
        'active',
        now() - interval '2 days',
        2,
        'Bảo hiểm Y tế TP.HCM',
        'GD4792104431890',
        DATE '2027-12-31',
        'Hộ gia đình',
        'verified',
        'Huỳnh Thị Mai Phương',
        'Vợ',
        '0907 345 999',
        'Mộng thịt độ II góc trong mắt trái gây kích thích cộm đỏ khi chạy xe ngoài nắng',
        'Tiểu phẫu mộng thịt ghép kết mạc tự thân mắt trái',
        'Không ghi nhận',
        'Chưa ghi nhận',
        'Không ghi nhận',
        'Nhạy cảm khói bụi và tia UV',
        now() - interval '20 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8500-000000000008',
        'e1e00001-2026-4000-8000-000000000001',
        'Bùi Thị Kim Oanh',
        'female',
        DATE '1986-12-05',
        '0902 764 518',
        'kimoanh.bui@thucphamthuytrang.site',
        '402 Điện Biên Phủ, Phường 11, Quận 10, TP. Hồ Chí Minh',
        'active',
        now() - interval '1 day',
        2,
        'Liberty HealthCare',
        'LIB-2026-90841',
        DATE '2027-11-30',
        'Classic Outpatient',
        'verified',
        'Bùi Văn Tài',
        'Chồng',
        '0902 764 500',
        'Khô mắt do tắc nghẽn tuyến Meibomius độ II, đang theo liệu trình ánh sáng xung IPL buổi 2/4',
        'Không',
        'Không ghi nhận',
        'Nhạy cảm chất bảo quản BAK trong thuốc nhỏ mắt',
        'Không ghi nhận',
        'Khô rát mắt khi dùng màn hình kéo dài',
        now() - interval '18 days',
        now()
    );

-- 3 tài khoản cổng bệnh nhân liên kết trực tiếp customer.patients (PBKDF2-SHA256 chuẩn IdentityService)
INSERT INTO identity.patient_accounts (
    id, tenant_id, patient_id, full_name, email, phone, password_hash, is_verified, status, last_login_at_utc, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8250-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        'Nguyễn Thị Thảo Vy',
        'thaovy.nguyen@thucphamthuytrang.site',
        '0908 412 668',
        'pbkdf2_sha256$100000$4eAAASAmQACAAAAAAAAAEQ==$d0p4FIB36gJxJDxYIPdYmhVQL33KIT3/gg9QpVLfzws=',
        true,
        'active',
        now() - interval '6 hours',
        now() - interval '45 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8250-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000002',
        'Trần Minh Quân',
        'minhquan.tran@thucphamthuytrang.site',
        '0913 789 234',
        'pbkdf2_sha256$100000$4eAAASAmQACAAAAAAAAAEg==$HDjh0z+lcAiVxhRkMwQm4cjfWHCY0Bc1kJSpYONfRWg=',
        true,
        'active',
        now() - interval '1 day',
        now() - interval '40 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8250-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000003',
        'Lê Hoàng Phúc',
        'hoangphuc.le@thucphamthuytrang.site',
        '0909 652 819',
        'pbkdf2_sha256$100000$4eAAASAmQACAAAAAAAAAEw==$zjPqxc6DmS5qIgt6+T08NhhMPJZaLUl1Ugm19Zg9oYA=',
        true,
        'active',
        now() - interval '2 days',
        now() - interval '60 days',
        now()
    );

-- -----------------------------------------------------------------------------
-- 8. 6 lịch hẹn thực tế (booking.appointments) & lịch sử cổng bệnh nhân
-- -----------------------------------------------------------------------------
INSERT INTO booking.appointments (
    id, tenant_id, patient_name, patient_phone, service_id, service_name,
    staff_id, staff_name, date, start_time, end_time, status, source, notes, created_at, updated_at
)
VALUES
    (
        'e1e00001-2026-4000-8600-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'Đặng Bảo Ngọc',
        '0938 221 709',
        'e1e00001-2026-4000-8300-000000000006',
        'Khám chuyên sâu tiền phẫu khúc xạ Femto LASIK / SMILE Pro',
        'e1e00001-2026-4000-8400-000000000003',
        'ThS.BS.CKI Lê Hoàng Nam',
        CURRENT_DATE,
        TIME '08:30:00',
        TIME '09:30:00',
        'in_progress',
        'online',
        'Bệnh nhân đã ngưng đeo kính áp tròng mềm đủ 14 ngày trước khám tiền phẫu.',
        now() - interval '2 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8600-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'Bùi Thị Kim Oanh',
        '0902 764 518',
        'e1e00001-2026-4000-8300-000000000005',
        'Điều trị khô mắt chuyên sâu bằng ánh sáng xung IPL',
        'e1e00001-2026-4000-8400-000000000005',
        'ThS.BS Vũ Đức Minh',
        CURRENT_DATE,
        TIME '10:00:00',
        TIME '10:45:00',
        'waiting',
        'online',
        'Liệu trình IPL buổi 2/4, đánh giá lại chỉ số TBUT và thông tuyến Meibomius.',
        now() - interval '1 day',
        now()
    ),
    (
        'e1e00001-2026-4000-8600-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'Phạm Gia Hân',
        '0918 532 741',
        'e1e00001-2026-4000-8300-000000000002',
        'Tầm soát tật khúc xạ học đường & Tư vấn kính áp tròng đêm Ortho-K',
        'e1e00001-2026-4000-8400-000000000004',
        'BS.CKI Phạm Ngọc Mai',
        CURRENT_DATE,
        TIME '15:00:00',
        TIME '15:45:00',
        'confirmed',
        'phone',
        'Tái khám định kỳ sau 3 tháng đeo kính Ortho-K, kiểm tra bản đồ giác mạc.',
        now() - interval '18 hours',
        now()
    ),
    (
        'e1e00001-2026-4000-8600-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'Nguyễn Thị Thảo Vy',
        '0908 412 668',
        'e1e00001-2026-4000-8300-000000000005',
        'Điều trị khô mắt chuyên sâu bằng ánh sáng xung IPL',
        'e1e00001-2026-4000-8400-000000000005',
        'ThS.BS Vũ Đức Minh',
        CURRENT_DATE + 1,
        TIME '09:00:00',
        TIME '09:45:00',
        'confirmed',
        'online',
        'Theo dõi đáp ứng nhỏ nước mắt nhân tạo không chất bảo quản và chiếu IPL buổi 2.',
        now() - interval '12 hours',
        now()
    ),
    (
        'e1e00001-2026-4000-8600-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'Trần Minh Quân',
        '0913 789 234',
        'e1e00001-2026-4000-8300-000000000008',
        'Khám & Tư vấn phẫu thuật đục thủy tinh thể Phaco đặt kính đa tiêu cự',
        'e1e00001-2026-4000-8400-000000000001',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        CURRENT_DATE + 2,
        TIME '08:00:00',
        TIME '08:45:00',
        'confirmed',
        'referral',
        'Hoàn tất hội chẩn chọn thủy tinh thể đa tiêu cự mắt phải và ấn định lịch mổ Phaco.',
        now() - interval '1 day',
        now()
    ),
    (
        'e1e00001-2026-4000-8600-000000000006',
        'e1e00001-2026-4000-8000-000000000001',
        'Lê Hoàng Phúc',
        '0909 652 819',
        'e1e00001-2026-4000-8300-000000000004',
        'Tầm soát Glaucoma (Đo nhãn áp không tiếp xúc & Thị trường kế tự động)',
        'e1e00001-2026-4000-8400-000000000002',
        'TS.BS Trần Thu Hà',
        CURRENT_DATE - 2,
        TIME '14:00:00',
        TIME '14:40:00',
        'completed',
        'online',
        'Đã hoàn thành đo nhãn áp Goldmann, chụp OCT RNFL và điều chỉnh toa Latanoprost 0.005%.',
        now() - interval '5 days',
        now() - interval '2 days'
    );

INSERT INTO booking.patient_appointment_history (
    id, tenant_id, patient_id, appointment_date, start_time, end_time,
    doctor_name, doctor_initials, service_name, status, status_group, actions_json, notes,
    created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8650-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        CURRENT_DATE + 1,
        TIME '09:00:00',
        TIME '09:45:00',
        'ThS.BS Vũ Đức Minh',
        'VM',
        'Điều trị khô mắt chuyên sâu bằng ánh sáng xung IPL',
        'Đã xác nhận',
        'upcoming',
        '["detail", "rebook"]'::jsonb,
        'Vui lòng không trang điểm vùng mí mắt trước khi thực hiện liệu trình IPL.',
        now() - interval '12 hours',
        now()
    ),
    (
        'e1e00001-2026-4000-8650-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        CURRENT_DATE - 4,
        TIME '14:30:00',
        TIME '15:00:00',
        'ThS.BS Vũ Đức Minh',
        'VM',
        'Khám mắt tổng quát & Đo khúc xạ chuyên sâu',
        'Đã hoàn thành',
        'done',
        '["detail", "rebook", "rate"]'::jsonb,
        'Đã cấp bệnh án VIS-MAT-2026-0101 và đơn thuốc nhỏ mắt Systane Ultra / Hylo-Comod.',
        now() - interval '4 days',
        now() - interval '4 days'
    ),
    (
        'e1e00001-2026-4000-8650-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000002',
        CURRENT_DATE + 2,
        TIME '08:00:00',
        TIME '08:45:00',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        'MQ',
        'Khám & Tư vấn phẫu thuật đục thủy tinh thể Phaco đặt kính đa tiêu cự',
        'Đã xác nhận',
        'upcoming',
        '["detail", "rebook"]'::jsonb,
        'Mang theo kết quả đo sinh trắc học IOLMaster 700 và danh sách thuốc huyết áp đang dùng.',
        now() - interval '1 day',
        now()
    ),
    (
        'e1e00001-2026-4000-8650-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000002',
        CURRENT_DATE - 3,
        TIME '09:00:00',
        TIME '09:30:00',
        'TS.BS Trần Thu Hà',
        'TH',
        'Chụp cắt lớp võng mạc & thị thần kinh OCT 3D',
        'Đã hoàn thành',
        'done',
        '["detail", "rebook", "rate"]'::jsonb,
        'Hoàng điểm bình thường, đủ điều kiện đặt kính nội nhãn đa tiêu cự khi phẫu thuật Phaco.',
        now() - interval '3 days',
        now() - interval '3 days'
    ),
    (
        'e1e00001-2026-4000-8650-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000003',
        CURRENT_DATE - 2,
        TIME '14:00:00',
        TIME '14:40:00',
        'TS.BS Trần Thu Hà',
        'TH',
        'Tầm soát Glaucoma (Đo nhãn áp không tiếp xúc & Thị trường kế tự động)',
        'Đã hoàn thành',
        'done',
        '["detail", "rebook", "rate"]'::jsonb,
        'Kết quả OCT RNFL và đơn thuốc hạ nhãn áp đã được cập nhật lên Sổ khám bệnh.',
        now() - interval '2 days',
        now() - interval '2 days'
    );

-- -----------------------------------------------------------------------------
-- 9. 5 bệnh án Nhãn khoa APSO, đơn thuốc nhỏ mắt, tệp đính kèm, kết quả cận lâm sàng & tin nhắn
-- -----------------------------------------------------------------------------
INSERT INTO customer.patient_clinical_records (
    id, tenant_id, patient_id, visit_code, visit_summary, doctor_name, visit_date, status,
    assessment_text, plan_text, subjective_text, objective_text,
    signed_by, signed_at_utc, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8700-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        'VIS-MAT-2026-0101',
        'Khám mắt tổng quát · Đo khúc xạ & Đánh giá khô mắt bề mặt nhãn cầu',
        'ThS.BS Vũ Đức Minh',
        now() - interval '4 days',
        'signed',
        '[H52.1] Cận thị hai mắt kèm loạn thị nhẹ; [H04.12] Hội chứng khô mắt mức độ trung bình do rối loạn chức năng tuyến Meibomius.',
        'Cấp đơn kính mới chuẩn thị lực 10/10; nhỏ Systane Ultra và Hylo-Comod 0.1% không chất bảo quản; thực hiện liệu trình ánh sáng xung IPL 3 buổi cách nhau 2 tuần; hướng dẫn quy tắc 20-20-20.',
        'Nhìn mờ nhẹ cuối ngày khi làm việc máy tính 9 giờ/ngày, cộm rát và chói nhẹ ánh đèn xe buổi tối khoảng 3 tháng nay.',
        'Thị lực: MP 2/10 -> có kính 10/10 (-3.25D -0.75D x 175°); MT 2/10 -> có kính 10/10 (-3.00D -0.50D x 10°). Nhãn áp (IOP): MP 15 mmHg, MT 16 mmHg. Sinh hiển vi: bờ mi có bọt nhẹ, TBUT MP 4 giây / MT 5 giây, giác mạc bắt màu fluorescein điểm nông vùng dưới. Đáy mắt: gai thị hồng, hoàng điểm phản xạ tốt.',
        'ThS.BS Vũ Đức Minh',
        now() - interval '4 days' + interval '30 minutes',
        now() - interval '4 days',
        now() - interval '4 days' + interval '30 minutes'
    ),
    (
        'e1e00001-2026-4000-8700-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000002',
        'VIS-MAT-2026-0102',
        'Khám chuyên sâu đục thủy tinh thể · Hội chẩn phẫu thuật Phaco',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        now() - interval '3 days',
        'signed',
        '[H25.1] Đục thủy tinh thể nhân tuổi già mắt phải độ III (LOCS III NC3/NO3); mắt trái đục nhẹ độ I. Hoàng điểm hai mắt nguyên vẹn trên OCT 3D.',
        'Chỉ định phẫu thuật Phaco mắt phải đặt thủy tinh thể nhân tạo đa tiêu cự kéo dài tiêu cự (EDOF); nhỏ dự phòng kháng sinh Vigamox 0.5% 3 ngày trước mổ; kiểm soát huyết áp < 140/90 mmHg.',
        'Mắt phải nhìn mờ như có màn sương phủ tăng dần 1 năm qua, chói lóa khi ra nắng và khó đọc chữ nhỏ.',
        'Thị lực: MP 3/10 (kính không tăng), MT 7/10 (có kính 8/10). Nhãn áp (IOP): MP 16 mmHg, MT 15 mmHg. Sinh hiển vi: giác mạc trong, tiền phòng sâu sạch, thủy tinh thể MP đục nhân vàng nâu độ III. IOLMaster 700: trục nhãn cầu MP 23.48 mm, K1/K2 43.25D/43.75D, công suất IOL dự kiến +21.0D.',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        now() - interval '3 days' + interval '40 minutes',
        now() - interval '3 days',
        now() - interval '3 days' + interval '40 minutes'
    ),
    (
        'e1e00001-2026-4000-8700-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000003',
        'VIS-MAT-2026-0103',
        'Tầm soát & Theo dõi Glaucoma · Đọc kết quả OCT RNFL & Thị trường kế',
        'TS.BS Trần Thu Hà',
        now() - interval '2 days',
        'signed',
        '[H40.1] Glaucoma góc mở nguyên phát hai mắt (mắt trái tổn thương sợi thần kinh RNFL cực dưới rõ hơn mắt phải). Mục tiêu nhãn áp đích <= 16 mmHg.',
        'Duy trì Latanoprost 0.005% nhỏ 1 giọt mỗi mắt vào 21:00 hằng ngày; bổ sung nước mắt nhân tạo không chất bảo quản Hylo-Comod 0.1%; hẹn đo lại nhãn áp sau 4 tuần và làm lại thị trường kế sau 3 tháng.',
        'Thỉnh thoảng tức nhẹ vùng hốc mắt trái về chiều, chưa thấy quầng tán sắc rõ, tuân thủ nhỏ thuốc buổi tối đều đặn.',
        'Thị lực: MP 8/10, MT 7/10. Nhãn áp Goldmann (IOP): MP 21 mmHg, MT 23 mmHg (CCT MP 538 µm, MT 532 µm). Soi góc tiền phòng: góc mở rộng độ III-IV theo Shaffer 360°. Đáy mắt: lõm gai thị C/D MP 0.65, MT 0.75; khuyết sợi thần kinh cực dưới MT trên OCT RNFL (trung bình MT 74 µm).',
        'TS.BS Trần Thu Hà',
        now() - interval '2 days' + interval '35 minutes',
        now() - interval '2 days',
        now() - interval '2 days' + interval '35 minutes'
    ),
    (
        'e1e00001-2026-4000-8700-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000004',
        'VIS-MAT-2026-0104',
        'Nhãn nhi · Tái khám kiểm soát cận thị học đường & Kính Ortho-K',
        'BS.CKI Phạm Ngọc Mai',
        now() - interval '1 day',
        'in_review',
        '[H52.1] Cận thị học đường tiến triển đang được kiểm soát tốt bằng kính áp tròng định hình giác mạc ban đêm Ortho-K kết hợp Atropine 0.01%.',
        'Tiếp tục đeo Ortho-K mỗi tối 8 giờ, nhỏ Atropine 0.01% trước ngủ; kiểm tra vệ sinh hộp kính định kỳ và tái khám đo trục nhãn cầu sau 3 tháng.',
        'Bé nhìn bảng trên lớp rõ suốt cả ngày sau khi tháo kính Ortho-K buổi sáng, không đỏ mắt hay cộm chói.',
        'Thị lực không kính sau tháo Ortho-K: MP 10/10, MT 10/10. Nhãn áp (IOP): MP 14 mmHg, MT 14 mmHg. Sinh hiển vi: giác mạc hai mắt trong suốt, không trầy biểu mô. Bản đồ giác mạc Pentacam: vùng điều trị định tâm tốt (bull''s eye). Chiều dài trục nhãn cầu: MP 24.62 mm (+0.04 mm/6 tháng), MT 24.48 mm.',
        NULL,
        NULL,
        now() - interval '1 day',
        now() - interval '12 hours'
    ),
    (
        'e1e00001-2026-4000-8700-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000005',
        'VIS-MAT-2026-0105',
        'Khám đáy mắt đái tháo đường · Sàng lọc bệnh võng mạc & Chụp OCT hoàng điểm',
        'TS.BS Trần Thu Hà',
        now() - interval '6 hours',
        'draft',
        '[H36.0] Bệnh võng mạc đái tháo đường không tăng sinh mức độ nhẹ hai mắt (vi phình mạch rải rác cực sau, chưa phù hoàng điểm trung tâm).',
        'Chưa có chỉ định tiêm nội nhãn hay laser võng mạc; phối hợp nội tiết giữ HbA1c < 7.0% và huyết áp ổn định; hẹn chụp OCT kiểm tra lại sau 4 tháng.',
        'Mắt nhìn hơi nhòe nhẹ khi đọc báo lâu, không thấy ruồi bay đột ngột hay chớp sáng.',
        'Thị lực: MP 7/10 (kính 9/10), MT 8/10 (kính 9/10). Nhãn áp (IOP): MP 17 mmHg, MT 17 mmHg. Đáy mắt giãn đồng tử: gai thị bờ rõ, vài chấm vi phình mạch rải rác vùng cực sau hai mắt, không xuất huyết dịch kính, độ dày hoàng điểm trung tâm OCT MP 258 µm / MT 262 µm.',
        NULL,
        NULL,
        now() - interval '6 hours',
        now() - interval '3 hours'
    );

INSERT INTO customer.patient_prescriptions (
    id, tenant_id, clinical_record_id, patient_id, prescribed_by, diagnosis, items_json, notes, status, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8750-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        'ThS.BS Vũ Đức Minh',
        '[H52.1 / H04.12] Cận loạn thị & Khô mắt do rối loạn tuyến Meibomius',
        '[
            {"medicationName":"Systane Ultra (Dung dịch nhỏ mắt không chất bảo quản)","dosage":"1 giọt/mắt","frequency":"4 lần/ngày","durationDays":30,"instructions":"Nhỏ cách nhau tối thiểu 5 phút với các loại thuốc nhỏ mắt khác."},
            {"medicationName":"Hylo-Comod 0.1% (Natri Hyaluronat)","dosage":"1 giọt/mắt","frequency":"3 lần/ngày (sáng, trưa, tối)","durationDays":30,"instructions":"Bảo quản nơi thoáng mát, đậy kín nắp sau khi sử dụng."}
        ]'::jsonb,
        'Chườm ấm mí mắt 10 phút mỗi tối và vệ sinh bờ mi sạch sẽ.',
        'active',
        now() - interval '4 days',
        now() - interval '4 days'
    ),
    (
        'e1e00001-2026-4000-8750-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000002',
        'e1e00001-2026-4000-8500-000000000002',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        '[H25.1] Đục thủy tinh thể nhân tuổi già mắt phải — Chuẩn bị phẫu thuật Phaco',
        '[
            {"medicationName":"Vigamox 0.5% (Moxifloxacin)","dosage":"1 giọt mắt phải","frequency":"4 lần/ngày (3 ngày trước mổ)","durationDays":7,"instructions":"Rửa tay sạch trước khi nhỏ, không để đầu lọ chạm mi mắt."},
            {"medicationName":"Systane Ultra","dosage":"1 giọt/mắt","frequency":"4 lần/ngày","durationDays":30,"instructions":"Làm dịu bề mặt nhãn cầu trước và sau phẫu thuật."}
        ]'::jsonb,
        'Không dụi mắt phải; báo ngay cho bác sĩ nếu mắt đỏ hoặc đau nhức bất thường.',
        'active',
        now() - interval '3 days',
        now() - interval '3 days'
    ),
    (
        'e1e00001-2026-4000-8750-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000003',
        'e1e00001-2026-4000-8500-000000000003',
        'TS.BS Trần Thu Hà',
        '[H40.1] Glaucoma góc mở nguyên phát hai mắt',
        '[
            {"medicationName":"Latanoprost 0.005% (Dung dịch nhỏ mắt hạ nhãn áp)","dosage":"1 giọt/mắt","frequency":"1 lần/ngày vào 21:00","durationDays":30,"instructions":"Ấn nhẹ góc trong mắt 1 phút sau khi nhỏ để tăng hấp thu tại mắt."},
            {"medicationName":"Hylo-Comod 0.1%","dosage":"1 giọt/mắt","frequency":"3 lần/ngày","durationDays":30,"instructions":"Nhỏ cách Latanoprost ít nhất 15 phút."}
        ]'::jsonb,
        'Tuyệt đối không tự ý ngưng thuốc hạ nhãn áp; tái khám đúng hẹn sau 4 tuần.',
        'active',
        now() - interval '2 days',
        now() - interval '2 days'
    ),
    (
        'e1e00001-2026-4000-8750-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000004',
        'e1e00001-2026-4000-8500-000000000004',
        'BS.CKI Phạm Ngọc Mai',
        '[H52.1] Kiểm soát cận thị học đường tiến triển',
        '[
            {"medicationName":"Atropine 0.01% (Dung dịch nhỏ mắt kiểm soát cận thị)","dosage":"1 giọt/mắt","frequency":"1 lần/tối trước ngủ","durationDays":60,"instructions":"Nhỏ trước khi đặt kính Ortho-K ít nhất 15 phút."},
            {"medicationName":"Hylo-Comod 0.1%","dosage":"1 giọt/mắt","frequency":"2 lần/ngày (sáng sau tháo kính, tối trước đeo kính)","durationDays":30,"instructions":"Giúp bôi trơn giác mạc an toàn khi sử dụng Ortho-K."}
        ]'::jsonb,
        'Tăng cường hoạt động ngoài trời ánh sáng tự nhiên tối thiểu 90 phút mỗi ngày.',
        'active',
        now() - interval '1 day',
        now() - interval '1 day'
    ),
    (
        'e1e00001-2026-4000-8750-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000005',
        'e1e00001-2026-4000-8500-000000000005',
        'TS.BS Trần Thu Hà',
        '[H36.0] Bệnh võng mạc đái tháo đường không tăng sinh nhẹ',
        '[
            {"medicationName":"Systane Ultra","dosage":"1 giọt/mắt","frequency":"3 lần/ngày","durationDays":30,"instructions":"Dưỡng ẩm bề mặt nhãn cầu."},
            {"medicationName":"Viên bổ mắt Lutein 10mg & Zeaxanthin 2mg","dosage":"1 viên","frequency":"1 lần/ngày sau ăn sáng","durationDays":60,"instructions":"Hỗ trợ bảo vệ điểm vàng võng mạc, tiếp tục thuốc tiểu đường theo bác sĩ Nội tiết."}
        ]'::jsonb,
        'Hồ sơ nháp chờ bác sĩ ký xác nhận sau khi đối chiếu kết quả HbA1c gần nhất.',
        'draft',
        now() - interval '6 hours',
        now() - interval '3 hours'
    );

INSERT INTO customer.patient_record_attachments (
    id, tenant_id, clinical_record_id, file_name, content_type, file_size_bytes, storage_key, category, uploaded_by, created_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8760-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000002',
        'iolmaster-700-tran-minh-quan.pdf',
        'application/pdf',
        312450,
        'tenants/e1e00001-2026-4000-8000-000000000001/emr/iolmaster-700-tran-minh-quan.pdf',
        'imaging',
        'CN.KX Đặng Thanh Thảo',
        now() - interval '3 days'
    ),
    (
        'e1e00001-2026-4000-8760-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000003',
        'oct-3d-rnfl-le-hoang-phuc.pdf',
        'application/pdf',
        428900,
        'tenants/e1e00001-2026-4000-8000-000000000001/emr/oct-3d-rnfl-le-hoang-phuc.pdf',
        'imaging',
        'CN.KX Đặng Thanh Thảo',
        now() - interval '2 days'
    ),
    (
        'e1e00001-2026-4000-8760-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000004',
        'pentacam-giac-mac-pham-gia-han.pdf',
        'application/pdf',
        386120,
        'tenants/e1e00001-2026-4000-8000-000000000001/emr/pentacam-giac-mac-pham-gia-han.pdf',
        'diagnostic',
        'CN.KX Đặng Thanh Thảo',
        now() - interval '1 day'
    ),
    (
        'e1e00001-2026-4000-8760-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8700-000000000005',
        'oct-hoang-diem-vo-thanh-hung.pdf',
        'application/pdf',
        351740,
        'tenants/e1e00001-2026-4000-8000-000000000001/emr/oct-hoang-diem-vo-thanh-hung.pdf',
        'imaging',
        'CN.KX Đặng Thanh Thảo',
        now() - interval '6 hours'
    );

INSERT INTO customer.patient_lab_results (
    id, tenant_id, patient_id, name, result_date, ordering_doctor, status, unread, values_json, notes, released_at_utc, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8770-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        'Khảo sát phim nước mắt TBUT & Bản đồ giác mạc Pentacam',
        CURRENT_DATE - 4,
        'ThS.BS Vũ Đức Minh',
        'abnormal',
        true,
        '[
            {"label":"Thời gian vỡ phim nước mắt (TBUT MP)","value":"4 giây","reference":">= 10 giây"},
            {"label":"Thời gian vỡ phim nước mắt (TBUT MT)","value":"5 giây","reference":">= 10 giây"},
            {"label":"Độ dày giác mạc trung tâm (CCT MP)","value":"546 µm","reference":"520 - 560 µm"},
            {"label":"Độ dày giác mạc trung tâm (CCT MT)","value":"549 µm","reference":"520 - 560 µm"},
            {"label":"Nhãn áp không tiếp xúc (MP / MT)","value":"15 / 16 mmHg","reference":"10 - 21 mmHg"}
        ]'::jsonb,
        'Phim nước mắt bay hơi nhanh do tắc nhẹ tuyến Meibomius. Khuyến nghị duy trì Systane Ultra và hoàn thành liệu trình ánh sáng xung IPL.',
        now() - interval '4 days',
        now() - interval '4 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8770-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000002',
        'Đo sinh trắc học nhãn cầu IOLMaster 700 & OCT 3D Hoàng điểm',
        CURRENT_DATE - 3,
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        'normal',
        true,
        '[
            {"label":"Chiều dài trục nhãn cầu MP (AL)","value":"23.48 mm","reference":"22.0 - 24.5 mm"},
            {"label":"Công suất giác mạc MP (K1 / K2)","value":"43.25D / 43.75D","reference":"41.0 - 45.5D"},
            {"label":"Công suất thủy tinh thể dự kiến (IOL)","value":"+21.0 D (EDOF)","reference":"Tính theo Barrett Universal II"},
            {"label":"Độ dày hoàng điểm trung tâm OCT MP","value":"252 µm","reference":"220 - 280 µm"}
        ]'::jsonb,
        'Cấu trúc hoàng điểm và giác mạc mắt phải đáp ứng tốt tiêu chuẩn phẫu thuật Phaco đặt kính đa tiêu cự.',
        now() - interval '3 days',
        now() - interval '3 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8770-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000003',
        'Chụp OCT 3D Lớp sợi thần kinh RNFL & Thị trường kế Humphrey',
        CURRENT_DATE - 2,
        'TS.BS Trần Thu Hà',
        'abnormal',
        true,
        '[
            {"label":"Nhãn áp Goldmann MP / MT","value":"21 / 23 mmHg","reference":"<= 16 mmHg (nhãn áp đích)"},
            {"label":"Độ dày RNFL trung bình MP","value":"86 µm","reference":"85 - 110 µm"},
            {"label":"Độ dày RNFL trung bình MT","value":"74 µm","reference":"85 - 110 µm"},
            {"label":"Chỉ số MD thị trường kế MT","value":"-4.8 dB","reference":"> -2.0 dB"}
        ]'::jsonb,
        'Ghi nhận mỏng nhẹ lớp sợi thần kinh cực dưới mắt trái. Cần nhỏ Latanoprost 0.005% đúng giờ 21:00 mỗi tối và tái khám đo lại nhãn áp sau 4 tuần.',
        now() - interval '2 days',
        now() - interval '2 days',
        now()
    );

INSERT INTO customer.patient_message_threads (
    id, tenant_id, patient_id, doctor_name, specialty, last_message, last_message_at_utc, unread_count, messages_json, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8780-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000001',
        'ThS.BS Vũ Đức Minh',
        'Bề mặt nhãn cầu & Khô mắt IPL',
        'Chị Thảo Vy duy trì nhỏ Systane Ultra và chườm ấm mí mắt 10 phút tối nay nhé, ngày mai phòng khám hẹn chị 09:00 chiếu IPL buổi 2.',
        now() - interval '3 hours',
        1,
        '[
            {"id":"eye-msg-001","sender":"patient","body":"Chào bác sĩ Minh, sau buổi chiếu IPL đầu tiên em thấy mắt đỡ cộm hơn hẳn khi nhìn máy tính. Ngày mai trước khi đến chiếu buổi 2 em có cần ngưng nhỏ nước mắt nhân tạo không ạ?","sentAtUtc":"2026-12-06T07:20:00Z","attachmentName":null},
            {"id":"eye-msg-002","sender":"doctor","body":"Chào chị Thảo Vy, chị vẫn nhỏ Systane Ultra bình thường nhưng tránh trang điểm vùng mí mắt sáng mai nhé. Phòng khám hẹn chị 09:00 tại tầng 2 khu Bề mặt nhãn cầu.","sentAtUtc":"2026-12-06T08:05:00Z","attachmentName":null}
        ]'::jsonb,
        now() - interval '2 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8780-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000002',
        'TTƯT.BS.CKII Nguyễn Minh Quang',
        'Phẫu thuật Phaco',
        'Kết quả IOLMaster 700 và OCT hoàng điểm của chú Quân rất đẹp, chú nhớ nhỏ Vigamox 0.5% mắt phải trước ngày phẫu thuật theo toa nhé.',
        now() - interval '5 hours',
        1,
        '[
            {"id":"eye-msg-101","sender":"doctor","body":"Kết quả IOLMaster 700 và OCT hoàng điểm của chú Quân đã có đầy đủ trên Sổ khám bệnh. Chú mang theo toa thuốc huyết áp buổi hẹn sắp tới để bác sĩ chốt ngày mổ Phaco nhé.","sentAtUtc":"2026-12-06T05:30:00Z","attachmentName":"iolmaster-700-tran-minh-quan.pdf"}
        ]'::jsonb,
        now() - interval '3 days',
        now()
    ),
    (
        'e1e00001-2026-4000-8780-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'e1e00001-2026-4000-8500-000000000003',
        'TS.BS Trần Thu Hà',
        'Đáy mắt & Glaucoma',
        'Anh Phúc nhớ nhỏ Latanoprost 0.005% đều đặn đúng 21:00 mỗi tối và ấn nhẹ góc mắt 1 phút sau nhỏ để hạ nhãn áp tối ưu nhé.',
        now() - interval '1 day',
        0,
        '[
            {"id":"eye-msg-201","sender":"doctor","body":"Kết quả chụp OCT RNFL và thị trường kế của anh Phúc đã được lưu vào hồ sơ. Anh duy trì Latanoprost 0.005% lúc 21:00 hằng ngày và tái khám đo lại nhãn áp sau 4 tuần.","sentAtUtc":"2026-12-05T09:00:00Z","attachmentName":"oct-3d-rnfl-le-hoang-phuc.pdf"}
        ]'::jsonb,
        now() - interval '2 days',
        now()
    );

-- -----------------------------------------------------------------------------
-- 10. Thu ngân phòng khám (5 hóa đơn & 4 phiếu thu) + Thanh toán gói SaaS nền tảng
-- -----------------------------------------------------------------------------
INSERT INTO billing.clinic_patient_invoices (
    id, tenant_id, invoice_number, patient_id, patient_name, appointment_id,
    issued_date, due_date, subtotal_vnd, discount_vnd, total_vnd, paid_vnd,
    status, line_items_json, notes, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8800-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'INV-MAT-2026-0001',
        'e1e00001-2026-4000-8500-000000000001',
        'Nguyễn Thị Thảo Vy',
        'e1e00001-2026-4000-8600-000000000004',
        CURRENT_DATE - 4,
        CURRENT_DATE + 3,
        1450000,
        50000,
        1400000,
        1400000,
        'paid',
        '[
            {"description":"Khám mắt tổng quát & Đo khúc xạ chuyên sâu","quantity":1,"unitPriceVnd":250000,"lineTotalVnd":250000,"serviceId":"e1e00001-2026-4000-8300-000000000001"},
            {"description":"Điều trị khô mắt chuyên sâu bằng ánh sáng xung IPL","quantity":1,"unitPriceVnd":1200000,"lineTotalVnd":1200000,"serviceId":"e1e00001-2026-4000-8300-000000000005"}
        ]'::jsonb,
        'Thanh toán đủ qua chuyển khoản VietQR tại quầy lễ tân.',
        now() - interval '4 days',
        now() - interval '4 days'
    ),
    (
        'e1e00001-2026-4000-8800-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'INV-MAT-2026-0002',
        'e1e00001-2026-4000-8500-000000000002',
        'Trần Minh Quân',
        'e1e00001-2026-4000-8600-000000000005',
        CURRENT_DATE - 3,
        CURRENT_DATE + 4,
        1150000,
        0,
        1150000,
        1150000,
        'paid',
        '[
            {"description":"Khám & Tư vấn phẫu thuật đục thủy tinh thể Phaco đặt kính đa tiêu cự","quantity":1,"unitPriceVnd":600000,"lineTotalVnd":600000,"serviceId":"e1e00001-2026-4000-8300-000000000008"},
            {"description":"Chụp cắt lớp võng mạc & thị thần kinh OCT 3D","quantity":1,"unitPriceVnd":550000,"lineTotalVnd":550000,"serviceId":"e1e00001-2026-4000-8300-000000000003"}
        ]'::jsonb,
        'Đã thanh toán tiền mặt đủ tại quầy thu ngân.',
        now() - interval '3 days',
        now() - interval '3 days'
    ),
    (
        'e1e00001-2026-4000-8800-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'INV-MAT-2026-0003',
        'e1e00001-2026-4000-8500-000000000003',
        'Lê Hoàng Phúc',
        'e1e00001-2026-4000-8600-000000000006',
        CURRENT_DATE - 2,
        CURRENT_DATE + 5,
        1050000,
        0,
        1050000,
        550000,
        'partially_paid',
        '[
            {"description":"Tầm soát Glaucoma (Đo nhãn áp không tiếp xúc & Thị trường kế tự động)","quantity":1,"unitPriceVnd":500000,"lineTotalVnd":500000,"serviceId":"e1e00001-2026-4000-8300-000000000004"},
            {"description":"Chụp cắt lớp võng mạc & thị thần kinh OCT 3D","quantity":1,"unitPriceVnd":550000,"lineTotalVnd":550000,"serviceId":"e1e00001-2026-4000-8300-000000000003"}
        ]'::jsonb,
        'Đã tạm ứng phần chụp OCT 3D; phần còn lại thanh toán cùng bảo lãnh PVI Care.',
        now() - interval '2 days',
        now() - interval '2 days'
    ),
    (
        'e1e00001-2026-4000-8800-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'INV-MAT-2026-0004',
        'e1e00001-2026-4000-8500-000000000006',
        'Đặng Bảo Ngọc',
        'e1e00001-2026-4000-8600-000000000001',
        CURRENT_DATE,
        CURRENT_DATE + 7,
        900000,
        0,
        900000,
        0,
        'pending',
        '[
            {"description":"Khám chuyên sâu tiền phẫu khúc xạ Femto LASIK / SMILE Pro","quantity":1,"unitPriceVnd":900000,"lineTotalVnd":900000,"serviceId":"e1e00001-2026-4000-8300-000000000006"}
        ]'::jsonb,
        'Đang khám tiền phẫu, thanh toán tại quầy sau khi hoàn tất tư vấn bác sĩ.',
        now() - interval '1 hour',
        now() - interval '1 hour'
    ),
    (
        'e1e00001-2026-4000-8800-000000000005',
        'e1e00001-2026-4000-8000-000000000001',
        'INV-MAT-2026-0005',
        'e1e00001-2026-4000-8500-000000000007',
        'Huỳnh Quốc Dũng',
        NULL,
        CURRENT_DATE - 2,
        CURRENT_DATE + 5,
        1800000,
        0,
        1800000,
        1800000,
        'paid',
        '[
            {"description":"Tiểu phẫu chắp, lẹo & mộng thịt ghép kết mạc tự thân","quantity":1,"unitPriceVnd":1800000,"lineTotalVnd":1800000,"serviceId":"e1e00001-2026-4000-8300-000000000007"}
        ]'::jsonb,
        'Đã hoàn tất tiểu phẫu mộng thịt mắt trái và thanh toán đủ bằng thẻ.',
        now() - interval '2 days',
        now() - interval '2 days'
    );

INSERT INTO billing.clinic_patient_payments (
    id, tenant_id, payment_number, invoice_id, patient_name, method, amount_vnd,
    status, collected_at_utc, reference_code, note, refund_reason, created_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8810-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'PAY-MAT-2026-0001',
        'e1e00001-2026-4000-8800-000000000001',
        'Nguyễn Thị Thảo Vy',
        'VietQR',
        1400000,
        'matched',
        now() - interval '4 days',
        'VQR-MAT-202612-001',
        'Khớp sao kê tự động qua VietQR.',
        NULL,
        now() - interval '4 days',
        now() - interval '4 days'
    ),
    (
        'e1e00001-2026-4000-8810-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'PAY-MAT-2026-0002',
        'e1e00001-2026-4000-8800-000000000002',
        'Trần Minh Quân',
        'Cash',
        1150000,
        'matched',
        now() - interval '3 days',
        NULL,
        'Thu tiền mặt tại quầy lễ tân.',
        NULL,
        now() - interval '3 days',
        now() - interval '3 days'
    ),
    (
        'e1e00001-2026-4000-8810-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'PAY-MAT-2026-0003',
        'e1e00001-2026-4000-8800-000000000003',
        'Lê Hoàng Phúc',
        'VietQR',
        550000,
        'matched',
        now() - interval '2 days',
        'VQR-MAT-202612-003',
        'Tạm ứng chi phí chụp OCT 3D.',
        NULL,
        now() - interval '2 days',
        now() - interval '2 days'
    ),
    (
        'e1e00001-2026-4000-8810-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'PAY-MAT-2026-0004',
        'e1e00001-2026-4000-8800-000000000005',
        'Huỳnh Quốc Dũng',
        'Card',
        1800000,
        'matched',
        now() - interval '2 days',
        'POS-MAT-202612-004',
        'Thanh toán thẻ POS tại phòng thủ thuật.',
        NULL,
        now() - interval '2 days',
        now() - interval '2 days'
    );

-- Read-model gói SaaS cấp Owner Admin cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng
INSERT INTO billing.tenant_billing_summaries (
    tenant_id, plan_code, plan_name, mrr, outstanding, next_invoice_date, source, created_at_utc, updated_at_utc
)
VALUES (
    'e1e00001-2026-4000-8000-000000000001',
    'growth',
    'Growth',
    129.00,
    0.00,
    DATE '2027-01-01',
    'read-model',
    TIMESTAMPTZ '2026-10-01T02:15:00Z',
    now()
);

INSERT INTO billing.invoices (
    id, tenant_id, invoice_number, issued_date, due_date, amount, status, created_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8820-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'SAAS-MAT-2026-11',
        DATE '2026-11-01',
        DATE '2026-11-10',
        129.00,
        'paid',
        TIMESTAMPTZ '2026-11-01T01:00:00Z'
    ),
    (
        'e1e00001-2026-4000-8820-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'SAAS-MAT-2026-12',
        DATE '2026-12-01',
        DATE '2026-12-10',
        129.00,
        'paid',
        TIMESTAMPTZ '2026-12-01T01:00:00Z'
    );

INSERT INTO billing.payments (
    id, tenant_id, paid_at_utc, amount, method, status
)
VALUES
    (
        'e1e00001-2026-4000-8830-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        TIMESTAMPTZ '2026-11-03T04:15:00Z',
        129.00,
        'VietQR',
        'succeeded'
    ),
    (
        'e1e00001-2026-4000-8830-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        TIMESTAMPTZ '2026-12-03T03:45:00Z',
        129.00,
        'VietQR',
        'succeeded'
    );

INSERT INTO billing.usage_snapshots (
    id, tenant_id, metric, used_value, limit_value, unit
)
VALUES
    ('e1e00001-2026-4000-8840-000000000001', 'e1e00001-2026-4000-8000-000000000001', 'Bác sĩ & Chuyên viên Nhãn khoa', 6, 10, 'nhân sự'),
    ('e1e00001-2026-4000-8840-000000000002', 'e1e00001-2026-4000-8000-000000000001', 'Lịch hẹn khám mắt trong tháng', 168, 1000, 'lượt'),
    ('e1e00001-2026-4000-8840-000000000003', 'e1e00001-2026-4000-8000-000000000001', 'Dung lượng hồ sơ EMR & ảnh OCT', 3.40, 25.00, 'GB');

-- -----------------------------------------------------------------------------
-- 11. Thông báo phòng khám, cấu hình kênh thông báo, lịch sử xuất báo cáo & nhật ký kiểm toán
-- -----------------------------------------------------------------------------
INSERT INTO notification.tenant_notifications (
    id, tenant_id, title, message, type, tone, icon, created_at_utc, read_at_utc, updated_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8900-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'Lịch hẹn tiền phẫu khúc xạ mới',
        'Bệnh nhân Đặng Bảo Ngọc đặt lịch Khám tiền phẫu Femto LASIK / SMILE Pro cùng ThS.BS.CKI Lê Hoàng Nam lúc 08:30 hôm nay.',
        'booking',
        'success',
        'calendar',
        now() - interval '2 hours',
        NULL,
        now()
    ),
    (
        'e1e00001-2026-4000-8900-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'Đã khớp thanh toán VietQR',
        'Hóa đơn INV-MAT-2026-0001 của bệnh nhân Nguyễn Thị Thảo Vy (1.400.000 ₫) đã xác nhận thanh toán thành công.',
        'payment',
        'payment',
        'credit-card',
        now() - interval '5 hours',
        NULL,
        now()
    ),
    (
        'e1e00001-2026-4000-8900-000000000003',
        'e1e00001-2026-4000-8000-000000000001',
        'Hoàn tất ảnh chụp OCT 3D & IOLMaster 700',
        'CN.KX Đặng Thanh Thảo đã tải lên kết quả sinh trắc học IOLMaster 700 cho bệnh nhân Trần Minh Quân.',
        'alert',
        'info',
        'eye',
        now() - interval '8 hours',
        now() - interval '6 hours',
        now()
    ),
    (
        'e1e00001-2026-4000-8900-000000000004',
        'e1e00001-2026-4000-8000-000000000001',
        'Nhắc ký xác nhận bệnh án APSO',
        'Bệnh án VIS-MAT-2026-0104 (Phạm Gia Hân - Ortho-K) đang ở trạng thái chờ bác sĩ rà soát và ký xác nhận.',
        'alert',
        'warning',
        'file-text',
        now() - interval '12 hours',
        NULL,
        now()
    );

INSERT INTO notification.tenant_notification_preferences (
    id, tenant_id, event_id, event_label, event_description,
    enabled_channels, quiet_hours_enabled, quiet_hours_start, quiet_hours_end,
    digest_mode, created_at_utc, updated_at_utc
)
VALUES
    ('e1e00001-2026-4000-8910-000000000001', 'e1e00001-2026-4000-8000-000000000001', 'booking-created', 'Lịch hẹn khám mắt mới', 'Thông báo ngay khi bệnh nhân đặt lịch khám mới trên website hoặc qua lễ tân.', ARRAY['in-app', 'email']::text[], true, '22:00', '07:00', 'realtime', now(), now()),
    ('e1e00001-2026-4000-8910-000000000002', 'e1e00001-2026-4000-8000-000000000001', 'booking-cancelled', 'Hủy lịch hẹn khám', 'Cảnh báo quầy tiếp đón khi có lịch hẹn bị hủy để điều phối khung giờ trống.', ARRAY['in-app', 'email']::text[], true, '22:00', '07:00', 'realtime', now(), now()),
    ('e1e00001-2026-4000-8910-000000000003', 'e1e00001-2026-4000-8000-000000000001', 'payment-received', 'Ghi nhận thanh toán thu ngân', 'Thông báo khi hóa đơn khám mắt khớp thanh toán VietQR hoặc tiền mặt.', ARRAY['in-app']::text[], true, '22:00', '07:00', 'realtime', now(), now()),
    ('e1e00001-2026-4000-8910-000000000004', 'e1e00001-2026-4000-8000-000000000001', 'no-show', 'Bệnh nhân không đến khám', 'Thông báo cuối ca khi bệnh nhân vắng mặt để bộ phận CSKH liên hệ đặt lại lịch.', ARRAY['in-app']::text[], true, '22:00', '07:00', 'hourly', now(), now()),
    ('e1e00001-2026-4000-8910-000000000005', 'e1e00001-2026-4000-8000-000000000001', 'reschedule', 'Yêu cầu đổi khung giờ khám', 'Thông báo khi bệnh nhân gửi yêu cầu dời lịch từ Sổ khám bệnh điện tử.', ARRAY['in-app', 'email']::text[], true, '22:00', '07:00', 'realtime', now(), now()),
    ('e1e00001-2026-4000-8910-000000000006', 'e1e00001-2026-4000-8000-000000000001', 'lab-result-ready', 'Kết quả chụp OCT / Pentacam sẵn sàng', 'Thông báo bác sĩ và bệnh nhân khi kết quả chẩn đoán hình ảnh nhãn khoa đã phát hành.', ARRAY['in-app', 'email']::text[], true, '22:00', '07:00', 'realtime', now(), now()),
    ('e1e00001-2026-4000-8910-000000000007', 'e1e00001-2026-4000-8000-000000000001', 'system-alert', 'Cảnh báo hệ thống & SSL tên miền', 'Thông báo trạng thái tên miền thucphamthuytrang.site và chứng chỉ HTTPS.', ARRAY['in-app', 'email']::text[], false, '22:00', '07:00', 'realtime', now(), now());

INSERT INTO report.report_export_requests (
    id, tenant_id, report_key, range_key, format, file_name, metric_count, status,
    requested_by, audit_reason, correlation_id, created_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8920-000000000001',
        'e1e00001-2026-4000-8000-000000000001',
        'overview',
        'month',
        'csv',
        'bao-cao-tong-quan-mat-anh-sang-thang-12.csv',
        12,
        'recorded-provider-free',
        'quanly@thucphamthuytrang.site',
        'Tổng hợp công suất khám khúc xạ, chụp OCT 3D và doanh thu tháng 12/2026.',
        'corr-mat-report-20261201',
        now() - interval '2 days'
    ),
    (
        'e1e00001-2026-4000-8920-000000000002',
        'e1e00001-2026-4000-8000-000000000001',
        'revenue',
        'week',
        'csv',
        'bao-cao-doanh-thu-mat-anh-sang-tuan-nay.csv',
        8,
        'recorded-provider-free',
        'quanly@thucphamthuytrang.site',
        'Đối soát doanh thu quầy thu ngân VietQR và tiền mặt định kỳ hàng tuần.',
        'corr-mat-report-20261205',
        now() - interval '12 hours'
    );

INSERT INTO platform.platform_audit_logs (
    id, occurred_at_utc, action, action_label, severity,
    tenant_id, tenant_slug, tenant_name, actor, actor_role,
    correlation_id, retention_policy, summary, sanitized_payload_json, created_at_utc
)
VALUES
    (
        'e1e00001-2026-4000-8930-000000000001',
        TIMESTAMPTZ '2026-10-01T02:15:00Z',
        'tenant.activated',
        'Kích hoạt phòng khám',
        'info',
        'e1e00001-2026-4000-8000-000000000001',
        'mat-anh-sang',
        'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
        'admin@thucphamthuytrang.site',
        'owner.super_admin',
        'corr-mat-activate-001',
        '6y-hipaa',
        'Kích hoạt Phòng Khám Chuyên Khoa Mắt Ánh Sáng trên gói Growth với 10 module chuyên khoa.',
        '{"planCode":"growth","status":"Active","specialty":"Nhãn khoa chuyên sâu"}'::jsonb,
        TIMESTAMPTZ '2026-10-01T02:15:00Z'
    ),
    (
        'e1e00001-2026-4000-8930-000000000002',
        TIMESTAMPTZ '2026-11-09T22:00:49Z',
        'domain.ssl_issued',
        'Cấp chứng chỉ SSL tên miền riêng',
        'info',
        'e1e00001-2026-4000-8000-000000000001',
        'mat-anh-sang',
        'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
        'admin@thucphamthuytrang.site',
        'owner.super_admin',
        'corr-mat-ssl-002',
        '90d-linear',
        'Xác thực DNS và cấp chứng chỉ HTTPS thành công cho tên miền chính thucphamthuytrang.site.',
        '{"domainName":"thucphamthuytrang.site","dnsStatus":"verified","sslStatus":"issued"}'::jsonb,
        TIMESTAMPTZ '2026-11-09T22:00:49Z'
    ),
    (
        'e1e00001-2026-4000-8930-000000000003',
        now() - interval '1 hour',
        'platform.eye_clinic_bootstrap',
        'Chuẩn hóa dữ liệu Phòng khám Mắt',
        'info',
        'e1e00001-2026-4000-8000-000000000001',
        'mat-anh-sang',
        'Phòng Khám Chuyên Khoa Mắt Ánh Sáng',
        'admin@thucphamthuytrang.site',
        'owner.super_admin',
        'corr-mat-bootstrap-003',
        '90d-linear',
        'Hoàn tất dọn sạch dữ liệu cũ và khởi tạo đồng bộ hệ sinh thái Phòng Khám Chuyên Khoa Mắt Ánh Sáng.',
        '{"services":8,"staff":6,"patients":8,"appointments":6,"clinicalRecords":5}'::jsonb,
        now() - interval '1 hour'
    );

COMMIT;
