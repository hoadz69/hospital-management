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
