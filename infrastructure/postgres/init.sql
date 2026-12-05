-- =============================================================================
-- File này là MIRROR (sao y) của
--   backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0001_create_tenant_mvp.sql
-- Mục đích: docker-compose dev mount file này vào /docker-entrypoint-initdb.d/
--          để postgres container init lần đầu có sẵn schema Phase 2.
--
-- ⚠️ CẢNH BÁO DRIFT:
--   - Khi backend/database thêm migration mới (0002_*.sql, 0003_*.sql, ...)
--     PHẢI sync nội dung mới vào file này thủ công, hoặc convert sang
--     migration runner (DbUp / FluentMigrator) ở Phase 4+.
--   - Server production KHÔNG dùng file này — chỉ dùng migration file thật.
--     Nếu init.sql lệch server, dev local sẽ phát sinh bug "schema mismatch"
--     khó debug.
--
-- Quy ước:
--   - Khi sync, copy y nguyên migration file (kể cả COMMENT ON, IF NOT EXISTS).
--   - KHÔNG thêm seed data vào file này — đó là việc của
--     infrastructure/postgres/seed/ hoặc migration data script.
--   - KHÔNG thêm DROP/TRUNCATE/DELETE — postgres image chỉ chạy init khi
--     volume rỗng, mọi destructive sẽ phá database hiện hữu.
--
-- Khác biệt cho phép so với migration 0001:
--   - Giữ thêm `CREATE SCHEMA IF NOT EXISTS tenant` để bootstrap schema
--     `tenant` cho service khác sẽ mount sau (Phase 3+). Đây là concern
--     của dev container, không thuộc Tenant Service migration.
-- =============================================================================

-- Tạo schema Tenant MVP cho Owner Super Admin quản lý tenant/phòng khám.
-- Migration này tạo tenant root, hồ sơ phòng khám, domain/subdomain và module enablement ban đầu.

CREATE SCHEMA IF NOT EXISTS platform;
CREATE SCHEMA IF NOT EXISTS tenant;

-- Bảng tenant gốc phục vụ Owner Super Admin quản lý vòng đời phòng khám.
CREATE TABLE IF NOT EXISTS platform.tenants (
  -- Định danh tenant dùng trong API và các bảng con.
  id uuid PRIMARY KEY,

  -- Slug tenant đã chuẩn hóa, dùng cho quản trị và subdomain mặc định.
  slug text NOT NULL,

  -- Tên hiển thị tenant trong Owner Super Admin.
  display_name text NOT NULL,

  -- Trạng thái vòng đời tenant: Draft, Active, Suspended hoặc Archived.
  status text NOT NULL,

  -- Mã gói dịch vụ được lưu tại thời điểm tạo tenant.
  plan_code text NOT NULL,

  -- Tên hiển thị của gói dịch vụ nếu caller gửi snapshot.
  plan_display_name text NULL,

  -- Thời điểm tạo tenant theo UTC.
  created_at_utc timestamptz NOT NULL,

  -- Thời điểm cập nhật tenant gần nhất theo UTC.
  updated_at_utc timestamptz NULL,

  -- Thời điểm tenant được active lần đầu theo UTC.
  activated_at_utc timestamptz NULL,

  -- Thời điểm tenant bị suspend gần nhất theo UTC.
  suspended_at_utc timestamptz NULL,

  -- Thời điểm tenant được archive theo UTC.
  archived_at_utc timestamptz NULL,

  -- Giới hạn status theo lifecycle đã chốt cho Phase 2.
  CONSTRAINT ck_tenants_status
    CHECK (status IN ('Draft', 'Active', 'Suspended', 'Archived')),

  -- Đảm bảo slug tenant duy nhất trên toàn platform.
  CONSTRAINT uq_tenants_slug UNIQUE (slug)
);

-- Bảng hồ sơ phòng khám thuộc một tenant.
CREATE TABLE IF NOT EXISTS platform.tenant_profiles (
  -- Tenant sở hữu hồ sơ; đồng thời là khóa chính one-to-one với platform.tenants.
  tenant_id uuid PRIMARY KEY REFERENCES platform.tenants (id) ON DELETE CASCADE,

  -- Tên phòng khám hiển thị trong hệ thống.
  clinic_name text NOT NULL,

  -- Email liên hệ của phòng khám nếu có.
  contact_email text NULL,

  -- Số điện thoại liên hệ của phòng khám nếu có.
  phone_number text NULL,

  -- Địa chỉ phòng khám nếu có.
  address_line text NULL,

  -- Chuyên khoa chính của phòng khám nếu có.
  specialty text NULL
);

