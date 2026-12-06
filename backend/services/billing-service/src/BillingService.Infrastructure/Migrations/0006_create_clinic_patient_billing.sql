-- Migration 0006: Tao bang thu ngan phong kham (hoa don benh nhan & giao dich thanh toan).
-- Tach biet hoan toan voi billing SaaS cap Owner (billing.tenant_billing_summaries, billing.invoices, billing.payments).
-- Idempotent: dung IF NOT EXISTS va ON CONFLICT DO NOTHING cho seed du lieu.

CREATE SCHEMA IF NOT EXISTS billing;

-- Hoa don thu phi benh nhan tai quay thu ngan phong kham, tenant-owned.
CREATE TABLE IF NOT EXISTS billing.clinic_patient_invoices (
    -- Dinh danh hoa don benh nhan.
    id uuid NOT NULL,
    -- Tenant phong kham so huu hoa don.
    tenant_id uuid NOT NULL,
    -- So hoa don duy nhat trong pham vi tenant, vi du INV-2026-0584.
    invoice_number text NOT NULL,
    -- Dinh danh benh nhan neu gan voi ho so Customer Service.
    patient_id uuid NULL,
    -- Ten benh nhan hien thi tren hoa don.
    patient_name text NOT NULL,
    -- Dinh danh lich hen lien quan neu co.
    appointment_id uuid NULL,
    -- Ngay phat hanh hoa don.
    issued_date date NOT NULL,
    -- Ngay den han thanh toan neu co.
    due_date date NULL,
    -- Tong tien truoc chiet khau tinh bang VND.
    subtotal_vnd bigint NOT NULL,
    -- So tien giam gia tinh bang VND.
    discount_vnd bigint NOT NULL DEFAULT 0,
    -- Tong tien phai thanh toan sau chiet khau tinh bang VND.
    total_vnd bigint NOT NULL,
    -- Tong tien da thu thuc te tinh bang VND.
    paid_vnd bigint NOT NULL DEFAULT 0,
    -- Trang thai hoa don: pending, paid, partially_paid, overdue, refunded hoac void.
    status text NOT NULL DEFAULT 'pending',
    -- Mang JSONB danh sach hang muc dich vu: description, quantity, unitPriceVnd, lineTotalVnd, serviceId.
    line_items_json jsonb NOT NULL DEFAULT '[]'::jsonb,
    -- Ghi chu kem theo hoa don.
    notes text NOT NULL DEFAULT '',
    -- Thoi diem tao hoa don theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat hoa don gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_clinic_patient_invoices PRIMARY KEY (id),
    CONSTRAINT ux_clinic_patient_invoices_tenant_number UNIQUE (tenant_id, invoice_number),
    CONSTRAINT ck_clinic_patient_invoices_subtotal CHECK (subtotal_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_discount CHECK (discount_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_total CHECK (total_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_paid CHECK (paid_vnd >= 0),
    CONSTRAINT ck_clinic_patient_invoices_status
        CHECK (status IN ('pending', 'paid', 'partially_paid', 'overdue', 'refunded', 'void')),
    CONSTRAINT ck_clinic_patient_invoices_line_items_array
        CHECK (jsonb_typeof(line_items_json) = 'array'),
    CONSTRAINT ck_clinic_patient_invoices_patient_name_not_blank
        CHECK (length(trim(patient_name)) > 0)
);

-- Tang toc danh sach hoa don theo tenant va ngay phat hanh moi nhat.
CREATE INDEX IF NOT EXISTS idx_clinic_patient_invoices_tenant_issued
    ON billing.clinic_patient_invoices (tenant_id, issued_date DESC, created_at_utc DESC);

-- Giao dich thu tien / hoan tien cua benh nhan tai phong kham, tenant-owned.
CREATE TABLE IF NOT EXISTS billing.clinic_patient_payments (
    -- Dinh danh giao dich thanh toan.
    id uuid NOT NULL,
    -- Tenant phong kham so huu giao dich.
    tenant_id uuid NOT NULL,
    -- So phieu thu duy nhat trong pham vi tenant, vi du PAY-2026-019.
    payment_number text NOT NULL,
    -- Hoa don duoc thanh toan.
    invoice_id uuid NOT NULL,
    -- Ten benh nhan thuc hien thanh toan.
    patient_name text NOT NULL,
    -- Phuong thuc thanh toan: Cash, VietQR, VNPay, MoMo, Card hoac Insurance.
    method text NOT NULL,
    -- So tien giao dich tinh bang VND (> 0).
    amount_vnd bigint NOT NULL,
    -- Trang thai giao dich: matched, pending, refund_requested hoac refunded.
    status text NOT NULL DEFAULT 'matched',
    -- Thoi diem thu tien theo UTC.
    collected_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Ma tham chieu giao dich ben thu ba neu co.
    reference_code text NULL,
    -- Ghi chu thu ngan hoac doi soat.
    note text NOT NULL DEFAULT '',
    -- Ly do hoan tien neu giao dich co yeu cau hoan.
    refund_reason text NULL,
    -- Thoi diem tao giao dich theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat giao dich gan nhat theo UTC.
    updated_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_clinic_patient_payments PRIMARY KEY (id),
    CONSTRAINT fk_clinic_patient_payments_invoice
        FOREIGN KEY (invoice_id)
        REFERENCES billing.clinic_patient_invoices (id)
        ON DELETE CASCADE,
    CONSTRAINT ux_clinic_patient_payments_tenant_number UNIQUE (tenant_id, payment_number),
    CONSTRAINT ck_clinic_patient_payments_method
        CHECK (method IN ('Cash', 'VietQR', 'VNPay', 'MoMo', 'Card', 'Insurance')),
    CONSTRAINT ck_clinic_patient_payments_amount CHECK (amount_vnd > 0),
    CONSTRAINT ck_clinic_patient_payments_status
        CHECK (status IN ('matched', 'pending', 'refund_requested', 'refunded')),
    CONSTRAINT ck_clinic_patient_payments_patient_name_not_blank
        CHECK (length(trim(patient_name)) > 0)
);

-- Tang toc danh sach giao dich thu ngan theo tenant va thoi diem thu tien moi nhat.
CREATE INDEX IF NOT EXISTS idx_clinic_patient_payments_tenant_collected
    ON billing.clinic_patient_payments (tenant_id, collected_at_utc DESC);

COMMENT ON TABLE billing.clinic_patient_invoices IS 'Hoa don benh nhan tai quay thu ngan phong kham, tach biet voi billing SaaS cap Owner.';
COMMENT ON COLUMN billing.clinic_patient_invoices.tenant_id IS 'Tenant so huu hoa don benh nhan.';
COMMENT ON COLUMN billing.clinic_patient_invoices.line_items_json IS 'Mang JSONB chi tiet cac hang muc dich vu trong hoa don.';
COMMENT ON TABLE billing.clinic_patient_payments IS 'Giao dich thanh toan va hoan tien benh nhan tai phong kham.';
COMMENT ON COLUMN billing.clinic_patient_payments.invoice_id IS 'Hoa don benh nhan tuong ung.';
COMMENT ON INDEX billing.idx_clinic_patient_invoices_tenant_issued IS 'Tang toc truy van hoa don benh nhan theo tenant va ngay phat hanh.';
COMMENT ON INDEX billing.idx_clinic_patient_payments_tenant_collected IS 'Tang toc truy van giao dich thu ngan theo tenant va thoi gian thu.';

-- Seed du lieu mau idempotent cho tenant mac dinh neu ton tai trong platform.tenants.
DO $$
DECLARE
    v_tenant_id uuid := 'b73f1d08-c105-4171-8e56-9b133c437de6';
    v_inv_paid uuid := '8c1a4b20-6f22-4b10-8a22-100000000001';
    v_inv_partial uuid := '8c1a4b20-6f22-4b10-8a22-100000000002';
    v_inv_pending uuid := '8c1a4b20-6f22-4b10-8a22-100000000003';
    v_inv_refund_req uuid := '8c1a4b20-6f22-4b10-8a22-100000000004';
BEGIN
    IF EXISTS (SELECT 1 FROM platform.tenants WHERE id = v_tenant_id) THEN
        INSERT INTO billing.clinic_patient_invoices (
            id,
            tenant_id,
            invoice_number,
            patient_id,
            patient_name,
            appointment_id,
            issued_date,
            due_date,
            subtotal_vnd,
            discount_vnd,
            total_vnd,
            paid_vnd,
            status,
            line_items_json,
            notes,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                v_inv_paid,
                v_tenant_id,
                'INV-2026-0581',
                NULL,
                'Nguyễn Minh Anh',
                NULL,
                (now() - interval '3 days')::date,
                (now() + interval '4 days')::date,
                650000,
                50000,
                600000,
                600000,
                'paid',
                '[
                    {"description":"Khám Nội tổng quát chuyên sâu","quantity":1,"unitPriceVnd":350000,"lineTotalVnd":350000},
                    {"description":"Điện tâm đồ 12 chuyển đạo","quantity":1,"unitPriceVnd":300000,"lineTotalVnd":300000}
                ]'::jsonb,
                'Thanh toán đủ qua VietQR tại quầy.',
                now() - interval '3 days',
                now() - interval '3 days'
            ),
            (
                v_inv_partial,
                v_tenant_id,
                'INV-2026-0582',
                NULL,
                'Trần Quốc Bảo',
                NULL,
                (now() - interval '1 day')::date,
                (now() + interval '7 days')::date,
                1400000,
                100000,
                1300000,
                800000,
                'partially_paid',
                '[
                    {"description":"Gói xét nghiệm sinh hóa & mỡ máu","quantity":1,"unitPriceVnd":950000,"lineTotalVnd":950000},
                    {"description":"Siêu âm ổ bụng tổng quát","quantity":1,"unitPriceVnd":450000,"lineTotalVnd":450000}
                ]'::jsonb,
                'Đã tạm ứng 800.000đ, phần còn lại thanh toán khi nhận kết quả.',
                now() - interval '1 day',
                now() - interval '1 day'
            ),
            (
                v_inv_pending,
                v_tenant_id,
                'INV-2026-0583',
                NULL,
                'Lê Thị Hồng Nhung',
                NULL,
                now()::date,
                (now() + interval '7 days')::date,
                420000,
                0,
                420000,
                0,
                'pending',
                '[
                    {"description":"Khám Tai Mũi Họng & nội soi","quantity":1,"unitPriceVnd":420000,"lineTotalVnd":420000}
                ]'::jsonb,
                'Chờ thanh toán tại quầy thu ngân.',
                now() - interval '2 hours',
                now() - interval '2 hours'
            ),
            (
                v_inv_refund_req,
                v_tenant_id,
                'INV-2026-0584',
                NULL,
                'Phạm Văn Khải',
                NULL,
                (now() - interval '2 days')::date,
                (now() + interval '5 days')::date,
                500000,
                0,
                500000,
                500000,
                'paid',
                '[
                    {"description":"Chụp X-Quang ngực thẳng","quantity":1,"unitPriceVnd":500000,"lineTotalVnd":500000}
                ]'::jsonb,
                'Bệnh nhân yêu cầu hoàn phí do đổi lịch chụp.',
                now() - interval '2 days',
                now() - interval '1 day'
            )
        ON CONFLICT (tenant_id, invoice_number) DO NOTHING;

        INSERT INTO billing.clinic_patient_payments (
            id,
            tenant_id,
            payment_number,
            invoice_id,
            patient_name,
            method,
            amount_vnd,
            status,
            collected_at_utc,
            reference_code,
            note,
            refund_reason,
            created_at_utc,
            updated_at_utc
        )
        VALUES
            (
                '8c1a4b20-6f22-4b10-8a22-200000000001',
                v_tenant_id,
                'PAY-2026-0191',
                v_inv_paid,
                'Nguyễn Minh Anh',
                'VietQR',
                600000,
                'matched',
                now() - interval '3 days',
                'VQR-202605-8812',
                'Khớp sao kê tự động qua VietQR.',
                NULL,
                now() - interval '3 days',
                now() - interval '3 days'
            ),
            (
                '8c1a4b20-6f22-4b10-8a22-200000000002',
                v_tenant_id,
                'PAY-2026-0192',
                v_inv_partial,
                'Trần Quốc Bảo',
                'Cash',
                800000,
                'matched',
                now() - interval '1 day',
                NULL,
                'Thu tiền mặt tạm ứng đợt 1.',
                NULL,
                now() - interval '1 day',
                now() - interval '1 day'
            ),
            (
                '8c1a4b20-6f22-4b10-8a22-200000000003',
                v_tenant_id,
                'PAY-2026-0193',
                v_inv_refund_req,
                'Phạm Văn Khải',
                'VNPay',
                500000,
                'refund_requested',
                now() - interval '2 days',
                'VNP-202605-4410',
                'Chờ kế toán xác nhận hoàn tiền.',
                'Bệnh nhân hủy chỉ định X-Quang trước khi thực hiện.',
                now() - interval '2 days',
                now() - interval '1 day'
            )
        ON CONFLICT (tenant_id, payment_number) DO NOTHING;
    END IF;
END $$;
