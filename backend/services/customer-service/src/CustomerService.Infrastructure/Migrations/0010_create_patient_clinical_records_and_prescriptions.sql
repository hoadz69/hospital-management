-- Migration 0010: Tao bang ho so kham benh APSO, don thuoc dien tu va tep dinh kem cho Customer Service.
-- Idempotent: dung IF NOT EXISTS va ON CONFLICT DO NOTHING cho seed du lieu.

CREATE SCHEMA IF NOT EXISTS customer;

-- Ho so kham benh APSO gan voi benh nhan trong pham vi tenant.
CREATE TABLE IF NOT EXISTS customer.patient_clinical_records (
    -- Dinh danh ho so kham benh.
    id uuid NOT NULL,
    -- Tenant so huu benh nhan va ho so kham benh, bat buoc cho tenant isolation.
    tenant_id uuid NOT NULL,
    -- Benh nhan cua lan kham.
    patient_id uuid NOT NULL,
    -- Ma lan kham trong quy trinh phong kham.
    visit_code text NOT NULL,
    -- Tom tat ngan gon lan kham (chuyen khoa, gio kham, bac si).
    visit_summary text NOT NULL,
    -- Ten bac si phu trach kham.
    doctor_name text NOT NULL,
    -- Thoi diem kham theo UTC.
    visit_date timestamptz NOT NULL,
    -- Trang thai ho so: draft, in_review, signed hoac amended.
    status text NOT NULL DEFAULT 'draft',
    -- Noi dung muc A - Assessment (chan doan va danh gia).
    assessment_text text NOT NULL DEFAULT '',
    -- Noi dung muc P - Plan (ke hoach dieu tri va theo doi).
    plan_text text NOT NULL DEFAULT '',
    -- Noi dung muc S - Subjective (trieu chung chu quan).
    subjective_text text NOT NULL DEFAULT '',
    -- Noi dung muc O - Objective (ket qua kham khach quan).
    objective_text text NOT NULL DEFAULT '',
    -- Bac si da ky xac nhan ho so, null neu chua ky.
    signed_by text NULL,
    -- Thoi diem ky xac nhan ho so theo UTC, null neu chua ky.
    signed_at_utc timestamptz NULL,
    -- Thoi diem tao ho so theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat ho so gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_clinical_records PRIMARY KEY (id),
    CONSTRAINT fk_patient_clinical_records_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    CONSTRAINT ck_patient_clinical_records_status
        CHECK (status IN ('draft', 'in_review', 'signed', 'amended')),
    CONSTRAINT ck_patient_clinical_records_visit_code_not_blank
        CHECK (length(trim(visit_code)) > 0),
    CONSTRAINT ck_patient_clinical_records_visit_summary_not_blank
        CHECK (length(trim(visit_summary)) > 0),
    CONSTRAINT ck_patient_clinical_records_doctor_name_not_blank
        CHECK (length(trim(doctor_name)) > 0)
);

-- Tang toc truy van ho so kham moi nhat theo tenant va benh nhan.
CREATE INDEX IF NOT EXISTS idx_patient_clinical_records_tenant_patient_visit
    ON customer.patient_clinical_records (tenant_id, patient_id, visit_date DESC);

-- Don thuoc dien tu (e-Prescribe) gan voi ho so kham benh APSO.
CREATE TABLE IF NOT EXISTS customer.patient_prescriptions (
    -- Dinh danh don thuoc dien tu.
    id uuid NOT NULL,
    -- Tenant so huu don thuoc.
    tenant_id uuid NOT NULL,
    -- Ho so kham benh APSO cha.
    clinical_record_id uuid NOT NULL,
    -- Benh nhan duoc ke don.
    patient_id uuid NOT NULL,
    -- Bac si hoac nhan vien y te ke don.
    prescribed_by text NOT NULL,
    -- Chan doan lam sang gan voi don thuoc.
    diagnosis text NOT NULL DEFAULT '',
    -- Mang JSON danh sach thuoc: medicationName, dosage, frequency, durationDays, instructions.
    items_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Ghi chu bo sung cho benh nhan hoac nha thuoc.
    notes text NOT NULL DEFAULT '',
    -- Trang thai don thuoc: draft, active, dispensed hoac cancelled.
    status text NOT NULL DEFAULT 'active',
    -- Thoi diem tao don thuoc theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat don thuoc gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_prescriptions PRIMARY KEY (id),
    CONSTRAINT fk_patient_prescriptions_clinical_record
        FOREIGN KEY (clinical_record_id)
        REFERENCES customer.patient_clinical_records (id)
        ON DELETE CASCADE,
    CONSTRAINT fk_patient_prescriptions_patient
        FOREIGN KEY (patient_id)
        REFERENCES customer.patients (id)
        ON DELETE CASCADE,
    CONSTRAINT ck_patient_prescriptions_items_array
        CHECK (jsonb_typeof(items_json) = 'array'),
    CONSTRAINT ck_patient_prescriptions_status
        CHECK (status IN ('draft', 'active', 'dispensed', 'cancelled')),
    CONSTRAINT ck_patient_prescriptions_prescribed_by_not_blank
        CHECK (length(trim(prescribed_by)) > 0)
);

