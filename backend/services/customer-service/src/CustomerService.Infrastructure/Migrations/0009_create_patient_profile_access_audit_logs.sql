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
