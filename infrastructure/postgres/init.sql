-- =============================================================================
-- File này là MIRROR (sao y) toàn bộ SQL migrations của 9 PostgreSQL services
-- (tenant, identity, template, catalog, booking, customer, billing, notification, report)
-- theo đúng thứ tự phụ thuộc, bao gồm các bảng Wave 2 (tenant/0008, customer/0010, billing/0006).
-- Mục đích: docker-compose dev mount file này vào /docker-entrypoint-initdb.d/
--          để postgres container init lần đầu có đủ toàn bộ schema/tables/indexes.
-- Quy ước: chỉ dùng IF NOT EXISTS / ADD COLUMN IF NOT EXISTS / ON CONFLICT DO NOTHING.
-- =============================================================================

CREATE SCHEMA IF NOT EXISTS tenant;

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0001_create_tenant_mvp.sql
-- -----------------------------------------------------------------------------
-- Tạo schema Tenant MVP cho Owner Super Admin quản lý tenant/phòng khám.
-- Migration này tạo tenant root, hồ sơ phòng khám, domain/subdomain và module enablement ban đầu.

CREATE SCHEMA IF NOT EXISTS platform;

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

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0002_add_owner_plan_module_persistence.sql
-- -----------------------------------------------------------------------------
-- Tạo persistence thật cho Owner Plan & Module Catalog trong Tenant Service.
-- Rollback thủ công nếu cần: chỉ drop các bảng 0002 theo thứ tự phụ thuộc sau khi đã backup dữ liệu audit.

CREATE SCHEMA IF NOT EXISTS platform;

-- Bảng catalog plan do Owner Super Admin quản lý ở phạm vi platform.
CREATE TABLE IF NOT EXISTS platform.plans (
  -- Mã plan ổn định được FE và backend dùng trong contract.
  plan_code text PRIMARY KEY,

  -- Tên plan hiển thị cho Owner Admin.
  name text NOT NULL,

  -- Mô tả ngắn giúp Owner Admin so sánh plan.
  description text NULL,

  -- Giá MRR hiện tại của plan theo currency_code.
  price_monthly numeric(12,2) NOT NULL,

  -- Mã tiền tệ ISO dùng cho giá MRR.
  currency_code text NOT NULL DEFAULT 'USD',

  -- Tone UI hiện tại để giữ contract FE.
  tone text NULL,

  -- Cho biết plan được đánh dấu phổ biến trên UI.
  is_popular boolean NOT NULL DEFAULT false,

  -- Thứ tự hiển thị plan trong catalog.
  display_order integer NOT NULL,

  -- Cho biết plan còn được chọn trong bulk-change hay không.
  is_active boolean NOT NULL DEFAULT true,

  -- Thời điểm tạo plan catalog theo UTC.
  created_at_utc timestamptz NOT NULL,

  -- Thời điểm cập nhật plan catalog theo UTC.
  updated_at_utc timestamptz NOT NULL,

  -- Giá plan không được âm.
  CONSTRAINT ck_plans_price_monthly_non_negative CHECK (price_monthly >= 0),

  -- Currency code không được rỗng.
  CONSTRAINT ck_plans_currency_code_not_empty CHECK (length(trim(currency_code)) > 0)
);

-- Tăng tốc list plan active theo thứ tự hiển thị.
CREATE INDEX IF NOT EXISTS ix_plans_is_active_display_order
  ON platform.plans (is_active, display_order);

-- Bảng module catalog cấp platform, không phải trạng thái bật/tắt riêng của tenant.
CREATE TABLE IF NOT EXISTS platform.modules (
  -- Mã module ổn định dùng trong entitlement matrix.
  module_code text PRIMARY KEY,

  -- Tên module hiển thị cho Owner Admin.
  name text NOT NULL,

  -- Nhóm module trong catalog.
  category text NOT NULL,

  -- Mô tả module nếu cần hiển thị sau này.
  description text NULL,

  -- Thứ tự hiển thị module trong matrix.
  display_order integer NOT NULL,

  -- Cho biết module còn active trong catalog hay không.
  is_active boolean NOT NULL DEFAULT true,

  -- Thời điểm tạo module catalog theo UTC.
  created_at_utc timestamptz NOT NULL,

  -- Thời điểm cập nhật module catalog theo UTC.
  updated_at_utc timestamptz NOT NULL
);

-- Tăng tốc nhóm module theo category và thứ tự hiển thị.
CREATE INDEX IF NOT EXISTS ix_modules_category_display_order
  ON platform.modules (category, display_order);

-- Tăng tốc list module active theo thứ tự hiển thị.
CREATE INDEX IF NOT EXISTS ix_modules_is_active_display_order
  ON platform.modules (is_active, display_order);

-- Bảng entitlement mô tả mỗi plan được dùng module nào và giới hạn ra sao.
CREATE TABLE IF NOT EXISTS platform.plan_module_entitlements (
  -- Plan sở hữu entitlement.
  plan_code text NOT NULL REFERENCES platform.plans (plan_code),

  -- Module được cấu hình trong plan.
  module_code text NOT NULL REFERENCES platform.modules (module_code),

  -- Cho biết module được bật trong plan hay không.
  is_enabled boolean NOT NULL,

  -- Giá trị giới hạn kỹ thuật nếu entitlement là quota.
  limit_value text NULL,

  -- Chuỗi hiển thị giữ nguyên contract FE, ví dụ unlimited hoặc 100/month.
  display_value text NULL,

  -- Thời điểm tạo entitlement theo UTC.
  created_at_utc timestamptz NOT NULL,

  -- Thời điểm cập nhật entitlement theo UTC.
  updated_at_utc timestamptz NOT NULL,

  -- Mỗi plan chỉ có một entitlement cho mỗi module.
  CONSTRAINT pk_plan_module_entitlements PRIMARY KEY (plan_code, module_code)
);

-- Tăng tốc query matrix theo plan.
CREATE INDEX IF NOT EXISTS ix_plan_module_entitlements_plan_code
  ON platform.plan_module_entitlements (plan_code);

-- Tăng tốc query module nào xuất hiện trong các plan.
CREATE INDEX IF NOT EXISTS ix_plan_module_entitlements_module_code
  ON platform.plan_module_entitlements (module_code);

-- Bảng assignment plan hiện tại của tenant, phục vụ Owner Super Admin bulk-change.
CREATE TABLE IF NOT EXISTS platform.tenant_plan_assignments (
  -- Định danh assignment, wave này backfill bằng tenant_id để idempotent.
  id uuid PRIMARY KEY,

  -- Tenant sở hữu assignment plan.
  tenant_id uuid NOT NULL REFERENCES platform.tenants (id) ON DELETE CASCADE,

  -- Plan hiện tại đang áp dụng cho tenant.
  current_plan_code text NOT NULL REFERENCES platform.plans (plan_code),

  -- Plan mục tiêu gần nhất nếu có thao tác đổi plan.
  target_plan_code text NULL REFERENCES platform.plans (plan_code),

  -- Cách áp dụng thay đổi; wave này chỉ hỗ trợ next_renewal.
  effective_at text NOT NULL DEFAULT 'next_renewal',

  -- Ngày gia hạn kế tiếp nếu Billing phase sau cung cấp.
  next_renewal_date date NULL,

  -- MRR hiện tại của tenant tại thời điểm assignment được lưu.
  current_mrr numeric(12,2) NOT NULL,

  -- Mã tiền tệ của current_mrr.
  currency_code text NOT NULL DEFAULT 'USD',

  -- Trạng thái assignment hiện tại.
  status text NOT NULL DEFAULT 'active',

  -- Lý do audit gần nhất do Owner Super Admin nhập.
  audit_reason text NULL,

  -- Actor/user id gần nhất nếu auth provider cung cấp.
  assigned_by_user_id text NULL,

  -- Thời điểm assignment được tạo hoặc đổi gần nhất theo UTC.
  assigned_at_utc timestamptz NOT NULL,

  -- Thời điểm assignment được cập nhật gần nhất theo UTC.
  updated_at_utc timestamptz NOT NULL,

  -- Version lạc quan để phase sau kiểm soát conflict nếu cần.
  version integer NOT NULL DEFAULT 1,

  -- Mỗi tenant chỉ có một assignment plan hiện tại.
  CONSTRAINT ux_tenant_plan_assignments_tenant_id UNIQUE (tenant_id),

  -- Wave này chỉ hỗ trợ đổi ở kỳ gia hạn kế tiếp.
  CONSTRAINT ck_tenant_plan_assignments_effective_at CHECK (effective_at IN ('next_renewal')),

  -- Trạng thái assignment được giới hạn để tránh giá trị mơ hồ.
  CONSTRAINT ck_tenant_plan_assignments_status CHECK (status IN ('active', 'scheduled', 'archived')),

  -- MRR không được âm.
  CONSTRAINT ck_tenant_plan_assignments_current_mrr_non_negative CHECK (current_mrr >= 0)
);

-- Tăng tốc lọc tenant theo plan hiện tại.
CREATE INDEX IF NOT EXISTS ix_tenant_plan_assignments_current_plan_code
  ON platform.tenant_plan_assignments (current_plan_code);

-- Tăng tốc lọc tenant theo plan mục tiêu.
CREATE INDEX IF NOT EXISTS ix_tenant_plan_assignments_target_plan_code
  ON platform.tenant_plan_assignments (target_plan_code);

-- Tăng tốc query batch theo trạng thái và ngày gia hạn.
CREATE INDEX IF NOT EXISTS ix_tenant_plan_assignments_status_next_renewal_date
  ON platform.tenant_plan_assignments (status, next_renewal_date);

-- Bảng audit tối thiểu cho mọi bulk-change owner-plan.
CREATE TABLE IF NOT EXISTS platform.tenant_plan_assignment_changes (
  -- Định danh audit row.
  id uuid PRIMARY KEY,

  -- Định danh một lần bulk operation để gom các tenant thay đổi cùng request.
  bulk_operation_id uuid NULL,

  -- Tenant được đổi plan.
  tenant_id uuid NOT NULL REFERENCES platform.tenants (id) ON DELETE CASCADE,

  -- Plan trước khi đổi.
  from_plan_code text NOT NULL,

  -- Plan sau khi đổi.
  to_plan_code text NOT NULL,

  -- Cách áp dụng thay đổi; wave này chỉ hỗ trợ next_renewal.
  effective_at text NOT NULL,

  -- Lý do audit bắt buộc do Owner Super Admin nhập.
  audit_reason text NOT NULL,

  -- Actor/user id nếu auth provider cung cấp.
  actor_user_id text NULL,

  -- Thời điểm tạo audit row theo UTC.
  created_at_utc timestamptz NOT NULL
);

-- Tăng tốc xem lịch sử đổi plan của một tenant.
CREATE INDEX IF NOT EXISTS ix_tenant_plan_assignment_changes_tenant_id_created_at
  ON platform.tenant_plan_assignment_changes (tenant_id, created_at_utc DESC);

-- Tăng tốc truy vấn audit rows theo bulk operation.
CREATE INDEX IF NOT EXISTS ix_tenant_plan_assignment_changes_bulk_operation_id
  ON platform.tenant_plan_assignment_changes (bulk_operation_id);

INSERT INTO platform.plans (
  plan_code,
  name,
  description,
  price_monthly,
  currency_code,
  tone,
  is_popular,
  display_order,
  is_active,
  created_at_utc,
  updated_at_utc)
VALUES
  ('starter', 'Starter', 'Cho phong kham nho, toi da 2 bac si', 49, 'USD', 'info', false, 10, true, now(), now()),
  ('growth', 'Growth', 'Pho bien nhat cho phong kham 3-10 bac si', 129, 'USD', 'neutral', true, 20, true, now(), now()),
  ('premium', 'Premium', 'Phong kham lon, da chi nhanh va van hanh nang cao', 299, 'USD', 'warning', false, 30, true, now(), now())
ON CONFLICT (plan_code) DO UPDATE
SET
  name = EXCLUDED.name,
  description = EXCLUDED.description,
  price_monthly = EXCLUDED.price_monthly,
  currency_code = EXCLUDED.currency_code,
  tone = EXCLUDED.tone,
  is_popular = EXCLUDED.is_popular,
  display_order = EXCLUDED.display_order,
  is_active = EXCLUDED.is_active,
  updated_at_utc = now();

INSERT INTO platform.modules (
  module_code,
  name,
  category,
  description,
  display_order,
  is_active,
  created_at_utc,
  updated_at_utc)
VALUES
  ('public-website', 'Public Website', 'Website', NULL, 10, true, now(), now()),
  ('booking-online', 'Booking Online', 'Booking', NULL, 20, true, now(), now()),
  ('doctor-schedule', 'Doctor Schedule', 'Clinic Ops', NULL, 30, true, now(), now()),
  ('patient-records', 'Patient Records', 'Customer', NULL, 40, true, now(), now()),
  ('apso-eprescribe', 'APSO E-prescribe', 'Records', NULL, 50, true, now(), now()),
  ('custom-domain', 'Custom domain', 'Domain', NULL, 60, true, now(), now()),
  ('ssl-auto-renew', 'SSL auto-renew', 'Domain', NULL, 70, true, now(), now()),
  ('telehealth', 'Telehealth', 'Care', NULL, 80, true, now(), now()),
  ('reports-analytics', 'Reports analytics', 'Analytics', NULL, 90, true, now(), now()),
  ('multi-branch', 'Multi-branch', 'Operations', NULL, 100, true, now(), now()),
  ('api-access', 'API access', 'Platform', NULL, 110, true, now(), now()),
  ('priority-support', 'Priority support', 'Support', NULL, 120, true, now(), now())
ON CONFLICT (module_code) DO UPDATE
SET
  name = EXCLUDED.name,
  category = EXCLUDED.category,
  description = EXCLUDED.description,
  display_order = EXCLUDED.display_order,
  is_active = EXCLUDED.is_active,
  updated_at_utc = now();

INSERT INTO platform.plan_module_entitlements (
  plan_code,
  module_code,
  is_enabled,
  limit_value,
  display_value,
  created_at_utc,
  updated_at_utc)
VALUES
  ('starter', 'public-website', true, NULL, 'limit-3-pages', now(), now()),
  ('growth', 'public-website', true, NULL, 'unlimited', now(), now()),
  ('premium', 'public-website', true, NULL, 'unlimited', now(), now()),
  ('starter', 'booking-online', true, NULL, '100/month', now(), now()),
  ('growth', 'booking-online', true, NULL, '1000/month', now(), now()),
  ('premium', 'booking-online', true, NULL, 'unlimited', now(), now()),
  ('starter', 'doctor-schedule', true, NULL, NULL, now(), now()),
  ('growth', 'doctor-schedule', true, NULL, NULL, now(), now()),
  ('premium', 'doctor-schedule', true, NULL, NULL, now(), now()),
  ('starter', 'patient-records', false, NULL, NULL, now(), now()),
  ('growth', 'patient-records', true, NULL, NULL, now(), now()),
  ('premium', 'patient-records', true, NULL, NULL, now(), now()),
  ('starter', 'apso-eprescribe', false, NULL, NULL, now(), now()),
  ('growth', 'apso-eprescribe', false, NULL, NULL, now(), now()),
  ('premium', 'apso-eprescribe', true, NULL, NULL, now(), now()),
  ('starter', 'custom-domain', false, NULL, NULL, now(), now()),
  ('growth', 'custom-domain', true, NULL, NULL, now(), now()),
  ('premium', 'custom-domain', true, NULL, NULL, now(), now()),
  ('starter', 'ssl-auto-renew', true, NULL, NULL, now(), now()),
  ('growth', 'ssl-auto-renew', true, NULL, NULL, now(), now()),
  ('premium', 'ssl-auto-renew', true, NULL, NULL, now(), now()),
  ('starter', 'telehealth', false, NULL, NULL, now(), now()),
  ('growth', 'telehealth', true, NULL, 'limit-50/m', now(), now()),
  ('premium', 'telehealth', true, NULL, 'unlimited', now(), now()),
  ('starter', 'reports-analytics', true, NULL, 'basic', now(), now()),
  ('growth', 'reports-analytics', true, NULL, 'advanced', now(), now()),
  ('premium', 'reports-analytics', true, NULL, 'advanced + export', now(), now()),
  ('starter', 'multi-branch', false, NULL, NULL, now(), now()),
  ('growth', 'multi-branch', false, NULL, NULL, now(), now()),
  ('premium', 'multi-branch', true, NULL, NULL, now(), now()),
  ('starter', 'api-access', false, NULL, NULL, now(), now()),
  ('growth', 'api-access', false, NULL, NULL, now(), now()),
  ('premium', 'api-access', true, NULL, NULL, now(), now()),
  ('starter', 'priority-support', false, NULL, NULL, now(), now()),
  ('growth', 'priority-support', true, NULL, 'email', now(), now()),
  ('premium', 'priority-support', true, NULL, 'phone+email 24/7', now(), now())
ON CONFLICT (plan_code, module_code) DO UPDATE
SET
  is_enabled = EXCLUDED.is_enabled,
  limit_value = EXCLUDED.limit_value,
  display_value = EXCLUDED.display_value,
  updated_at_utc = now();

INSERT INTO platform.tenant_plan_assignments (
  id,
  tenant_id,
  current_plan_code,
  target_plan_code,
  effective_at,
  next_renewal_date,
  current_mrr,
  currency_code,
  status,
  audit_reason,
  assigned_by_user_id,
  assigned_at_utc,
  updated_at_utc,
  version)
SELECT
  t.id,
  t.id,
  CASE WHEN p.plan_code IS NULL THEN 'starter' ELSE t.plan_code END,
  CASE WHEN p.plan_code IS NULL THEN 'starter' ELSE t.plan_code END,
  'next_renewal',
  (current_date + interval '30 days')::date,
  coalesce(p.price_monthly, 49),
  coalesce(p.currency_code, 'USD'),
  'active',
  'Initial backfill from platform.tenants plan snapshot.',
  NULL,
  coalesce(t.created_at_utc, now()),
  now(),
  1
FROM platform.tenants t
LEFT JOIN platform.plans p ON p.plan_code = t.plan_code
ON CONFLICT (tenant_id) DO UPDATE
SET
  current_plan_code = EXCLUDED.current_plan_code,
  target_plan_code = EXCLUDED.target_plan_code,
  current_mrr = EXCLUDED.current_mrr,
  currency_code = EXCLUDED.currency_code,
  updated_at_utc = now();

COMMENT ON TABLE platform.plans IS 'Lưu catalog plan của nền tảng cho Owner Super Admin.';
COMMENT ON COLUMN platform.plans.plan_code IS 'Mã plan ổn định dùng trong API và bulk-change.';
COMMENT ON COLUMN platform.plans.name IS 'Tên plan hiển thị cho Owner Admin.';
COMMENT ON COLUMN platform.plans.description IS 'Mô tả ngắn của plan.';
COMMENT ON COLUMN platform.plans.price_monthly IS 'Giá MRR hiện tại của plan.';
COMMENT ON COLUMN platform.plans.currency_code IS 'Mã tiền tệ của giá plan.';
COMMENT ON COLUMN platform.plans.tone IS 'Tone UI để giữ contract với frontend hiện tại.';
COMMENT ON COLUMN platform.plans.is_popular IS 'Cho biết plan được đánh dấu phổ biến.';
COMMENT ON COLUMN platform.plans.display_order IS 'Thứ tự hiển thị plan trong catalog.';
COMMENT ON COLUMN platform.plans.is_active IS 'Cho biết plan còn được chọn trong bulk-change hay không.';
COMMENT ON CONSTRAINT ck_plans_price_monthly_non_negative ON platform.plans IS 'Đảm bảo giá plan không âm.';
COMMENT ON CONSTRAINT ck_plans_currency_code_not_empty ON platform.plans IS 'Đảm bảo currency code không rỗng.';
COMMENT ON INDEX platform.ix_plans_is_active_display_order IS 'Tăng tốc list plan active theo thứ tự hiển thị.';

COMMENT ON TABLE platform.modules IS 'Lưu module catalog cấp platform cho entitlement matrix.';
COMMENT ON COLUMN platform.modules.module_code IS 'Mã module ổn định dùng trong API và entitlement.';
COMMENT ON COLUMN platform.modules.name IS 'Tên module hiển thị cho Owner Admin.';
COMMENT ON COLUMN platform.modules.category IS 'Nhóm module trong catalog.';
COMMENT ON COLUMN platform.modules.display_order IS 'Thứ tự hiển thị module trong matrix.';
COMMENT ON COLUMN platform.modules.is_active IS 'Cho biết module còn active trong catalog hay không.';
COMMENT ON INDEX platform.ix_modules_category_display_order IS 'Tăng tốc nhóm module theo category.';
COMMENT ON INDEX platform.ix_modules_is_active_display_order IS 'Tăng tốc list module active theo thứ tự hiển thị.';

COMMENT ON TABLE platform.plan_module_entitlements IS 'Lưu quyền sử dụng module theo từng plan.';
COMMENT ON COLUMN platform.plan_module_entitlements.plan_code IS 'Plan sở hữu entitlement.';
COMMENT ON COLUMN platform.plan_module_entitlements.module_code IS 'Module được cấu hình trong plan.';
COMMENT ON COLUMN platform.plan_module_entitlements.is_enabled IS 'Cho biết module được bật trong plan hay không.';
COMMENT ON COLUMN platform.plan_module_entitlements.limit_value IS 'Giá trị quota kỹ thuật nếu có.';
COMMENT ON COLUMN platform.plan_module_entitlements.display_value IS 'Chuỗi hiển thị giữ contract FE.';
COMMENT ON CONSTRAINT pk_plan_module_entitlements ON platform.plan_module_entitlements IS 'Mỗi plan chỉ có một entitlement cho mỗi module.';
COMMENT ON INDEX platform.ix_plan_module_entitlements_plan_code IS 'Tăng tốc query entitlement theo plan.';
COMMENT ON INDEX platform.ix_plan_module_entitlements_module_code IS 'Tăng tốc query entitlement theo module.';

COMMENT ON TABLE platform.tenant_plan_assignments IS 'Lưu plan assignment hiện tại của mỗi tenant.';
COMMENT ON COLUMN platform.tenant_plan_assignments.id IS 'Định danh assignment plan.';
COMMENT ON COLUMN platform.tenant_plan_assignments.tenant_id IS 'Tenant sở hữu assignment plan.';
COMMENT ON COLUMN platform.tenant_plan_assignments.current_plan_code IS 'Plan hiện tại đang áp dụng cho tenant.';
COMMENT ON COLUMN platform.tenant_plan_assignments.target_plan_code IS 'Plan mục tiêu gần nhất nếu có thao tác đổi plan.';
COMMENT ON COLUMN platform.tenant_plan_assignments.effective_at IS 'Cách áp dụng thay đổi plan.';
COMMENT ON COLUMN platform.tenant_plan_assignments.next_renewal_date IS 'Ngày gia hạn kế tiếp nếu có.';
COMMENT ON COLUMN platform.tenant_plan_assignments.current_mrr IS 'MRR hiện tại của tenant.';
COMMENT ON COLUMN platform.tenant_plan_assignments.audit_reason IS 'Lý do audit gần nhất do Owner Super Admin nhập.';
COMMENT ON CONSTRAINT ux_tenant_plan_assignments_tenant_id ON platform.tenant_plan_assignments IS 'Mỗi tenant chỉ có một assignment plan hiện tại.';
COMMENT ON CONSTRAINT ck_tenant_plan_assignments_effective_at ON platform.tenant_plan_assignments IS 'Wave này chỉ hỗ trợ next_renewal.';
COMMENT ON CONSTRAINT ck_tenant_plan_assignments_status ON platform.tenant_plan_assignments IS 'Giới hạn trạng thái assignment.';
COMMENT ON CONSTRAINT ck_tenant_plan_assignments_current_mrr_non_negative ON platform.tenant_plan_assignments IS 'Đảm bảo MRR không âm.';
COMMENT ON INDEX platform.ix_tenant_plan_assignments_current_plan_code IS 'Tăng tốc lọc tenant theo plan hiện tại.';
COMMENT ON INDEX platform.ix_tenant_plan_assignments_target_plan_code IS 'Tăng tốc lọc tenant theo plan mục tiêu.';
COMMENT ON INDEX platform.ix_tenant_plan_assignments_status_next_renewal_date IS 'Tăng tốc batch theo trạng thái và ngày gia hạn.';