-- Tang toc truy van don thuoc theo ho so kham trong tenant.
CREATE INDEX IF NOT EXISTS idx_patient_prescriptions_tenant_record
    ON customer.patient_prescriptions (tenant_id, clinical_record_id, created_at_utc DESC);

-- Metadata tep dinh kem can lam sang gan voi ho so kham benh.
CREATE TABLE IF NOT EXISTS customer.patient_record_attachments (
    -- Dinh danh tep dinh kem.
    id uuid NOT NULL,
    -- Tenant so huu tep dinh kem.
    tenant_id uuid NOT NULL,
    -- Ho so kham benh cha.
    clinical_record_id uuid NOT NULL,
    -- Ten tep hien thi.
    file_name text NOT NULL,
    -- MIME content type cua tep.
    content_type text NOT NULL,
    -- Kich thuoc tep tinh theo byte.
    file_size_bytes bigint NOT NULL DEFAULT 0,
    -- Khoa luu tru an toan cua tep.
    storage_key text NOT NULL,
    -- Nhom tai lieu, vi du diagnostic, imaging, lab.
    category text NOT NULL DEFAULT 'diagnostic',
    -- Nguoi tai tep len ho so.
    uploaded_by text NOT NULL,
    -- Thoi diem ghi nhan metadata tep theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_patient_record_attachments PRIMARY KEY (id),
    CONSTRAINT fk_patient_record_attachments_clinical_record
        FOREIGN KEY (clinical_record_id)
        REFERENCES customer.patient_clinical_records (id)
        ON DELETE CASCADE,
    CONSTRAINT ck_patient_record_attachments_size_non_negative
        CHECK (file_size_bytes >= 0),
    CONSTRAINT ck_patient_record_attachments_file_name_not_blank
        CHECK (length(trim(file_name)) > 0),
    CONSTRAINT ck_patient_record_attachments_storage_key_not_blank
        CHECK (length(trim(storage_key)) > 0)
);

-- Tang toc truy van tep dinh kem theo ho so kham trong tenant.
CREATE INDEX IF NOT EXISTS idx_patient_record_attachments_tenant_record
    ON customer.patient_record_attachments (tenant_id, clinical_record_id);

COMMENT ON TABLE customer.patient_clinical_records IS 'Ho so kham benh APSO theo lan kham cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patient_clinical_records.tenant_id IS 'Tenant so huu ho so kham benh.';
COMMENT ON COLUMN customer.patient_clinical_records.patient_id IS 'Benh nhan cua lan kham.';
COMMENT ON COLUMN customer.patient_clinical_records.status IS 'Trang thai ho so: draft, in_review, signed hoac amended.';
COMMENT ON TABLE customer.patient_prescriptions IS 'Don thuoc dien tu (e-Prescribe) gan voi ho so kham benh APSO.';
COMMENT ON COLUMN customer.patient_prescriptions.items_json IS 'Mang JSONB danh sach thuoc gom medicationName, dosage, frequency, durationDays, instructions.';
COMMENT ON TABLE customer.patient_record_attachments IS 'Metadata tep dinh kem can lam sang gan voi ho so kham benh.';
COMMENT ON INDEX customer.idx_patient_clinical_records_tenant_patient_visit IS 'Tang toc doc ho so kham benh moi nhat theo tenant va benh nhan.';
COMMENT ON INDEX customer.idx_patient_prescriptions_tenant_record IS 'Tang toc doc don thuoc dien tu theo ho so kham.';
COMMENT ON INDEX customer.idx_patient_record_attachments_tenant_record IS 'Tang toc doc tep dinh kem theo ho so kham.';

