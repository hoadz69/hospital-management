-- Migration 0002: Them lich lam viec va dich vu duoc gan cho nhan su Catalog Service.
-- Schema catalog la bounded context cua catalog-service; du lieu tenant-owned luon co tenant_id.
-- Idempotent: dung IF NOT EXISTS cho object moi.

-- Bang lich lam viec theo thu trong tuan cua nhan su.
CREATE TABLE IF NOT EXISTS catalog.staff_work_schedules (
    -- Dinh danh dong lich, dung cho API/doc/debug sau nay.
    id uuid NOT NULL,
    -- Tenant so huu lich lam viec, bat buoc de query tenant-scoped.
    tenant_id uuid NOT NULL,
    -- Nhan su so huu lich lam viec.
    staff_id uuid NOT NULL REFERENCES catalog.staff_members (id) ON DELETE CASCADE,
    -- Thu trong tuan theo quy uoc 1..7.
    day_of_week integer NOT NULL,
    -- Gio bat dau lam viec, luu dang HH:mm tu client.
    start_time text NOT NULL DEFAULT '',
    -- Gio ket thuc lam viec, luu dang HH:mm tu client.
    end_time text NOT NULL DEFAULT '',
    -- Cho biet nhan su co lam trong ngay nay hay khong.
    is_available boolean NOT NULL DEFAULT false,
    -- Thoi diem tao dong lich theo UTC.
    created_at timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat dong lich theo UTC.
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_staff_work_schedules PRIMARY KEY (id),
    CONSTRAINT ck_staff_work_schedules_day CHECK (day_of_week BETWEEN 1 AND 7),
    CONSTRAINT ck_staff_work_schedules_time_required CHECK (
        is_available = false OR (length(start_time) > 0 AND length(end_time) > 0)
    ),
    CONSTRAINT ux_staff_work_schedules_tenant_staff_day UNIQUE (tenant_id, staff_id, day_of_week)
);

-- Index query lich theo nhan su trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_work_schedules_tenant_staff
    ON catalog.staff_work_schedules (tenant_id, staff_id);

-- Bang gan dich vu cho nhan su.
CREATE TABLE IF NOT EXISTS catalog.staff_service_assignments (
    -- Tenant so huu quan he gan dich vu.
    tenant_id uuid NOT NULL,
    -- Nhan su duoc gan dich vu.
    staff_id uuid NOT NULL REFERENCES catalog.staff_members (id) ON DELETE CASCADE,
    -- Dich vu duoc gan cho nhan su.
    service_id uuid NOT NULL REFERENCES catalog.clinic_services (id) ON DELETE CASCADE,
    -- Thoi diem tao quan he theo UTC.
    created_at timestamptz NOT NULL DEFAULT now(),
    -- Thoi diem cap nhat quan he theo UTC.
    updated_at timestamptz NOT NULL DEFAULT now(),
    -- Khoa chinh composite cung la invariant: mot dich vu chi duoc gan mot lan cho mot nhan su trong tenant.
    CONSTRAINT pk_staff_service_assignments PRIMARY KEY (tenant_id, staff_id, service_id)
);

-- Index query dich vu duoc gan theo nhan su trong tenant.
CREATE INDEX IF NOT EXISTS idx_staff_service_assignments_tenant_staff
    ON catalog.staff_service_assignments (tenant_id, staff_id);

COMMENT ON TABLE catalog.staff_work_schedules IS 'Luu lich lam viec theo thu trong tuan cua nhan su phong kham trong tenant.';
COMMENT ON COLUMN catalog.staff_work_schedules.tenant_id IS 'ID tenant so huu lich lam viec, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_work_schedules.staff_id IS 'ID nhan su so huu dong lich lam viec.';
COMMENT ON COLUMN catalog.staff_work_schedules.day_of_week IS 'Thu trong tuan theo quy uoc 1..7.';
COMMENT ON COLUMN catalog.staff_work_schedules.is_available IS 'Cho biet nhan su co lam viec trong ngay nay hay khong.';
COMMENT ON CONSTRAINT ux_staff_work_schedules_tenant_staff_day ON catalog.staff_work_schedules IS 'Moi nhan su chi co mot cau hinh lich cho moi thu trong tenant.';
COMMENT ON INDEX catalog.idx_staff_work_schedules_tenant_staff IS 'Tang toc load lich lam viec theo nhan su trong tenant.';

COMMENT ON TABLE catalog.staff_service_assignments IS 'Luu quan he dich vu duoc gan cho nhan su phong kham trong tenant.';
COMMENT ON COLUMN catalog.staff_service_assignments.tenant_id IS 'ID tenant so huu quan he gan dich vu, bat buoc cho tenant isolation.';
COMMENT ON COLUMN catalog.staff_service_assignments.staff_id IS 'ID nhan su duoc gan dich vu.';
COMMENT ON COLUMN catalog.staff_service_assignments.service_id IS 'ID dich vu duoc gan cho nhan su.';
COMMENT ON CONSTRAINT pk_staff_service_assignments ON catalog.staff_service_assignments IS 'Mot dich vu chi duoc gan mot lan cho mot nhan su trong tenant.';
COMMENT ON INDEX catalog.idx_staff_service_assignments_tenant_staff IS 'Tang toc load dich vu duoc gan theo nhan su trong tenant.';