-- Bảng domain/subdomain gắn với tenant để phục vụ routing website về sau.
CREATE TABLE IF NOT EXISTS platform.tenant_domains (
  -- Định danh domain record.
  id uuid PRIMARY KEY,

  -- Tenant sở hữu domain/subdomain.
  tenant_id uuid NOT NULL REFERENCES platform.tenants (id) ON DELETE CASCADE,

  -- Domain hiển thị được owner nhập hoặc hệ thống cấp.
  domain_name text NOT NULL,

  -- Domain đã chuẩn hóa để lookup và enforce unique không lệch hoa thường.
  normalized_domain_name text NOT NULL,

  -- Loại domain: DefaultSubdomain hoặc Custom.
  domain_type text NOT NULL,

  -- Trạng thái domain trong Tenant MVP.
  status text NOT NULL,

  -- Cho biết domain này là domain chính của tenant.
  is_primary boolean NOT NULL DEFAULT false,

  -- Thời điểm domain được gắn vào tenant theo UTC.
  created_at_utc timestamptz NOT NULL,

  -- Thời điểm domain được xác minh theo UTC nếu có.
  verified_at_utc timestamptz NULL,

  -- Giới hạn loại domain được Tenant Service hỗ trợ trong Phase 2.
  CONSTRAINT ck_tenant_domains_type
    CHECK (domain_type IN ('DefaultSubdomain', 'Custom')),

  -- Giới hạn trạng thái domain được Tenant Service hỗ trợ trong Phase 2.
  CONSTRAINT ck_tenant_domains_status
    CHECK (status IN ('Pending', 'Active', 'Suspended')),

  -- Đảm bảo một domain đã chuẩn hóa chỉ thuộc một tenant.
  CONSTRAINT uq_tenant_domains_normalized_domain_name UNIQUE (normalized_domain_name)
);

-- Tăng tốc truy vấn domain theo tenant khi load tenant detail.
CREATE INDEX IF NOT EXISTS ix_tenant_domains_tenant_id
  ON platform.tenant_domains (tenant_id);

-- Tăng tốc truy vấn domain chính của tenant.
CREATE INDEX IF NOT EXISTS ix_tenant_domains_tenant_id_is_primary
  ON platform.tenant_domains (tenant_id, is_primary);

-- Bảng module được bật/tắt cho từng tenant.
CREATE TABLE IF NOT EXISTS platform.tenant_modules (
  -- Tenant sở hữu cấu hình module.
  tenant_id uuid NOT NULL REFERENCES platform.tenants (id) ON DELETE CASCADE,

  -- Mã module được bật/tắt.
  module_code text NOT NULL,

  -- Cho biết module đang bật hay tắt.
  is_enabled boolean NOT NULL DEFAULT true,

  -- Mã gói là nguồn bật module nếu có.
  source_plan_code text NULL,

  -- Thời điểm cấu hình module được tạo theo UTC.
  created_at_utc timestamptz NOT NULL,

  -- Thời điểm cấu hình module được cập nhật theo UTC.
  updated_at_utc timestamptz NULL,

  -- Mỗi tenant chỉ có một cấu hình cho mỗi module code.
  CONSTRAINT pk_tenant_modules PRIMARY KEY (tenant_id, module_code)
);

-- Tăng tốc truy vấn module theo tenant khi load tenant detail.
CREATE INDEX IF NOT EXISTS ix_tenant_modules_tenant_id
  ON platform.tenant_modules (tenant_id);

