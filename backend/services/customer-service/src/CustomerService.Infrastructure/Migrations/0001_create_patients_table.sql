-- Migration 0001: Tao bang patients cho Customer Service.
-- Schema customer rieng cho bounded context customer-service.
-- Idempotent: dung IF NOT EXISTS.

CREATE SCHEMA IF NOT EXISTS customer;

CREATE TABLE IF NOT EXISTS customer.patients (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    full_name text NOT NULL,
    gender text NOT NULL DEFAULT ''other'',
    date_of_birth date NOT NULL,
    phone text NOT NULL,
    email text NOT NULL DEFAULT '''',
    address text NOT NULL DEFAULT '''',
    status text NOT NULL DEFAULT ''active'',
    last_visit timestamptz NULL,
    total_visits integer NOT NULL DEFAULT 0,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patients PRIMARY KEY (id),
    CONSTRAINT ck_patients_status CHECK (status IN (''active'', ''inactive'')),
    CONSTRAINT ck_patients_gender CHECK (gender IN (''male'', ''female'', ''other''))
);

CREATE INDEX IF NOT EXISTS idx_patients_tenant_id ON customer.patients (tenant_id);
CREATE INDEX IF NOT EXISTS idx_patients_tenant_name ON customer.patients (tenant_id, full_name);
CREATE INDEX IF NOT EXISTS idx_patients_tenant_phone ON customer.patients (tenant_id, phone);

COMMENT ON TABLE customer.patients IS ''Ho so benh nhan/khach hang phong kham, tenant-owned.'';
COMMENT ON COLUMN customer.patients.tenant_id IS ''ID tenant so huu benh nhan, bat buoc cho tenant isolation.'';