COMMENT ON TABLE platform.tenant_plan_assignment_changes IS 'Lưu audit history cho các lần Owner Super Admin đổi plan tenant.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.bulk_operation_id IS 'Định danh gom các tenant thay đổi cùng request.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.tenant_id IS 'Tenant được đổi plan.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.from_plan_code IS 'Plan trước khi đổi.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.to_plan_code IS 'Plan sau khi đổi.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.effective_at IS 'Cách áp dụng thay đổi plan.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.audit_reason IS 'Lý do audit bắt buộc do Owner Super Admin nhập.';
COMMENT ON COLUMN platform.tenant_plan_assignment_changes.actor_user_id IS 'Actor/user id nếu auth provider cung cấp.';
COMMENT ON INDEX platform.ix_tenant_plan_assignment_changes_tenant_id_created_at IS 'Tăng tốc xem lịch sử đổi plan của một tenant.';
COMMENT ON INDEX platform.ix_tenant_plan_assignment_changes_bulk_operation_id IS 'Tăng tốc truy vấn audit rows theo bulk operation.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0003_add_tenant_domain_dns_ssl_state.sql
-- -----------------------------------------------------------------------------
-- Bo sung state DNS retry va SSL cho domain cua tenant.
-- Migration idempotent, khong tao background worker/DNS provider that; API ghi nhan retry state de FE bo mock.

-- Cac cot moi phuc vu GET domain state, POST dns-retry va GET ssl-status.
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

-- Backfill domain cu tu status Phase 2 sang contract DNS/SSL moi.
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

-- Query path chinh: list domain theo tenant va loc domain dang can retry/poll.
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

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0004_create_ssl_issuance_jobs.sql
-- -----------------------------------------------------------------------------
-- Tao durable queue cho SSL issuance jobs cua Tenant Service.
-- Migration idempotent, chi luu metadata an toan de worker co the recover sau restart; khong luu certificate/private key/provider secret.

-- Queue tenant-scoped cho domain da duoc mark SSL pending.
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

-- Chi cho phep mot job active cho mot tenant/domain de tranh cap SSL trung lap.
CREATE UNIQUE INDEX IF NOT EXISTS ux_ssl_issuance_jobs_active_domain
  ON platform.ssl_issuance_jobs (tenant_id, domain_id)
  WHERE status IN ('queued', 'processing');

-- Query path chinh cua worker: claim job queued da den han theo thoi gian san sang.
CREATE INDEX IF NOT EXISTS ix_ssl_issuance_jobs_status_available
  ON platform.ssl_issuance_jobs (status, available_at_utc, created_at_utc);

-- Query path recovery: tim job processing da qua lease de retry hoac dead-letter an toan.
CREATE INDEX IF NOT EXISTS ix_ssl_issuance_jobs_processing_updated
  ON platform.ssl_issuance_jobs (status, updated_at_utc, attempt)
  WHERE status = 'processing';

-- Query path audit: xem job SSL theo tenant/domain.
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

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0005_add_ssl_certificate_reference_metadata.sql
-- -----------------------------------------------------------------------------
-- Them metadata tham chieu certificate SSL cho tenant domain.
-- Migration chi luu opaque reference va metadata an toan; certificate body/key material nam ngoai PostgreSQL.

ALTER TABLE platform.tenant_domains
  -- Opaque reference toi certificate store runtime ben ngoai PostgreSQL.
  ADD COLUMN IF NOT EXISTS ssl_certificate_ref text NULL,
  -- Fingerprint SHA-256 an toan de audit/edge verify certificate da luu.
  ADD COLUMN IF NOT EXISTS ssl_fingerprint_sha256 text NULL,
  -- Thoi diem certificate bat dau hop le theo UTC neu da cap.
  ADD COLUMN IF NOT EXISTS ssl_not_before_utc timestamptz NULL,
  -- Thoi diem worker nen renew certificate truoc khi het han.
  ADD COLUMN IF NOT EXISTS ssl_renewal_due_at_utc timestamptz NULL;

-- Query path renewal: tim domain da issued va den han renew trong tung tenant.
CREATE INDEX IF NOT EXISTS ix_tenant_domains_ssl_renewal_due
  ON platform.tenant_domains (ssl_status, ssl_renewal_due_at_utc)
  WHERE ssl_renewal_due_at_utc IS NOT NULL;

COMMENT ON COLUMN platform.tenant_domains.ssl_certificate_ref IS 'Opaque reference toi certificate store runtime ben ngoai PostgreSQL; khong chua certificate body/key material.';
COMMENT ON COLUMN platform.tenant_domains.ssl_fingerprint_sha256 IS 'Fingerprint SHA-256 an toan cua certificate de audit hoac edge verify.';
COMMENT ON COLUMN platform.tenant_domains.ssl_not_before_utc IS 'Thoi diem certificate SSL bat dau hop le theo UTC neu da cap.';
COMMENT ON COLUMN platform.tenant_domains.ssl_renewal_due_at_utc IS 'Thoi diem nen renew certificate SSL truoc khi het han.';
COMMENT ON INDEX platform.ix_tenant_domains_ssl_renewal_due IS 'Tang toc tim domain SSL da den han renew bang metadata an toan.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0006_create_tenant_onboarding_operation_requests.sql
-- -----------------------------------------------------------------------------
-- Migration 0006: Tao bang operation-intent onboarding cho cac thao tac Owner Admin sau khi tao tenant.
-- Rollback thu cong neu can: drop table platform.tenant_onboarding_operation_requests sau khi da backup audit onboarding.

create schema if not exists platform;

-- Luu cac yeu cau onboarding do Owner Admin tao, chua thuc thi side effect ngoai Tenant Service.
create table if not exists platform.tenant_onboarding_operation_requests (
    -- Dinh danh operation-intent trong Tenant Service.
    id uuid not null,
    -- Tenant so huu operation-intent.
    tenant_id uuid not null,
    -- Loai thao tac: template-apply, logo-upload, custom-domain, admin-invite.
    operation_type text not null,
    -- Trang thai hien tai cua operation, mac dinh queued de worker/provider tuong lai xu ly.
    status text not null default 'queued',
    -- Template can ap dung neu thao tac la template apply.
    template_id text null,
    -- Ten file logo intake neu thao tac la logo upload metadata.
    logo_file_name text null,
    -- Domain rieng can dang ky neu thao tac la custom domain.
    custom_domain_name text null,
    -- Email Clinic Admin can moi neu thao tac la admin invite.
    invite_email text null,
    -- Actor Owner Admin tao yeu cau.
    requested_by text not null,
    -- Ly do nghiep vu bat buoc de audit.
    reason text not null,
    -- Metadata mo rong cho worker/provider tuong lai, khong chua secret.
    metadata_json jsonb not null default '{}'::jsonb,
    -- Thoi diem tao operation theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat operation gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_onboarding_operation_requests primary key (id),
    constraint ck_tenant_onboarding_operation_requests_type check (operation_type in ('template-apply', 'logo-upload', 'custom-domain', 'admin-invite')),
    constraint ck_tenant_onboarding_operation_requests_status check (status in ('queued', 'processing', 'completed', 'failed', 'cancelled')),
    constraint ck_tenant_onboarding_operation_requests_reason_not_blank check (length(btrim(reason)) > 0),
    constraint ck_tenant_onboarding_operation_requests_requested_by_not_blank check (length(btrim(requested_by)) > 0)
);

-- Query path Owner Admin: doc cac operation onboarding moi nhat cua tenant.
create index if not exists idx_tenant_onboarding_operation_requests_tenant_created_at
    on platform.tenant_onboarding_operation_requests (tenant_id, created_at_utc desc);

-- Query path worker/Owner Admin: loc operation theo tenant, loai va trang thai.
create index if not exists idx_tenant_onboarding_operation_requests_tenant_type_status
    on platform.tenant_onboarding_operation_requests (tenant_id, operation_type, status);

comment on table platform.tenant_onboarding_operation_requests is 'Operation-intent onboarding tenant-scoped do Owner Admin tao, chua thuc thi side effect ngoai Tenant Service.';
comment on column platform.tenant_onboarding_operation_requests.tenant_id is 'Tenant so huu operation-intent onboarding.';
comment on column platform.tenant_onboarding_operation_requests.operation_type is 'Loai thao tac onboarding: template-apply, logo-upload, custom-domain, admin-invite.';
comment on column platform.tenant_onboarding_operation_requests.status is 'Trang thai xu ly operation-intent.';
comment on column platform.tenant_onboarding_operation_requests.template_id is 'Template can ap dung neu operation la template apply.';
comment on column platform.tenant_onboarding_operation_requests.logo_file_name is 'Ten file logo intake neu operation la logo upload metadata.';
comment on column platform.tenant_onboarding_operation_requests.custom_domain_name is 'Domain rieng can dang ky neu operation la custom domain.';
comment on column platform.tenant_onboarding_operation_requests.invite_email is 'Email Clinic Admin can moi neu operation la admin invite.';
comment on column platform.tenant_onboarding_operation_requests.requested_by is 'Actor Owner Admin tao operation-intent.';
comment on column platform.tenant_onboarding_operation_requests.reason is 'Ly do nghiep vu dung cho audit.';
comment on column platform.tenant_onboarding_operation_requests.metadata_json is 'Metadata mo rong cho worker tuong lai, khong chua secret.';
comment on index platform.idx_tenant_onboarding_operation_requests_tenant_created_at is 'Tang toc doc operation onboarding moi nhat theo tenant.';
comment on index platform.idx_tenant_onboarding_operation_requests_tenant_type_status is 'Tang toc loc operation onboarding theo tenant, loai va trang thai.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0007_create_platform_audit_logs_and_settings.sql
-- -----------------------------------------------------------------------------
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

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0008_create_tenant_system_settings.sql
-- -----------------------------------------------------------------------------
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

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/identity-service/src/IdentityService.Infrastructure/Migrations/0001_create_clinic_admin_invites.sql
-- -----------------------------------------------------------------------------
-- Tạo bảng lưu lời mời Clinic Admin để Identity Service xử lý onboarding theo tenant.
-- Rollback thủ công: drop table identity.clinic_admin_invites nếu chắc chắn không còn dữ liệu lời mời cần giữ.

create schema if not exists identity;

-- Bảng user tenant-scoped tối thiểu để provision Clinic Admin trong luồng invite.
create table if not exists identity.users (
    -- Định danh user nội bộ Identity Service.
    id uuid not null,
    -- Tenant mà user thuộc về.
    tenant_id uuid not null,
    -- Email hiển thị của user.
    email text not null,
    -- Email chuẩn hóa lower-case để enforce unique trong tenant.
    normalized_email text not null,
    -- Hash mật khẩu đã thiết lập; null khi user còn pending invite.
    password_hash text null,
    -- Trạng thái user: pending_invite, active, disabled.
    status text not null,
    -- Thời điểm tạo user theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_identity_users primary key (id),
    constraint ck_identity_users_status check (status in ('pending_invite', 'active', 'disabled'))
);

-- Một email chỉ có một user Identity trong cùng tenant.
create unique index if not exists ux_identity_users_tenant_email
    on identity.users (tenant_id, normalized_email);

-- Bổ sung cột password_hash khi migration cũ đã từng tạo bảng users trước đó.
alter table if exists identity.users
    add column if not exists password_hash text;

-- Bảng role tenant-scoped của user để gán Clinic Admin ngay khi provision.
create table if not exists identity.user_roles (
    -- User được gán role.
    user_id uuid not null,
    -- Tenant scope của role.
    tenant_id uuid not null,
    -- Role chuẩn theo shared authorization contract.
    role_name text not null,
    -- Thời điểm gán role theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_identity_user_roles primary key (user_id, role_name),
    constraint fk_identity_user_roles_user_id foreign key (user_id) references identity.users (id)
);

-- Một user chỉ nhận một role cùng tên một lần.
create unique index if not exists ux_identity_user_roles_user_role
    on identity.user_roles (user_id, role_name);

-- Bảng token đặt mật khẩu một lần cho user pending.
create table if not exists identity.password_setup_tokens (
    -- Định danh token dùng trong link setup sau này.
    id uuid not null,
    -- Tenant scope của token.
    tenant_id uuid not null,
    -- User pending được phép dùng token.
    user_id uuid not null,
    -- Hash SHA-256 của raw token; raw token không được lưu trong DB.
    token_hash text not null,
    -- Trạng thái token: active, used, expired, revoked.
    status text not null,
    -- Thời điểm token hết hạn theo UTC.
    expires_at_utc timestamptz not null,
    -- Thời điểm tạo token theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_password_setup_tokens primary key (id),
    constraint fk_password_setup_tokens_user_id foreign key (user_id) references identity.users (id),
    constraint ck_password_setup_tokens_status check (status in ('active', 'used', 'expired', 'revoked'))
);

-- Query path chính: tìm token active theo user hoặc dọn token hết hạn theo tenant.
create index if not exists idx_password_setup_tokens_user_status
    on identity.password_setup_tokens (user_id, status, expires_at_utc);

-- Query path chính: redeem token theo hash và trạng thái active.
create index if not exists idx_password_setup_tokens_hash_status
    on identity.password_setup_tokens (token_hash, status, expires_at_utc);

-- Bảng lưu lời mời Clinic Admin do Owner Super Admin tạo trong luồng onboarding.
create table if not exists identity.clinic_admin_invites (
    -- Định danh lời mời dùng cho audit và worker gửi email sau này.
    id uuid not null,
    -- Tenant nhận lời mời; mọi truy vấn nghiệp vụ phải lọc theo tenant_id.
    tenant_id uuid not null,
    -- Email hiển thị đã chuẩn hóa nhẹ ở Application boundary.
    email text not null,
    -- Email chuẩn hóa lower-case để enforce unique trong tenant.
    normalized_email text not null,
    -- Trạng thái lời mời: queued, sent, accepted, expired, failed.
    status text not null,
    -- User pending đã được provision cho lời mời này.
    provisioned_user_id uuid not null,
    -- Actor Owner Super Admin tạo lời mời.
    requested_by text not null,
    -- Lý do audit khi tạo lời mời.
    reason text not null,
    -- Thời điểm tạo lời mời theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_clinic_admin_invites primary key (id),
    constraint fk_clinic_admin_invites_provisioned_user_id foreign key (provisioned_user_id) references identity.users (id),
    constraint ck_clinic_admin_invites_status check (status in ('queued', 'sent', 'accepted', 'expired', 'failed'))
);

-- Một email Clinic Admin chỉ có một lời mời active trong cùng tenant ở MVP.
create unique index if not exists ux_clinic_admin_invites_tenant_email
    on identity.clinic_admin_invites (tenant_id, normalized_email);

-- Query path chính: liệt kê lời mời theo tenant mới nhất trước cho vận hành Owner/Admin sau này.
create index if not exists idx_clinic_admin_invites_tenant_created_at
    on identity.clinic_admin_invites (tenant_id, created_at_utc desc);

-- Bảng outbox delivery để provider email xử lý lời mời sau này.
create table if not exists identity.invite_delivery_outbox (
    -- Định danh outbox message.
    id uuid not null,
    -- Tenant scope của message.
    tenant_id uuid not null,
    -- Lời mời gốc cần gửi.
    invite_id uuid not null,
    -- User pending nhận lời mời.
    user_id uuid not null,
    -- Email nhận lời mời.
    recipient_email text not null,
    -- Kênh delivery, hiện chuẩn bị email.
    delivery_channel text not null,
    -- Template email cần dùng.
    template_key text not null,
    -- Payload an toàn cho worker; không chứa raw password setup token.
    payload_json jsonb not null default '{}'::jsonb,
    -- Trạng thái outbox: queued, processing, sent, failed, cancelled.
    status text not null,
    -- Số lần worker đã claim message để gửi.
    delivery_attempts integer not null default 0,
    -- Thời điểm provider đã nhận email để gửi.
    sent_at_utc timestamptz null,
    -- Mã lỗi an toàn gần nhất nếu gửi thất bại.
    last_error_code text null,
    -- Thông điệp lỗi an toàn gần nhất nếu gửi thất bại.
    last_error_message text null,
    -- Thời điểm tạo message theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_invite_delivery_outbox primary key (id),
    constraint fk_invite_delivery_outbox_invite_id foreign key (invite_id) references identity.clinic_admin_invites (id),
    constraint fk_invite_delivery_outbox_user_id foreign key (user_id) references identity.users (id),
    constraint ck_invite_delivery_outbox_status check (status in ('queued', 'processing', 'sent', 'failed', 'cancelled')),
    constraint ck_invite_delivery_outbox_channel check (delivery_channel in ('email'))
);

alter table if exists identity.invite_delivery_outbox
    add column if not exists delivery_attempts integer not null default 0,
    add column if not exists sent_at_utc timestamptz null,
    add column if not exists last_error_code text null,
    add column if not exists last_error_message text null;

do $$
begin
    alter table if exists identity.invite_delivery_outbox
        drop constraint if exists ck_invite_delivery_outbox_status;

    alter table if exists identity.invite_delivery_outbox
        add constraint ck_invite_delivery_outbox_status
        check (status in ('queued', 'processing', 'sent', 'failed', 'cancelled'));
end $$;

-- Query path chính: worker lấy outbox queued cũ nhất trước theo tenant.
create index if not exists idx_invite_delivery_outbox_status_created_at
    on identity.invite_delivery_outbox (status, created_at_utc, tenant_id);

-- Query path chính: worker claim lại message processing quá lease.
create index if not exists idx_invite_delivery_outbox_status_updated_at
    on identity.invite_delivery_outbox (status, updated_at_utc, created_at_utc);

comment on table identity.clinic_admin_invites is 'Lưu lời mời Clinic Admin thuộc tenant để Identity Service xử lý onboarding.';
comment on table identity.users is 'Lưu user tenant-scoped tối thiểu của Identity Service.';
comment on table identity.user_roles is 'Lưu role tenant-scoped của user Identity.';
comment on table identity.password_setup_tokens is 'Lưu hash token đặt mật khẩu một lần cho user pending.';
comment on table identity.invite_delivery_outbox is 'Lưu outbox email invite để provider delivery xử lý bất đồng bộ.';
comment on column identity.clinic_admin_invites.tenant_id is 'Tenant nhận lời mời Clinic Admin.';
comment on column identity.clinic_admin_invites.normalized_email is 'Email Clinic Admin đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.clinic_admin_invites.status is 'Trạng thái lời mời: queued, sent, accepted, expired hoặc failed.';
comment on column identity.clinic_admin_invites.provisioned_user_id is 'User pending đã được provision cho lời mời Clinic Admin.';
comment on column identity.users.normalized_email is 'Email user đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.users.password_hash is 'Hash mật khẩu của user sau khi hoàn tất setup; không lưu plaintext password.';
comment on column identity.user_roles.role_name is 'Role chuẩn gán cho user, ví dụ clinic.admin.';
comment on column identity.password_setup_tokens.token_hash is 'Hash SHA-256 của raw token đặt mật khẩu; không lưu raw token trong DB.';
comment on column identity.password_setup_tokens.expires_at_utc is 'Thời điểm token đặt mật khẩu hết hạn theo UTC.';
comment on column identity.invite_delivery_outbox.payload_json is 'Payload an toàn cho worker gửi email, không chứa raw password setup token.';
comment on column identity.invite_delivery_outbox.delivery_attempts is 'Số lần worker đã claim message email invite để gửi.';
comment on column identity.invite_delivery_outbox.sent_at_utc is 'Thời điểm provider đã nhận email invite để gửi.';
comment on column identity.invite_delivery_outbox.last_error_code is 'Mã lỗi an toàn gần nhất khi gửi email invite thất bại.';
comment on column identity.invite_delivery_outbox.last_error_message is 'Thông điệp lỗi an toàn gần nhất khi gửi email invite thất bại.';
comment on index identity.ux_clinic_admin_invites_tenant_email is 'Đảm bảo một email chỉ có một lời mời Clinic Admin trong cùng tenant ở MVP.';
comment on index identity.ux_identity_users_tenant_email is 'Đảm bảo một email chỉ có một user Identity trong cùng tenant.';
comment on index identity.ux_identity_user_roles_user_role is 'Đảm bảo mỗi user chỉ nhận một role cùng tên một lần.';
comment on index identity.idx_invite_delivery_outbox_status_created_at is 'Hỗ trợ worker claim outbox queued cũ nhất theo tenant.';
comment on index identity.idx_invite_delivery_outbox_status_updated_at is 'Hỗ trợ worker claim lại outbox processing quá lease.';
comment on index identity.idx_password_setup_tokens_hash_status is 'Hỗ trợ redeem token đặt mật khẩu theo hash và trạng thái active.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/identity-service/src/IdentityService.Infrastructure/Migrations/0002_create_patient_accounts_and_otp.sql
-- -----------------------------------------------------------------------------
-- Migration 0002: Tạo bảng tài khoản bệnh nhân và thử thách OTP cho Identity Service.
-- Idempotent: dùng IF NOT EXISTS cho schema, table và index.

create schema if not exists identity;

-- Bảng tài khoản bệnh nhân thuộc từng tenant, liên kết tới customer.patients.id qua patient_id.
create table if not exists identity.patient_accounts (
    id uuid not null,
    tenant_id uuid not null,
    patient_id uuid null,
    full_name text not null,
    email text not null,
    phone text not null default '',
    password_hash text not null,
    is_verified boolean not null default false,
    status text not null default 'active',
    last_login_at_utc timestamptz null,
    created_at_utc timestamptz not null default now(),
    updated_at_utc timestamptz not null default now(),
    constraint pk_identity_patient_accounts primary key (id),
    constraint uq_identity_patient_accounts_tenant_email unique (tenant_id, email),
    constraint ck_identity_patient_accounts_status check (status in ('active', 'locked', 'pending_verification'))
);

create index if not exists idx_patient_accounts_tenant_email
    on identity.patient_accounts (tenant_id, email);

-- Bảng thử thách OTP 6 chữ số (lưu SHA-256 hash, không lưu mã plaintext) cho đăng ký và đặt lại mật khẩu.
create table if not exists identity.patient_otp_challenges (
    id uuid not null,
    tenant_id uuid not null,
    account_id uuid null references identity.patient_accounts (id) on delete cascade,
    recipient text not null,
    purpose text not null,
    otp_hash text not null,
    expires_at_utc timestamptz not null,
    consumed_at_utc timestamptz null,
    attempt_count integer not null default 0,
    delivery_channel text not null default 'dev-sandbox',
    outbox_status text not null default 'queued_provider_free',
    created_at_utc timestamptz not null default now(),
    constraint pk_identity_patient_otp_challenges primary key (id),
    constraint ck_identity_patient_otp_challenges_purpose check (purpose in ('register_verify', 'password_reset', 'login_otp'))
);

create index if not exists idx_patient_otp_challenges_lookup
    on identity.patient_otp_challenges (tenant_id, recipient, purpose, created_at_utc desc);