COMMENT ON TABLE platform.tenants IS 'Lưu tenant gốc của từng phòng khám trên nền tảng Clinic SaaS.';
COMMENT ON COLUMN platform.tenants.id IS 'Định danh tenant dùng trong API và các bảng con.';
COMMENT ON COLUMN platform.tenants.slug IS 'Slug tenant đã chuẩn hóa, dùng cho quản trị và subdomain mặc định.';
COMMENT ON COLUMN platform.tenants.display_name IS 'Tên hiển thị tenant trong Owner Super Admin.';
COMMENT ON COLUMN platform.tenants.status IS 'Trạng thái vòng đời tenant: Draft, Active, Suspended hoặc Archived.';
COMMENT ON COLUMN platform.tenants.plan_code IS 'Mã gói dịch vụ được lưu tại thời điểm tạo tenant.';
COMMENT ON COLUMN platform.tenants.plan_display_name IS 'Tên hiển thị của gói dịch vụ nếu có snapshot từ caller.';
COMMENT ON COLUMN platform.tenants.created_at_utc IS 'Thời điểm tạo tenant theo UTC.';
COMMENT ON COLUMN platform.tenants.updated_at_utc IS 'Thời điểm cập nhật tenant gần nhất theo UTC.';
COMMENT ON COLUMN platform.tenants.activated_at_utc IS 'Thời điểm tenant được active lần đầu theo UTC.';
COMMENT ON COLUMN platform.tenants.suspended_at_utc IS 'Thời điểm tenant bị suspend gần nhất theo UTC.';
COMMENT ON COLUMN platform.tenants.archived_at_utc IS 'Thời điểm tenant được archive theo UTC.';
COMMENT ON CONSTRAINT ck_tenants_status ON platform.tenants IS 'Giới hạn trạng thái tenant trong lifecycle đã chốt cho Phase 2.';
COMMENT ON CONSTRAINT uq_tenants_slug ON platform.tenants IS 'Đảm bảo mỗi tenant có slug duy nhất trên platform.';

COMMENT ON TABLE platform.tenant_profiles IS 'Lưu hồ sơ phòng khám thuộc một tenant.';
COMMENT ON COLUMN platform.tenant_profiles.tenant_id IS 'Tenant sở hữu hồ sơ phòng khám.';
COMMENT ON COLUMN platform.tenant_profiles.clinic_name IS 'Tên phòng khám hiển thị trong hệ thống.';
COMMENT ON COLUMN platform.tenant_profiles.contact_email IS 'Email liên hệ của phòng khám nếu có.';
COMMENT ON COLUMN platform.tenant_profiles.phone_number IS 'Số điện thoại liên hệ của phòng khám nếu có.';
COMMENT ON COLUMN platform.tenant_profiles.address_line IS 'Địa chỉ phòng khám nếu có.';
COMMENT ON COLUMN platform.tenant_profiles.specialty IS 'Chuyên khoa chính của phòng khám nếu có.';

COMMENT ON TABLE platform.tenant_domains IS 'Lưu domain hoặc subdomain gắn với tenant.';
COMMENT ON COLUMN platform.tenant_domains.id IS 'Định danh domain record.';
COMMENT ON COLUMN platform.tenant_domains.tenant_id IS 'Tenant sở hữu domain/subdomain.';
COMMENT ON COLUMN platform.tenant_domains.domain_name IS 'Domain hiển thị được owner nhập hoặc hệ thống cấp.';
COMMENT ON COLUMN platform.tenant_domains.normalized_domain_name IS 'Domain đã chuẩn hóa để lookup và enforce unique.';
COMMENT ON COLUMN platform.tenant_domains.domain_type IS 'Loại domain: DefaultSubdomain hoặc Custom.';
COMMENT ON COLUMN platform.tenant_domains.status IS 'Trạng thái domain trong Tenant MVP.';
COMMENT ON COLUMN platform.tenant_domains.is_primary IS 'Cho biết domain này là domain chính của tenant.';
COMMENT ON COLUMN platform.tenant_domains.created_at_utc IS 'Thời điểm domain được gắn vào tenant theo UTC.';
COMMENT ON COLUMN platform.tenant_domains.verified_at_utc IS 'Thời điểm domain được xác minh theo UTC nếu có.';
COMMENT ON CONSTRAINT ck_tenant_domains_type ON platform.tenant_domains IS 'Giới hạn loại domain được Tenant Service hỗ trợ trong Phase 2.';
COMMENT ON CONSTRAINT ck_tenant_domains_status ON platform.tenant_domains IS 'Giới hạn trạng thái domain được Tenant Service hỗ trợ trong Phase 2.';
COMMENT ON CONSTRAINT uq_tenant_domains_normalized_domain_name ON platform.tenant_domains IS 'Đảm bảo một domain đã chuẩn hóa chỉ thuộc một tenant.';
COMMENT ON INDEX platform.ix_tenant_domains_tenant_id IS 'Tăng tốc truy vấn domain theo tenant.';
COMMENT ON INDEX platform.ix_tenant_domains_tenant_id_is_primary IS 'Tăng tốc truy vấn domain chính của tenant.';

