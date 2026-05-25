-- Migration 0007: Tạo read-model kết quả xét nghiệm cho patient portal.
-- Rollback thủ công nếu cần: drop bảng customer.patient_lab_results sau khi đã backup read-model cần giữ.

CREATE SCHEMA IF NOT EXISTS customer;

-- Lưu kết quả xét nghiệm đã phát hành cho bệnh nhân xem trong patient portal.
CREATE TABLE IF NOT EXISTS customer.patient_lab_results (
    -- ID kết quả xét nghiệm dùng trong API patient portal.
    id uuid NOT NULL,
    -- Tenant sở hữu bệnh nhân và kết quả xét nghiệm.
    tenant_id uuid NOT NULL,
    -- Bệnh nhân mà kết quả xét nghiệm thuộc về.
    patient_id uuid NOT NULL,
    -- Tên xét nghiệm hoặc gói xét nghiệm hiển thị cho bệnh nhân.
    name text NOT NULL,
    -- Ngày kết quả được ghi nhận theo lịch phòng khám.
    result_date date NOT NULL,
    -- Bác sĩ chỉ định hoặc phụ trách đọc kết quả.
    ordering_doctor text NOT NULL DEFAULT '',
    -- Trạng thái lâm sàng của kết quả: normal, abnormal hoặc pending.
    status text NOT NULL,
    -- Cờ cho biết bệnh nhân còn chưa đọc kết quả trong portal hay không.
    unread boolean NOT NULL DEFAULT true,
    -- Mảng JSON các chỉ số xét nghiệm đã chuẩn hóa: label, value, reference.
    values_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Ghi chú an toàn để hiển thị cho bệnh nhân, không chứa chỉ dẫn cấp cứu.
    notes text NOT NULL DEFAULT '',
    -- Thời điểm kết quả được phát hành lên portal, null khi đang pending.
    released_at_utc timestamptz NULL,
    -- Thời điểm tạo read-model.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thời điểm cập nhật read-model gần nhất.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Primary key của read-model kết quả xét nghiệm.
    CONSTRAINT pk_patient_lab_results PRIMARY KEY (id),
    -- Kết quả xét nghiệm phải gắn với một bệnh nhân tồn tại trong Customer Service.
    CONSTRAINT fk_patient_lab_results_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    -- Tên xét nghiệm không được để trống.
    CONSTRAINT ck_patient_lab_results_name_not_blank CHECK (length(trim(name)) > 0),
    -- Trạng thái chỉ nhận các giá trị portal đang hỗ trợ.
    CONSTRAINT ck_patient_lab_results_status CHECK (status IN ('normal', 'abnormal', 'pending')),
    -- JSON chỉ số xét nghiệm phải là array để client có thể parse ổn định.
    CONSTRAINT ck_patient_lab_results_values_array CHECK (jsonb_typeof(values_json) = 'array')
);

-- Tăng tốc danh sách kết quả xét nghiệm mới nhất theo tenant và bệnh nhân.
CREATE INDEX IF NOT EXISTS idx_patient_lab_results_tenant_patient_date
    ON customer.patient_lab_results (tenant_id, patient_id, result_date DESC, released_at_utc DESC);

-- Tăng tốc lọc kết quả chưa đọc trong patient portal sau này.
CREATE INDEX IF NOT EXISTS idx_patient_lab_results_tenant_patient_unread
    ON customer.patient_lab_results (tenant_id, patient_id, unread)
    WHERE unread = true;

COMMENT ON TABLE customer.patient_lab_results IS 'Read-model kết quả xét nghiệm của bệnh nhân trong patient portal.';
COMMENT ON COLUMN customer.patient_lab_results.tenant_id IS 'Tenant sở hữu bệnh nhân và kết quả xét nghiệm.';
COMMENT ON COLUMN customer.patient_lab_results.patient_id IS 'Bệnh nhân mà kết quả xét nghiệm thuộc về.';
COMMENT ON COLUMN customer.patient_lab_results.name IS 'Tên xét nghiệm hoặc gói xét nghiệm hiển thị cho bệnh nhân.';
COMMENT ON COLUMN customer.patient_lab_results.result_date IS 'Ngày kết quả được ghi nhận theo lịch phòng khám.';
COMMENT ON COLUMN customer.patient_lab_results.ordering_doctor IS 'Bác sĩ chỉ định hoặc phụ trách đọc kết quả.';
COMMENT ON COLUMN customer.patient_lab_results.status IS 'Trạng thái kết quả: normal, abnormal hoặc pending.';
COMMENT ON COLUMN customer.patient_lab_results.values_json IS 'Mảng JSON các chỉ số xét nghiệm gồm label, value và reference.';
COMMENT ON COLUMN customer.patient_lab_results.released_at_utc IS 'Thời điểm kết quả được phát hành lên portal theo UTC.';
COMMENT ON INDEX customer.idx_patient_lab_results_tenant_patient_date IS 'Tăng tốc đọc kết quả xét nghiệm mới nhất theo tenant và bệnh nhân.';
COMMENT ON INDEX customer.idx_patient_lab_results_tenant_patient_unread IS 'Tăng tốc đếm/đọc kết quả xét nghiệm chưa đọc của bệnh nhân.';