comment on table identity.patient_accounts is 'Lưu tài khoản đăng nhập của bệnh nhân theo từng tenant.';
comment on column identity.patient_accounts.tenant_id is 'Tenant sở hữu tài khoản bệnh nhân.';
comment on column identity.patient_accounts.patient_id is 'ID hồ sơ bệnh nhân liên kết trong customer.patients.';
comment on column identity.patient_accounts.password_hash is 'Hash mật khẩu PBKDF2-SHA256 của bệnh nhân.';
comment on table identity.patient_otp_challenges is 'Lưu hash OTP 6 chữ số và trạng thái xác thực/thử lại cho bệnh nhân.';
comment on column identity.patient_otp_challenges.otp_hash is 'Hash SHA-256 của mã OTP 6 chữ số; không lưu plaintext.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/identity-service/src/IdentityService.Infrastructure/Migrations/0003_create_refresh_tokens.sql
-- -----------------------------------------------------------------------------
create table if not exists identity.refresh_tokens (
    id uuid not null,
    tenant_id uuid not null,
    subject_id uuid not null,
    subject_type text not null,
    role text not null,
    token_hash text not null,
    expires_at_utc timestamptz not null,
    revoked_at_utc timestamptz null,
    created_at_utc timestamptz not null default now(),
    constraint pk_identity_refresh_tokens primary key (id),
    constraint uq_identity_refresh_tokens_token_hash unique (token_hash),
    constraint ck_identity_refresh_tokens_subject_type check (subject_type in ('clinic_admin', 'owner_admin', 'patient'))
);

create index if not exists idx_refresh_tokens_subject_lookup
    on identity.refresh_tokens (tenant_id, subject_id, subject_type, created_at_utc desc);

create index if not exists idx_refresh_tokens_expires_at
    on identity.refresh_tokens (expires_at_utc);

comment on table identity.refresh_tokens is 'Lưu SHA-256 hash của refresh token để cấp mới và thu hồi theo cơ chế rotation.';
comment on column identity.refresh_tokens.tenant_id is 'Tenant sở hữu phiên đăng nhập.';
comment on column identity.refresh_tokens.subject_id is 'ID người dùng hoặc tài khoản bệnh nhân sở hữu token.';
comment on column identity.refresh_tokens.subject_type is 'Loại chủ thể: clinic_admin, owner_admin hoặc patient.';
comment on column identity.refresh_tokens.token_hash is 'Hash SHA-256 dạng hex của refresh token; không lưu plaintext.';
comment on column identity.refresh_tokens.revoked_at_utc is 'Thời điểm token bị thu hồi sau khi xoay vòng hoặc đăng xuất.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/template-service/src/TemplateService.Infrastructure/Migrations/0001_create_active_tenant_templates.sql
-- -----------------------------------------------------------------------------
-- Migration 0001: Tao bang active template theo tenant cho Template Service.
-- Rollback thu cong neu can: drop bang template.active_tenant_templates sau khi da backup trang thai template active.

create schema if not exists template;

-- Luu template active hien tai cua tung tenant sau khi Clinic Admin hoac Owner apply thanh cong.
create table if not exists template.active_tenant_templates (
    -- Tenant so huu trang thai template active.
    tenant_id uuid not null,
    -- Template key dang active trong registry Template Service.
    template_key text not null,
    -- Mode apply gan nhat: full, style-only hoac content-only.
    mode text not null,
    -- Actor thuc hien apply neu runtime co thong tin.
    applied_by text null,
    -- Ly do audit khi Owner Super Admin apply template cho tenant.
    reason text null,
    -- Thoi diem apply gan nhat theo UTC.
    applied_at_utc timestamptz not null,
    -- Thoi diem tao row theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat row theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_active_tenant_templates primary key (tenant_id),
    -- Chi chap nhan cac mode apply da public qua contract.
    constraint ck_active_tenant_templates_mode check (mode in ('full', 'style-only', 'content-only'))
);

-- Query path Template Service: doc template active theo tenant id.
create index if not exists idx_template_active_tenant_templates_tenant
    on template.active_tenant_templates (tenant_id);

comment on table template.active_tenant_templates is 'Trang thai template active hien tai cua tung tenant trong Template Service.';
comment on column template.active_tenant_templates.tenant_id is 'Tenant so huu template active.';
comment on column template.active_tenant_templates.template_key is 'Template key dang active trong registry Template Service.';
comment on column template.active_tenant_templates.mode is 'Mode apply gan nhat cua template active.';
comment on column template.active_tenant_templates.applied_by is 'Actor thuc hien apply template neu co.';
comment on column template.active_tenant_templates.reason is 'Ly do audit khi Owner Super Admin apply template.';
comment on column template.active_tenant_templates.applied_at_utc is 'Thoi diem apply template gan nhat theo UTC.';
comment on constraint ck_active_tenant_templates_mode on template.active_tenant_templates is 'Dam bao mode apply nam trong contract da ho tro.';
comment on index template.idx_template_active_tenant_templates_tenant is 'Tang toc doc active template theo tenant.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/catalog-service/src/CatalogService.Infrastructure/Migrations/0001_create_catalog_tables.sql
-- -----------------------------------------------------------------------------
-- Migration 0001: Tao bang clinic_services va staff_members cho Catalog Service.
-- Schema catalog rieng cho bounded context catalog-service.
-- Idempotent: dung IF NOT EXISTS cho moi object.

-- Tao schema catalog neu chua co.
CREATE SCHEMA IF NOT EXISTS catalog;

-- Bang dich vu phong kham, tenant-owned.
CREATE TABLE IF NOT EXISTS catalog.clinic_services (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    name text NOT NULL,
    category text NOT NULL DEFAULT 'general',
    description text NOT NULL DEFAULT '',
    duration_minutes integer NOT NULL DEFAULT 30,
    price numeric(12, 2) NOT NULL DEFAULT 0,
    currency text NOT NULL DEFAULT 'VND',
    status text NOT NULL DEFAULT 'draft',
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_clinic_services PRIMARY KEY (id),
    CONSTRAINT ck_clinic_services_status CHECK (status IN ('active', 'inactive', 'draft'))
);

-- Index tenant isolation cho clinic_services.
CREATE INDEX IF NOT EXISTS idx_clinic_services_tenant_id
    ON catalog.clinic_services (tenant_id);

-- Index tim kiem theo ten trong tenant.
CREATE INDEX IF NOT EXISTS idx_clinic_services_tenant_name
    ON catalog.clinic_services (tenant_id, name);

-- Bang nhan su phong kham, tenant-owned.
CREATE TABLE IF NOT EXISTS catalog.staff_members (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    full_name text NOT NULL,
    role text NOT NULL DEFAULT 'other',
    specialization text NOT NULL DEFAULT '',
    phone text NOT NULL DEFAULT '',
    email text NOT NULL DEFAULT '',
    avatar_url text NULL,
    status text NOT NULL DEFAULT 'active',
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_staff_members PRIMARY KEY (id),
    CONSTRAINT ck_staff_members_status CHECK (status IN ('active', 'on_leave', 'inactive')),
    CONSTRAINT ck_staff_members_role CHECK (role IN ('doctor', 'nurse', 'technician', 'receptionist', 'pharmacist', 'therapist', 'other'))
);

-- Index tenant isolation cho staff_members.
CREATE INDEX IF NOT EXISTS idx_staff_members_tenant_id
    ON catalog.staff_members (tenant_id);

-- Index tim kiem theo ten trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_members_tenant_name
    ON catalog.staff_members (tenant_id, full_name);

-- Comment bang va cot chinh.
COMMENT ON TABLE catalog.clinic_services IS 'Dich vu kham/chua benh cua phong kham, tenant-owned.';
COMMENT ON TABLE catalog.staff_members IS 'Nhan su phong kham (bac si, dieu duong, ky thuat vien...), tenant-owned.';
COMMENT ON COLUMN catalog.clinic_services.tenant_id IS 'ID tenant so huu dich vu, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_members.tenant_id IS 'ID tenant so huu nhan su, bat buoc cho tenant isolation.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/catalog-service/src/CatalogService.Infrastructure/Migrations/0002_add_staff_schedule_assignments.sql
-- -----------------------------------------------------------------------------
-- Migration 0002: Them lich lam viec va dich vu duoc gan cho nhan su Catalog Service.
-- Schema catalog la bounded context cua catalog-service; du lieu tenant-owned luon co tenant_id.
-- Idempotent: dung IF NOT EXISTS cho object moi.