COMMENT ON TABLE platform.tenant_modules IS 'Lưu module được bật/tắt cho từng tenant.';
COMMENT ON COLUMN platform.tenant_modules.tenant_id IS 'Tenant sở hữu cấu hình module.';
COMMENT ON COLUMN platform.tenant_modules.module_code IS 'Mã module được bật/tắt.';
COMMENT ON COLUMN platform.tenant_modules.is_enabled IS 'Cho biết module đang bật hay tắt.';
COMMENT ON COLUMN platform.tenant_modules.source_plan_code IS 'Mã gói là nguồn bật module nếu có.';
COMMENT ON COLUMN platform.tenant_modules.created_at_utc IS 'Thời điểm cấu hình module được tạo theo UTC.';
COMMENT ON COLUMN platform.tenant_modules.updated_at_utc IS 'Thời điểm cấu hình module được cập nhật theo UTC.';
COMMENT ON INDEX platform.ix_tenant_modules_tenant_id IS 'Tăng tốc truy vấn module theo tenant.';

-- Catalog Service local bootstrap mirror cho staff schedule/assigned-service persistence.
-- Server runtime van apply migration file cua Catalog Service; block nay giup local init co schema tuong ung.
CREATE SCHEMA IF NOT EXISTS catalog;

CREATE TABLE IF NOT EXISTS catalog.staff_work_schedules (
    -- Dinh danh dong lich, dung cho API/doc/debug sau nay.
    id uuid NOT NULL,
    -- Tenant so huu lich lam viec, bat buoc de query tenant-scoped.
    tenant_id uuid NOT NULL,
    -- Nhan su so huu lich lam viec.
    staff_id uuid NOT NULL,
    -- Thu trong tuan theo quy uoc 1..7.
    day_of_week integer NOT NULL,
    -- Gio bat dau lam viec, luu dang HH:mm tu client.
    start_time text NOT NULL DEFAULT '',
    -- Gio ket thuc lam viec, luu dang HH:mm tu client.
    end_time text NOT NULL DEFAULT '',
    -- Cho biet nhan su co lam trong ngay nay hay khong.
    is_available boolean NOT NULL DEFAULT false,
    -- Thoi diem tao dong lich theo UTC.
    created_at timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat dong lich theo UTC.
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_staff_work_schedules PRIMARY KEY (id),
    CONSTRAINT ck_staff_work_schedules_day CHECK (day_of_week BETWEEN 1 AND 7),
    CONSTRAINT ck_staff_work_schedules_time_required CHECK (
        is_available = false OR (length(start_time) > 0 AND length(end_time) > 0)
    ),
    CONSTRAINT ux_staff_work_schedules_tenant_staff_day UNIQUE (tenant_id, staff_id, day_of_week)
);

CREATE INDEX IF NOT EXISTS idx_staff_work_schedules_tenant_staff
    ON catalog.staff_work_schedules (tenant_id, staff_id);

CREATE TABLE IF NOT EXISTS catalog.staff_service_assignments (
    -- Tenant so huu quan he gan dich vu.
    tenant_id uuid NOT NULL,
    -- Nhan su duoc gan dich vu.
    staff_id uuid NOT NULL,
    -- Dich vu duoc gan cho nhan su.
    service_id uuid NOT NULL,
    -- Thoi diem tao quan he theo UTC.
    created_at timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat quan he theo UTC.
    updated_at timestamptz NOT NULL DEFAULT now(),
    -- Khoa chinh composite cung la invariant: mot dich vu chi duoc gan mot lan cho mot nhan su trong tenant.
    CONSTRAINT pk_staff_service_assignments PRIMARY KEY (tenant_id, staff_id, service_id)
);

CREATE INDEX IF NOT EXISTS idx_staff_service_assignments_tenant_staff
    ON catalog.staff_service_assignments (tenant_id, staff_id);

COMMENT ON TABLE catalog.staff_work_schedules IS 'Luu lich lam viec theo thu trong tuan cua nhan su phong kham trong tenant.';
COMMENT ON COLUMN catalog.staff_work_schedules.tenant_id IS 'ID tenant so huu lich lam viec, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_work_schedules.staff_id IS 'ID nhan su so huu dong lich lam viec.';
COMMENT ON COLUMN catalog.staff_work_schedules.day_of_week IS 'Thu trong tuan theo quy uoc 1..7.';
COMMENT ON COLUMN catalog.staff_work_schedules.is_available IS 'Cho biet nhan su co lam viec trong ngay nay hay khong.';
COMMENT ON CONSTRAINT ux_staff_work_schedules_tenant_staff_day ON catalog.staff_work_schedules IS 'Moi nhan su chi co mot cau hinh lich cho moi thu trong tenant.';
COMMENT ON INDEX catalog.idx_staff_work_schedules_tenant_staff IS 'Tang toc load lich lam viec theo nhan su trong tenant.';

