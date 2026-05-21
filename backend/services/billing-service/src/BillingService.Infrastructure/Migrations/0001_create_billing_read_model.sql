-- Migration 0001: Tao read model billing read-only cho Owner Admin.
-- Rollback thu cong neu can: drop cac bang billing.usage_snapshots, billing.plan_changes,
-- billing.payments, billing.invoices, billing.tenant_billing_summaries sau khi da backup du lieu billing.

create schema if not exists billing;

-- Luu tong quan billing hien hanh cua tung tenant de Owner Admin xem nhanh.
create table if not exists billing.tenant_billing_summaries (
    -- Tenant so huu snapshot billing, dong thoi la khoa chinh cua read model.
    tenant_id uuid not null,
    -- Ma goi hien tai cua tenant.
    plan_code text not null,
    -- Ten hien thi cua goi hien tai.
    plan_name text not null,
    -- Doanh thu dinh ky hang thang du kien, dung numeric de khong mat chinh xac tien te.
    mrr numeric(12,2) not null,
    -- Tong tien chua thanh toan hien tai cua tenant.
    outstanding numeric(12,2) not null,
    -- Ngay du kien phat hanh hoa don tiep theo.
    next_invoice_date date not null,
    -- Nguon du lieu tra ve cho UI, mac dinh la read-model khi da co persistence.
    source text not null default 'read-model',
    -- Thoi diem tao snapshot theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat snapshot gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_billing_summaries primary key (tenant_id),
    -- Tien billing khong duoc am trong read model hien thi.
    constraint ck_tenant_billing_summaries_non_negative_amounts check (mrr >= 0 and outstanding >= 0)
);

-- Luu cac hoa don gan voi tenant trong read model billing.
create table if not exists billing.invoices (
    -- Dinh danh hoa don trong Billing Service.
    id uuid not null,
    -- Tenant so huu hoa don.
    tenant_id uuid not null,
    -- So hoa don hien thi cho Owner Admin.
    invoice_number text not null,
    -- Ngay phat hanh hoa don.
    issued_date date not null,
    -- Ngay den han thanh toan.
    due_date date not null,
    -- Tong tien tren hoa don.
    amount numeric(12,2) not null,
    -- Trang thai hoa don da chuan hoa cho UI.
    status text not null,
    -- Thoi diem tao row read model theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_invoices primary key (id),
    constraint fk_invoices_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id),
    -- So hoa don khong duoc trung trong cung tenant.
    constraint ux_billing_invoices_tenant_invoice_number unique (tenant_id, invoice_number),
    -- Tong tien hoa don khong duoc am.
    constraint ck_billing_invoices_amount_non_negative check (amount >= 0)
);

-- Query path Owner Admin: lay hoa don gan nhat cua tenant theo ngay den han.
create index if not exists idx_billing_invoices_tenant_due_date
    on billing.invoices (tenant_id, due_date desc);

-- Luu cac thanh toan gan voi tenant trong read model billing.
create table if not exists billing.payments (
    -- Dinh danh thanh toan trong Billing Service.
    id uuid not null,
    -- Tenant so huu thanh toan.
    tenant_id uuid not null,
    -- Thoi diem ghi nhan thanh toan theo UTC.
    paid_at_utc timestamptz not null,
    -- So tien da thanh toan.
    amount numeric(12,2) not null,
    -- Kenh/phuong thuc thanh toan da chuan hoa cho UI.
    method text not null,
    -- Trang thai thanh toan da chuan hoa cho UI.
    status text not null,
    constraint pk_payments primary key (id),
    constraint fk_payments_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id),
    -- So tien thanh toan khong duoc am.
    constraint ck_billing_payments_amount_non_negative check (amount >= 0)
);

-- Query path Owner Admin: lay thanh toan moi nhat cua tenant.
create index if not exists idx_billing_payments_tenant_paid_at
    on billing.payments (tenant_id, paid_at_utc desc);

-- Luu lich su doi goi gan nhat cua tenant.
create table if not exists billing.plan_changes (
    -- Dinh danh row lich su doi goi.
    id uuid not null,
    -- Tenant so huu lich su doi goi.
    tenant_id uuid not null,
    -- Thoi diem doi goi theo UTC.
    changed_at_utc timestamptz not null,
    -- Ma goi truoc do, null neu la gan dau tien.
    from_plan_code text null,
    -- Ma goi moi sau khi thay doi.
    to_plan_code text not null,
    -- Ly do nghiep vu hoac nguon thao tac doi goi.
    reason text not null,
    constraint pk_plan_changes primary key (id),
    constraint fk_plan_changes_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id)
);

-- Query path Owner Admin: lay lich su doi goi moi nhat cua tenant.
create index if not exists idx_billing_plan_changes_tenant_changed_at
    on billing.plan_changes (tenant_id, changed_at_utc desc);

