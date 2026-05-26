-- Migration 0004: Tao ledger refund provider-free cho Owner Admin theo doi yeu cau refund.
-- Rollback thu cong neu can: drop table billing.refund_ledger sau khi da backup audit refund.

create schema if not exists billing;

-- Luu ledger refund do operation-intent refund tao ra, chua goi payment provider reversal.
create table if not exists billing.refund_ledger (
    -- Dinh danh row refund ledger trong Billing Service.
    id uuid not null,
    -- Tenant so huu refund ledger.
    tenant_id uuid not null,
    -- Operation-intent refund goc tao ra ledger nay.
    operation_request_id uuid not null,
    -- Hoa don duoc yeu cau refund.
    invoice_id uuid not null,
    -- So tien snapshot tu invoice read model neu co, null neu invoice chua seed trong Billing Service.
    requested_amount numeric(12,2) null,
    -- Trang thai xu ly refund trong ledger provider-free.
    status text not null default 'requested',
    -- Actor Owner Admin tao refund request.
    requested_by text not null,
    -- Ly do nghiep vu bat buoc de audit refund.
    reason text not null,
    -- Ma tham chieu provider neu worker tuong lai da xu ly, khong chua secret.
    provider_reference text null,
    -- Metadata mo rong cho worker/provider tuong lai, khong chua secret.
    metadata_json jsonb not null default '{}'::jsonb,
    -- Thoi diem tao ledger theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat ledger gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_billing_refund_ledger primary key (id),
    constraint fk_billing_refund_ledger_operation_request
        foreign key (operation_request_id) references billing.operation_requests (id),
    constraint ux_billing_refund_ledger_operation_request unique (operation_request_id),
    constraint ck_billing_refund_ledger_status check (status in ('requested', 'processing', 'settled', 'failed', 'cancelled')),
    constraint ck_billing_refund_ledger_amount_non_negative check (requested_amount is null or requested_amount >= 0),
    constraint ck_billing_refund_ledger_reason_not_blank check (length(btrim(reason)) > 0),
    constraint ck_billing_refund_ledger_requested_by_not_blank check (length(btrim(requested_by)) > 0)
);

-- Query path Owner Admin: doc refund ledger moi nhat cua tenant.
create index if not exists idx_billing_refund_ledger_tenant_created_at
    on billing.refund_ledger (tenant_id, created_at_utc desc);

-- Query path worker/Owner Admin: loc refund ledger theo tenant va trang thai.
create index if not exists idx_billing_refund_ledger_tenant_status
    on billing.refund_ledger (tenant_id, status);

-- Query path Owner Admin: doi chieu refund theo hoa don trong mot tenant.
create index if not exists idx_billing_refund_ledger_tenant_invoice
    on billing.refund_ledger (tenant_id, invoice_id);

comment on table billing.refund_ledger is 'Ledger refund tenant-scoped provider-free cho Owner Admin theo doi yeu cau refund.';
comment on column billing.refund_ledger.tenant_id is 'Tenant so huu refund ledger.';
comment on column billing.refund_ledger.operation_request_id is 'Operation-intent refund goc tao ra row ledger.';
comment on column billing.refund_ledger.invoice_id is 'Hoa don duoc yeu cau refund.';
comment on column billing.refund_ledger.requested_amount is 'So tien snapshot tu invoice read model neu co.';
comment on column billing.refund_ledger.status is 'Trang thai xu ly refund provider-free.';
comment on column billing.refund_ledger.requested_by is 'Actor Owner Admin tao refund request.';
comment on column billing.refund_ledger.reason is 'Ly do nghiep vu dung cho audit refund.';
comment on column billing.refund_ledger.provider_reference is 'Ma tham chieu provider neu worker sau nay da xu ly.';
comment on constraint ux_billing_refund_ledger_operation_request on billing.refund_ledger is 'Dam bao moi operation-intent refund chi tao mot row ledger.';
comment on index billing.idx_billing_refund_ledger_tenant_created_at is 'Tang toc doc refund ledger moi nhat theo tenant.';
comment on index billing.idx_billing_refund_ledger_tenant_status is 'Tang toc loc refund ledger theo tenant va trang thai.';
comment on index billing.idx_billing_refund_ledger_tenant_invoice is 'Tang toc doi chieu refund theo hoa don trong mot tenant.';