-- Bang lich lam viec theo thu trong tuan cua nhan su.
CREATE TABLE IF NOT EXISTS catalog.staff_work_schedules (
    -- Dinh danh dong lich, dung cho API/doc/debug sau nay.
    id uuid NOT NULL,
    -- Tenant so huu lich lam viec, bat buoc de query tenant-scoped.
    tenant_id uuid NOT NULL,
    -- Nhan su so huu lich lam viec.
    staff_id uuid NOT NULL REFERENCES catalog.staff_members (id) ON DELETE CASCADE,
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

-- Index query lich theo nhan su trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_work_schedules_tenant_staff
    ON catalog.staff_work_schedules (tenant_id, staff_id);

-- Bang gan dich vu cho nhan su.
CREATE TABLE IF NOT EXISTS catalog.staff_service_assignments (
    -- Tenant so huu quan he gan dich vu.
    tenant_id uuid NOT NULL,
    -- Nhan su duoc gan dich vu.
    staff_id uuid NOT NULL REFERENCES catalog.staff_members (id) ON DELETE CASCADE,
    -- Dich vu duoc gan cho nhan su.
    service_id uuid NOT NULL REFERENCES catalog.clinic_services (id) ON DELETE CASCADE,
    -- Thoi diem tao quan he theo UTC.
    created_at timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat quan he theo UTC.
    updated_at timestamptz NOT NULL DEFAULT now(),
    -- Khoa chinh composite cung la invariant: mot dich vu chi duoc gan mot lan cho mot nhan su trong tenant.
    CONSTRAINT pk_staff_service_assignments PRIMARY KEY (tenant_id, staff_id, service_id)
);

-- Index query dich vu duoc gan theo nhan su trong tenant.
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

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/catalog-service/src/CatalogService.Infrastructure/Migrations/0003_create_staff_schedule_audit_logs.sql
-- -----------------------------------------------------------------------------
-- Migration 0003: Luu audit khi Clinic Admin cap nhat lich lam viec va dich vu duoc gan cho nhan su.
-- Bang audit nay thuoc Catalog Service, tenant-owned va khong goi provider thong bao ben ngoai.
-- Idempotent: dung IF NOT EXISTS cho object moi.

-- Bang audit thao tac thay doi lich lam viec/dich vu gan cho nhan su.
CREATE TABLE IF NOT EXISTS catalog.staff_schedule_audit_logs (
    -- Dinh danh audit row dung de trace thao tac schedule.
    id uuid NOT NULL,
    -- Tenant so huu nhan su va audit row.
    tenant_id uuid NOT NULL,
    -- Nhan su bi thay doi lich lam viec hoac danh sach dich vu duoc gan.
    staff_id uuid NOT NULL REFERENCES catalog.staff_members (id) ON DELETE CASCADE,
    -- Loai thao tac audit, hien tai la replace-schedule.
    action_type text NOT NULL,
    -- So dong lich lam viec sau khi Application normalize.
    schedule_day_count integer NOT NULL DEFAULT 0,
    -- So dich vu duoc gan sau khi Application normalize.
    assigned_service_count integer NOT NULL DEFAULT 0,
    -- Actor yeu cau thay doi; co the la user id/email hoac fallback an toan.
    requested_by text NOT NULL,
    -- Ly do audit de nhan biet ngu canh nghiep vu cua thay doi.
    audit_reason text NOT NULL,
    -- Correlation id noi audit voi request/log neu co.
    correlation_id text NULL,
    -- Thoi diem ghi audit theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_staff_schedule_audit_logs PRIMARY KEY (id),
    CONSTRAINT ck_staff_schedule_audit_logs_counts_non_negative CHECK (
        schedule_day_count >= 0 AND assigned_service_count >= 0
    )
);

-- Index doc audit moi nhat cua mot nhan su trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_schedule_audit_logs_tenant_staff_created
    ON catalog.staff_schedule_audit_logs (tenant_id, staff_id, created_at_utc DESC);

-- Index doc audit moi nhat toan tenant cho man hinh quan tri sau nay.
CREATE INDEX IF NOT EXISTS idx_staff_schedule_audit_logs_tenant_created
    ON catalog.staff_schedule_audit_logs (tenant_id, created_at_utc DESC);

COMMENT ON TABLE catalog.staff_schedule_audit_logs IS 'Luu audit provider-free khi Clinic Admin cap nhat lich lam viec hoac dich vu duoc gan cho nhan su.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.tenant_id IS 'ID tenant so huu nhan su va audit row, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.staff_id IS 'ID nhan su bi thay doi lich lam viec hoac danh sach dich vu duoc gan.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.action_type IS 'Loai thao tac audit, vi du replace-schedule.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.schedule_day_count IS 'So dong lich lam viec sau khi Application normalize.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.assigned_service_count IS 'So dich vu duoc gan sau khi Application normalize.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.requested_by IS 'Actor yeu cau thay doi lich nhan su.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.audit_reason IS 'Ly do audit giai thich ngu canh thay doi lich nhan su.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.correlation_id IS 'Correlation id noi audit voi request/log neu co.';
COMMENT ON CONSTRAINT ck_staff_schedule_audit_logs_counts_non_negative ON catalog.staff_schedule_audit_logs IS 'So dong lich va so dich vu gan khong duoc am.';
COMMENT ON INDEX catalog.idx_staff_schedule_audit_logs_tenant_staff_created IS 'Tang toc doc audit schedule moi nhat cua mot nhan su trong tenant.';
COMMENT ON INDEX catalog.idx_staff_schedule_audit_logs_tenant_created IS 'Tang toc doc audit schedule moi nhat toan tenant.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0001_create_appointments_table.sql
-- -----------------------------------------------------------------------------
-- Migration 0001: Tao bang appointments cho Booking Service.
-- Schema booking rieng cho bounded context booking-service.
-- Idempotent: dung IF NOT EXISTS cho moi object.

-- Tao schema booking neu chua co.
CREATE SCHEMA IF NOT EXISTS booking;

-- Bang lich hen kham benh, tenant-owned.
CREATE TABLE IF NOT EXISTS booking.appointments (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    patient_name text NOT NULL,
    patient_phone text NOT NULL,
    service_id uuid NOT NULL,
    service_name text NOT NULL DEFAULT '',
    staff_id uuid NOT NULL,
    staff_name text NOT NULL DEFAULT '',
    date date NOT NULL,
    start_time time NOT NULL,
    end_time time NOT NULL,
    status text NOT NULL DEFAULT 'confirmed',
    source text NOT NULL DEFAULT 'online',
    notes text NOT NULL DEFAULT '',
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_appointments PRIMARY KEY (id),
    CONSTRAINT ck_appointments_status CHECK (status IN ('confirmed', 'waiting', 'in_progress', 'completed', 'cancelled', 'no_show')),
    CONSTRAINT ck_appointments_source CHECK (source IN ('online', 'phone', 'walk_in', 'referral'))
);

-- Index tenant isolation.
CREATE INDEX IF NOT EXISTS idx_appointments_tenant_id
    ON booking.appointments (tenant_id);

-- Index tim kiem theo tenant + ngay (query chinh cua FE).
CREATE INDEX IF NOT EXISTS idx_appointments_tenant_date
    ON booking.appointments (tenant_id, date);

-- Index tim kiem theo tenant + staff (xem lich cua bac si).
CREATE INDEX IF NOT EXISTS idx_appointments_tenant_staff
    ON booking.appointments (tenant_id, staff_id, date);

-- Comment bang va cot chinh.
COMMENT ON TABLE booking.appointments IS 'Lich hen kham benh cua benh nhan, tenant-owned. Lien ket voi Catalog Service qua service_id va staff_id.';
COMMENT ON COLUMN booking.appointments.tenant_id IS 'ID tenant so huu lich hen, bat buoc cho tenant isolation.';
COMMENT ON COLUMN booking.appointments.service_id IS 'ID dich vu tu Catalog Service, denormalized service_name de hien thi.';
COMMENT ON COLUMN booking.appointments.staff_id IS 'ID nhan su tu Catalog Service, denormalized staff_name de hien thi.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0002_create_patient_appointment_history.sql
-- -----------------------------------------------------------------------------
-- Migration 0002: Tạo read-model lịch sử lịch hẹn cho patient portal.
-- Rollback thủ công nếu cần: drop bảng booking.patient_appointment_history sau khi đã backup read-model cần giữ.

CREATE SCHEMA IF NOT EXISTS booking;

-- Lưu lịch hẹn đã chuẩn hóa để bệnh nhân đọc trong patient portal mà không phụ thuộc bảng ghi lịch hẹn vận hành.
CREATE TABLE IF NOT EXISTS booking.patient_appointment_history (
    -- ID lịch hẹn dùng trong API patient portal.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và lịch hẹn.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà lịch hẹn thuộc về.
    patient_id uuid NOT NULL,
    -- Ngày hẹn theo lịch phòng khám.
    appointment_date date NOT NULL,
    -- Giờ bắt đầu lịch hẹn.
    start_time time NOT NULL,
    -- Giờ kết thúc lịch hẹn.
    end_time time NOT NULL,
    -- Tên bác sĩ hoặc nhân sự phụ trách hiển thị cho bệnh nhân.
    doctor_name text NOT NULL,
    -- Tên viết tắt an toàn để UI hiển thị avatar chữ.
    doctor_initials text NOT NULL DEFAULT '',
    -- Tên dịch vụ khám/điều trị hiển thị cho bệnh nhân.
    service_name text NOT NULL,
    -- Nhãn trạng thái hiển thị cho bệnh nhân.
    status text NOT NULL,
    -- Nhóm trạng thái dùng cho filter patient portal.
    status_group text NOT NULL,
    -- Mảng JSON action UI được phép hiển thị: detail, rebook, rate.
    actions_json jsonb NOT NULL DEFAULT '["detail"]'::jsonb,
    -- Ghi chú an toàn để hiển thị cho bệnh nhân.
    notes text NOT NULL DEFAULT '',
    -- Thời điểm tạo read-model.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật read-model gần nhất.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của read-model lịch hẹn patient portal.
    CONSTRAINT pk_patient_appointment_history PRIMARY KEY (id),
    -- Tên bác sĩ/nhân sự không được để trống.
    CONSTRAINT ck_patient_appointment_history_doctor_name_not_blank CHECK (length(trim(doctor_name)) > 0),
    -- Tên dịch vụ không được để trống.
    CONSTRAINT ck_patient_appointment_history_service_name_not_blank CHECK (length(trim(service_name)) > 0),
    -- Nhóm trạng thái chỉ nhận các nhóm filter patient portal đang hỗ trợ.
    CONSTRAINT ck_patient_appointment_history_status_group CHECK (status_group IN ('upcoming', 'done', 'cancelled')),
    -- JSON action phải là array để client parse ổn định.
    CONSTRAINT ck_patient_appointment_history_actions_array CHECK (jsonb_typeof(actions_json) = 'array')
);

-- Tăng tốc đọc lịch sử lịch hẹn mới nhất theo tenant và bệnh nhân.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_history_tenant_patient_date
    ON booking.patient_appointment_history (tenant_id, patient_id, appointment_date DESC, start_time DESC);

-- Tăng tốc filter theo nhóm trạng thái trong patient portal.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_history_tenant_patient_status
    ON booking.patient_appointment_history (tenant_id, patient_id, status_group, appointment_date DESC);

COMMENT ON TABLE booking.patient_appointment_history IS 'Read-model lịch sử lịch hẹn của bệnh nhân trong patient portal.';
COMMENT ON COLUMN booking.patient_appointment_history.tenant_id IS 'Tenant sở hữu bệnh nhân và lịch hẹn.';
COMMENT ON COLUMN booking.patient_appointment_history.patient_id IS 'Bệnh nhân mà lịch hẹn thuộc về.';
COMMENT ON COLUMN booking.patient_appointment_history.appointment_date IS 'Ngày hẹn theo lịch phòng khám.';
COMMENT ON COLUMN booking.patient_appointment_history.doctor_name IS 'Tên bác sĩ hoặc nhân sự phụ trách hiển thị cho bệnh nhân.';
COMMENT ON COLUMN booking.patient_appointment_history.service_name IS 'Tên dịch vụ khám/điều trị hiển thị cho bệnh nhân.';
COMMENT ON COLUMN booking.patient_appointment_history.status_group IS 'Nhóm trạng thái dùng cho filter patient portal: upcoming, done hoặc cancelled.';
COMMENT ON COLUMN booking.patient_appointment_history.actions_json IS 'Mảng JSON action UI được phép hiển thị như detail, rebook hoặc rate.';
COMMENT ON CONSTRAINT ck_patient_appointment_history_status_group ON booking.patient_appointment_history IS 'Giữ status_group trong các nhóm filter patient portal đang hỗ trợ.';
COMMENT ON CONSTRAINT ck_patient_appointment_history_actions_array ON booking.patient_appointment_history IS 'Đảm bảo actions_json luôn là mảng JSON để client parse ổn định.';
COMMENT ON INDEX booking.idx_patient_appointment_history_tenant_patient_date IS 'Tăng tốc đọc lịch sử lịch hẹn mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX booking.idx_patient_appointment_history_tenant_patient_status IS 'Tăng tốc filter lịch hẹn patient portal theo nhóm trạng thái.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0003_create_patient_appointment_actions.sql
-- -----------------------------------------------------------------------------
-- Migration 0003: Tạo bảng lưu action rating/rebook intent của bệnh nhân trên patient portal.
-- Rollback thủ công nếu cần: drop bảng booking.patient_appointment_actions sau khi đã backup audit/action cần giữ.

CREATE SCHEMA IF NOT EXISTS booking;

-- Lưu action provider-free trên lịch hẹn để đóng gap rating/rebook trước khi có workflow giữ slot hoặc notification provider.
CREATE TABLE IF NOT EXISTS booking.patient_appointment_actions (
    -- ID action dùng để truy vết từng lần bệnh nhân thao tác.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và lịch hẹn.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân phát sinh action.
    patient_id uuid NOT NULL,
    -- Lịch hẹn patient portal mà action gắn vào.
    appointment_id uuid NOT NULL,
    -- Loại action hiện hỗ trợ: rating hoặc rebook.
    action_type text NOT NULL,
    -- Điểm đánh giá 1..5 nếu action_type là rating.
    rating_score integer NULL,
    -- Bối cảnh ngắn từ UI, không chứa secret hoặc token.
    detail text NOT NULL DEFAULT '',
    -- Lý do audit bắt buộc khi ghi action liên quan dữ liệu bệnh nhân.
    audit_reason text NOT NULL,
    -- Thời điểm tạo action theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của action patient portal.
    CONSTRAINT pk_patient_appointment_actions PRIMARY KEY (id),
    -- Action phải thuộc một lịch hẹn patient portal đã tồn tại trong cùng read-model Booking.
    CONSTRAINT fk_patient_appointment_actions_appointment
        FOREIGN KEY (appointment_id) REFERENCES booking.patient_appointment_history (id),
    -- Giữ action_type trong các hành vi patient portal đang được Booking xử lý.
    CONSTRAINT ck_patient_appointment_actions_action_type CHECK (action_type IN ('rating', 'rebook')),
    -- Rating phải có điểm 1..5, rebook không được kèm điểm đánh giá.
    CONSTRAINT ck_patient_appointment_actions_rating_score CHECK (
        (action_type = 'rating' AND rating_score BETWEEN 1 AND 5)
        OR (action_type = 'rebook' AND rating_score IS NULL)
    ),
    -- Audit reason không được để trống vì đây là dữ liệu hành vi gắn với bệnh nhân.
    CONSTRAINT ck_patient_appointment_actions_audit_reason_not_blank CHECK (length(trim(audit_reason)) > 0)
);

-- Tăng tốc đọc action mới nhất của một bệnh nhân trong patient portal.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_actions_tenant_patient_created
    ON booking.patient_appointment_actions (tenant_id, patient_id, created_at_utc DESC);

-- Tăng tốc truy vết action theo lịch hẹn cụ thể.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_actions_tenant_patient_appointment
    ON booking.patient_appointment_actions (tenant_id, patient_id, appointment_id, created_at_utc DESC);

COMMENT ON TABLE booking.patient_appointment_actions IS 'Lưu action rating/rebook intent của bệnh nhân trên lịch hẹn patient portal.';
COMMENT ON COLUMN booking.patient_appointment_actions.tenant_id IS 'Tenant sở hữu bệnh nhân và lịch hẹn.';
COMMENT ON COLUMN booking.patient_appointment_actions.patient_id IS 'Bệnh nhân phát sinh action trên patient portal.';
COMMENT ON COLUMN booking.patient_appointment_actions.appointment_id IS 'Lịch hẹn patient portal mà action gắn vào.';
COMMENT ON COLUMN booking.patient_appointment_actions.action_type IS 'Loại action: rating hoặc rebook.';
COMMENT ON COLUMN booking.patient_appointment_actions.rating_score IS 'Điểm đánh giá 1..5 khi action là rating.';
COMMENT ON COLUMN booking.patient_appointment_actions.audit_reason IS 'Lý do audit bắt buộc khi ghi action liên quan dữ liệu bệnh nhân.';
COMMENT ON CONSTRAINT fk_patient_appointment_actions_appointment ON booking.patient_appointment_actions IS 'Đảm bảo action chỉ gắn vào lịch hẹn patient portal đã tồn tại.';
COMMENT ON CONSTRAINT ck_patient_appointment_actions_action_type ON booking.patient_appointment_actions IS 'Giới hạn action_type trong rating hoặc rebook.';
COMMENT ON CONSTRAINT ck_patient_appointment_actions_rating_score ON booking.patient_appointment_actions IS 'Đảm bảo rating có điểm 1..5 và rebook không kèm điểm.';
COMMENT ON INDEX booking.idx_patient_appointment_actions_tenant_patient_created IS 'Tăng tốc đọc action mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX booking.idx_patient_appointment_actions_tenant_patient_appointment IS 'Tăng tốc truy vết action theo một lịch hẹn patient portal.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0004_create_patient_appointment_rebook_requests.sql
-- -----------------------------------------------------------------------------
-- Migration 0004: Tạo bảng lưu yêu cầu rebook/giữ slot provider-free của bệnh nhân trên patient portal.
-- Rollback thủ công nếu cần: drop bảng booking.patient_appointment_rebook_requests sau khi đã backup workflow cần giữ.

CREATE SCHEMA IF NOT EXISTS booking;

-- Lưu yêu cầu đặt lại lịch hẹn để CSKH hoặc workflow provider xử lý ở slice sau; migration này chưa tạo lịch hẹn mới.
CREATE TABLE IF NOT EXISTS booking.patient_appointment_rebook_requests (
    -- ID yêu cầu dùng để truy vết workflow rebook.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và lịch hẹn gốc.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân tạo yêu cầu đặt lại lịch.
    patient_id uuid NOT NULL,
    -- Lịch hẹn patient portal gốc mà bệnh nhân muốn đặt lại.
    source_appointment_id uuid NOT NULL,
    -- Ngày mong muốn nếu bệnh nhân đã chọn.
    requested_date date NULL,
    -- Giờ bắt đầu mong muốn nếu bệnh nhân đã chọn slot.
    preferred_start_time time NULL,
    -- Giờ kết thúc mong muốn nếu bệnh nhân đã chọn slot.
    preferred_end_time time NULL,
    -- Tên bác sĩ mong muốn do UI gửi, chỉ dùng để điều phối ban đầu.
    preferred_doctor_name text NOT NULL DEFAULT '',
    -- Tên dịch vụ mong muốn do UI gửi, chỉ dùng để điều phối ban đầu.
    preferred_service_name text NOT NULL DEFAULT '',
    -- Ghi chú ngắn của bệnh nhân hoặc CSKH, không chứa secret/token.
    note text NOT NULL DEFAULT '',
    -- Trạng thái workflow provider-free trước khi có thao tác đặt lịch thật.
    status text NOT NULL DEFAULT 'requested',
    -- Thời điểm hết hạn giữ slot tạm nếu yêu cầu có đủ ngày/giờ.
    slot_hold_expires_at_utc timestamptz NULL,
    -- Lý do audit bắt buộc khi ghi yêu cầu liên quan dữ liệu bệnh nhân.
    audit_reason text NOT NULL,
    -- Thời điểm tạo yêu cầu theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật yêu cầu theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của yêu cầu rebook patient portal.
    CONSTRAINT pk_patient_appointment_rebook_requests PRIMARY KEY (id),
    -- Yêu cầu rebook phải gắn với lịch hẹn patient portal đã tồn tại.
    CONSTRAINT fk_patient_appointment_rebook_requests_source_appointment
        FOREIGN KEY (source_appointment_id) REFERENCES booking.patient_appointment_history (id),
    -- Trạng thái chỉ nhận các bước workflow provider-free đã biết.
    CONSTRAINT ck_patient_appointment_rebook_requests_status CHECK (status IN ('requested', 'hold_requested', 'confirmed', 'cancelled', 'expired')),
    -- Nếu có giờ bắt đầu thì phải có giờ kết thúc và ngược lại.
    CONSTRAINT ck_patient_appointment_rebook_requests_time_pair CHECK (
        (preferred_start_time IS NULL AND preferred_end_time IS NULL)
        OR (preferred_start_time IS NOT NULL AND preferred_end_time IS NOT NULL AND preferred_start_time < preferred_end_time)
    ),
    -- Khi đã chọn khung giờ thì ngày mong muốn là bắt buộc để tránh slot mơ hồ.
    CONSTRAINT ck_patient_appointment_rebook_requests_date_for_time CHECK (
        preferred_start_time IS NULL OR requested_date IS NOT NULL
    ),
    -- Audit reason không được để trống vì đây là workflow gắn với bệnh nhân.
    CONSTRAINT ck_patient_appointment_rebook_requests_audit_reason_not_blank CHECK (length(trim(audit_reason)) > 0)
);

-- Tăng tốc đọc yêu cầu rebook mới nhất của một bệnh nhân trong patient portal.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_rebook_requests_tenant_patient_created
    ON booking.patient_appointment_rebook_requests (tenant_id, patient_id, created_at_utc DESC);

-- Tăng tốc truy vết yêu cầu rebook theo lịch hẹn gốc.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_rebook_requests_tenant_patient_source
    ON booking.patient_appointment_rebook_requests (tenant_id, patient_id, source_appointment_id, created_at_utc DESC);

-- Tăng tốc worker/provider sau này khi cần xử lý yêu cầu theo trạng thái và hạn giữ slot.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_rebook_requests_tenant_status_expiry
    ON booking.patient_appointment_rebook_requests (tenant_id, status, slot_hold_expires_at_utc);

COMMENT ON TABLE booking.patient_appointment_rebook_requests IS 'Lưu yêu cầu rebook/giữ slot provider-free của bệnh nhân trên patient portal.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.tenant_id IS 'Tenant sở hữu bệnh nhân và lịch hẹn gốc.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.patient_id IS 'Bệnh nhân tạo yêu cầu đặt lại lịch.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.source_appointment_id IS 'Lịch hẹn patient portal gốc mà bệnh nhân muốn đặt lại.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.requested_date IS 'Ngày mong muốn nếu bệnh nhân đã chọn.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.preferred_start_time IS 'Giờ bắt đầu mong muốn nếu bệnh nhân đã chọn slot.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.preferred_end_time IS 'Giờ kết thúc mong muốn nếu bệnh nhân đã chọn slot.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.status IS 'Trạng thái workflow provider-free của yêu cầu rebook.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.slot_hold_expires_at_utc IS 'Thời điểm hết hạn giữ slot tạm nếu yêu cầu có đủ ngày/giờ.';
COMMENT ON COLUMN booking.patient_appointment_rebook_requests.audit_reason IS 'Lý do audit bắt buộc khi ghi yêu cầu liên quan dữ liệu bệnh nhân.';
COMMENT ON CONSTRAINT fk_patient_appointment_rebook_requests_source_appointment ON booking.patient_appointment_rebook_requests IS 'Đảm bảo yêu cầu rebook chỉ gắn với lịch hẹn patient portal đã tồn tại.';
COMMENT ON CONSTRAINT ck_patient_appointment_rebook_requests_status ON booking.patient_appointment_rebook_requests IS 'Giữ status trong các bước workflow rebook provider-free đã biết.';
COMMENT ON CONSTRAINT ck_patient_appointment_rebook_requests_time_pair ON booking.patient_appointment_rebook_requests IS 'Đảm bảo khung giờ mong muốn luôn có đủ start/end và start nhỏ hơn end.';
COMMENT ON CONSTRAINT ck_patient_appointment_rebook_requests_date_for_time ON booking.patient_appointment_rebook_requests IS 'Bắt buộc ngày mong muốn khi request có khung giờ.';
COMMENT ON CONSTRAINT ck_patient_appointment_rebook_requests_audit_reason_not_blank ON booking.patient_appointment_rebook_requests IS 'Đảm bảo audit reason không rỗng khi ghi workflow gắn với bệnh nhân.';
COMMENT ON INDEX booking.idx_patient_appointment_rebook_requests_tenant_patient_created IS 'Tăng tốc đọc yêu cầu rebook mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX booking.idx_patient_appointment_rebook_requests_tenant_patient_source IS 'Tăng tốc truy vết yêu cầu rebook theo lịch hẹn gốc.';
COMMENT ON INDEX booking.idx_patient_appointment_rebook_requests_tenant_status_expiry IS 'Tăng tốc worker/provider xử lý yêu cầu theo trạng thái và hạn giữ slot.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/booking-service/src/BookingService.Infrastructure/Migrations/0005_create_appointment_status_audit_logs.sql
-- -----------------------------------------------------------------------------
-- Migration 0005: Tạo audit log cho thao tác đổi trạng thái lịch hẹn Clinic Admin.
-- Rollback thủ công nếu cần: drop bảng booking.appointment_status_audit_logs sau khi đã backup audit cần giữ.

CREATE SCHEMA IF NOT EXISTS booking;

-- Bảng audit tenant-owned cho workflow đổi trạng thái lịch hẹn.
CREATE TABLE IF NOT EXISTS booking.appointment_status_audit_logs (
    -- ID audit log duy nhất cho từng lần đổi trạng thái.
    id uuid NOT NULL,
    -- Tenant sở hữu lịch hẹn, dùng để enforce tenant isolation khi truy vấn audit.
    tenant_id uuid NOT NULL,
    -- Lịch hẹn được đổi trạng thái.
    appointment_id uuid NOT NULL,
    -- Trạng thái trước khi cập nhật.
    previous_status text NOT NULL,
    -- Trạng thái mới sau khi cập nhật.
    new_status text NOT NULL,
    -- Actor nghiệp vụ gửi yêu cầu, không lưu token hoặc thông tin bí mật.
    requested_by text NOT NULL,
    -- Lý do audit bắt buộc khi Clinic Admin đổi trạng thái.
    audit_reason text NOT NULL,
    -- Thời điểm ghi audit theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_appointment_status_audit_logs PRIMARY KEY (id),
    CONSTRAINT fk_appointment_status_audit_logs_appointment
        FOREIGN KEY (appointment_id) REFERENCES booking.appointments (id),
    CONSTRAINT ck_appointment_status_audit_logs_previous_status
        CHECK (previous_status IN ('confirmed', 'waiting', 'in_progress', 'completed', 'cancelled', 'no_show')),
    CONSTRAINT ck_appointment_status_audit_logs_new_status
        CHECK (new_status IN ('confirmed', 'waiting', 'in_progress', 'completed', 'cancelled', 'no_show')),
    CONSTRAINT ck_appointment_status_audit_logs_reason_not_blank
        CHECK (length(trim(audit_reason)) > 0),
    CONSTRAINT ck_appointment_status_audit_logs_requested_by_not_blank
        CHECK (length(trim(requested_by)) > 0)
);

-- Tăng tốc màn chi tiết/audit timeline theo tenant và lịch hẹn.
CREATE INDEX IF NOT EXISTS idx_appointment_status_audit_logs_tenant_appointment_created
    ON booking.appointment_status_audit_logs (tenant_id, appointment_id, created_at_utc DESC);

COMMENT ON TABLE booking.appointment_status_audit_logs IS 'Audit log tenant-owned cho thao tác Clinic Admin đổi trạng thái lịch hẹn.';
COMMENT ON COLUMN booking.appointment_status_audit_logs.tenant_id IS 'Tenant sở hữu lịch hẹn và dòng audit.';
COMMENT ON COLUMN booking.appointment_status_audit_logs.appointment_id IS 'Lịch hẹn được đổi trạng thái.';
COMMENT ON COLUMN booking.appointment_status_audit_logs.previous_status IS 'Trạng thái trước khi cập nhật.';
COMMENT ON COLUMN booking.appointment_status_audit_logs.new_status IS 'Trạng thái mới sau khi cập nhật.';
COMMENT ON COLUMN booking.appointment_status_audit_logs.requested_by IS 'Actor nghiệp vụ gửi yêu cầu, không chứa token hoặc secret.';
COMMENT ON COLUMN booking.appointment_status_audit_logs.audit_reason IS 'Lý do audit bắt buộc khi đổi trạng thái lịch hẹn.';
COMMENT ON CONSTRAINT fk_appointment_status_audit_logs_appointment ON booking.appointment_status_audit_logs IS 'Gắn audit với lịch hẹn Booking Service sở hữu.';
COMMENT ON CONSTRAINT ck_appointment_status_audit_logs_reason_not_blank ON booking.appointment_status_audit_logs IS 'Đảm bảo lý do audit không rỗng.';
COMMENT ON INDEX booking.idx_appointment_status_audit_logs_tenant_appointment_created IS 'Tăng tốc đọc audit timeline theo tenant và lịch hẹn.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0001_create_patients_table.sql
-- -----------------------------------------------------------------------------
-- Migration 0001: Tao bang patients cho Customer Service.
-- Schema customer rieng cho bounded context customer-service.
-- Idempotent: dung IF NOT EXISTS.

CREATE SCHEMA IF NOT EXISTS customer;

CREATE TABLE IF NOT EXISTS customer.patients (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    full_name text NOT NULL,
    gender text NOT NULL DEFAULT 'other',
    date_of_birth date NOT NULL,
    phone text NOT NULL,
    email text NOT NULL DEFAULT '',
    address text NOT NULL DEFAULT '',
    status text NOT NULL DEFAULT 'active',
    last_visit timestamptz NULL,
    total_visits integer NOT NULL DEFAULT 0,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patients PRIMARY KEY (id),
    CONSTRAINT ck_patients_status CHECK (status IN ('active', 'inactive')),
    CONSTRAINT ck_patients_gender CHECK (gender IN ('male', 'female', 'other'))
);

CREATE INDEX IF NOT EXISTS idx_patients_tenant_id ON customer.patients (tenant_id);
CREATE INDEX IF NOT EXISTS idx_patients_tenant_name ON customer.patients (tenant_id, full_name);
CREATE INDEX IF NOT EXISTS idx_patients_tenant_phone ON customer.patients (tenant_id, phone);

COMMENT ON TABLE customer.patients IS 'Ho so benh nhan/khach hang phong kham, tenant-owned.';
COMMENT ON COLUMN customer.patients.tenant_id IS 'ID tenant so huu benh nhan, bat buoc cho tenant isolation.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0002_add_patient_insurance_fields.sql
-- -----------------------------------------------------------------------------
-- Migration 0002: Bo sung nhom thong tin bao hiem cho ho so benh nhan.
-- Rollback thu cong: xoa cac cot insurance_* neu chac chan chua co du lieu can giu.

ALTER TABLE customer.patients
    -- Ten nha cung cap bao hiem/BHYT do phong kham nhap cho benh nhan.
    ADD COLUMN IF NOT EXISTS insurance_provider text NOT NULL DEFAULT '',
    -- Ma hop dong/the bao hiem, van thuoc patient tenant-owned data.
    ADD COLUMN IF NOT EXISTS insurance_policy_code text NOT NULL DEFAULT '',
    -- Ngay het han quyen loi bao hiem neu co.
    ADD COLUMN IF NOT EXISTS insurance_expires_at date NULL,
    -- Goi/quyen loi bao hiem hien thi trong ho so benh nhan.
    ADD COLUMN IF NOT EXISTS insurance_plan text NOT NULL DEFAULT '',
    -- Trang thai verify voi nha cung cap bao hiem, dang text MVP de chua khoa lifecycle qua som.
    ADD COLUMN IF NOT EXISTS insurance_verify_status text NOT NULL DEFAULT '';

COMMENT ON COLUMN customer.patients.insurance_provider IS 'Ten nha cung cap bao hiem/BHYT cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patients.insurance_policy_code IS 'Ma the hoac hop dong bao hiem cua benh nhan.';
COMMENT ON COLUMN customer.patients.insurance_expires_at IS 'Ngay het han quyen loi bao hiem neu phong kham co thong tin.';
COMMENT ON COLUMN customer.patients.insurance_plan IS 'Ten goi/quyen loi bao hiem duoc hien thi trong ho so.';
COMMENT ON COLUMN customer.patients.insurance_verify_status IS 'Trang thai phong kham da verify bao hiem voi provider hay chua.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0003_add_patient_emergency_contact_fields.sql
-- -----------------------------------------------------------------------------
-- Migration 0003: Bo sung lien he khan chinh cho ho so benh nhan.
-- Rollback thu cong: xoa cac cot emergency_contact_* neu chac chan chua co du lieu can giu.

ALTER TABLE customer.patients
    -- Ten nguoi lien he khan do phong kham nhap cho benh nhan.
    ADD COLUMN IF NOT EXISTS emergency_contact_name text NOT NULL DEFAULT '',
    -- Moi quan he cua nguoi lien he khan voi benh nhan.
    ADD COLUMN IF NOT EXISTS emergency_contact_relationship text NOT NULL DEFAULT '',
    -- So dien thoai nguoi lien he khan, van thuoc patient tenant-owned data.
    ADD COLUMN IF NOT EXISTS emergency_contact_phone text NOT NULL DEFAULT '';

COMMENT ON COLUMN customer.patients.emergency_contact_name IS 'Ten nguoi lien he khan chinh cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patients.emergency_contact_relationship IS 'Moi quan he cua nguoi lien he khan voi benh nhan.';
COMMENT ON COLUMN customer.patients.emergency_contact_phone IS 'So dien thoai nguoi lien he khan cua benh nhan.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0004_add_patient_medical_background_fields.sql
-- -----------------------------------------------------------------------------
-- Migration 0004: Bo sung tien su benh va di ung cho ho so benh nhan.
-- Rollback thu cong: xoa cac cot medical_history_* va allergy_* neu chac chan chua co du lieu can giu.
-- Query path chinh van la tenant_id + id qua index/primary key hien co, khong can them index rieng.

ALTER TABLE customer.patients
    -- Benh man tinh do phong kham ghi nhan trong ho so benh nhan.
    ADD COLUMN IF NOT EXISTS medical_history_chronic text NOT NULL DEFAULT '',
    -- Tien su phau thuat/thu thuat quan trong cua benh nhan.
    ADD COLUMN IF NOT EXISTS medical_history_surgeries text NOT NULL DEFAULT '',
    -- Tien su gia dinh co y nghia lam sang.
    ADD COLUMN IF NOT EXISTS medical_history_family text NOT NULL DEFAULT '',
    -- Di ung thuoc can canh bao khi ke toa.
    ADD COLUMN IF NOT EXISTS allergy_drug text NOT NULL DEFAULT '',
    -- Di ung thuc pham do benh nhan/phong kham ghi nhan.
    ADD COLUMN IF NOT EXISTS allergy_food text NOT NULL DEFAULT '',
    -- Di ung moi truong nhu bui, phan hoa hoac tac nhan theo mua.
    ADD COLUMN IF NOT EXISTS allergy_environmental text NOT NULL DEFAULT '';

COMMENT ON COLUMN customer.patients.medical_history_chronic IS 'Benh man tinh cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patients.medical_history_surgeries IS 'Tien su phau thuat hoac thu thuat quan trong cua benh nhan.';
COMMENT ON COLUMN customer.patients.medical_history_family IS 'Tien su gia dinh co y nghia lam sang cua benh nhan.';
COMMENT ON COLUMN customer.patients.allergy_drug IS 'Di ung thuoc can canh bao khi kham va ke toa.';
COMMENT ON COLUMN customer.patients.allergy_food IS 'Di ung thuc pham cua benh nhan.';
COMMENT ON COLUMN customer.patients.allergy_environmental IS 'Di ung moi truong cua benh nhan.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0005_create_patient_sensitive_field_audit_logs.sql
-- -----------------------------------------------------------------------------
-- Migration 0005: Tao audit log cho moi lan ghi field PII cua benh nhan.
-- Rollback thu cong neu can: drop bang customer.patient_sensitive_field_audit_logs sau khi da backup audit.

CREATE SCHEMA IF NOT EXISTS customer;

-- Luu audit toi thieu cho thao tac ghi field nhay cam cua benh nhan trong tung tenant.
CREATE TABLE IF NOT EXISTS customer.patient_sensitive_field_audit_logs (
    -- Dinh danh audit row.
    id uuid NOT NULL,
    -- Tenant so huu benh nhan va audit row, bat buoc cho tenant isolation.
    tenant_id uuid NOT NULL,
    -- Benh nhan co field PII bi cap nhat.
    patient_id uuid NOT NULL,
    -- Ma thao tac nghiep vu, vi du medical-background.update.
    operation text NOT NULL,
    -- Danh sach field PII bi ghi, luu dang chuoi tu whitelist noi bo.
    field_keys text NOT NULL,
    -- Ly do audit caller bat buoc gui len khi ghi PII.
    audit_reason text NOT NULL,
    -- User/actor thuc hien neu auth context cung cap.
    actor_id text NULL,
    -- Correlation id dung de noi log qua Gateway va Customer Service.
    correlation_id text NULL,
    -- Thoi diem ghi audit theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_sensitive_field_audit_logs PRIMARY KEY (id),
    CONSTRAINT fk_patient_sensitive_field_audit_logs_patient
        FOREIGN KEY (patient_id) REFERENCES customer.patients (id)
);

-- Query path audit: xem lich su ghi PII theo tenant/benh nhan moi nhat.
CREATE INDEX IF NOT EXISTS idx_patient_sensitive_audit_tenant_patient_created
    ON customer.patient_sensitive_field_audit_logs (tenant_id, patient_id, created_at_utc DESC);

-- Query path van hanh: tra cuu theo correlation id khi debug incident.
CREATE INDEX IF NOT EXISTS idx_patient_sensitive_audit_correlation
    ON customer.patient_sensitive_field_audit_logs (correlation_id)
    WHERE correlation_id IS NOT NULL;

COMMENT ON TABLE customer.patient_sensitive_field_audit_logs IS 'Audit log moi lan Customer Service ghi field PII cua benh nhan.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.tenant_id IS 'Tenant so huu benh nhan va audit row.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.patient_id IS 'Benh nhan co field PII bi cap nhat.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.operation IS 'Ma thao tac nghiep vu da ghi field PII.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.field_keys IS 'Danh sach field PII bi ghi trong thao tac.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.audit_reason IS 'Ly do audit caller bat buoc gui len khi ghi PII.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.actor_id IS 'User/actor thuc hien neu auth context cung cap.';
COMMENT ON COLUMN customer.patient_sensitive_field_audit_logs.correlation_id IS 'Correlation id de noi request voi log va Gateway.';
COMMENT ON INDEX customer.idx_patient_sensitive_audit_tenant_patient_created IS 'Tang toc xem audit PII theo tenant/benh nhan moi nhat.';
COMMENT ON INDEX customer.idx_patient_sensitive_audit_correlation IS 'Tang toc tra cuu audit PII theo correlation id.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0006_create_patient_portal_action_audit_logs.sql
-- -----------------------------------------------------------------------------
-- Migration 0006: Tạo audit log cho hành động bệnh nhân trong patient portal.
-- Rollback thủ công nếu cần: drop bảng customer.patient_portal_action_audit_logs sau khi đã backup audit.

CREATE SCHEMA IF NOT EXISTS customer;

-- Lưu audit mỗi lần patient portal ghi nhận hành động liên quan bệnh nhân.
CREATE TABLE IF NOT EXISTS customer.patient_portal_action_audit_logs (
    -- Định danh audit row.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và hành động portal.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà hành động portal gắn với.
    patient_id uuid NOT NULL,
    -- Loại hành động trên portal, ví dụ mark-read hoặc download-pdf.
    action_type text NOT NULL,
    -- Màn hình portal phát sinh hành động.
    surface text NOT NULL,
    -- Đối tượng đích nếu có, ví dụ lab result id hoặc appointment id.
    target_id text NOT NULL DEFAULT '',
    -- Nhãn hiển thị của đối tượng đích nếu có.
    target_label text NOT NULL DEFAULT '',
    -- Mô tả ngắn bối cảnh UI của hành động.
    detail text NOT NULL DEFAULT '',
    -- Lý do audit caller bắt buộc gửi lên để truy vết PII/patient action.
    audit_reason text NOT NULL,
    -- User/actor thực hiện nếu auth context cung cấp.
    actor_id text NULL,
    -- Correlation id để nối request với Gateway/log.
    correlation_id text NULL,
    -- Thời điểm ghi audit theo UTC.
    created_at_utc timestamp with time zone NOT NULL,
    -- Primary key của audit log.
    CONSTRAINT pk_patient_portal_action_audit_logs PRIMARY KEY (id),
    -- Audit row phải gắn với một bệnh nhân tồn tại trong Customer Service.
    CONSTRAINT fk_patient_portal_action_audit_logs_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    -- Loại hành động không được để trống.
    CONSTRAINT ck_patient_portal_action_audit_logs_action_type_not_blank CHECK (length(trim(action_type)) > 0),
    -- Màn hình phát sinh hành động không được để trống.
    CONSTRAINT ck_patient_portal_action_audit_logs_surface_not_blank CHECK (length(trim(surface)) > 0),
    -- Lý do audit không được để trống.
    CONSTRAINT ck_patient_portal_action_audit_logs_audit_reason_not_blank CHECK (length(trim(audit_reason)) > 0)
);

-- Query chính: lấy audit theo tenant/bệnh nhân gần nhất.
CREATE INDEX IF NOT EXISTS idx_patient_portal_action_audit_logs_tenant_patient_created
    ON customer.patient_portal_action_audit_logs (tenant_id, patient_id, created_at_utc DESC);

-- Query phụ: truy vết request theo correlation id khi điều tra sự cố.
CREATE INDEX IF NOT EXISTS idx_patient_portal_action_audit_logs_correlation
    ON customer.patient_portal_action_audit_logs (correlation_id)
    WHERE correlation_id IS NOT NULL;

COMMENT ON TABLE customer.patient_portal_action_audit_logs IS 'Audit log hành động bệnh nhân trong patient portal.';
COMMENT ON COLUMN customer.patient_portal_action_audit_logs.tenant_id IS 'Tenant sở hữu bệnh nhân và hành động portal.';
COMMENT ON COLUMN customer.patient_portal_action_audit_logs.patient_id IS 'Bệnh nhân mà hành động portal gắn với.';
COMMENT ON COLUMN customer.patient_portal_action_audit_logs.action_type IS 'Loại hành động trên patient portal.';
COMMENT ON COLUMN customer.patient_portal_action_audit_logs.surface IS 'Màn hình patient portal phát sinh hành động.';
COMMENT ON COLUMN customer.patient_portal_action_audit_logs.audit_reason IS 'Lý do audit bắt buộc khi ghi hành động patient portal.';
COMMENT ON COLUMN customer.patient_portal_action_audit_logs.correlation_id IS 'Correlation id để nối request với Gateway và log.';
COMMENT ON INDEX customer.idx_patient_portal_action_audit_logs_tenant_patient_created IS 'Tăng tốc xem audit patient portal theo tenant/bệnh nhân mới nhất.';
COMMENT ON INDEX customer.idx_patient_portal_action_audit_logs_correlation IS 'Tăng tốc tra cứu audit patient portal theo correlation id.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0007_create_patient_lab_results.sql
-- -----------------------------------------------------------------------------
-- Migration 0007: Tạo read-model kết quả xét nghiệm cho patient portal.
-- Rollback thủ công nếu cần: drop bảng customer.patient_lab_results sau khi đã backup read-model cần giữ.

CREATE SCHEMA IF NOT EXISTS customer;

-- Lưu kết quả xét nghiệm đã phát hành cho bệnh nhân xem trong patient portal.
CREATE TABLE IF NOT EXISTS customer.patient_lab_results (
    -- ID kết quả xét nghiệm dùng trong API patient portal.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và kết quả xét nghiệm.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà kết quả xét nghiệm thuộc về.
    patient_id uuid NOT NULL,
    -- Tên xét nghiệm hoặc gói xét nghiệm hiển thị cho bệnh nhân.
    name text NOT NULL,
    -- Ngày kết quả được ghi nhận theo lịch phòng khám.
    result_date date NOT NULL,
    -- Bác sĩ chỉ định hoặc phụ trách đọc kết quả.
    ordering_doctor text NOT NULL DEFAULT '',
    -- Trạng thái lâm sàng của kết quả: normal, abnormal hoặc pending.
    status text NOT NULL,
    -- Cờ cho biết bệnh nhân còn chưa đọc kết quả trong portal hay không.
    unread boolean NOT NULL DEFAULT true,
    -- Mảng JSON các chỉ số xét nghiệm đã chuẩn hóa: label, value, reference.
    values_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Ghi chú an toàn để hiển thị cho bệnh nhân, không chứa chỉ dẫn cấp cứu.
    notes text NOT NULL DEFAULT '',
    -- Thời điểm kết quả được phát hành lên portal, null khi đang pending.
    released_at_utc timestamptz NULL,
    -- Thời điểm tạo read-model.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật read-model gần nhất.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của read-model kết quả xét nghiệm.
    CONSTRAINT pk_patient_lab_results PRIMARY KEY (id),
    -- Kết quả xét nghiệm phải gắn với một bệnh nhân tồn tại trong Customer Service.
    CONSTRAINT fk_patient_lab_results_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    -- Tên xét nghiệm không được để trống.
    CONSTRAINT ck_patient_lab_results_name_not_blank CHECK (length(trim(name)) > 0),
    -- Trạng thái chỉ nhận các giá trị portal đang hỗ trợ.
    CONSTRAINT ck_patient_lab_results_status CHECK (status IN ('normal', 'abnormal', 'pending')),
    -- JSON chỉ số xét nghiệm phải là array để client có thể parse ổn định.
    CONSTRAINT ck_patient_lab_results_values_array CHECK (jsonb_typeof(values_json) = 'array')
);

-- Tăng tốc danh sách kết quả xét nghiệm mới nhất theo tenant và bệnh nhân.
CREATE INDEX IF NOT EXISTS idx_patient_lab_results_tenant_patient_date
    ON customer.patient_lab_results (tenant_id, patient_id, result_date DESC, released_at_utc DESC);

-- Tăng tốc lọc kết quả chưa đọc trong patient portal sau này.
CREATE INDEX IF NOT EXISTS idx_patient_lab_results_tenant_patient_unread
    ON customer.patient_lab_results (tenant_id, patient_id, unread)
    WHERE unread = true;

COMMENT ON TABLE customer.patient_lab_results IS 'Read-model kết quả xét nghiệm của bệnh nhân trong patient portal.';
COMMENT ON COLUMN customer.patient_lab_results.tenant_id IS 'Tenant sở hữu bệnh nhân và kết quả xét nghiệm.';
COMMENT ON COLUMN customer.patient_lab_results.patient_id IS 'Bệnh nhân mà kết quả xét nghiệm thuộc về.';
COMMENT ON COLUMN customer.patient_lab_results.name IS 'Tên xét nghiệm hoặc gói xét nghiệm hiển thị cho bệnh nhân.';
COMMENT ON COLUMN customer.patient_lab_results.result_date IS 'Ngày kết quả được ghi nhận theo lịch phòng khám.';
COMMENT ON COLUMN customer.patient_lab_results.ordering_doctor IS 'Bác sĩ chỉ định hoặc phụ trách đọc kết quả.';
COMMENT ON COLUMN customer.patient_lab_results.status IS 'Trạng thái kết quả: normal, abnormal hoặc pending.';
COMMENT ON COLUMN customer.patient_lab_results.values_json IS 'Mảng JSON các chỉ số xét nghiệm gồm label, value và reference.';
COMMENT ON COLUMN customer.patient_lab_results.released_at_utc IS 'Thời điểm kết quả được phát hành lên portal theo UTC.';
COMMENT ON INDEX customer.idx_patient_lab_results_tenant_patient_date IS 'Tăng tốc đọc kết quả xét nghiệm mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX customer.idx_patient_lab_results_tenant_patient_unread IS 'Tăng tốc đếm/đọc kết quả xét nghiệm chưa đọc của bệnh nhân.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0008_create_patient_message_threads.sql
-- -----------------------------------------------------------------------------
-- Migration 0008: Tạo read-model thread tin nhắn cho patient portal.
-- Rollback thủ công nếu cần: drop bảng customer.patient_message_threads sau khi đã backup read-model cần giữ.

CREATE SCHEMA IF NOT EXISTS customer;

-- Lưu thread tin nhắn đã đồng bộ để bệnh nhân đọc trong patient portal.
CREATE TABLE IF NOT EXISTS customer.patient_message_threads (
    -- ID thread tin nhắn dùng trong API patient portal.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và thread tin nhắn.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà thread tin nhắn thuộc về.
    patient_id uuid NOT NULL,
    -- Tên bác sĩ hoặc nhân viên y tế hiển thị trong thread.
    doctor_name text NOT NULL,
    -- Chuyên khoa hoặc nhóm chăm sóc hiển thị cho bệnh nhân.
    specialty text NOT NULL DEFAULT '',
    -- Nội dung preview tin nhắn cuối cùng.
    last_message text NOT NULL DEFAULT '',
    -- Thời điểm tin nhắn cuối cùng theo UTC.
    last_message_at_utc timestamptz NOT NULL,
    -- Số tin nhắn bệnh nhân chưa đọc.
    unread_count integer NOT NULL DEFAULT 0,
    -- Mảng JSON tin nhắn đã chuẩn hóa: id, sender, body, sentAtUtc, attachmentName.
    messages_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Thời điểm tạo thread.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật thread gần nhất.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của read-model thread tin nhắn.
    CONSTRAINT pk_patient_message_threads PRIMARY KEY (id),
    -- Thread tin nhắn phải gắn với một bệnh nhân tồn tại trong Customer Service.
    CONSTRAINT fk_patient_message_threads_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    -- Tên bác sĩ/nhân viên y tế không được để trống.
    CONSTRAINT ck_patient_message_threads_doctor_name_not_blank CHECK (length(trim(doctor_name)) > 0),
    -- Số tin chưa đọc không được âm.
    CONSTRAINT ck_patient_message_threads_unread_count_non_negative CHECK (unread_count >= 0),
    -- JSON tin nhắn phải là array để client có thể parse ổn định.
    CONSTRAINT ck_patient_message_threads_messages_array CHECK (jsonb_typeof(messages_json) = 'array')
);

-- Tăng tốc danh sách thread mới nhất theo tenant và bệnh nhân.
CREATE INDEX IF NOT EXISTS idx_patient_message_threads_tenant_patient_last
    ON customer.patient_message_threads (tenant_id, patient_id, last_message_at_utc DESC);

-- Tăng tốc lọc thread còn tin chưa đọc trong patient portal sau này.
CREATE INDEX IF NOT EXISTS idx_patient_message_threads_tenant_patient_unread
    ON customer.patient_message_threads (tenant_id, patient_id, unread_count)
    WHERE unread_count > 0;

COMMENT ON TABLE customer.patient_message_threads IS 'Read-model thread tin nhắn của bệnh nhân trong patient portal.';
COMMENT ON COLUMN customer.patient_message_threads.tenant_id IS 'Tenant sở hữu bệnh nhân và thread tin nhắn.';
COMMENT ON COLUMN customer.patient_message_threads.patient_id IS 'Bệnh nhân mà thread tin nhắn thuộc về.';
COMMENT ON COLUMN customer.patient_message_threads.doctor_name IS 'Tên bác sĩ hoặc nhân viên y tế hiển thị trong thread.';
COMMENT ON COLUMN customer.patient_message_threads.specialty IS 'Chuyên khoa hoặc nhóm chăm sóc hiển thị cho bệnh nhân.';
COMMENT ON COLUMN customer.patient_message_threads.last_message IS 'Nội dung preview tin nhắn cuối cùng.';
COMMENT ON COLUMN customer.patient_message_threads.last_message_at_utc IS 'Thời điểm tin nhắn cuối cùng theo UTC.';
COMMENT ON COLUMN customer.patient_message_threads.unread_count IS 'Số tin nhắn bệnh nhân chưa đọc.';
COMMENT ON COLUMN customer.patient_message_threads.messages_json IS 'Mảng JSON tin nhắn gồm id, sender, body, sentAtUtc và attachmentName.';
COMMENT ON INDEX customer.idx_patient_message_threads_tenant_patient_last IS 'Tăng tốc đọc thread tin nhắn mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX customer.idx_patient_message_threads_tenant_patient_unread IS 'Tăng tốc đếm/đọc thread còn tin chưa đọc của bệnh nhân.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0009_create_patient_profile_access_audit_logs.sql
-- -----------------------------------------------------------------------------
-- Migration 0009: Tao audit log cho moi lan Clinic Admin doc ho so PII cua benh nhan.
-- Rollback thu cong neu can: drop bang customer.patient_profile_access_audit_logs sau khi da backup audit.

CREATE SCHEMA IF NOT EXISTS customer;

-- Luu audit moi lan Clinic Admin mo/xem ho so PII cua benh nhan trong tung tenant.
CREATE TABLE IF NOT EXISTS customer.patient_profile_access_audit_logs (
    -- Dinh danh audit row.
    id uuid NOT NULL,
    -- Tenant so huu benh nhan va audit row, bat buoc cho tenant isolation.
    tenant_id uuid NOT NULL,
    -- Benh nhan co ho so PII duoc doc.
    patient_id uuid NOT NULL,
    -- Phan ho so duoc mo, vi du profile-summary hoac medical-background.
    section text NOT NULL,
    -- Boi canh ngan cua thao tac doc ho so.
    detail text NOT NULL DEFAULT '',
    -- Ly do audit caller bat buoc gui len khi doc PII.
    audit_reason text NOT NULL,
    -- Actor Clinic Admin neu auth context cung cap.
    actor_id text NULL,
    -- Correlation id de noi request voi Gateway va log.
    correlation_id text NULL,
    -- Thoi diem ghi audit theo UTC.
    created_at_utc timestamptz NOT NULL,
    -- Primary key cua audit log.
    CONSTRAINT pk_patient_profile_access_audit_logs PRIMARY KEY (id),
    -- Audit row phai gan voi mot benh nhan ton tai trong Customer Service.
    CONSTRAINT fk_patient_profile_access_audit_logs_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    -- Section khong duoc de trong de phuc vu dieu tra PII access.
    CONSTRAINT ck_patient_profile_access_audit_logs_section_not_blank CHECK (length(trim(section)) > 0),
    -- Ly do audit khong duoc de trong.
    CONSTRAINT ck_patient_profile_access_audit_logs_audit_reason_not_blank CHECK (length(trim(audit_reason)) > 0)
);

-- Query chinh: xem audit doc ho so theo tenant/benh nhan moi nhat.
CREATE INDEX IF NOT EXISTS idx_patient_profile_access_audit_logs_tenant_patient_created
    ON customer.patient_profile_access_audit_logs (tenant_id, patient_id, created_at_utc DESC);

-- Query phu: tra cuu audit theo correlation id khi debug request.
CREATE INDEX IF NOT EXISTS idx_patient_profile_access_audit_logs_correlation
    ON customer.patient_profile_access_audit_logs (correlation_id)
    WHERE correlation_id IS NOT NULL;

COMMENT ON TABLE customer.patient_profile_access_audit_logs IS 'Audit log moi lan Clinic Admin doc ho so PII cua benh nhan.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.tenant_id IS 'Tenant so huu benh nhan va audit row.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.patient_id IS 'Benh nhan co ho so PII duoc doc.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.section IS 'Phan ho so benh nhan duoc mo trong UI.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.detail IS 'Boi canh ngan cua thao tac doc ho so.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.audit_reason IS 'Ly do audit bat buoc khi doc ho so PII.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.actor_id IS 'User/actor Clinic Admin thuc hien neu auth context cung cap.';
COMMENT ON COLUMN customer.patient_profile_access_audit_logs.correlation_id IS 'Correlation id de noi request voi Gateway va log.';
COMMENT ON INDEX customer.idx_patient_profile_access_audit_logs_tenant_patient_created IS 'Tang toc xem audit doc ho so theo tenant/benh nhan moi nhat.';
COMMENT ON INDEX customer.idx_patient_profile_access_audit_logs_correlation IS 'Tang toc tra cuu audit doc ho so theo correlation id.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/customer-service/src/CustomerService.Infrastructure/Migrations/0010_create_patient_clinical_records_and_prescriptions.sql
-- -----------------------------------------------------------------------------
-- Migration 0010: Tao bang ho so kham benh APSO, don thuoc dien tu va tep dinh kem cho Customer Service.
-- Idempotent: dung IF NOT EXISTS va ON CONFLICT DO NOTHING cho seed du lieu.

CREATE SCHEMA IF NOT EXISTS customer;

-- Ho so kham benh APSO gan voi benh nhan trong pham vi tenant.
CREATE TABLE IF NOT EXISTS customer.patient_clinical_records (
    -- Dinh danh ho so kham benh.
    id uuid NOT NULL,
    -- Tenant so huu benh nhan va ho so kham benh, bat buoc cho tenant isolation.
    tenant_id uuid NOT NULL,
    -- Benh nhan cua lan kham.
    patient_id uuid NOT NULL,
    -- Ma lan kham trong quy trinh phong kham.
    visit_code text NOT NULL,
    -- Tom tat ngan gon lan kham (chuyen khoa, gio kham, bac si).
    visit_summary text NOT NULL,
    -- Ten bac si phu trach kham.
    doctor_name text NOT NULL,
    -- Thoi diem kham theo UTC.
    visit_date timestamptz NOT NULL,
    -- Trang thai ho so: draft, in_review, signed hoac amended.
    status text NOT NULL DEFAULT 'draft',
    -- Noi dung muc A - Assessment (chan doan va danh gia).
    assessment_text text NOT NULL DEFAULT '',
    -- Noi dung muc P - Plan (ke hoach dieu tri va theo doi).
    plan_text text NOT NULL DEFAULT '',
    -- Noi dung muc S - Subjective (trieu chung chu quan).
    subjective_text text NOT NULL DEFAULT '',
    -- Noi dung muc O - Objective (ket qua kham khach quan).
    objective_text text NOT NULL DEFAULT '',
    -- Bac si da ky xac nhan ho so, null neu chua ky.
    signed_by text NULL,
    -- Thoi diem ky xac nhan ho so theo UTC, null neu chua ky.
    signed_at_utc timestamptz NULL,
    -- Thoi diem tao ho so theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat ho so gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_clinical_records PRIMARY KEY (id),
    CONSTRAINT fk_patient_clinical_records_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    CONSTRAINT ck_patient_clinical_records_status
        CHECK (status IN ('draft', 'in_review', 'signed', 'amended')),
    CONSTRAINT ck_patient_clinical_records_visit_code_not_blank
        CHECK (length(trim(visit_code)) > 0),
    CONSTRAINT ck_patient_clinical_records_visit_summary_not_blank
        CHECK (length(trim(visit_summary)) > 0),
    CONSTRAINT ck_patient_clinical_records_doctor_name_not_blank
        CHECK (length(trim(doctor_name)) > 0)
);

-- Tang toc truy van ho so kham moi nhat theo tenant va benh nhan.
CREATE INDEX IF NOT EXISTS idx_patient_clinical_records_tenant_patient_visit
    ON customer.patient_clinical_records (tenant_id, patient_id, visit_date DESC);

-- Don thuoc dien tu (e-Prescribe) gan voi ho so kham benh APSO.
CREATE TABLE IF NOT EXISTS customer.patient_prescriptions (
    -- Dinh danh don thuoc dien tu.
    id uuid NOT NULL,
    -- Tenant so huu don thuoc.
    tenant_id uuid NOT NULL,
    -- Ho so kham benh APSO cha.
    clinical_record_id uuid NOT NULL,
    -- Benh nhan duoc ke don.
    patient_id uuid NOT NULL,
    -- Bac si hoac nhan vien y te ke don.
    prescribed_by text NOT NULL,
    -- Chan doan lam sang gan voi don thuoc.
    diagnosis text NOT NULL DEFAULT '',
    -- Mang JSON danh sach thuoc: medicationName, dosage, frequency, durationDays, instructions.
    items_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Ghi chu bo sung cho benh nhan hoac nha thuoc.
    notes text NOT NULL DEFAULT '',
    -- Trang thai don thuoc: draft, active, dispensed hoac cancelled.
    status text NOT NULL DEFAULT 'active',
    -- Thoi diem tao don thuoc theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat don thuoc gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_prescriptions PRIMARY KEY (id),
    CONSTRAINT fk_patient_prescriptions_clinical_record
        FOREIGN KEY (clinical_record_id)
        REFERENCES customer.patient_clinical_records (id)
        ON DELETE CASCADE,
    CONSTRAINT fk_patient_prescriptions_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    CONSTRAINT ck_patient_prescriptions_items_array
        CHECK (jsonb_typeof(items_json) = 'array'),
    CONSTRAINT ck_patient_prescriptions_status
        CHECK (status IN ('draft', 'active', 'dispensed', 'cancelled')),
    CONSTRAINT ck_patient_prescriptions_prescribed_by_not_blank
        CHECK (length(trim(prescribed_by)) > 0)
);

-- Tang toc truy van don thuoc theo ho so kham trong tenant.
CREATE INDEX IF NOT EXISTS idx_patient_prescriptions_tenant_record
    ON customer.patient_prescriptions (tenant_id, clinical_record_id, created_at_utc DESC);

-- Metadata tep dinh kem can lam sang gan voi ho so kham benh.
CREATE TABLE IF NOT EXISTS customer.patient_record_attachments (
    -- Dinh danh tep dinh kem.
    id uuid NOT NULL,
    -- Tenant so huu tep dinh kem.
    tenant_id uuid NOT NULL,
    -- Ho so kham benh cha.
    clinical_record_id uuid NOT NULL,
    -- Ten tep hien thi.
    file_name text NOT NULL,
    -- MIME content type cua tep.
    content_type text NOT NULL,
    -- Kich thuoc tep tinh theo byte.
    file_size_bytes bigint NOT NULL DEFAULT 0,
    -- Khoa luu tru an toan cua tep.
    storage_key text NOT NULL,
    -- Nhom tai lieu, vi du diagnostic, imaging, lab.
    category text NOT NULL DEFAULT 'diagnostic',
    -- Nguoi tai tep len ho so.
    uploaded_by text NOT NULL,
    -- Thoi diem ghi nhan metadata tep theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_record_attachments PRIMARY KEY (id),
    CONSTRAINT fk_patient_record_attachments_clinical_record
        FOREIGN KEY (clinical_record_id)
        REFERENCES customer.patient_clinical_records (id)
        ON DELETE CASCADE,
    CONSTRAINT ck_patient_record_attachments_size_non_negative
        CHECK (file_size_bytes >= 0),
    CONSTRAINT ck_patient_record_attachments_file_name_not_blank
        CHECK (length(trim(file_name)) > 0),
    CONSTRAINT ck_patient_record_attachments_storage_key_not_blank
        CHECK (length(trim(storage_key)) > 0)
);

-- Tang toc truy van tep dinh kem theo ho so kham trong tenant.
CREATE INDEX IF NOT EXISTS idx_patient_record_attachments_tenant_record
    ON customer.patient_record_attachments (tenant_id, clinical_record_id);

COMMENT ON TABLE customer.patient_clinical_records IS 'Ho so kham benh APSO theo lan kham cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patient_clinical_records.tenant_id IS 'Tenant so huu ho so kham benh.';
COMMENT ON COLUMN customer.patient_clinical_records.patient_id IS 'Benh nhan cua lan kham.';
COMMENT ON COLUMN customer.patient_clinical_records.status IS 'Trang thai ho so: draft, in_review, signed hoac amended.';
COMMENT ON TABLE customer.patient_prescriptions IS 'Don thuoc dien tu (e-Prescribe) gan voi ho so kham benh APSO.';
COMMENT ON COLUMN customer.patient_prescriptions.items_json IS 'Mang JSONB danh sach thuoc gom medicationName, dosage, frequency, durationDays, instructions.';
COMMENT ON TABLE customer.patient_record_attachments IS 'Metadata tep dinh kem can lam sang gan voi ho so kham benh.';
COMMENT ON INDEX customer.idx_patient_clinical_records_tenant_patient_visit IS 'Tang toc doc ho so kham benh moi nhat theo tenant va benh nhan.';
COMMENT ON INDEX customer.idx_patient_prescriptions_tenant_record IS 'Tang toc doc don thuoc dien tu theo ho so kham.';
COMMENT ON INDEX customer.idx_patient_record_attachments_tenant_record IS 'Tang toc doc tep dinh kem theo ho so kham.';

-- Seed du lieu mau idempotent cho tenant mac dinh neu ton tai trong platform.tenants.
DO $$
DECLARE
    v_tenant_id uuid := 'b73f1d08-c105-4171-8e56-9b133c437de6';
    v_patient_id uuid;
    v_record_signed_id uuid := '9d2e5c10-7b1a-4d30-9f11-100000000001';
    v_record_review_id uuid := '9d2e5c10-7b1a-4d30-9f11-100000000002';
    v_record_draft_id uuid := '9d2e5c10-7b1a-4d30-9f11-100000000003';
BEGIN
    IF EXISTS (SELECT 1 FROM platform.tenants WHERE id = v_tenant_id) THEN
        SELECT id INTO v_patient_id
        FROM customer.patients
        WHERE tenant_id = v_tenant_id
        ORDER BY created_at ASC
        LIMIT 1;

        IF v_patient_id IS NULL THEN
            v_patient_id := '9d2e5c10-7b1a-4d30-9f11-000000000101';
            INSERT INTO customer.patients (
                id,
                tenant_id,
                full_name,
                gender,
                date_of_birth,
                phone,
                email,
                address,
                status,
                last_visit,
                total_visits,
                created_at,
                updated_at
            )
            VALUES (
                v_patient_id,
                v_tenant_id,
                'Nguyễn Minh Anh',
                'female',
                DATE '1992-05-14',
                '0901234501',
                'minhanh.nguyen@clinicos.demo',
                '128 Nguyễn Thị Minh Khai, Q.3, TP.HCM',
                'active',
                now() - interval '2 days',
                3,
                now() - interval '30 days',
                now()
            )
            ON CONFLICT (id) DO NOTHING;
        END IF;

        INSERT INTO customer.patient_clinical_records (
            id,
            tenant_id,
            patient_id,
            visit_code,
            visit_summary,
            doctor_name,
            visit_date,
            status,
            assessment_text,
            plan_text,
            subjective_text,
            objective_text,
            signed_by,
            signed_at_utc,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                v_record_signed_id,
                v_tenant_id,
                v_patient_id,
                'VIS-2026-0801',
                'Khám Nội tổng quát · Theo dõi huyết áp & mỡ máu',
                'BS. Trần Hoàng Nam',
                now() - interval '7 days',
                'signed',
                'Tăng huyết áp độ 1 ổn định với phác đồ hiện tại; rối loạn lipid máu nhẹ.',
                'Tiếp tục Amlodipine 5mg buổi sáng; kiểm soát chế độ ăn giảm muối, tái khám sau 30 ngày.',
                'Đau đầu nhẹ buổi sáng trong 3 ngày gần đây, không chóng mặt hay đau ngực.',
                'HA: 128/80 mmHg · Mạch: 76 l/phút · SpO2: 99% · BMI: 22.4 kg/m2.',
                'BS. Trần Hoàng Nam',
                now() - interval '7 days' + interval '25 minutes',
                now() - interval '7 days',
                now() - interval '7 days' + interval '25 minutes'
            ),
            (
                v_record_review_id,
                v_tenant_id,
                v_patient_id,
                'VIS-2026-0814',
                'Tái khám Tim mạch · Đọc kết quả sinh hóa máu',
                'BS. Lê Thu Hà',
                now() - interval '2 days',
                'in_review',
                'Chỉ số LDL-C giảm nhẹ so với lần trước; chức năng gan thận trong giới hạn bình thường.',
                'Chờ bác sĩ rà soát bổ sung liều Atorvastatin và xác nhận ký hồ sơ.',
                'Ngủ ngon hơn, hết cảm giác nặng đầu buổi sáng, tuân thủ uống thuốc đều đặn.',
                'HA: 122/78 mmHg · Mạch: 72 l/phút · LDL-C: 3.1 mmol/L · Creatinine: 74 umol/L.',
                NULL,
                NULL,
                now() - interval '2 days',
                now() - interval '1 day'
            ),
            (
                v_record_draft_id,
                v_tenant_id,
                v_patient_id,
                'VIS-2026-0820',
                'Khám Tai Mũi Họng · Viêm mũi dị ứng theo mùa',
                'BS. Phạm Gia Bảo',
                now() - interval '4 hours',
                'draft',
                'Theo dõi viêm mũi dị ứng thời tiết, chưa ghi nhận bội nhiễm xoang.',
                'Rửa mũi nước muối sinh lý 2 lần/ngày, cân nhắc kháng histamine thế hệ 2 nếu hắt hơi nhiều.',
                'Nghẹt mũi nhẹ và hắt hơi vào sáng sớm khi thời tiết chuyển lạnh.',
                'Niêm mạc mũi phù nề nhẹ, họng sạch, nhiệt độ 36.7°C.',
                NULL,
                NULL,
                now() - interval '4 hours',
                now() - interval '2 hours'
            )
        ON CONFLICT (id) DO NOTHING;

        INSERT INTO customer.patient_prescriptions (
            id,
            tenant_id,
            clinical_record_id,
            patient_id,
            prescribed_by,
            diagnosis,
            items_json,
            notes,
            status,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                '9d2e5c10-7b1a-4d30-9f11-200000000001',
                v_tenant_id,
                v_record_signed_id,
                v_patient_id,
                'BS. Trần Hoàng Nam',
                'Tăng huyết áp độ 1 · Rối loạn lipid máu',
                '[
                    {"medicationName":"Amlodipine 5mg","dosage":"1 viên","frequency":"1 lần/ngày (sáng)","durationDays":30,"instructions":"Uống sau ăn sáng, đo huyết áp mỗi sáng."},
                    {"medicationName":"Atorvastatin 10mg","dosage":"1 viên","frequency":"1 lần/ngày (tối)","durationDays":30,"instructions":"Uống trước khi ngủ, tránh bưởi chùm."}
                ]'::jsonb,
                'Không tự ý ngưng thuốc khi thấy huyết áp ổn định.',
                'active',
                now() - interval '7 days',
                now() - interval '7 days'
            ),
            (
                '9d2e5c10-7b1a-4d30-9f11-200000000002',
                v_tenant_id,
                v_record_review_id,
                v_patient_id,
                'BS. Lê Thu Hà',
                'Theo dõi rối loạn lipid máu',
                '[
                    {"medicationName":"Omega-3 1000mg","dosage":"1 viên","frequency":"1 lần/ngày","durationDays":30,"instructions":"Uống cùng bữa ăn chính."}
                ]'::jsonb,
                'Kết hợp vận động tối thiểu 30 phút/ngày.',
                'draft',
                now() - interval '2 days',
                now() - interval '1 day'
            )
        ON CONFLICT (id) DO NOTHING;

        INSERT INTO customer.patient_record_attachments (
            id,
            tenant_id,
            clinical_record_id,
            file_name,
            content_type,
            file_size_bytes,
            storage_key,
            category,
            uploaded_by,
            created_at_utc
        )
        VALUES
            (
                '9d2e5c10-7b1a-4d30-9f11-300000000001',
                v_tenant_id,
                v_record_signed_id,
                'ecg-12-lead-20260801.pdf',
                'application/pdf',
                248120,
                'tenants/b73f1d08-c105-4171-8e56-9b133c437de6/emr/ecg-12-lead-20260801.pdf',
                'diagnostic',
                'KTV. Võ Minh Tuấn',
                now() - interval '7 days'
            ),
            (
                '9d2e5c10-7b1a-4d30-9f11-300000000002',
                v_tenant_id,
                v_record_review_id,
                'lipid-panel-biochem-20260814.pdf',
                'application/pdf',
                184320,
                'tenants/b73f1d08-c105-4171-8e56-9b133c437de6/emr/lipid-panel-biochem-20260814.pdf',
                'lab',
                'XN. Nguyễn Thảo Vy',
                now() - interval '2 days'
            )
        ON CONFLICT (id) DO NOTHING;
    END IF;
