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
