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