END $$;

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0001_create_billing_read_model.sql
-- -----------------------------------------------------------------------------
-- Migration 0001: Tao read model billing read-only cho Owner Admin.
-- Rollback thu cong neu can: drop cac bang billing.usage_snapshots, billing.plan_changes,
-- billing.payments, billing.invoices, billing.tenant_billing_summaries sau khi da backup du lieu billing.

create schema if not exists billing;

-- Luu tong quan billing hien hanh cua tung tenant de Owner Admin xem nhanh.
create table if not exists billing.tenant_billing_summaries (
    -- Tenant so huu snapshot billing, dong thoi la khoa chinh cua read model.
    tenant_id uuid not null,
    -- Ma goi hien tai cua tenant.
    plan_code text not null,
    -- Ten hien thi cua goi hien tai.
    plan_name text not null,
    -- Doanh thu dinh ky hang thang du kien, dung numeric de khong mat chinh xac tien te.
    mrr numeric(12,2) not null,
    -- Tong tien chua thanh toan hien tai cua tenant.
    outstanding numeric(12,2) not null,
    -- Ngay du kien phat hanh hoa don tiep theo.
    next_invoice_date date not null,
    -- Nguon du lieu tra ve cho UI, mac dinh la read-model khi da co persistence.
    source text not null default 'read-model',
    -- Thoi diem tao snapshot theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat snapshot gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_billing_summaries primary key (tenant_id),
    -- Tien billing khong duoc am trong read model hien thi.
    constraint ck_tenant_billing_summaries_non_negative_amounts check (mrr >= 0 and outstanding >= 0)
);

