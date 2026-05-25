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
