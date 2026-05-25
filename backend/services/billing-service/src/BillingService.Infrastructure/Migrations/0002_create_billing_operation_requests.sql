-- Migration 0002: Tao bang operation-intent billing cho cac thao tac Owner Admin.
-- Rollback thu cong neu can: drop table billing.operation_requests sau khi da backup audit billing.

create schema if not exists billing;

-- Luu cac yeu cau thao tac billing do Owner Admin tao, chua thuc thi side effect ngoai Billing Service.
create table if not exists billing.operation_requests (
    -- Dinh danh operation-intent trong Billing Service.
    id uuid not null,
    -- Tenant so huu operation-intent.
    tenant_id uuid not null,
    -- Loai thao tac: export, reminder, refund, plan-change, suspension-review.
    operation_type text not null,
    -- Trang thai hien tai cua operation, mac dinh queued de worker tuong lai xu ly.
    status text not null default 'queued',
    -- Hoa don lien quan neu thao tac can invoice cu the.
    invoice_id uuid null,
    -- Ma goi dich den neu thao tac la doi goi.
    target_plan_code text null,
    -- Actor Owner Admin tao yeu cau.
    requested_by text not null,
    -- Ly do nghiep vu bat buoc de audit.
    reason text not null,
    -- Metadata mo rong cho provider/worker tuong lai, khong chua secret.
    metadata_json jsonb not null default '{}'::jsonb,
    -- Thoi diem tao operation theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat operation gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_billing_operation_requests primary key (id),
    constraint ck_billing_operation_requests_type check (operation_type in ('export', 'reminder', 'refund', 'plan-change', 'suspension-review')),
    constraint ck_billing_operation_requests_status check (status in ('queued', 'processing', 'completed', 'failed', 'cancelled')),
    constraint ck_billing_operation_requests_reason_not_blank check (length(btrim(reason)) > 0),
    constraint ck_billing_operation_requests_requested_by_not_blank check (length(btrim(requested_by)) > 0)
);

-- Query path Owner Admin: doc cac operation moi nhat cua tenant.
create index if not exists idx_billing_operation_requests_tenant_created_at
    on billing.operation_requests (tenant_id, created_at_utc desc);

-- Query path worker/Owner Admin: loc operation theo tenant, loai va trang thai.
create index if not exists idx_billing_operation_requests_tenant_type_status
    on billing.operation_requests (tenant_id, operation_type, status);

comment on table billing.operation_requests is 'Operation-intent billing tenant-scoped do Owner Admin tao, chua thuc thi side effect ngoai Billing Service.';
comment on column billing.operation_requests.tenant_id is 'Tenant so huu operation-intent billing.';
comment on column billing.operation_requests.operation_type is 'Loai thao tac billing: export, reminder, refund, plan-change, suspension-review.';
comment on column billing.operation_requests.status is 'Trang thai xu ly operation-intent.';
comment on column billing.operation_requests.invoice_id is 'Hoa don lien quan neu co.';
comment on column billing.operation_requests.target_plan_code is 'Ma goi dich den neu operation la doi goi.';
comment on column billing.operation_requests.requested_by is 'Actor Owner Admin tao operation-intent.';
comment on column billing.operation_requests.reason is 'Ly do nghiep vu dung cho audit.';
comment on column billing.operation_requests.metadata_json is 'Metadata mo rong cho worker tuong lai, khong chua secret.';
comment on index billing.idx_billing_operation_requests_tenant_created_at is 'Tang toc doc operation billing moi nhat theo tenant.';
comment on index billing.idx_billing_operation_requests_tenant_type_status is 'Tang toc loc operation billing theo tenant, loai va trang thai.';