-- Luu cac hoa don gan voi tenant trong read model billing.
create table if not exists billing.invoices (
    -- Dinh danh hoa don trong Billing Service.
    id uuid not null,
    -- Tenant so huu hoa don.
    tenant_id uuid not null,
    -- So hoa don hien thi cho Owner Admin.
    invoice_number text not null,
    -- Ngay phat hanh hoa don.
    issued_date date not null,
    -- Ngay den han thanh toan.
    due_date date not null,
    -- Tong tien tren hoa don.
    amount numeric(12,2) not null,
    -- Trang thai hoa don da chuan hoa cho UI.
    status text not null,
    -- Thoi diem tao row read model theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_invoices primary key (id),
    constraint fk_invoices_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id),
    -- So hoa don khong duoc trung trong cung tenant.
    constraint ux_billing_invoices_tenant_invoice_number unique (tenant_id, invoice_number),
    -- Tong tien hoa don khong duoc am.
    constraint ck_billing_invoices_amount_non_negative check (amount >= 0)
);

-- Query path Owner Admin: lay hoa don gan nhat cua tenant theo ngay den han.
create index if not exists idx_billing_invoices_tenant_due_date
    on billing.invoices (tenant_id, due_date desc);

-- Luu cac thanh toan gan voi tenant trong read model billing.
create table if not exists billing.payments (
    -- Dinh danh thanh toan trong Billing Service.
    id uuid not null,
    -- Tenant so huu thanh toan.
    tenant_id uuid not null,
    -- Thoi diem ghi nhan thanh toan theo UTC.
    paid_at_utc timestamptz not null,
    -- So tien da thanh toan.
    amount numeric(12,2) not null,
    -- Kenh/phuong thuc thanh toan da chuan hoa cho UI.
    method text not null,
    -- Trang thai thanh toan da chuan hoa cho UI.
    status text not null,
    constraint pk_payments primary key (id),
    constraint fk_payments_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id),
    -- So tien thanh toan khong duoc am.
    constraint ck_billing_payments_amount_non_negative check (amount >= 0)
);

-- Query path Owner Admin: lay thanh toan moi nhat cua tenant.
create index if not exists idx_billing_payments_tenant_paid_at
    on billing.payments (tenant_id, paid_at_utc desc);

-- Luu lich su doi goi gan nhat cua tenant.
create table if not exists billing.plan_changes (
    -- Dinh danh row lich su doi goi.
    id uuid not null,
    -- Tenant so huu lich su doi goi.
    tenant_id uuid not null,
    -- Thoi diem doi goi theo UTC.
    changed_at_utc timestamptz not null,
    -- Ma goi truoc do, null neu la gan dau tien.
    from_plan_code text null,
    -- Ma goi moi sau khi thay doi.
    to_plan_code text not null,
    -- Ly do nghiep vu hoac nguon thao tac doi goi.
    reason text not null,
    constraint pk_plan_changes primary key (id),
    constraint fk_plan_changes_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id)
);

-- Query path Owner Admin: lay lich su doi goi moi nhat cua tenant.
create index if not exists idx_billing_plan_changes_tenant_changed_at
    on billing.plan_changes (tenant_id, changed_at_utc desc);

-- Luu snapshot su dung module/tai nguyen cua tenant.
create table if not exists billing.usage_snapshots (
    -- Dinh danh row usage trong Billing Service.
    id uuid not null,
    -- Tenant so huu chi so usage.
    tenant_id uuid not null,
    -- Ten chi so usage, vi du active_staff.
    metric text not null,
    -- Gia tri da su dung.
    used_value numeric(14,2) not null,
    -- Gioi han cua goi, null neu khong gioi han.
    limit_value numeric(14,2) null,
    -- Don vi hien thi cua chi so usage.
    unit text not null,
    constraint pk_usage_snapshots primary key (id),
    constraint fk_usage_snapshots_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id),
    -- Moi tenant chi co mot row cho moi metric trong snapshot hien tai.
    constraint ux_billing_usage_snapshots_tenant_metric unique (tenant_id, metric),
    -- Gia tri usage khong duoc am.
    constraint ck_billing_usage_snapshots_used_non_negative check (used_value >= 0)
);

-- Query path Owner Admin: lay usage theo tenant va metric.
create index if not exists idx_billing_usage_snapshots_tenant_metric
    on billing.usage_snapshots (tenant_id, metric);

comment on table billing.tenant_billing_summaries is 'Snapshot tong quan billing hien hanh cua tung tenant cho Owner Admin.';
comment on column billing.tenant_billing_summaries.tenant_id is 'Tenant so huu snapshot billing.';
comment on column billing.tenant_billing_summaries.plan_code is 'Ma goi hien tai cua tenant.';
comment on column billing.tenant_billing_summaries.plan_name is 'Ten hien thi cua goi hien tai.';
comment on column billing.tenant_billing_summaries.mrr is 'Doanh thu dinh ky hang thang du kien cua tenant.';
comment on column billing.tenant_billing_summaries.outstanding is 'Tong tien chua thanh toan cua tenant.';
comment on column billing.tenant_billing_summaries.next_invoice_date is 'Ngay du kien phat hanh hoa don tiep theo.';
comment on column billing.tenant_billing_summaries.source is 'Nguon du lieu billing response, mac dinh read-model khi da persist.';
comment on constraint ck_tenant_billing_summaries_non_negative_amounts on billing.tenant_billing_summaries is 'Dam bao cac tong tien billing khong am.';

comment on table billing.invoices is 'Hoa don read-only cua tenant trong Billing Service.';
comment on column billing.invoices.tenant_id is 'Tenant so huu hoa don.';
comment on column billing.invoices.invoice_number is 'So hoa don hien thi cho Owner Admin.';
comment on column billing.invoices.amount is 'Tong tien tren hoa don.';
comment on constraint ux_billing_invoices_tenant_invoice_number on billing.invoices is 'Dam bao so hoa don khong trung trong cung tenant.';
comment on index billing.idx_billing_invoices_tenant_due_date is 'Tang toc lay hoa don gan nhat theo tenant va due_date.';

comment on table billing.payments is 'Thanh toan read-only cua tenant trong Billing Service.';
comment on column billing.payments.tenant_id is 'Tenant so huu thanh toan.';
comment on column billing.payments.paid_at_utc is 'Thoi diem ghi nhan thanh toan theo UTC.';
comment on column billing.payments.method is 'Kenh hoac phuong thuc thanh toan da chuan hoa.';
comment on index billing.idx_billing_payments_tenant_paid_at is 'Tang toc lay thanh toan moi nhat theo tenant.';

comment on table billing.plan_changes is 'Lich su thay doi goi cua tenant trong Billing Service.';
comment on column billing.plan_changes.tenant_id is 'Tenant so huu lich su doi goi.';
comment on column billing.plan_changes.changed_at_utc is 'Thoi diem tenant doi goi theo UTC.';
comment on column billing.plan_changes.reason is 'Ly do nghiep vu hoac nguon thao tac doi goi.';
comment on index billing.idx_billing_plan_changes_tenant_changed_at is 'Tang toc lay lich su doi goi moi nhat theo tenant.';

comment on table billing.usage_snapshots is 'Snapshot usage cua tenant de doi chieu voi gioi han goi billing.';
comment on column billing.usage_snapshots.tenant_id is 'Tenant so huu chi so usage.';
comment on column billing.usage_snapshots.metric is 'Ten chi so usage trong Billing Service.';
comment on column billing.usage_snapshots.used_value is 'Gia tri da su dung cua metric.';
comment on column billing.usage_snapshots.limit_value is 'Gioi han cua goi cho metric, null neu khong gioi han.';
comment on constraint ux_billing_usage_snapshots_tenant_metric on billing.usage_snapshots is 'Dam bao moi tenant chi co mot snapshot cho moi metric.';
comment on index billing.idx_billing_usage_snapshots_tenant_metric is 'Tang toc doc usage theo tenant va metric.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0002_create_billing_operation_requests.sql
-- -----------------------------------------------------------------------------
-- Migration 0002: Tao bang operation-intent billing cho cac thao tac Owner Admin.
-- Rollback thu cong neu can: drop table billing.operation_requests sau khi da backup audit billing.

create schema if not exists billing;

-- Luu cac yeu cau thao tac billing do Owner Admin tao, chua thuc thi side effect ngoai Billing Service.
create table if not exists billing.operation_requests (
    -- Dinh danh operation-intent trong Billing Service.
    id uuid not null,
    -- Tenant so huu operation-intent.
    tenant_id uuid not null,
    -- Loai thao tac: export, reminder, refund, plan-change, suspension-review.
    operation_type text not null,
    -- Trang thai hien tai cua operation, mac dinh queued de worker tuong lai xu ly.
    status text not null default 'queued',
    -- Hoa don lien quan neu thao tac can invoice cu the.
    invoice_id uuid null,
    -- Ma goi dich den neu thao tac la doi goi.
    target_plan_code text null,
    -- Actor Owner Admin tao yeu cau.
    requested_by text not null,
    -- Ly do nghiep vu bat buoc de audit.
    reason text not null,
    -- Metadata mo rong cho provider/worker tuong lai, khong chua secret.
    metadata_json jsonb not null default '{}'::jsonb,
    -- Thoi diem tao operation theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat operation gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_billing_operation_requests primary key (id),
    constraint ck_billing_operation_requests_type check (operation_type in ('export', 'reminder', 'refund', 'plan-change', 'suspension-review')),
    constraint ck_billing_operation_requests_status check (status in ('queued', 'processing', 'completed', 'failed', 'cancelled')),
    constraint ck_billing_operation_requests_reason_not_blank check (length(btrim(reason)) > 0),
    constraint ck_billing_operation_requests_requested_by_not_blank check (length(btrim(requested_by)) > 0)
);

-- Query path Owner Admin: doc cac operation moi nhat cua tenant.
create index if not exists idx_billing_operation_requests_tenant_created_at
    on billing.operation_requests (tenant_id, created_at_utc desc);

-- Query path worker/Owner Admin: loc operation theo tenant, loai va trang thai.
create index if not exists idx_billing_operation_requests_tenant_type_status
    on billing.operation_requests (tenant_id, operation_type, status);

comment on table billing.operation_requests is 'Operation-intent billing tenant-scoped do Owner Admin tao, chua thuc thi side effect ngoai Billing Service.';
comment on column billing.operation_requests.tenant_id is 'Tenant so huu operation-intent billing.';
comment on column billing.operation_requests.operation_type is 'Loai thao tac billing: export, reminder, refund, plan-change, suspension-review.';
comment on column billing.operation_requests.status is 'Trang thai xu ly operation-intent.';
comment on column billing.operation_requests.invoice_id is 'Hoa don lien quan neu co.';
comment on column billing.operation_requests.target_plan_code is 'Ma goi dich den neu operation la doi goi.';
comment on column billing.operation_requests.requested_by is 'Actor Owner Admin tao operation-intent.';
comment on column billing.operation_requests.reason is 'Ly do nghiep vu dung cho audit.';
comment on column billing.operation_requests.metadata_json is 'Metadata mo rong cho worker tuong lai, khong chua secret.';
comment on index billing.idx_billing_operation_requests_tenant_created_at is 'Tang toc doc operation billing moi nhat theo tenant.';
comment on index billing.idx_billing_operation_requests_tenant_type_status is 'Tang toc loc operation billing theo tenant, loai va trang thai.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0003_allow_billing_refund_operation_requests.sql
-- -----------------------------------------------------------------------------
-- Mo rong operation-intent billing de Owner Admin co the ghi nhan refund request provider-free.
-- Rollback thu cong neu can: xoa/cancel cac operation_type='refund' roi doi lai check constraint cu.

-- Check constraint cu khong cho refund; drop/add lai idempotent de runtime da apply 0002 van cap nhat duoc.
alter table if exists billing.operation_requests
    drop constraint if exists ck_billing_operation_requests_type;

