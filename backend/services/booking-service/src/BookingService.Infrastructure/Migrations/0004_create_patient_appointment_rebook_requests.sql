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
