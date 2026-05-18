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
    category text NOT NULL DEFAULT ''general'',
    description text NOT NULL DEFAULT '''',
    duration_minutes integer NOT NULL DEFAULT 30,
    price numeric(12, 2) NOT NULL DEFAULT 0,
    currency text NOT NULL DEFAULT ''VND'',
    status text NOT NULL DEFAULT ''draft'',
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_clinic_services PRIMARY KEY (id),
    CONSTRAINT ck_clinic_services_status CHECK (status IN (''active'', ''inactive'', ''draft''))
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
    role text NOT NULL DEFAULT ''other'',
    specialization text NOT NULL DEFAULT '''',
    phone text NOT NULL DEFAULT '''',
    email text NOT NULL DEFAULT '''',
    avatar_url text NULL,
    status text NOT NULL DEFAULT ''active'',
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_staff_members PRIMARY KEY (id),
    CONSTRAINT ck_staff_members_status CHECK (status IN (''active'', ''on_leave'', ''inactive'')),
    CONSTRAINT ck_staff_members_role CHECK (role IN (''doctor'', ''nurse'', ''technician'', ''receptionist'', ''pharmacist'', ''therapist'', ''other''))
);

-- Index tenant isolation cho staff_members.
CREATE INDEX IF NOT EXISTS idx_staff_members_tenant_id
    ON catalog.staff_members (tenant_id);

-- Index tim kiem theo ten trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_members_tenant_name
    ON catalog.staff_members (tenant_id, full_name);

-- Comment bang va cot chinh.
COMMENT ON TABLE catalog.clinic_services IS ''Dich vu kham/chua benh cua phong kham, tenant-owned.'';
COMMENT ON TABLE catalog.staff_members IS ''Nhan su phong kham (bac si, dieu duong, ky thuat vien...), tenant-owned.'';
COMMENT ON COLUMN catalog.clinic_services.tenant_id IS ''ID tenant so huu dich vu, bat buoc cho tenant isolation.'';
COMMENT ON COLUMN catalog.staff_members.tenant_id IS ''ID tenant so huu nhan su, bat buoc cho tenant isolation.'';