alter table if exists billing.operation_requests
    add constraint ck_billing_operation_requests_type
        check (operation_type in ('export', 'reminder', 'refund', 'plan-change', 'suspension-review'));

comment on constraint ck_billing_operation_requests_type on billing.operation_requests
    is 'Gioi han operation billing provider-free: export, reminder, refund, plan-change, suspension-review.';

comment on column billing.operation_requests.operation_type
    is 'Loai thao tac billing: export, reminder, refund, plan-change, suspension-review.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0004_create_billing_refund_ledger.sql
-- -----------------------------------------------------------------------------
-- Migration 0004: Tao ledger refund provider-free cho Owner Admin theo doi yeu cau refund.
-- Rollback thu cong neu can: drop table billing.refund_ledger sau khi da backup audit refund.

create schema if not exists billing;

-- Luu ledger refund do operation-intent refund tao ra, chua goi payment provider reversal.
create table if not exists billing.refund_ledger (
    -- Dinh danh row refund ledger trong Billing Service.
    id uuid not null,
    -- Tenant so huu refund ledger.
    tenant_id uuid not null,
    -- Operation-intent refund goc tao ra ledger nay.
    operation_request_id uuid not null,
    -- Hoa don duoc yeu cau refund.
    invoice_id uuid not null,
    -- So tien snapshot tu invoice read model neu co, null neu invoice chua seed trong Billing Service.
    requested_amount numeric(12,2) null,
    -- Trang thai xu ly refund trong ledger provider-free.
    status text not null default 'requested',
    -- Actor Owner Admin tao refund request.
    requested_by text not null,
    -- Ly do nghiep vu bat buoc de audit refund.
    reason text not null,
    -- Ma tham chieu provider neu worker tuong lai da xu ly, khong chua secret.
    provider_reference text null,
    -- Metadata mo rong cho worker/provider tuong lai, khong chua secret.
    metadata_json jsonb not null default '{}'::jsonb,
    -- Thoi diem tao ledger theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat ledger gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_billing_refund_ledger primary key (id),
    constraint fk_billing_refund_ledger_operation_request
        foreign key (operation_request_id) references billing.operation_requests (id),
    constraint ux_billing_refund_ledger_operation_request unique (operation_request_id),
    constraint ck_billing_refund_ledger_status check (status in ('requested', 'processing', 'settled', 'failed', 'cancelled')),
    constraint ck_billing_refund_ledger_amount_non_negative check (requested_amount is null or requested_amount >= 0),
    constraint ck_billing_refund_ledger_reason_not_blank check (length(btrim(reason)) > 0),
    constraint ck_billing_refund_ledger_requested_by_not_blank check (length(btrim(requested_by)) > 0)
);

-- Query path Owner Admin: doc refund ledger moi nhat cua tenant.
create index if not exists idx_billing_refund_ledger_tenant_created_at
    on billing.refund_ledger (tenant_id, created_at_utc desc);

-- Query path worker/Owner Admin: loc refund ledger theo tenant va trang thai.
create index if not exists idx_billing_refund_ledger_tenant_status
    on billing.refund_ledger (tenant_id, status);

-- Query path Owner Admin: doi chieu refund theo hoa don trong mot tenant.
create index if not exists idx_billing_refund_ledger_tenant_invoice
    on billing.refund_ledger (tenant_id, invoice_id);

comment on table billing.refund_ledger is 'Ledger refund tenant-scoped provider-free cho Owner Admin theo doi yeu cau refund.';
comment on column billing.refund_ledger.tenant_id is 'Tenant so huu refund ledger.';
comment on column billing.refund_ledger.operation_request_id is 'Operation-intent refund goc tao ra row ledger.';
comment on column billing.refund_ledger.invoice_id is 'Hoa don duoc yeu cau refund.';
comment on column billing.refund_ledger.requested_amount is 'So tien snapshot tu invoice read model neu co.';
comment on column billing.refund_ledger.status is 'Trang thai xu ly refund provider-free.';
comment on column billing.refund_ledger.requested_by is 'Actor Owner Admin tao refund request.';
comment on column billing.refund_ledger.reason is 'Ly do nghiep vu dung cho audit refund.';
comment on column billing.refund_ledger.provider_reference is 'Ma tham chieu provider neu worker sau nay da xu ly.';
comment on constraint ux_billing_refund_ledger_operation_request on billing.refund_ledger is 'Dam bao moi operation-intent refund chi tao mot row ledger.';
comment on index billing.idx_billing_refund_ledger_tenant_created_at is 'Tang toc doc refund ledger moi nhat theo tenant.';
comment on index billing.idx_billing_refund_ledger_tenant_status is 'Tang toc loc refund ledger theo tenant va trang thai.';
comment on index billing.idx_billing_refund_ledger_tenant_invoice is 'Tang toc doi chieu refund theo hoa don trong mot tenant.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0005_create_billing_refund_provider_outbox.sql
-- -----------------------------------------------------------------------------
-- Migration 0005: Tao refund provider outbox de worker payment provider xu ly sau, chua goi provider that.
-- Rollback thu cong neu can: drop table billing.refund_provider_outbox sau khi da backup audit refund.

create schema if not exists billing;

-- Luu intent goi payment provider cho refund, tach khoi request lifecycle va khong chua secret/provider raw payload.
create table if not exists billing.refund_provider_outbox (
    -- Dinh danh outbox row cho worker claim va audit.
    id uuid not null,
    -- Tenant so huu refund provider outbox.
    tenant_id uuid not null,
    -- Operation-intent refund goc da duoc Owner Admin tao.
    operation_request_id uuid not null,
    -- Refund ledger row tuong ung voi outbox nay.
    refund_ledger_id uuid not null,
    -- Hoa don can refund theo read model Billing Service.
    invoice_id uuid not null,
    -- Payload an toan cho worker/provider, khong chua secret hoac raw provider token.
    provider_payload_json jsonb not null,
    -- Trang thai provider-free ban dau; worker payment provider se cap nhat o slice rieng.
    status text not null default 'queued-provider-free',
    -- Ma tham chieu provider neu worker sau nay da xu ly.
    provider_reference text null,
    -- So lan worker da thu xu ly row nay.
    attempt_count integer not null default 0,
    -- Thoi diem tiep theo worker duoc phep thu lai.
    next_attempt_at_utc timestamptz null,
    -- Thoi diem worker claim row; null nghia la chua co worker xu ly.
    claimed_at_utc timestamptz null,
    -- Thoi diem worker hoan tat hoac danh dau failed.
    completed_at_utc timestamptz null,
    -- Loi an toan gan nhat neu provider worker fail.
    last_error text null,
    -- Thoi diem queue outbox theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat outbox gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_billing_refund_provider_outbox primary key (id),
    constraint fk_billing_refund_provider_outbox_operation_request
        foreign key (operation_request_id) references billing.operation_requests (id),
    constraint fk_billing_refund_provider_outbox_refund_ledger
        foreign key (refund_ledger_id) references billing.refund_ledger (id),
    constraint ux_billing_refund_provider_outbox_operation_request unique (operation_request_id),
    constraint ck_billing_refund_provider_outbox_status check (status in ('queued-provider-free', 'claimed', 'sent', 'failed', 'cancelled')),
    constraint ck_billing_refund_provider_outbox_attempt_count check (attempt_count >= 0),
    constraint ck_billing_refund_provider_outbox_payload_object check (jsonb_typeof(provider_payload_json) = 'object')
);

-- Query worker chinh: tim refund outbox dang cho xu ly theo tenant/status va lich retry.
create index if not exists idx_billing_refund_provider_outbox_claim
    on billing.refund_provider_outbox (tenant_id, status, next_attempt_at_utc, created_at_utc)
    where status = 'queued-provider-free';

-- Query van hanh: doc refund provider outbox moi nhat cua tenant.
create index if not exists idx_billing_refund_provider_outbox_tenant_created_at
    on billing.refund_provider_outbox (tenant_id, created_at_utc desc);

-- Query truy vet: doi chieu outbox theo refund ledger.
create index if not exists idx_billing_refund_provider_outbox_refund_ledger
    on billing.refund_provider_outbox (refund_ledger_id);

comment on table billing.refund_provider_outbox is 'Outbox provider-free cho worker payment provider xu ly refund tenant-scoped o slice sau.';
comment on column billing.refund_provider_outbox.tenant_id is 'Tenant so huu refund provider outbox.';
comment on column billing.refund_provider_outbox.operation_request_id is 'Operation-intent refund goc tao ra outbox row.';
comment on column billing.refund_provider_outbox.refund_ledger_id is 'Refund ledger row tuong ung voi outbox nay.';
comment on column billing.refund_provider_outbox.provider_payload_json is 'Payload an toan cho worker/provider, khong chua secret hoac token provider.';
comment on column billing.refund_provider_outbox.status is 'Trang thai provider-free cua refund outbox.';
comment on constraint ux_billing_refund_provider_outbox_operation_request on billing.refund_provider_outbox is 'Dam bao moi operation-intent refund chi queue mot provider outbox row.';
comment on index billing.idx_billing_refund_provider_outbox_claim is 'Tang toc worker claim refund outbox dang queued-provider-free.';
comment on index billing.idx_billing_refund_provider_outbox_tenant_created_at is 'Tang toc doc refund provider outbox moi nhat theo tenant.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/billing-service/src/BillingService.Infrastructure/Migrations/0006_create_clinic_patient_billing.sql
-- -----------------------------------------------------------------------------
-- Migration 0006: Tao bang thu ngan phong kham (hoa don benh nhan & giao dich thanh toan).
-- Tach biet hoan toan voi billing SaaS cap Owner (billing.tenant_billing_summaries, billing.invoices, billing.payments).
-- Idempotent: dung IF NOT EXISTS va ON CONFLICT DO NOTHING cho seed du lieu.

CREATE SCHEMA IF NOT EXISTS billing;

-- Hoa don thu phi benh nhan tai quay thu ngan phong kham, tenant-owned.
CREATE TABLE IF NOT EXISTS billing.clinic_patient_invoices (
    -- Dinh danh hoa don benh nhan.
    id uuid NOT NULL,
    -- Tenant phong kham so huu hoa don.
    tenant_id uuid NOT NULL,
    -- So hoa don duy nhat trong pham vi tenant, vi du INV-2026-0584.
    invoice_number text NOT NULL,
    -- Dinh danh benh nhan neu gan voi ho so Customer Service.
    patient_id uuid NULL,
    -- Ten benh nhan hien thi tren hoa don.
    patient_name text NOT NULL,
    -- Dinh danh lich hen lien quan neu co.
    appointment_id uuid NULL,
    -- Ngay phat hanh hoa don.
    issued_date date NOT NULL,
    -- Ngay den han thanh toan neu co.
    due_date date NULL,
    -- Tong tien truoc chiet khau tinh bang VND.
    subtotal_vnd bigint NOT NULL,
    -- So tien giam gia tinh bang VND.
    discount_vnd bigint NOT NULL DEFAULT 0,
    -- Tong tien phai thanh toan sau chiet khau tinh bang VND.
    total_vnd bigint NOT NULL,
    -- Tong tien da thu thuc te tinh bang VND.
    paid_vnd bigint NOT NULL DEFAULT 0,
    -- Trang thai hoa don: pending, paid, partially_paid, overdue, refunded hoac void.
    status text NOT NULL DEFAULT 'pending',
    -- Mang JSONB danh sach hang muc dich vu: description, quantity, unitPriceVnd, lineTotalVnd, serviceId.
    line_items_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Ghi chu kem theo hoa don.
    notes text NOT NULL DEFAULT '',
    -- Thoi diem tao hoa don theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat hoa don gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_clinic_patient_invoices PRIMARY KEY (id),
    CONSTRAINT ux_clinic_patient_invoices_tenant_number UNIQUE (tenant_id, invoice_number),
    CONSTRAINT ck_clinic_patient_invoices_subtotal CHECK (subtotal_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_discount CHECK (discount_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_total CHECK (total_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_paid CHECK (paid_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_status
        CHECK (status IN ('pending', 'paid', 'partially_paid', 'overdue', 'refunded', 'void')),
    CONSTRAINT ck_clinic_patient_invoices_line_items_array
        CHECK (jsonb_typeof(line_items_json) = 'array'),
    CONSTRAINT ck_clinic_patient_invoices_patient_name_not_blank
        CHECK (length(trim(patient_name)) > 0)
);

-- Tang toc danh sach hoa don theo tenant va ngay phat hanh moi nhat.
CREATE INDEX IF NOT EXISTS idx_clinic_patient_invoices_tenant_issued
    ON billing.clinic_patient_invoices (tenant_id, issued_date DESC, created_at_utc DESC);

-- Giao dich thu tien / hoan tien cua benh nhan tai phong kham, tenant-owned.
CREATE TABLE IF NOT EXISTS billing.clinic_patient_payments (
    -- Dinh danh giao dich thanh toan.
    id uuid NOT NULL,
    -- Tenant phong kham so huu giao dich.
    tenant_id uuid NOT NULL,
    -- So phieu thu duy nhat trong pham vi tenant, vi du PAY-2026-019.
    payment_number text NOT NULL,
    -- Hoa don duoc thanh toan.
    invoice_id uuid NOT NULL,
    -- Ten benh nhan thuc hien thanh toan.
    patient_name text NOT NULL,
    -- Phuong thuc thanh toan: Cash, VietQR, VNPay, MoMo, Card hoac Insurance.
    method text NOT NULL,
    -- So tien giao dich tinh bang VND (> 0).
    amount_vnd bigint NOT NULL,
    -- Trang thai giao dich: matched, pending, refund_requested hoac refunded.
    status text NOT NULL DEFAULT 'matched',
    -- Thoi diem thu tien theo UTC.
    collected_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Ma tham chieu giao dich ben thu ba neu co.
    reference_code text NULL,
    -- Ghi chu thu ngan hoac doi soat.
    note text NOT NULL DEFAULT '',
    -- Ly do hoan tien neu giao dich co yeu cau hoan.
    refund_reason text NULL,
    -- Thoi diem tao giao dich theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat giao dich gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_clinic_patient_payments PRIMARY KEY (id),
    CONSTRAINT fk_clinic_patient_payments_invoice
        FOREIGN KEY (invoice_id)
        REFERENCES billing.clinic_patient_invoices (id)
        ON DELETE CASCADE,
    CONSTRAINT ux_clinic_patient_payments_tenant_number UNIQUE (tenant_id, payment_number),
    CONSTRAINT ck_clinic_patient_payments_method
        CHECK (method IN ('Cash', 'VietQR', 'VNPay', 'MoMo', 'Card', 'Insurance')),
    CONSTRAINT ck_clinic_patient_payments_amount CHECK (amount_vnd > 0),
    CONSTRAINT ck_clinic_patient_payments_status
        CHECK (status IN ('matched', 'pending', 'refund_requested', 'refunded')),
    CONSTRAINT ck_clinic_patient_payments_patient_name_not_blank
        CHECK (length(trim(patient_name)) > 0)
);

-- Tang toc danh sach giao dich thu ngan theo tenant va thoi diem thu tien moi nhat.
CREATE INDEX IF NOT EXISTS idx_clinic_patient_payments_tenant_collected
    ON billing.clinic_patient_payments (tenant_id, collected_at_utc DESC);

COMMENT ON TABLE billing.clinic_patient_invoices IS 'Hoa don benh nhan tai quay thu ngan phong kham, tach biet voi billing SaaS cap Owner.';
COMMENT ON COLUMN billing.clinic_patient_invoices.tenant_id IS 'Tenant so huu hoa don benh nhan.';
COMMENT ON COLUMN billing.clinic_patient_invoices.line_items_json IS 'Mang JSONB chi tiet cac hang muc dich vu trong hoa don.';
COMMENT ON TABLE billing.clinic_patient_payments IS 'Giao dich thanh toan va hoan tien benh nhan tai phong kham.';
COMMENT ON COLUMN billing.clinic_patient_payments.invoice_id IS 'Hoa don benh nhan tuong ung.';
COMMENT ON INDEX billing.idx_clinic_patient_invoices_tenant_issued IS 'Tang toc truy van hoa don benh nhan theo tenant va ngay phat hanh.';
COMMENT ON INDEX billing.idx_clinic_patient_payments_tenant_collected IS 'Tang toc truy van giao dich thu ngan theo tenant va thoi gian thu.';

-- Seed du lieu mau idempotent cho tenant mac dinh neu ton tai trong platform.tenants.
DO $$
DECLARE
    v_tenant_id uuid := 'b73f1d08-c105-4171-8e56-9b133c437de6';
    v_inv_paid uuid := '8c1a4b20-6f22-4b10-8a22-100000000001';
    v_inv_partial uuid := '8c1a4b20-6f22-4b10-8a22-100000000002';
    v_inv_pending uuid := '8c1a4b20-6f22-4b10-8a22-100000000003';
    v_inv_refund_req uuid := '8c1a4b20-6f22-4b10-8a22-100000000004';
BEGIN
    IF EXISTS (SELECT 1 FROM platform.tenants WHERE id = v_tenant_id) THEN
        INSERT INTO billing.clinic_patient_invoices (
            id,
            tenant_id,
            invoice_number,
            patient_id,
            patient_name,
            appointment_id,
            issued_date,
            due_date,
            subtotal_vnd,
            discount_vnd,
            total_vnd,
            paid_vnd,
            status,
            line_items_json,
            notes,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                v_inv_paid,
                v_tenant_id,
                'INV-2026-0581',
                NULL,
                'Nguyễn Minh Anh',
                NULL,
                (now() - interval '3 days')::date,
                (now() + interval '4 days')::date,
                650000,
                50000,
                600000,
                600000,
                'paid',
                '[
                    {"description":"Khám Nội tổng quát chuyên sâu","quantity":1,"unitPriceVnd":350000,"lineTotalVnd":350000},
                    {"description":"Điện tâm đồ 12 chuyển đạo","quantity":1,"unitPriceVnd":300000,"lineTotalVnd":300000}
                ]'::jsonb,
                'Thanh toán đủ qua VietQR tại quầy.',
                now() - interval '3 days',
                now() - interval '3 days'
            ),
            (
                v_inv_partial,
                v_tenant_id,
                'INV-2026-0582',
                NULL,
                'Trần Quốc Bảo',
                NULL,
                (now() - interval '1 day')::date,
                (now() + interval '7 days')::date,
                1400000,
                100000,
                1300000,
                800000,
                'partially_paid',
                '[
                    {"description":"Gói xét nghiệm sinh hóa & mỡ máu","quantity":1,"unitPriceVnd":950000,"lineTotalVnd":950000},
                    {"description":"Siêu âm ổ bụng tổng quát","quantity":1,"unitPriceVnd":450000,"lineTotalVnd":450000}
                ]'::jsonb,
                'Đã tạm ứng 800.000đ, phần còn lại thanh toán khi nhận kết quả.',
                now() - interval '1 day',
                now() - interval '1 day'
            ),
            (
                v_inv_pending,
                v_tenant_id,
                'INV-2026-0583',
                NULL,
                'Lê Thị Hồng Nhung',
                NULL,
                now()::date,
                (now() + interval '7 days')::date,
                420000,
                0,
                420000,
                0,
                'pending',
                '[
                    {"description":"Khám Tai Mũi Họng & nội soi","quantity":1,"unitPriceVnd":420000,"lineTotalVnd":420000}
                ]'::jsonb,
                'Chờ thanh toán tại quầy thu ngân.',
                now() - interval '2 hours',
                now() - interval '2 hours'
            ),
            (
                v_inv_refund_req,
                v_tenant_id,
                'INV-2026-0584',
                NULL,
                'Phạm Văn Khải',
                NULL,
                (now() - interval '2 days')::date,
                (now() + interval '5 days')::date,
                500000,
                0,
                500000,
                500000,
                'paid',
                '[
                    {"description":"Chụp X-Quang ngực thẳng","quantity":1,"unitPriceVnd":500000,"lineTotalVnd":500000}
                ]'::jsonb,
                'Bệnh nhân yêu cầu hoàn phí do đổi lịch chụp.',
                now() - interval '2 days',
                now() - interval '1 day'
            )
        ON CONFLICT (tenant_id, invoice_number) DO NOTHING;

        INSERT INTO billing.clinic_patient_payments (
            id,
            tenant_id,
            payment_number,
            invoice_id,
            patient_name,
            method,
            amount_vnd,
            status,
            collected_at_utc,
            reference_code,
            note,
            refund_reason,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                '8c1a4b20-6f22-4b10-8a22-200000000001',
                v_tenant_id,
                'PAY-2026-0191',
                v_inv_paid,
                'Nguyễn Minh Anh',
                'VietQR',
                600000,
                'matched',
                now() - interval '3 days',
                'VQR-202605-8812',
                'Khớp sao kê tự động qua VietQR.',
                NULL,
                now() - interval '3 days',
                now() - interval '3 days'
            ),
            (
                '8c1a4b20-6f22-4b10-8a22-200000000002',
                v_tenant_id,
                'PAY-2026-0192',
                v_inv_partial,
                'Trần Quốc Bảo',
                'Cash',
                800000,
                'matched',
                now() - interval '1 day',
                NULL,
                'Thu tiền mặt tạm ứng đợt 1.',
                NULL,
                now() - interval '1 day',
                now() - interval '1 day'
            ),
            (
                '8c1a4b20-6f22-4b10-8a22-200000000003',
                v_tenant_id,
                'PAY-2026-0193',
                v_inv_refund_req,
                'Phạm Văn Khải',
                'VNPay',
                500000,
                'refund_requested',
                now() - interval '2 days',
                'VNP-202605-4410',
                'Chờ kế toán xác nhận hoàn tiền.',
                'Bệnh nhân hủy chỉ định X-Quang trước khi thực hiện.',
                now() - interval '2 days',
                now() - interval '1 day'
            )
        ON CONFLICT (tenant_id, payment_number) DO NOTHING;
    END IF;
END $$;

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0001_create_tenant_notifications.sql
-- -----------------------------------------------------------------------------
-- Tạo read-model notification tenant-scoped và audit mark-read cho Clinic Admin inbox.
create schema if not exists notification;

-- Lưu notification inbox theo tenant; delivery provider/realtime fan-out nằm ngoài migration này.
create table if not exists notification.tenant_notifications (
    -- Định danh notification dùng trong API mark-read.
    id uuid not null,
    -- Tenant sở hữu notification và là điều kiện bắt buộc trong mọi query.
    tenant_id uuid not null,
    -- Tiêu đề ngắn hiển thị trong inbox Clinic Admin.
    title text not null,
    -- Nội dung preview an toàn, không chứa secret/provider payload thô.
    message text not null,
    -- Nhóm notification để UI filter nhanh.
    type text not null,
    -- Tone UI gợi ý cho frontend.
    tone text not null default 'info',
    -- Nhãn icon ngắn để UI có fallback khi chưa có icon provider.
    icon text not null default 'i',
    -- Thời điểm tạo notification theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm đã đọc; null nghĩa là chưa đọc.
    read_at_utc timestamptz null,
    -- Thời điểm cập nhật read-state gần nhất.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_notifications primary key (id),
    -- Chỉ cho phép các nhóm notification đang được UI/handler hỗ trợ.
    constraint ck_tenant_notifications_type check (type in ('booking', 'payment', 'alert')),
    -- Tone giới hạn để frontend không phải xử lý giá trị tùy tiện từ provider.
    constraint ck_tenant_notifications_tone check (tone in ('success', 'payment', 'danger', 'warning', 'info'))
);

-- Query chính: tenant + unread/filter + sort theo thời gian mới nhất.
create index if not exists idx_tenant_notifications_tenant_unread_created
    on notification.tenant_notifications (tenant_id, read_at_utc, created_at_utc desc);