COMMENT ON TABLE catalog.staff_service_assignments IS 'Luu quan he dich vu duoc gan cho nhan su phong kham trong tenant.';
COMMENT ON COLUMN catalog.staff_service_assignments.tenant_id IS 'ID tenant so huu quan he gan dich vu, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_service_assignments.staff_id IS 'ID nhan su duoc gan dich vu.';
COMMENT ON COLUMN catalog.staff_service_assignments.service_id IS 'ID dich vu duoc gan cho nhan su.';
COMMENT ON CONSTRAINT pk_staff_service_assignments ON catalog.staff_service_assignments IS 'Mot dich vu chi duoc gan mot lan cho mot nhan su trong tenant.';
COMMENT ON INDEX catalog.idx_staff_service_assignments_tenant_staff IS 'Tang toc load dich vu duoc gan theo nhan su trong tenant.';
-- Addendum mirror cho migration 0003_add_tenant_domain_dns_ssl_state.sql.
-- Phuc vu local bootstrap DNS retry/SSL state; server runtime van apply migration file that.
ALTER TABLE platform.tenant_domains
  ADD COLUMN IF NOT EXISTS dns_status text NULL,
  ADD COLUMN IF NOT EXISTS dns_records jsonb NULL,
  ADD COLUMN IF NOT EXISTS last_checked_at_utc timestamptz NULL,
  ADD COLUMN IF NOT EXISTS retry_count integer NOT NULL DEFAULT 0,
  ADD COLUMN IF NOT EXISTS next_retry_at_utc timestamptz NULL,
  ADD COLUMN IF NOT EXISTS ssl_status text NULL,
  ADD COLUMN IF NOT EXISTS ssl_issuer text NULL,
  ADD COLUMN IF NOT EXISTS expires_at_utc timestamptz NULL,
  ADD COLUMN IF NOT EXISTS status_message text NULL;

UPDATE platform.tenant_domains
SET
  dns_status = COALESCE(
    dns_status,
    CASE
      WHEN status = 'Active' THEN 'verified'
      WHEN status = 'Suspended' THEN 'failed'
      ELSE 'pending'
    END),
  ssl_status = COALESCE(
    ssl_status,
    CASE
      WHEN status = 'Active' THEN 'issued'
      WHEN status = 'Suspended' THEN 'failed'
      ELSE 'pending'
    END),
  last_checked_at_utc = COALESCE(last_checked_at_utc, verified_at_utc, created_at_utc),
  status_message = COALESCE(
    status_message,
    CASE
      WHEN status = 'Active' THEN 'Domain DNS verified and SSL state is available.'
      ELSE 'Domain is waiting for DNS propagation and SSL provisioning.'
    END),
  dns_records = COALESCE(dns_records, jsonb_build_array(jsonb_build_object(
    'recordType', 'CNAME',
    'host', domain_name,
    'expectedValue', 'cname.clinicos.local',
    'actualValue', null,
    'status', CASE WHEN status = 'Active' THEN 'verified' ELSE 'pending' END,
    'message', 'CNAME should point to the Clinic SaaS gateway.'
  )));

ALTER TABLE platform.tenant_domains
  ALTER COLUMN dns_status SET NOT NULL,
  ALTER COLUMN ssl_status SET NOT NULL;

DO $$
BEGIN
  IF NOT EXISTS (
    SELECT 1
    FROM pg_constraint
    WHERE conname = 'ck_tenant_domains_dns_status'
      AND conrelid = 'platform.tenant_domains'::regclass
  ) THEN
    ALTER TABLE platform.tenant_domains
      ADD CONSTRAINT ck_tenant_domains_dns_status
        CHECK (dns_status IN ('pending', 'propagating', 'failed', 'verified'));
  END IF;

  IF NOT EXISTS (
    SELECT 1
    FROM pg_constraint
    WHERE conname = 'ck_tenant_domains_ssl_status'
      AND conrelid = 'platform.tenant_domains'::regclass
  ) THEN
    ALTER TABLE platform.tenant_domains
      ADD CONSTRAINT ck_tenant_domains_ssl_status
        CHECK (ssl_status IN ('none', 'pending', 'issued', 'failed'));
  END IF;

  IF NOT EXISTS (
    SELECT 1
    FROM pg_constraint
    WHERE conname = 'ck_tenant_domains_retry_count'
      AND conrelid = 'platform.tenant_domains'::regclass
  ) THEN
    ALTER TABLE platform.tenant_domains
      ADD CONSTRAINT ck_tenant_domains_retry_count
        CHECK (retry_count >= 0);
  END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_tenant_domains_tenant_dns_status
  ON platform.tenant_domains (tenant_id, dns_status);

