-- Migration 0003: Luu audit khi Clinic Admin cap nhat lich lam viec va dich vu duoc gan cho nhan su.
-- Bang audit nay thuoc Catalog Service, tenant-owned va khong goi provider thong bao ben ngoai.
-- Idempotent: dung IF NOT EXISTS cho object moi.

-- Bang audit thao tac thay doi lich lam viec/dich vu gan cho nhan su.
CREATE TABLE IF NOT EXISTS catalog.staff_schedule_audit_logs (
    -- Dinh danh audit row dung de trace thao tac schedule.
    id uuid NOT NULL,
    -- Tenant so huu nhan su va audit row.
    tenant_id uuid NOT NULL,
    -- Nhan su bi thay doi lich lam viec hoac danh sach dich vu duoc gan.
    staff_id uuid NOT NULL REFERENCES catalog.staff_members (id) ON DELETE CASCADE,
    -- Loai thao tac audit, hien tai la replace-schedule.
    action_type text NOT NULL,
    -- So dong lich lam viec sau khi Application normalize.
    schedule_day_count integer NOT NULL DEFAULT 0,
    -- So dich vu duoc gan sau khi Application normalize.
    assigned_service_count integer NOT NULL DEFAULT 0,
    -- Actor yeu cau thay doi; co the la user id/email hoac fallback an toan.
    requested_by text NOT NULL,
    -- Ly do audit de nhan biet ngu canh nghiep vu cua thay doi.
    audit_reason text NOT NULL,
    -- Correlation id noi audit voi request/log neu co.
    correlation_id text NULL,
    -- Thoi diem ghi audit theo UTC.
    created_at_utc timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_staff_schedule_audit_logs PRIMARY KEY (id),
    CONSTRAINT ck_staff_schedule_audit_logs_counts_non_negative CHECK (
        schedule_day_count >= 0 AND assigned_service_count >= 0
    )
);

-- Index doc audit moi nhat cua mot nhan su trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_schedule_audit_logs_tenant_staff_created
    ON catalog.staff_schedule_audit_logs (tenant_id, staff_id, created_at_utc DESC);

-- Index doc audit moi nhat toan tenant cho man hinh quan tri sau nay.
CREATE INDEX IF NOT EXISTS idx_staff_schedule_audit_logs_tenant_created
    ON catalog.staff_schedule_audit_logs (tenant_id, created_at_utc DESC);

COMMENT ON TABLE catalog.staff_schedule_audit_logs IS 'Luu audit provider-free khi Clinic Admin cap nhat lich lam viec hoac dich vu duoc gan cho nhan su.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.tenant_id IS 'ID tenant so huu nhan su va audit row, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.staff_id IS 'ID nhan su bi thay doi lich lam viec hoac danh sach dich vu duoc gan.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.action_type IS 'Loai thao tac audit, vi du replace-schedule.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.schedule_day_count IS 'So dong lich lam viec sau khi Application normalize.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.assigned_service_count IS 'So dich vu duoc gan sau khi Application normalize.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.requested_by IS 'Actor yeu cau thay doi lich nhan su.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.audit_reason IS 'Ly do audit giai thich ngu canh thay doi lich nhan su.';
COMMENT ON COLUMN catalog.staff_schedule_audit_logs.correlation_id IS 'Correlation id noi audit voi request/log neu co.';
COMMENT ON CONSTRAINT ck_staff_schedule_audit_logs_counts_non_negative ON catalog.staff_schedule_audit_logs IS 'So dong lich va so dich vu gan khong duoc am.';
COMMENT ON INDEX catalog.idx_staff_schedule_audit_logs_tenant_staff_created IS 'Tang toc doc audit schedule moi nhat cua mot nhan su trong tenant.';
COMMENT ON INDEX catalog.idx_staff_schedule_audit_logs_tenant_created IS 'Tang toc doc audit schedule moi nhat toan tenant.';