-- Query filter theo nhóm notification trong inbox.
create index if not exists idx_tenant_notifications_tenant_type_created
    on notification.tenant_notifications (tenant_id, type, created_at_utc desc);

-- Lưu audit mỗi lần Clinic Admin đánh dấu notification đã đọc.
create table if not exists notification.tenant_notification_read_audit_logs (
    -- Định danh audit event.
    id uuid not null,
    -- Tenant sở hữu notification được thao tác.
    tenant_id uuid not null,
    -- Danh sách notification id đã được client chọn; mảng rỗng nghĩa là mark all unread.
    notification_ids_json jsonb not null default '[]'::jsonb,
    -- Số notification thực sự chuyển trạng thái từ unread sang read.
    marked_read integer not null,
    -- Lý do audit do client/handler bắt buộc truyền.
    audit_reason text not null,
    -- Actor thao tác nếu auth context có thể resolve.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway/Notification Service.
    correlation_id text null,
    -- Thời điểm tạo audit theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_read_audit_logs primary key (id),
    -- Audit không được ghi số âm dù không có notification nào cần cập nhật.
    constraint ck_tenant_notification_read_audit_logs_marked_read check (marked_read >= 0),
    -- notification_ids_json phải là JSON array để dễ đối chiếu thao tác hàng loạt.
    constraint ck_tenant_notification_read_audit_logs_ids_array check (jsonb_typeof(notification_ids_json) = 'array')
);

-- Query audit theo tenant và thời gian gần nhất.
create index if not exists idx_tenant_notification_read_audit_logs_tenant_created
    on notification.tenant_notification_read_audit_logs (tenant_id, created_at_utc desc);

comment on schema notification is 'Schema sở hữu read-model notification và read-state audit của Notification Service.';
comment on table notification.tenant_notifications is 'Lưu notification inbox tenant-scoped cho Clinic Admin.';
comment on column notification.tenant_notifications.tenant_id is 'Tenant sở hữu notification; mọi query đọc/ghi phải filter theo cột này.';
comment on column notification.tenant_notifications.read_at_utc is 'Thời điểm notification được đánh dấu đã đọc; null là chưa đọc.';
comment on table notification.tenant_notification_read_audit_logs is 'Lưu audit mark-read notification để truy vết thao tác Clinic Admin.';
comment on column notification.tenant_notification_read_audit_logs.audit_reason is 'Lý do nghiệp vụ bắt buộc khi thay đổi read-state notification.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0002_create_tenant_notification_preferences.sql
-- -----------------------------------------------------------------------------
-- Tạo bảng preference notification tenant-scoped để Clinic Admin lưu cấu hình kênh, digest và quiet hours.
create schema if not exists notification;

-- Lưu cấu hình notification theo từng sự kiện trong tenant; provider delivery đọc bảng này ở worker/provider slice sau.
create table if not exists notification.tenant_notification_preferences (
    -- Định danh dòng preference dùng cho audit và truy vết.
    id uuid not null,
    -- Tenant sở hữu preference; mọi route đọc/ghi phải filter theo cột này.
    tenant_id uuid not null,
    -- Mã sự kiện nghiệp vụ được UI và handler whitelist.
    event_id text not null,
    -- Nhãn hiển thị sự kiện tại Clinic Admin.
    event_label text not null,
    -- Mô tả ngắn giúp người vận hành hiểu khi nào sự kiện phát notification.
    event_description text not null,
    -- Danh sách kênh đang bật cho sự kiện.
    enabled_channels text[] not null default '{}'::text[],
    -- Cho biết quiet hours chung của tenant có đang bật hay không.
    quiet_hours_enabled boolean not null default true,
    -- Giờ bắt đầu quiet hours dạng HH:mm, lưu text để tránh hiểu sai timezone ở DB.
    quiet_hours_start text not null default '22:00',
    -- Giờ kết thúc quiet hours dạng HH:mm, lưu text để tránh hiểu sai timezone ở DB.
    quiet_hours_end text not null default '07:00',
    -- Cadence gom notification theo tenant.
    digest_mode text not null default 'realtime',
    -- Thời điểm tạo preference theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật preference gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_preferences primary key (id),
    -- Mỗi tenant chỉ có một preference cho mỗi sự kiện.
    constraint ux_tenant_notification_preferences_tenant_event unique (tenant_id, event_id),
    -- Sự kiện giới hạn theo ma trận notification hiện có của Clinic Admin.
    constraint ck_tenant_notification_preferences_event check (event_id in (
        'booking-created',
        'booking-cancelled',
        'payment-received',
        'no-show',
        'reschedule',
        'lab-result-ready',
        'system-alert'
    )),
    -- Kênh giới hạn để provider worker không nhận giá trị tùy tiện từ client.
    constraint ck_tenant_notification_preferences_channels check (
        enabled_channels <@ array['in-app', 'email', 'sms', 'zalo-oa']::text[]
    ),
    -- Digest mode giới hạn theo các cadence UI đang hỗ trợ.
    constraint ck_tenant_notification_preferences_digest check (digest_mode in ('realtime', 'hourly', 'daily-summary')),
    -- Quiet hours dùng định dạng HH:mm để handler và provider worker diễn giải nhất quán.
    constraint ck_tenant_notification_preferences_quiet_start check (quiet_hours_start ~ '^([01][0-9]|2[0-3]):[0-5][0-9]$'),
    constraint ck_tenant_notification_preferences_quiet_end check (quiet_hours_end ~ '^([01][0-9]|2[0-3]):[0-5][0-9]$')
);

-- Query chính: đọc preference theo tenant để hydrate trang cài đặt.
create index if not exists idx_tenant_notification_preferences_tenant_event
    on notification.tenant_notification_preferences (tenant_id, event_id);

-- Lưu audit mỗi lần Clinic Admin cập nhật preference notification.
create table if not exists notification.tenant_notification_preference_audit_logs (
    -- Định danh audit event.
    id uuid not null,
    -- Tenant sở hữu preference được thao tác.
    tenant_id uuid not null,
    -- Snapshot preference thay đổi, chỉ chứa event/channel/digest/quiet-hours an toàn.
    preferences_json jsonb not null,
    -- Số dòng preference được upsert trong request.
    updated_count integer not null,
    -- Lý do audit bắt buộc khi thay đổi cấu hình delivery.
    audit_reason text not null,
    -- Actor thao tác nếu auth context có thể resolve.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway/Notification Service.
    correlation_id text null,
    -- Thời điểm tạo audit theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_preference_audit_logs primary key (id),
    -- Audit không được ghi số âm.
    constraint ck_tenant_notification_preference_audit_logs_updated_count check (updated_count >= 0),
    -- preferences_json phải là object để provider/debug tooling đọc được cấu trúc snapshot.
    constraint ck_tenant_notification_preference_audit_logs_payload_object check (jsonb_typeof(preferences_json) = 'object')
);

-- Query audit theo tenant và thời gian gần nhất.
create index if not exists idx_tenant_notification_preference_audit_logs_tenant_created
    on notification.tenant_notification_preference_audit_logs (tenant_id, created_at_utc desc);

comment on table notification.tenant_notification_preferences is 'Lưu cấu hình kênh nhận notification theo sự kiện cho từng tenant.';
comment on column notification.tenant_notification_preferences.tenant_id is 'Tenant sở hữu preference; mọi truy vấn phải filter theo cột này.';
comment on column notification.tenant_notification_preferences.enabled_channels is 'Danh sách kênh delivery đang bật cho sự kiện: in-app, email, sms hoặc zalo-oa.';
comment on column notification.tenant_notification_preferences.digest_mode is 'Cadence gom notification của tenant: realtime, hourly hoặc daily-summary.';
comment on table notification.tenant_notification_preference_audit_logs is 'Lưu audit khi Clinic Admin thay đổi cấu hình notification preference.';
comment on column notification.tenant_notification_preference_audit_logs.preferences_json is 'Snapshot preference an toàn để audit, không chứa token/provider payload thô.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0003_create_tenant_notification_test_probes.sql
-- -----------------------------------------------------------------------------
-- Tạo read-model test notification provider-free để Clinic Admin bấm thử cấu hình mà chưa gọi Email/SMS/Zalo.
create schema if not exists notification;

-- Lưu từng test probe tenant-scoped để provider worker hoặc vận hành có thể xử lý sau.
create table if not exists notification.tenant_notification_test_probes (
    -- Định danh probe dùng trong API Location và audit.
    id uuid not null,
    -- Tenant sở hữu probe; mọi query/worker sau này phải filter theo tenant.
    tenant_id uuid not null,
    -- Mã sự kiện được test, dùng cùng whitelist với notification preferences.
    event_id text not null,
    -- Nhãn sự kiện tại thời điểm ghi nhận để audit không phụ thuộc label UI tương lai.
    event_label text not null,
    -- Danh sách kênh người vận hành muốn test.
    channels text[] not null,
    -- Digest mode đang chọn khi test notification.
    digest_mode text not null,
    -- Quiet hours đang bật hay tắt tại thời điểm test.
    quiet_hours_enabled boolean not null,
    -- Trạng thái provider-free; chưa đồng nghĩa notification thật đã được gửi.
    status text not null,
    -- Lý do audit bắt buộc khi Clinic Admin bấm test notification.
    audit_reason text not null,
    -- Actor thao tác nếu auth context resolve được.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway và Notification Service.
    correlation_id text null,
    -- Thời điểm ghi nhận probe theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_test_probes primary key (id),
    -- Sự kiện giới hạn theo ma trận notification hiện có.
    constraint ck_tenant_notification_test_probes_event check (event_id in (
        'booking-created',
        'booking-cancelled',
        'payment-received',
        'no-show',
        'reschedule',
        'lab-result-ready',
        'system-alert'
    )),
    -- Kênh giới hạn để provider worker không nhận giá trị ngoài contract.
    constraint ck_tenant_notification_test_probes_channels check (
        cardinality(channels) > 0
        and channels <@ array['in-app', 'email', 'sms', 'zalo-oa']::text[]
    ),
    -- Digest mode giới hạn theo các cadence UI đang hỗ trợ.
    constraint ck_tenant_notification_test_probes_digest check (digest_mode in ('realtime', 'hourly', 'daily-summary')),
    -- Trạng thái ban đầu thể hiện đây là hàng chờ provider-free.
    constraint ck_tenant_notification_test_probes_status check (status in ('queued-provider-free'))
);

-- Query chính: đọc probe gần nhất theo tenant khi cần vận hành hoặc worker scan.
create index if not exists idx_tenant_notification_test_probes_tenant_created
    on notification.tenant_notification_test_probes (tenant_id, created_at_utc desc);

-- Query phụ: truy vết probe theo event trong một tenant.
create index if not exists idx_tenant_notification_test_probes_tenant_event
    on notification.tenant_notification_test_probes (tenant_id, event_id, created_at_utc desc);

-- Lưu audit chi tiết cho mỗi probe để tách payload audit khỏi hàng probe chính.
create table if not exists notification.tenant_notification_test_probe_audit_logs (
    -- Định danh audit event.
    id uuid not null,
    -- Tenant sở hữu probe được audit.
    tenant_id uuid not null,
    -- Probe mà audit event này ghi nhận.
    probe_id uuid not null,
    -- Snapshot an toàn của event/channel/digest/quiet-hours/status.
    payload_json jsonb not null,
    -- Lý do audit bắt buộc khi bấm test.
    audit_reason text not null,
    -- Actor thao tác nếu auth context resolve được.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway và Notification Service.
    correlation_id text null,
    -- Thời điểm tạo audit theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_test_probe_audit_logs primary key (id),
    -- Audit phải trỏ tới probe cùng bounded context Notification.
    constraint fk_tenant_notification_test_probe_audit_logs_probe
        foreign key (probe_id) references notification.tenant_notification_test_probes (id),
    -- payload_json phải là object để tooling đọc được cấu trúc snapshot.
    constraint ck_tenant_notification_test_probe_audit_logs_payload_object check (jsonb_typeof(payload_json) = 'object')
);

-- Query audit theo tenant và thời gian gần nhất.
create index if not exists idx_tenant_notification_test_probe_audit_logs_tenant_created
    on notification.tenant_notification_test_probe_audit_logs (tenant_id, created_at_utc desc);

-- Query audit theo probe khi điều tra một lần test cụ thể.
create index if not exists idx_tenant_notification_test_probe_audit_logs_probe
    on notification.tenant_notification_test_probe_audit_logs (probe_id);

comment on table notification.tenant_notification_test_probes is 'Lưu test notification probe provider-free theo tenant để kiểm tra cấu hình trước khi có delivery provider.';
comment on column notification.tenant_notification_test_probes.tenant_id is 'Tenant sở hữu probe; mọi truy vấn phải filter theo cột này.';
comment on column notification.tenant_notification_test_probes.channels is 'Danh sách kênh muốn test: in-app, email, sms hoặc zalo-oa.';
comment on column notification.tenant_notification_test_probes.status is 'Trạng thái provider-free của probe, chưa phải trạng thái gửi notification thật.';
comment on table notification.tenant_notification_test_probe_audit_logs is 'Lưu audit khi Clinic Admin ghi nhận test notification probe.';
comment on column notification.tenant_notification_test_probe_audit_logs.payload_json is 'Snapshot probe an toàn để audit, không chứa token/provider payload thô.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0004_create_tenant_notification_delivery_outbox.sql
-- -----------------------------------------------------------------------------
-- Tạo delivery outbox provider-free để worker Email/SMS/Zalo/In-app có hàng chờ tenant-scoped ở slice sau.
create schema if not exists notification;

-- Lưu từng delivery intent theo channel; migration này chưa gọi provider thật và chưa claim hàng.
create table if not exists notification.tenant_notification_delivery_outbox (
    -- Định danh outbox row dùng cho worker claim và audit.
    id uuid not null,
    -- Tenant sở hữu notification; mọi query/worker phải filter theo tenant.
    tenant_id uuid not null,
    -- Loại nguồn tạo delivery intent, hiện dùng test-probe để không trộn với event thật.
    source_type text not null,
    -- ID nguồn tạo delivery intent, ví dụ probe id.
    source_id uuid not null,
    -- Mã sự kiện nghiệp vụ được delivery.
    event_id text not null,
    -- Nhãn sự kiện tại thời điểm queue để provider payload không phụ thuộc UI tương lai.
    event_label text not null,
    -- Channel cần delivery: in-app, email, sms hoặc zalo-oa.
    channel text not null,
    -- Digest mode tại thời điểm queue để worker sau này quyết định realtime/digest.
    digest_mode text not null,
    -- Quiet hours đang bật hay tắt tại thời điểm queue.
    quiet_hours_enabled boolean not null,
    -- Payload an toàn cho worker/provider; không chứa token/secret/provider raw body.
    provider_payload_json jsonb not null,
    -- Trạng thái provider-free ban đầu; worker/provider thật sẽ cập nhật ở slice riêng.
    status text not null,
    -- Actor thao tác nếu auth context resolve được.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway và Notification Service.
    correlation_id text null,
    -- Thời điểm queue theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm worker claim row; null nghĩa là chưa có worker xử lý.
    claimed_at_utc timestamptz null,
    -- Thời điểm worker hoàn tất hoặc đánh dấu failed; null nghĩa là chưa kết thúc.
    completed_at_utc timestamptz null,
    -- Lỗi an toàn nếu worker/provider sau này đánh dấu failed.
    last_error text null,
    constraint pk_tenant_notification_delivery_outbox primary key (id),
    -- Mỗi source chỉ queue một row cho mỗi channel để tránh gửi lặp khi retry ghi probe.
    constraint ux_tenant_notification_delivery_outbox_source_channel unique (tenant_id, source_type, source_id, channel),
    -- Source hiện tại là test probe nên outbox row phải trỏ được về probe gốc.
    constraint fk_tenant_notification_delivery_outbox_test_probe
        foreign key (source_id) references notification.tenant_notification_test_probes (id),
    -- Source type đang được hỗ trợ rõ ràng trong slice này.
    constraint ck_tenant_notification_delivery_outbox_source check (source_type in ('test-probe')),
    -- Event giới hạn theo ma trận notification hiện có.
    constraint ck_tenant_notification_delivery_outbox_event check (event_id in (
        'booking-created',
        'booking-cancelled',
        'payment-received',
        'no-show',
        'reschedule',
        'lab-result-ready',
        'system-alert'
    )),
    -- Channel giới hạn để worker không nhận giá trị ngoài contract.
    constraint ck_tenant_notification_delivery_outbox_channel check (channel in ('in-app', 'email', 'sms', 'zalo-oa')),
    -- Digest mode giới hạn theo các cadence UI đang hỗ trợ.
    constraint ck_tenant_notification_delivery_outbox_digest check (digest_mode in ('realtime', 'hourly', 'daily-summary')),
    -- Trạng thái ban đầu thể hiện row mới chỉ được queue, chưa gọi provider thật.
    constraint ck_tenant_notification_delivery_outbox_status check (status in ('queued-provider-free', 'claimed', 'sent', 'failed')),
    -- Payload phải là JSON object để worker/provider đọc được cấu trúc an toàn.
    constraint ck_tenant_notification_delivery_outbox_payload_object check (jsonb_typeof(provider_payload_json) = 'object')
);

-- Query worker chính: tìm hàng chưa claim theo tenant/channel và thời gian queue.
create index if not exists idx_tenant_notification_delivery_outbox_claim
    on notification.tenant_notification_delivery_outbox (tenant_id, channel, status, created_at_utc)
    where status = 'queued-provider-free';

-- Query vận hành: đọc lịch sử delivery intent gần nhất theo tenant.
create index if not exists idx_tenant_notification_delivery_outbox_tenant_created
    on notification.tenant_notification_delivery_outbox (tenant_id, created_at_utc desc);

-- Query truy vết từ probe/event nguồn sang các channel đã queue.
create index if not exists idx_tenant_notification_delivery_outbox_source
    on notification.tenant_notification_delivery_outbox (tenant_id, source_type, source_id);

comment on table notification.tenant_notification_delivery_outbox is 'Lưu delivery intent provider-free theo tenant để worker Email/SMS/Zalo/In-app xử lý ở slice sau.';
comment on column notification.tenant_notification_delivery_outbox.tenant_id is 'Tenant sở hữu delivery intent; worker và query vận hành phải filter theo cột này.';
comment on column notification.tenant_notification_delivery_outbox.source_id is 'ID nguồn tạo outbox row, hiện là ID test notification probe.';
comment on column notification.tenant_notification_delivery_outbox.channel is 'Channel cần delivery: in-app, email, sms hoặc zalo-oa.';
comment on column notification.tenant_notification_delivery_outbox.provider_payload_json is 'Payload an toàn cho provider worker, không chứa secret/token/provider raw body.';
comment on column notification.tenant_notification_delivery_outbox.status is 'Trạng thái delivery intent; queued-provider-free nghĩa là chưa có provider thật xử lý.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/notification-service/src/NotificationService.Infrastructure/Migrations/0005_allow_cancelled_notification_delivery_outbox.sql
-- -----------------------------------------------------------------------------
-- Migration 0005: Cho phep Clinic Admin huy delivery outbox provider-free truoc khi provider worker xu ly.
-- Rollback thu cong neu can: chuyen cac row cancelled sang failed/queued phu hop roi doi constraint ve danh sach status cu.

alter table notification.tenant_notification_delivery_outbox
    drop constraint if exists ck_tenant_notification_delivery_outbox_status;

alter table notification.tenant_notification_delivery_outbox
    add constraint ck_tenant_notification_delivery_outbox_status
    check (status in ('queued-provider-free', 'claimed', 'sent', 'failed', 'cancelled'));

comment on constraint ck_tenant_notification_delivery_outbox_status
    on notification.tenant_notification_delivery_outbox
    is 'Gioi han trang thai delivery intent, bao gom cancelled cho thao tac huy provider-free truoc khi worker claim.';

-- -----------------------------------------------------------------------------
-- SOURCE: backend/services/report-service/src/ReportService.Infrastructure/Migrations/0001_create_report_export_requests.sql
-- -----------------------------------------------------------------------------
-- Tạo bảng audit cho thao tác export báo cáo của Clinic Admin trong từng tenant.
create schema if not exists report;

-- Bảng lưu từng request export provider-free để truy vết trước khi có worker/PDF/BI provider thật.
create table if not exists report.report_export_requests (
    -- Định danh export request dùng trong audit và response API.
    id uuid not null,

    -- Tenant sở hữu thao tác export; mọi query phải filter theo tenant này.
    tenant_id uuid not null,

    -- Tab report được export như overview, appointments, services, doctors, revenue hoặc customers.
    report_key text not null,

    -- Khoảng thời gian report được export như week, month, quarter hoặc custom.
    range_key text not null,

    -- Định dạng export đã ghi nhận; MVP chỉ hỗ trợ csv.
    format text not null,

    -- Tên file UI tạo cho thao tác export.
    file_name text not null,

    -- Số metric/KPI trong snapshot local được export.
    metric_count integer not null,

    -- Trạng thái provider-free của request, chưa đồng nghĩa đã chạy provider export thật.
    status text not null,

    -- Actor hiển thị từ UI hoặc user context nếu có.
    requested_by text null,

    -- Lý do audit bắt buộc khi export report.
    audit_reason text not null,

    -- Correlation id nhận từ Gateway để nối log request.
    correlation_id text null,

    -- Thời điểm ghi nhận request theo UTC.
    created_at_utc timestamptz not null,

    -- Primary key ổn định cho export request.
    constraint pk_report_export_requests primary key (id),

    -- Chặn metric count âm vì đây là snapshot count.
    constraint ck_report_export_requests_metric_count check (metric_count >= 0),

    -- MVP chỉ nhận định dạng CSV provider-free.
    constraint ck_report_export_requests_format check (format in ('csv'))
);

-- Query path chính: đọc lịch sử export gần nhất của một tenant.
create index if not exists idx_report_export_requests_tenant_created_at
    on report.report_export_requests (tenant_id, created_at_utc desc);

-- Query path phụ: đọc audit theo tab/range để debug hoặc dashboard sau này.
create index if not exists idx_report_export_requests_tenant_report_range_created_at
    on report.report_export_requests (tenant_id, report_key, range_key, created_at_utc desc);

comment on table report.report_export_requests is 'Lưu audit request khi Clinic Admin export báo cáo trong phạm vi tenant.';
comment on column report.report_export_requests.tenant_id is 'Tenant sở hữu thao tác export report.';
comment on column report.report_export_requests.report_key is 'Tab report được export như overview hoặc appointments.';
comment on column report.report_export_requests.range_key is 'Khoảng thời gian report được export.';
comment on column report.report_export_requests.format is 'Định dạng export, MVP chỉ hỗ trợ csv.';
comment on column report.report_export_requests.file_name is 'Tên file UI tạo cho thao tác export.';
comment on column report.report_export_requests.metric_count is 'Số metric/KPI trong snapshot export.';
comment on column report.report_export_requests.status is 'Trạng thái provider-free của request export.';
comment on column report.report_export_requests.requested_by is 'Actor yêu cầu export nếu xác định được.';
comment on column report.report_export_requests.audit_reason is 'Lý do audit bắt buộc khi export report.';
comment on column report.report_export_requests.correlation_id is 'Correlation id nối log Gateway và Report Service.';
comment on column report.report_export_requests.created_at_utc is 'Thời điểm ghi nhận request theo UTC.';
comment on index report.idx_report_export_requests_tenant_created_at is 'Tối ưu đọc lịch sử export gần nhất theo tenant.';
comment on index report.idx_report_export_requests_tenant_report_range_created_at is 'Tối ưu tra cứu export audit theo tenant, tab report và range.';
