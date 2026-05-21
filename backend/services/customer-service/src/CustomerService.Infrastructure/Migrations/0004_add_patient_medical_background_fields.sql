-- Migration 0004: Bo sung tien su benh va di ung cho ho so benh nhan.
-- Rollback thu cong: xoa cac cot medical_history_* va allergy_* neu chac chan chua co du lieu can giu.
-- Query path chinh van la tenant_id + id qua index/primary key hien co, khong can them index rieng.

ALTER TABLE customer.patients
    -- Benh man tinh do phong kham ghi nhan trong ho so benh nhan.
    ADD COLUMN IF NOT EXISTS medical_history_chronic text NOT NULL DEFAULT '',
    -- Tien su phau thuat/thu thuat quan trong cua benh nhan.
    ADD COLUMN IF NOT EXISTS medical_history_surgeries text NOT NULL DEFAULT '',
    -- Tien su gia dinh co y nghia lam sang.
    ADD COLUMN IF NOT EXISTS medical_history_family text NOT NULL DEFAULT '',
    -- Di ung thuoc can canh bao khi ke toa.
    ADD COLUMN IF NOT EXISTS allergy_drug text NOT NULL DEFAULT '',
    -- Di ung thuc pham do benh nhan/phong kham ghi nhan.
    ADD COLUMN IF NOT EXISTS allergy_food text NOT NULL DEFAULT '',
    -- Di ung moi truong nhu bui, phan hoa hoac tac nhan theo mua.
    ADD COLUMN IF NOT EXISTS allergy_environmental text NOT NULL DEFAULT '';

COMMENT ON COLUMN customer.patients.medical_history_chronic IS 'Benh man tinh cua benh nhan trong tenant.';
COMMENT ON COLUMN customer.patients.medical_history_surgeries IS 'Tien su phau thuat hoac thu thuat quan trong cua benh nhan.';
COMMENT ON COLUMN customer.patients.medical_history_family IS 'Tien su gia dinh co y nghia lam sang cua benh nhan.';
COMMENT ON COLUMN customer.patients.allergy_drug IS 'Di ung thuoc can canh bao khi kham va ke toa.';
COMMENT ON COLUMN customer.patients.allergy_food IS 'Di ung thuc pham cua benh nhan.';
COMMENT ON COLUMN customer.patients.allergy_environmental IS 'Di ung moi truong cua benh nhan.';