CREATE INDEX IF NOT EXISTS ix_tenant_domains_tenant_ssl_status
  ON platform.tenant_domains (tenant_id, ssl_status);

COMMENT ON COLUMN platform.tenant_domains.dns_status IS 'Trang thai DNS retry hien tai cua domain: pending, propagating, failed hoac verified.';
COMMENT ON COLUMN platform.tenant_domains.dns_records IS 'Danh sach CNAME/TXT dang JSONB de FE hien thi diagnostic DNS.';
COMMENT ON COLUMN platform.tenant_domains.last_checked_at_utc IS 'Thoi diem he thong kiem tra DNS gan nhat theo UTC.';
COMMENT ON COLUMN platform.tenant_domains.retry_count IS 'So lan owner yeu cau retry DNS cho domain.';
COMMENT ON COLUMN platform.tenant_domains.next_retry_at_utc IS 'Thoi diem du kien co the retry/poll DNS tiep theo.';
COMMENT ON COLUMN platform.tenant_domains.ssl_status IS 'Trang thai SSL cua domain: none, pending, issued hoac failed.';
COMMENT ON COLUMN platform.tenant_domains.ssl_issuer IS 'Issuer cua certificate neu SSL da duoc cap.';
COMMENT ON COLUMN platform.tenant_domains.expires_at_utc IS 'Thoi diem certificate SSL het han theo UTC neu co.';
COMMENT ON COLUMN platform.tenant_domains.status_message IS 'Thong diep ngan an toan cho FE hien thi trang thai DNS/SSL.';
COMMENT ON CONSTRAINT ck_tenant_domains_dns_status ON platform.tenant_domains IS 'Gioi han trang thai DNS ma Domain DNS/SSL API tra cho FE.';
COMMENT ON CONSTRAINT ck_tenant_domains_ssl_status ON platform.tenant_domains IS 'Gioi han trang thai SSL ma Domain DNS/SSL API tra cho FE.';
COMMENT ON CONSTRAINT ck_tenant_domains_retry_count ON platform.tenant_domains IS 'Dam bao retry_count khong am.';
COMMENT ON INDEX platform.ix_tenant_domains_tenant_dns_status IS 'Tang toc truy van domain theo tenant va trang thai DNS.';
COMMENT ON INDEX platform.ix_tenant_domains_tenant_ssl_status IS 'Tang toc truy van domain theo tenant va trang thai SSL.';

-- Addendum mirror cho migration 0005_add_ssl_certificate_reference_metadata.sql.
-- Chi luu opaque reference va metadata an toan; certificate body/key material nam ngoai PostgreSQL.
ALTER TABLE platform.tenant_domains
  ADD COLUMN IF NOT EXISTS ssl_certificate_ref text NULL,
  ADD COLUMN IF NOT EXISTS ssl_fingerprint_sha256 text NULL,
  ADD COLUMN IF NOT EXISTS ssl_not_before_utc timestamptz NULL,
  ADD COLUMN IF NOT EXISTS ssl_renewal_due_at_utc timestamptz NULL;

CREATE INDEX IF NOT EXISTS ix_tenant_domains_ssl_renewal_due
  ON platform.tenant_domains (ssl_status, ssl_renewal_due_at_utc)
  WHERE ssl_renewal_due_at_utc IS NOT NULL;

COMMENT ON COLUMN platform.tenant_domains.ssl_certificate_ref IS 'Opaque reference toi certificate store runtime ben ngoai PostgreSQL; khong chua certificate body/key material.';
COMMENT ON COLUMN platform.tenant_domains.ssl_fingerprint_sha256 IS 'Fingerprint SHA-256 an toan cua certificate de audit hoac edge verify.';
COMMENT ON COLUMN platform.tenant_domains.ssl_not_before_utc IS 'Thoi diem certificate SSL bat dau hop le theo UTC neu da cap.';
COMMENT ON COLUMN platform.tenant_domains.ssl_renewal_due_at_utc IS 'Thoi diem nen renew certificate SSL truoc khi het han.';
COMMENT ON INDEX platform.ix_tenant_domains_ssl_renewal_due IS 'Tang toc tim domain SSL da den han renew bang metadata an toan.';

