-- Migration 0005: Tao refund provider outbox de worker payment provider xu ly sau, chua goi provider that.
-- Rollback thu cong neu can: drop table billing.refund_provider_outbox sau khi da backup audit refund.

create schema if not exists billing;

-- Luu intent goi payment provider cho refund, tach khoi request lifecycle va khong chua secret/provider raw payload.
create table if not exists billing.refund_provider_outbox (
    -- Dinh danh outbox row cho worker claim va audit.
    id uuid not null,
    -- Tenant so huu refund provider outbox.
    tenant_id uuid not null,
    -- Operation-intent refund goc da duoc Owner Admin tao.
    operation_request_id uuid not null,
    -- Refund ledger row tuong ung voi outbox nay.
    refund_ledger_id uuid not null,
    -- Hoa don can refund theo read model Billing Service.
    invoice_id uuid not null,
    -- Payload an toan cho worker/provider, khong chua secret hoac raw provider token.
    provider_payload_json jsonb not null,
    -- Trang thai provider-free ban dau; worker payment provider se cap nhat o slice rieng.
    status text not null default 'queued-provider-free',
    -- Ma tham chieu provider neu worker sau nay da xu ly.
    provider_reference text null,
    -- So lan worker da thu xu ly row nay.
    attempt_count integer not null default 0,
    -- Thoi diem tiep theo worker duoc phep thu lai.
    next_attempt_at_utc timestamptz null,
    -- Thoi diem worker claim row; null nghia la chua co worker xu ly.
    claimed_at_utc timestamptz null,
    -- Thoi diem worker hoan tat hoac danh dau failed.
    completed_at_utc timestamptz null,
    -- Loi an toan gan nhat neu provider worker fail.
    last_error text null,
    -- Thoi diem queue outbox theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat outbox gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_billing_refund_provider_outbox primary key (id),
    constraint fk_billing_refund_provider_outbox_operation_request
        foreign key (operation_request_id) references billing.operation_requests (id),
    constraint fk_billing_refund_provider_outbox_refund_ledger
        foreign key (refund_ledger_id) references billing.refund_ledger (id),
    constraint ux_billing_refund_provider_outbox_operation_request unique (operation_request_id),
    constraint ck_billing_refund_provider_outbox_status check (status in ('queued-provider-free', 'claimed', 'sent', 'failed', 'cancelled')),
    constraint ck_billing_refund_provider_outbox_attempt_count check (attempt_count >= 0),
    constraint ck_billing_refund_provider_outbox_payload_object check (jsonb_typeof(provider_payload_json) = 'object')
);

-- Query worker chinh: tim refund outbox dang cho xu ly theo tenant/status va lich retry.
create index if not exists idx_billing_refund_provider_outbox_claim
    on billing.refund_provider_outbox (tenant_id, status, next_attempt_at_utc, created_at_utc)
    where status = 'queued-provider-free';

-- Query van hanh: doc refund provider outbox moi nhat cua tenant.
create index if not exists idx_billing_refund_provider_outbox_tenant_created_at
    on billing.refund_provider_outbox (tenant_id, created_at_utc desc);

-- Query truy vet: doi chieu outbox theo refund ledger.
create index if not exists idx_billing_refund_provider_outbox_refund_ledger
    on billing.refund_provider_outbox (refund_ledger_id);

comment on table billing.refund_provider_outbox is 'Outbox provider-free cho worker payment provider xu ly refund tenant-scoped o slice sau.';
comment on column billing.refund_provider_outbox.tenant_id is 'Tenant so huu refund provider outbox.';
comment on column billing.refund_provider_outbox.operation_request_id is 'Operation-intent refund goc tao ra outbox row.';
comment on column billing.refund_provider_outbox.refund_ledger_id is 'Refund ledger row tuong ung voi outbox nay.';
comment on column billing.refund_provider_outbox.provider_payload_json is 'Payload an toan cho worker/provider, khong chua secret hoac token provider.';
comment on column billing.refund_provider_outbox.status is 'Trang thai provider-free cua refund outbox.';
comment on constraint ux_billing_refund_provider_outbox_operation_request on billing.refund_provider_outbox is 'Dam bao moi operation-intent refund chi queue mot provider outbox row.';
comment on index billing.idx_billing_refund_provider_outbox_claim is 'Tang toc worker claim refund outbox dang queued-provider-free.';
comment on index billing.idx_billing_refund_provider_outbox_tenant_created_at is 'Tang toc doc refund provider outbox moi nhat theo tenant.';
