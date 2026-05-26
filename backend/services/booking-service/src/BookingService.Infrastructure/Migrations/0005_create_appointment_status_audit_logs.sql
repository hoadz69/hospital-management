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