-- Addendum mirror cho migration 0004_create_ssl_issuance_jobs.sql.
-- Tao durable queue metadata cho SSL issuance jobs; khong luu certificate/private key/provider secret.
CREATE TABLE IF NOT EXISTS platform.ssl_issuance_jobs (
  -- Dinh danh job noi bo cua Tenant Service.
  id uuid not null,

  -- Tenant so huu domain can cap SSL.
  tenant_id uuid not null,

  -- Domain dang cho worker cap SSL.
  domain_id uuid not null,

  -- Trang thai durable queue: queued, processing, completed hoac dead_letter.
  status text not null,

  -- So lan worker da thu xu ly job.
  attempt integer not null default 1,

  -- Ma loi an toan gan nhat neu job fail/dead-letter.
  last_error_code text null,

  -- Thoi diem job san sang duoc claim.
  available_at_utc timestamptz not null,

  -- Thoi diem job duoc tao.
  created_at_utc timestamptz not null,

  -- Thoi diem job cap nhat gan nhat.
  updated_at_utc timestamptz not null,

  -- Thoi diem job ket thuc thanh cong hoac dead-letter.
  completed_at_utc timestamptz null,

  CONSTRAINT pk_ssl_issuance_jobs PRIMARY KEY (id),
  CONSTRAINT fk_ssl_issuance_jobs_tenant_id
    FOREIGN KEY (tenant_id)
    REFERENCES platform.tenants (id)
    ON DELETE CASCADE,
  CONSTRAINT fk_ssl_issuance_jobs_domain_id
    FOREIGN KEY (domain_id)
    REFERENCES platform.tenant_domains (id)
    ON DELETE CASCADE,
  CONSTRAINT ck_ssl_issuance_jobs_status
    CHECK (status IN ('queued', 'processing', 'completed', 'dead_letter')),
  CONSTRAINT ck_ssl_issuance_jobs_attempt
    CHECK (attempt >= 1)
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_ssl_issuance_jobs_active_domain
  ON platform.ssl_issuance_jobs (tenant_id, domain_id)
  WHERE status IN ('queued', 'processing');

CREATE INDEX IF NOT EXISTS ix_ssl_issuance_jobs_status_available
  ON platform.ssl_issuance_jobs (status, available_at_utc, created_at_utc);

-- Query path recovery: tim job processing da qua lease de retry hoac dead-letter an toan.
CREATE INDEX IF NOT EXISTS ix_ssl_issuance_jobs_processing_updated
  ON platform.ssl_issuance_jobs (status, updated_at_utc, attempt)
  WHERE status = 'processing';

CREATE INDEX IF NOT EXISTS ix_ssl_issuance_jobs_tenant_domain
  ON platform.ssl_issuance_jobs (tenant_id, domain_id, created_at_utc DESC);

COMMENT ON TABLE platform.ssl_issuance_jobs IS 'Luu durable queue metadata cho SSL issuance jobs cua Tenant Service.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.id IS 'Dinh danh job noi bo cua durable queue.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.tenant_id IS 'Tenant so huu domain can cap SSL.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.domain_id IS 'Domain dang cho worker cap SSL.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.status IS 'Trang thai durable queue: queued, processing, completed hoac dead_letter.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.attempt IS 'So lan worker da thu xu ly job.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.last_error_code IS 'Ma loi an toan gan nhat; khong chua secret/provider payload.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.available_at_utc IS 'Thoi diem job san sang duoc worker claim.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.created_at_utc IS 'Thoi diem tao job theo UTC.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.updated_at_utc IS 'Thoi diem cap nhat job gan nhat theo UTC.';
COMMENT ON COLUMN platform.ssl_issuance_jobs.completed_at_utc IS 'Thoi diem job completed hoac dead-letter theo UTC.';
COMMENT ON CONSTRAINT pk_ssl_issuance_jobs ON platform.ssl_issuance_jobs IS 'Khoa chinh cua durable SSL issuance queue.';
COMMENT ON CONSTRAINT fk_ssl_issuance_jobs_tenant_id ON platform.ssl_issuance_jobs IS 'Dam bao job thuoc tenant ton tai trong platform.tenants.';
COMMENT ON CONSTRAINT fk_ssl_issuance_jobs_domain_id ON platform.ssl_issuance_jobs IS 'Dam bao job thuoc domain ton tai trong platform.tenant_domains.';
COMMENT ON CONSTRAINT ck_ssl_issuance_jobs_status ON platform.ssl_issuance_jobs IS 'Gioi han trang thai durable queue SSL issuance.';
COMMENT ON CONSTRAINT ck_ssl_issuance_jobs_attempt ON platform.ssl_issuance_jobs IS 'Dam bao attempt cua worker khong nho hon 1.';
COMMENT ON INDEX platform.ux_ssl_issuance_jobs_active_domain IS 'Ngan cap SSL trung lap khi tenant/domain dang queued hoac processing.';
COMMENT ON INDEX platform.ix_ssl_issuance_jobs_status_available IS 'Tang toc worker claim job queued da den han.';
COMMENT ON INDEX platform.ix_ssl_issuance_jobs_processing_updated IS 'Tang toc recovery job SSL dang processing qua lease.';
COMMENT ON INDEX platform.ix_ssl_issuance_jobs_tenant_domain IS 'Tang toc audit job SSL theo tenant/domain.';

-- Addendum mirror cho migration 0007_create_platform_audit_logs_and_settings.sql.
-- Tạo bảng nhật ký kiểm toán platform (platform_audit_logs) và cấu hình vận hành nền tảng (platform_settings).
CREATE SCHEMA IF NOT EXISTS platform;

-- Bảng lưu nhật ký kiểm toán cấp platform và cross-tenant cho Owner Super Admin.
CREATE TABLE IF NOT EXISTS platform.platform_audit_logs (
    -- Định danh duy nhất của bản ghi nhật ký kiểm toán.
    id uuid NOT NULL,

    -- Thời điểm phát sinh sự kiện nghiệp vụ theo chuẩn UTC.
    occurred_at_utc timestamptz NOT NULL,

    -- Mã hành động chuẩn hóa dùng để lọc và nhóm sự kiện.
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

CREATE INDEX IF NOT EXISTS idx_platform_audit_logs_occurred_at
    ON platform.platform_audit_logs (occurred_at_utc DESC);

CREATE INDEX IF NOT EXISTS idx_platform_audit_logs_severity_action_occurred_at
    ON platform.platform_audit_logs (severity, action, occurred_at_utc DESC);

CREATE INDEX IF NOT EXISTS idx_platform_audit_logs_tenant_id_occurred_at
    ON platform.platform_audit_logs (tenant_id, occurred_at_utc DESC);

-- Bảng singleton lưu cấu hình vận hành nền tảng cho Owner Super Admin (chỉ có 1 dòng 'default').
CREATE TABLE IF NOT EXISTS platform.platform_settings (
    -- Khóa singleton định danh cấu hình nền tảng, luôn là 'default'.
    settings_key text NOT NULL,

    -- Hậu tố subdomain mặc định khi cấp phát phòng khám mới.
    default_subdomain_suffix text NOT NULL,

    -- Hostname đích dùng cho bản ghi CNAME của custom domain phòng khám.
    cname_target text NOT NULL,

    -- Tiền tố bản ghi DNS TXT dùng xác minh quyền sở hữu domain.
    txt_verify_prefix text NOT NULL,

    -- Bật/tắt cấp phát chứng chỉ SSL tự động cho domain đã xác minh.
    auto_ssl_enabled boolean NOT NULL DEFAULT true,

    -- Số ngày lưu trữ nhật ký vận hành tuyến tính (30..365).
    linear_audit_days integer NOT NULL,

    -- Số năm lưu trữ hồ sơ kiểm toán dài hạn theo chuẩn HIPAA (6..10).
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

    CONSTRAINT pk_platform_settings PRIMARY KEY (settings_key),
    CONSTRAINT ck_platform_settings_singleton
        CHECK (settings_key = 'default'),
    CONSTRAINT ck_platform_settings_linear_audit_days
        CHECK (linear_audit_days BETWEEN 30 AND 365),
    CONSTRAINT ck_platform_settings_hipaa_archive_years
        CHECK (hipaa_archive_years BETWEEN 6 AND 10)
);

-- Seed dòng cấu hình nền tảng mặc định (provider-free, không secret).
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