-- Luu snapshot su dung module/tai nguyen cua tenant.
create table if not exists billing.usage_snapshots (
    -- Dinh danh row usage trong Billing Service.
    id uuid not null,
    -- Tenant so huu chi so usage.
    tenant_id uuid not null,
    -- Ten chi so usage, vi du active_staff.
    metric text not null,
    -- Gia tri da su dung.
    used_value numeric(14,2) not null,
    -- Gioi han cua goi, null neu khong gioi han.
    limit_value numeric(14,2) null,
    -- Don vi hien thi cua chi so usage.
    unit text not null,
    constraint pk_usage_snapshots primary key (id),
    constraint fk_usage_snapshots_tenant_billing_summary
        foreign key (tenant_id) references billing.tenant_billing_summaries (tenant_id),
    -- Moi tenant chi co mot row cho moi metric trong snapshot hien tai.
    constraint ux_billing_usage_snapshots_tenant_metric unique (tenant_id, metric),
    -- Gia tri usage khong duoc am.
    constraint ck_billing_usage_snapshots_used_non_negative check (used_value >= 0)
);

-- Query path Owner Admin: lay usage theo tenant va metric.
create index if not exists idx_billing_usage_snapshots_tenant_metric
    on billing.usage_snapshots (tenant_id, metric);

comment on table billing.tenant_billing_summaries is 'Snapshot tong quan billing hien hanh cua tung tenant cho Owner Admin.';
comment on column billing.tenant_billing_summaries.tenant_id is 'Tenant so huu snapshot billing.';
comment on column billing.tenant_billing_summaries.plan_code is 'Ma goi hien tai cua tenant.';
comment on column billing.tenant_billing_summaries.plan_name is 'Ten hien thi cua goi hien tai.';
comment on column billing.tenant_billing_summaries.mrr is 'Doanh thu dinh ky hang thang du kien cua tenant.';
comment on column billing.tenant_billing_summaries.outstanding is 'Tong tien chua thanh toan cua tenant.';
comment on column billing.tenant_billing_summaries.next_invoice_date is 'Ngay du kien phat hanh hoa don tiep theo.';
comment on column billing.tenant_billing_summaries.source is 'Nguon du lieu billing response, mac dinh read-model khi da persist.';
comment on constraint ck_tenant_billing_summaries_non_negative_amounts on billing.tenant_billing_summaries is 'Dam bao cac tong tien billing khong am.';

comment on table billing.invoices is 'Hoa don read-only cua tenant trong Billing Service.';
comment on column billing.invoices.tenant_id is 'Tenant so huu hoa don.';
comment on column billing.invoices.invoice_number is 'So hoa don hien thi cho Owner Admin.';
comment on column billing.invoices.amount is 'Tong tien tren hoa don.';
comment on constraint ux_billing_invoices_tenant_invoice_number on billing.invoices is 'Dam bao so hoa don khong trung trong cung tenant.';
comment on index billing.idx_billing_invoices_tenant_due_date is 'Tang toc lay hoa don gan nhat theo tenant va due_date.';

comment on table billing.payments is 'Thanh toan read-only cua tenant trong Billing Service.';
comment on column billing.payments.tenant_id is 'Tenant so huu thanh toan.';
comment on column billing.payments.paid_at_utc is 'Thoi diem ghi nhan thanh toan theo UTC.';
comment on column billing.payments.method is 'Kenh hoac phuong thuc thanh toan da chuan hoa.';
comment on index billing.idx_billing_payments_tenant_paid_at is 'Tang toc lay thanh toan moi nhat theo tenant.';

comment on table billing.plan_changes is 'Lich su thay doi goi cua tenant trong Billing Service.';
comment on column billing.plan_changes.tenant_id is 'Tenant so huu lich su doi goi.';
comment on column billing.plan_changes.changed_at_utc is 'Thoi diem tenant doi goi theo UTC.';
comment on column billing.plan_changes.reason is 'Ly do nghiep vu hoac nguon thao tac doi goi.';
comment on index billing.idx_billing_plan_changes_tenant_changed_at is 'Tang toc lay lich su doi goi moi nhat theo tenant.';

comment on table billing.usage_snapshots is 'Snapshot usage cua tenant de doi chieu voi gioi han goi billing.';
comment on column billing.usage_snapshots.tenant_id is 'Tenant so huu chi so usage.';
comment on column billing.usage_snapshots.metric is 'Ten chi so usage trong Billing Service.';
comment on column billing.usage_snapshots.used_value is 'Gia tri da su dung cua metric.';
comment on column billing.usage_snapshots.limit_value is 'Gioi han cua goi cho metric, null neu khong gioi han.';
comment on constraint ux_billing_usage_snapshots_tenant_metric on billing.usage_snapshots is 'Dam bao moi tenant chi co mot snapshot cho moi metric.';
comment on index billing.idx_billing_usage_snapshots_tenant_metric is 'Tang toc doc usage theo tenant va metric.';
