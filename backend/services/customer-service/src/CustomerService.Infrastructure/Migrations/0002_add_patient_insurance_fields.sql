-- Migration 0002: Bo sung nhom thong tin bao hiem cho ho so benh nhan.
-- Rollback thu cong: xoa cac cot insurance_* neu chac chan chua co du lieu can giu.

ALTER TABLE customer.patients
    -- Ten nha cung cap bao hiem/BHYT do phong kham nhap cho benh nhan.
    ADD COLUMN IF NOT EXISTS insurance_provider text NOT NULL DEFAULT '',
    -- Ma hop dong/the bao hiem, van thuoc patient tenant-owned data.
    ADD COLUMN IF NOT EXISTS insurance_policy_code text NOT NULL DEFAULT '',
    -- Ngay het han quyen loi bao hiem neu co.
    ADD COLUMN IF NOT EXISTS insurance_expires_at date NULL,
    -- Goi/quyen loi bao hiem hien thi trong ho so benh nhan.
    ADD COLUMN IF NOT EXISTS insurance_plan text NOT NULL DEFAULT '',
    -- Trang thai verify voi nha cung cap bao hiem, dang text MVP de chua khoa lifecycle qua som.
    ADD COLUMN IF NOT EXISTS insurance_verify_status text NOT NULL DEFAULT '';

COMMENT ON COLUMN customer.patients.insurance_provider IS 'Ten nha cung cap bao hiem/BHYT cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patients.insurance_policy_code IS 'Ma the hoac hop dong bao hiem cua benh nhan.';
COMMENT ON COLUMN customer.patients.insurance_expires_at IS 'Ngay het han quyen loi bao hiem neu phong kham co thong tin.';
COMMENT ON COLUMN customer.patients.insurance_plan IS 'Ten goi/quyen loi bao hiem duoc hien thi trong ho so.';
COMMENT ON COLUMN customer.patients.insurance_verify_status IS 'Trang thai phong kham da verify bao hiem voi provider hay chua.';