-- Seed du lieu mau idempotent cho tenant mac dinh neu ton tai trong platform.tenants.
DO $$
DECLARE
    v_tenant_id uuid := 'b73f1d08-c105-4171-8e56-9b133c437de6';
    v_patient_id uuid;
    v_record_signed_id uuid := '9d2e5c10-7b1a-4d30-9f11-100000000001';
    v_record_review_id uuid := '9d2e5c10-7b1a-4d30-9f11-100000000002';
    v_record_draft_id uuid := '9d2e5c10-7b1a-4d30-9f11-100000000003';
BEGIN
    IF EXISTS (SELECT 1 FROM platform.tenants WHERE id = v_tenant_id) THEN
        SELECT id INTO v_patient_id
        FROM customer.patients
        WHERE tenant_id = v_tenant_id
        ORDER BY created_at ASC
        LIMIT 1;

        IF v_patient_id IS NULL THEN
            v_patient_id := '9d2e5c10-7b1a-4d30-9f11-000000000101';
            INSERT INTO customer.patients (
                id,
                tenant_id,
                full_name,
                gender,
                date_of_birth,
                phone,
                email,
                address,
                status,
                last_visit,
                total_visits,
                created_at,
                updated_at
            )
            VALUES (
                v_patient_id,
                v_tenant_id,
                'Nguyễn Minh Anh',
                'female',
                DATE '1992-05-14',
                '0901234501',
                'minhanh.nguyen@clinicos.demo',
                '128 Nguyễn Thị Minh Khai, Q.3, TP.HCM',
                'active',
                now() - interval '2 days',
                3,
                now() - interval '30 days',
                now()
            )
            ON CONFLICT (id) DO NOTHING;
        END IF;

        INSERT INTO customer.patient_clinical_records (
            id,
            tenant_id,
            patient_id,
            visit_code,
            visit_summary,
            doctor_name,
            visit_date,
            status,
            assessment_text,
            plan_text,
            subjective_text,
            objective_text,
            signed_by,
            signed_at_utc,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                v_record_signed_id,
                v_tenant_id,
                v_patient_id,
                'VIS-2026-0801',
                'Khám Nội tổng quát · Theo dõi huyết áp & mỡ máu',
                'BS. Trần Hoàng Nam',
                now() - interval '7 days',
                'signed',
                'Tăng huyết áp độ 1 ổn định với phác đồ hiện tại; rối loạn lipid máu nhẹ.',
                'Tiếp tục Amlodipine 5mg buổi sáng; kiểm soát chế độ ăn giảm muối, tái khám sau 30 ngày.',
                'Đau đầu nhẹ buổi sáng trong 3 ngày gần đây, không chóng mặt hay đau ngực.',
                'HA: 128/80 mmHg · Mạch: 76 l/phút · SpO2: 99% · BMI: 22.4 kg/m2.',
                'BS. Trần Hoàng Nam',
                now() - interval '7 days' + interval '25 minutes',
                now() - interval '7 days',
                now() - interval '7 days' + interval '25 minutes'
            ),
            (
                v_record_review_id,
                v_tenant_id,
                v_patient_id,
                'VIS-2026-0814',
                'Tái khám Tim mạch · Đọc kết quả sinh hóa máu',
                'BS. Lê Thu Hà',
                now() - interval '2 days',
                'in_review',
                'Chỉ số LDL-C giảm nhẹ so với lần trước; chức năng gan thận trong giới hạn bình thường.',
                'Chờ bác sĩ rà soát bổ sung liều Atorvastatin và xác nhận ký hồ sơ.',
                'Ngủ ngon hơn, hết cảm giác nặng đầu buổi sáng, tuân thủ uống thuốc đều đặn.',
                'HA: 122/78 mmHg · Mạch: 72 l/phút · LDL-C: 3.1 mmol/L · Creatinine: 74 umol/L.',
                NULL,
                NULL,
                now() - interval '2 days',
                now() - interval '1 day'
            ),
            (
                v_record_draft_id,
                v_tenant_id,
                v_patient_id,
                'VIS-2026-0820',
                'Khám Tai Mũi Họng · Viêm mũi dị ứng theo mùa',
                'BS. Phạm Gia Bảo',
                now() - interval '4 hours',
                'draft',
                'Theo dõi viêm mũi dị ứng thời tiết, chưa ghi nhận bội nhiễm xoang.',
                'Rửa mũi nước muối sinh lý 2 lần/ngày, cân nhắc kháng histamine thế hệ 2 nếu hắt hơi nhiều.',
                'Nghẹt mũi nhẹ và hắt hơi vào sáng sớm khi thời tiết chuyển lạnh.',
                'Niêm mạc mũi phù nề nhẹ, họng sạch, nhiệt độ 36.7°C.',
                NULL,
                NULL,
                now() - interval '4 hours',
                now() - interval '2 hours'
            )
        ON CONFLICT (id) DO NOTHING;

        INSERT INTO customer.patient_prescriptions (
            id,
            tenant_id,
            clinical_record_id,
            patient_id,
            prescribed_by,
            diagnosis,
            items_json,
            notes,
            status,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                '9d2e5c10-7b1a-4d30-9f11-200000000001',
                v_tenant_id,
                v_record_signed_id,
                v_patient_id,
                'BS. Trần Hoàng Nam',
                'Tăng huyết áp độ 1 · Rối loạn lipid máu',
                '[
                    {"medicationName":"Amlodipine 5mg","dosage":"1 viên","frequency":"1 lần/ngày (sáng)","durationDays":30,"instructions":"Uống sau ăn sáng, đo huyết áp mỗi sáng."},
                    {"medicationName":"Atorvastatin 10mg","dosage":"1 viên","frequency":"1 lần/ngày (tối)","durationDays":30,"instructions":"Uống trước khi ngủ, tránh bưởi chùm."}
                ]'::jsonb,
                'Không tự ý ngưng thuốc khi thấy huyết áp ổn định.',
                'active',
                now() - interval '7 days',
                now() - interval '7 days'
            ),
            (
                '9d2e5c10-7b1a-4d30-9f11-200000000002',
                v_tenant_id,
                v_record_review_id,
                v_patient_id,
                'BS. Lê Thu Hà',
                'Theo dõi rối loạn lipid máu',
                '[
                    {"medicationName":"Omega-3 1000mg","dosage":"1 viên","frequency":"1 lần/ngày","durationDays":30,"instructions":"Uống cùng bữa ăn chính."}
                ]'::jsonb,
                'Kết hợp vận động tối thiểu 30 phút/ngày.',
                'draft',
                now() - interval '2 days',
                now() - interval '1 day'
            )
        ON CONFLICT (id) DO NOTHING;

        INSERT INTO customer.patient_record_attachments (
            id,
            tenant_id,
            clinical_record_id,
            file_name,
            content_type,
            file_size_bytes,
            storage_key,
            category,
            uploaded_by,
            created_at_utc
        )
        VALUES
            (
                '9d2e5c10-7b1a-4d30-9f11-300000000001',
                v_tenant_id,
                v_record_signed_id,
                'ecg-12-lead-20260801.pdf',
                'application/pdf',
                248120,
                'tenants/b73f1d08-c105-4171-8e56-9b133c437de6/emr/ecg-12-lead-20260801.pdf',
                'diagnostic',
                'KTV. Võ Minh Tuấn',
                now() - interval '7 days'
            ),
            (
                '9d2e5c10-7b1a-4d30-9f11-300000000002',
                v_tenant_id,
                v_record_review_id,
                'lipid-panel-biochem-20260814.pdf',
                'application/pdf',
                184320,
                'tenants/b73f1d08-c105-4171-8e56-9b133c437de6/emr/lipid-panel-biochem-20260814.pdf',
                'lab',
                'XN. Nguyễn Thảo Vy',
                now() - interval '2 days'
            )
        ON CONFLICT (id) DO NOTHING;
    END IF;
END $$;
