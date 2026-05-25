-- Migration 0002: Tạo read-model lịch sử lịch hẹn cho patient portal.
-- Rollback thủ công nếu cần: drop bảng booking.patient_appointment_history sau khi đã backup read-model cần giữ.

CREATE SCHEMA IF NOT EXISTS booking;

-- Lưu lịch hẹn đã chuẩn hóa để bệnh nhân đọc trong patient portal mà không phụ thuộc bảng ghi lịch hẹn vận hành.
CREATE TABLE IF NOT EXISTS booking.patient_appointment_history (
    -- ID lịch hẹn dùng trong API patient portal.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và lịch hẹn.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà lịch hẹn thuộc về.
    patient_id uuid NOT NULL,
    -- Ngày hẹn theo lịch phòng khám.
    appointment_date date NOT NULL,
    -- Giờ bắt đầu lịch hẹn.
    start_time time NOT NULL,
    -- Giờ kết thúc lịch hẹn.
    end_time time NOT NULL,
    -- Tên bác sĩ hoặc nhân sự phụ trách hiển thị cho bệnh nhân.
    doctor_name text NOT NULL,
    -- Tên viết tắt an toàn để UI hiển thị avatar chữ.
    doctor_initials text NOT NULL DEFAULT '',
    -- Tên dịch vụ khám/điều trị hiển thị cho bệnh nhân.
    service_name text NOT NULL,
    -- Nhãn trạng thái hiển thị cho bệnh nhân.
    status text NOT NULL,
    -- Nhóm trạng thái dùng cho filter patient portal.
    status_group text NOT NULL,
    -- Mảng JSON action UI được phép hiển thị: detail, rebook, rate.
    actions_json jsonb NOT NULL DEFAULT '["detail"]'::jsonb,
    -- Ghi chú an toàn để hiển thị cho bệnh nhân.
    notes text NOT NULL DEFAULT '',
    -- Thời điểm tạo read-model.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật read-model gần nhất.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của read-model lịch hẹn patient portal.
    CONSTRAINT pk_patient_appointment_history PRIMARY KEY (id),
    -- Tên bác sĩ/nhân sự không được để trống.
    CONSTRAINT ck_patient_appointment_history_doctor_name_not_blank CHECK (length(trim(doctor_name)) > 0),
    -- Tên dịch vụ không được để trống.
    CONSTRAINT ck_patient_appointment_history_service_name_not_blank CHECK (length(trim(service_name)) > 0),
    -- Nhóm trạng thái chỉ nhận các nhóm filter patient portal đang hỗ trợ.
    CONSTRAINT ck_patient_appointment_history_status_group CHECK (status_group IN ('upcoming', 'done', 'cancelled')),
    -- JSON action phải là array để client parse ổn định.
    CONSTRAINT ck_patient_appointment_history_actions_array CHECK (jsonb_typeof(actions_json) = 'array')
);

-- Tăng tốc đọc lịch sử lịch hẹn mới nhất theo tenant và bệnh nhân.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_history_tenant_patient_date
    ON booking.patient_appointment_history (tenant_id, patient_id, appointment_date DESC, start_time DESC);

-- Tăng tốc filter theo nhóm trạng thái trong patient portal.
CREATE INDEX IF NOT EXISTS idx_patient_appointment_history_tenant_patient_status
    ON booking.patient_appointment_history (tenant_id, patient_id, status_group, appointment_date DESC);

COMMENT ON TABLE booking.patient_appointment_history IS 'Read-model lịch sử lịch hẹn của bệnh nhân trong patient portal.';
COMMENT ON COLUMN booking.patient_appointment_history.tenant_id IS 'Tenant sở hữu bệnh nhân và lịch hẹn.';
COMMENT ON COLUMN booking.patient_appointment_history.patient_id IS 'Bệnh nhân mà lịch hẹn thuộc về.';
COMMENT ON COLUMN booking.patient_appointment_history.appointment_date IS 'Ngày hẹn theo lịch phòng khám.';
COMMENT ON COLUMN booking.patient_appointment_history.doctor_name IS 'Tên bác sĩ hoặc nhân sự phụ trách hiển thị cho bệnh nhân.';
COMMENT ON COLUMN booking.patient_appointment_history.service_name IS 'Tên dịch vụ khám/điều trị hiển thị cho bệnh nhân.';
COMMENT ON COLUMN booking.patient_appointment_history.status_group IS 'Nhóm trạng thái dùng cho filter patient portal: upcoming, done hoặc cancelled.';
COMMENT ON COLUMN booking.patient_appointment_history.actions_json IS 'Mảng JSON action UI được phép hiển thị như detail, rebook hoặc rate.';
COMMENT ON CONSTRAINT ck_patient_appointment_history_status_group ON booking.patient_appointment_history IS 'Giữ status_group trong các nhóm filter patient portal đang hỗ trợ.';
COMMENT ON CONSTRAINT ck_patient_appointment_history_actions_array ON booking.patient_appointment_history IS 'Đảm bảo actions_json luôn là mảng JSON để client parse ổn định.';
COMMENT ON INDEX booking.idx_patient_appointment_history_tenant_patient_date IS 'Tăng tốc đọc lịch sử lịch hẹn mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX booking.idx_patient_appointment_history_tenant_patient_status IS 'Tăng tốc filter lịch hẹn patient portal theo nhóm trạng thái.';
