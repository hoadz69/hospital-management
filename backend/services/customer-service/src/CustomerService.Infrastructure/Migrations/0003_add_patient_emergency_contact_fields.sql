-- Migration 0003: Bo sung lien he khan chinh cho ho so benh nhan.
-- Rollback thu cong: xoa cac cot emergency_contact_* neu chac chan chua co du lieu can giu.

ALTER TABLE customer.patients
    -- Ten nguoi lien he khan do phong kham nhap cho benh nhan.
    ADD COLUMN IF NOT EXISTS emergency_contact_name text NOT NULL DEFAULT '',
    -- Moi quan he cua nguoi lien he khan voi benh nhan.
    ADD COLUMN IF NOT EXISTS emergency_contact_relationship text NOT NULL DEFAULT '',
    -- So dien thoai nguoi lien he khan, van thuoc patient tenant-owned data.
    ADD COLUMN IF NOT EXISTS emergency_contact_phone text NOT NULL DEFAULT '';

COMMENT ON COLUMN customer.patients.emergency_contact_name IS 'Ten nguoi lien he khan chinh cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patients.emergency_contact_relationship IS 'Moi quan he cua nguoi lien he khan voi benh nhan.';
COMMENT ON COLUMN customer.patients.emergency_contact_phone IS 'So dien thoai nguoi lien he khan cua benh nhan.';
