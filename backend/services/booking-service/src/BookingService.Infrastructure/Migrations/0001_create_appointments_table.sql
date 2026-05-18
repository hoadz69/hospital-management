-- Migration 0001: Tao bang appointments cho Booking Service.
-- Schema booking rieng cho bounded context booking-service.
-- Idempotent: dung IF NOT EXISTS cho moi object.

-- Tao schema booking neu chua co.
CREATE SCHEMA IF NOT EXISTS booking;

-- Bang lich hen kham benh, tenant-owned.
CREATE TABLE IF NOT EXISTS booking.appointments (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    patient_name text NOT NULL,
    patient_phone text NOT NULL,
    service_id uuid NOT NULL,
    service_name text NOT NULL DEFAULT '''',
    staff_id uuid NOT NULL,
    staff_name text NOT NULL DEFAULT '''',
    date date NOT NULL,
    start_time time NOT NULL,
    end_time time NOT NULL,
    status text NOT NULL DEFAULT ''confirmed'',
    source text NOT NULL DEFAULT ''online'',
    notes text NOT NULL DEFAULT '''',
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_appointments PRIMARY KEY (id),
    CONSTRAINT ck_appointments_status CHECK (status IN (''confirmed'', ''waiting'', ''in_progress'', ''completed'', ''cancelled'', ''no_show'')),
    CONSTRAINT ck_appointments_source CHECK (source IN (''online'', ''phone'', ''walk_in'', ''referral''))
);

-- Index tenant isolation.
CREATE INDEX IF NOT EXISTS idx_appointments_tenant_id
    ON booking.appointments (tenant_id);

-- Index tim kiem theo tenant + ngay (query chinh cua FE).
CREATE INDEX IF NOT EXISTS idx_appointments_tenant_date
    ON booking.appointments (tenant_id, date);

-- Index tim kiem theo tenant + staff (xem lich cua bac si).
CREATE INDEX IF NOT EXISTS idx_appointments_tenant_staff
    ON booking.appointments (tenant_id, staff_id, date);

-- Comment bang va cot chinh.
COMMENT ON TABLE booking.appointments IS ''Lich hen kham benh cua benh nhan, tenant-owned. Lien ket voi Catalog Service qua service_id va staff_id.'';
COMMENT ON COLUMN booking.appointments.tenant_id IS ''ID tenant so huu lich hen, bat buoc cho tenant isolation.'';
COMMENT ON COLUMN booking.appointments.service_id IS ''ID dich vu tu Catalog Service, denormalized service_name de hien thi.'';
COMMENT ON COLUMN booking.appointments.staff_id IS ''ID nhan su tu Catalog Service, denormalized staff_name de hien thi.'';
