-- Migration 0008: Tạo read-model thread tin nhắn cho patient portal.
-- Rollback thủ công nếu cần: drop bảng customer.patient_message_threads sau khi đã backup read-model cần giữ.

CREATE SCHEMA IF NOT EXISTS customer;

-- Lưu thread tin nhắn đã đồng bộ để bệnh nhân đọc trong patient portal.
CREATE TABLE IF NOT EXISTS customer.patient_message_threads (
    -- ID thread tin nhắn dùng trong API patient portal.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và thread tin nhắn.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà thread tin nhắn thuộc về.
    patient_id uuid NOT NULL,
    -- Tên bác sĩ hoặc nhân viên y tế hiển thị trong thread.
    doctor_name text NOT NULL,
    -- Chuyên khoa hoặc nhóm chăm sóc hiển thị cho bệnh nhân.
    specialty text NOT NULL DEFAULT '',
    -- Nội dung preview tin nhắn cuối cùng.
    last_message text NOT NULL DEFAULT '',
    -- Thời điểm tin nhắn cuối cùng theo UTC.
    last_message_at_utc timestamptz NOT NULL,
    -- Số tin nhắn bệnh nhân chưa đọc.
    unread_count integer NOT NULL DEFAULT 0,
    -- Mảng JSON tin nhắn đã chuẩn hóa: id, sender, body, sentAtUtc, attachmentName.
    messages_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Thời điểm tạo thread.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật thread gần nhất.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của read-model thread tin nhắn.
    CONSTRAINT pk_patient_message_threads PRIMARY KEY (id),
    -- Thread tin nhắn phải gắn với một bệnh nhân tồn tại trong Customer Service.
    CONSTRAINT fk_patient_message_threads_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    -- Tên bác sĩ/nhân viên y tế không được để trống.
    CONSTRAINT ck_patient_message_threads_doctor_name_not_blank CHECK (length(trim(doctor_name)) > 0),
    -- Số tin chưa đọc không được âm.
    CONSTRAINT ck_patient_message_threads_unread_count_non_negative CHECK (unread_count >= 0),
    -- JSON tin nhắn phải là array để client có thể parse ổn định.
    CONSTRAINT ck_patient_message_threads_messages_array CHECK (jsonb_typeof(messages_json) = 'array')
);

-- Tăng tốc danh sách thread mới nhất theo tenant và bệnh nhân.
CREATE INDEX IF NOT EXISTS idx_patient_message_threads_tenant_patient_last
    ON customer.patient_message_threads (tenant_id, patient_id, last_message_at_utc DESC);

-- Tăng tốc lọc thread còn tin chưa đọc trong patient portal sau này.
CREATE INDEX IF NOT EXISTS idx_patient_message_threads_tenant_patient_unread
    ON customer.patient_message_threads (tenant_id, patient_id, unread_count)
    WHERE unread_count > 0;

COMMENT ON TABLE customer.patient_message_threads IS 'Read-model thread tin nhắn của bệnh nhân trong patient portal.';
COMMENT ON COLUMN customer.patient_message_threads.tenant_id IS 'Tenant sở hữu bệnh nhân và thread tin nhắn.';
COMMENT ON COLUMN customer.patient_message_threads.patient_id IS 'Bệnh nhân mà thread tin nhắn thuộc về.';
COMMENT ON COLUMN customer.patient_message_threads.doctor_name IS 'Tên bác sĩ hoặc nhân viên y tế hiển thị trong thread.';
COMMENT ON COLUMN customer.patient_message_threads.specialty IS 'Chuyên khoa hoặc nhóm chăm sóc hiển thị cho bệnh nhân.';
COMMENT ON COLUMN customer.patient_message_threads.last_message IS 'Nội dung preview tin nhắn cuối cùng.';
COMMENT ON COLUMN customer.patient_message_threads.last_message_at_utc IS 'Thời điểm tin nhắn cuối cùng theo UTC.';
COMMENT ON COLUMN customer.patient_message_threads.unread_count IS 'Số tin nhắn bệnh nhân chưa đọc.';
COMMENT ON COLUMN customer.patient_message_threads.messages_json IS 'Mảng JSON tin nhắn gồm id, sender, body, sentAtUtc và attachmentName.';
COMMENT ON INDEX customer.idx_patient_message_threads_tenant_patient_last IS 'Tăng tốc đọc thread tin nhắn mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX customer.idx_patient_message_threads_tenant_patient_unread IS 'Tăng tốc đếm/đọc thread còn tin chưa đọc của bệnh nhân.';
