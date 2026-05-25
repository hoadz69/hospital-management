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
