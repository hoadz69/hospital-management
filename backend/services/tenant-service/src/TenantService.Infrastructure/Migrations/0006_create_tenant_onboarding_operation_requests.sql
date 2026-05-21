-- Migration 0006: Tao bang operation-intent onboarding cho cac thao tac Owner Admin sau khi tao tenant.
-- Rollback thu cong neu can: drop table platform.tenant_onboarding_operation_requests sau khi da backup audit onboarding.

create schema if not exists platform;

-- Luu cac yeu cau onboarding do Owner Admin tao, chua thuc thi side effect ngoai Tenant Service.
create table if not exists platform.tenant_onboarding_operation_requests (
    -- Dinh danh operation-intent trong Tenant Service.
    id uuid not null,
    -- Tenant so huu operation-intent.
    tenant_id uuid not null,
    -- Loai thao tac: template-apply, logo-upload, custom-domain, admin-invite.
    operation_type text not null,
    -- Trang thai hien tai cua operation, mac dinh queued de worker/provider tuong lai xu ly.
    status text not null default 'queued',
    -- Template can ap dung neu thao tac la template apply.
    template_id text null,
    -- Ten file logo intake neu thao tac la logo upload metadata.
    logo_file_name text null,
    -- Domain rieng can dang ky neu thao tac la custom domain.
    custom_domain_name text null,
    -- Email Clinic Admin can moi neu thao tac la admin invite.
    invite_email text null,
    -- Actor Owner Admin tao yeu cau.
    requested_by text not null,
    -- Ly do nghiep vu bat buoc de audit.
    reason text not null,
    -- Metadata mo rong cho worker/provider tuong lai, khong chua secret.
    metadata_json jsonb not null default '{}'::jsonb,
    -- Thoi diem tao operation theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat operation gan nhat theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_onboarding_operation_requests primary key (id),
    constraint ck_tenant_onboarding_operation_requests_type check (operation_type in ('template-apply', 'logo-upload', 'custom-domain', 'admin-invite')),
    constraint ck_tenant_onboarding_operation_requests_status check (status in ('queued', 'processing', 'completed', 'failed', 'cancelled')),
    constraint ck_tenant_onboarding_operation_requests_reason_not_blank check (length(btrim(reason)) > 0),
    constraint ck_tenant_onboarding_operation_requests_requested_by_not_blank check (length(btrim(requested_by)) > 0)
);

-- Query path Owner Admin: doc cac operation onboarding moi nhat cua tenant.
create index if not exists idx_tenant_onboarding_operation_requests_tenant_created_at
    on platform.tenant_onboarding_operation_requests (tenant_id, created_at_utc desc);

-- Query path worker/Owner Admin: loc operation theo tenant, loai va trang thai.
create index if not exists idx_tenant_onboarding_operation_requests_tenant_type_status
    on platform.tenant_onboarding_operation_requests (tenant_id, operation_type, status);

comment on table platform.tenant_onboarding_operation_requests is 'Operation-intent onboarding tenant-scoped do Owner Admin tao, chua thuc thi side effect ngoai Tenant Service.';
comment on column platform.tenant_onboarding_operation_requests.tenant_id is 'Tenant so huu operation-intent onboarding.';
comment on column platform.tenant_onboarding_operation_requests.operation_type is 'Loai thao tac onboarding: template-apply, logo-upload, custom-domain, admin-invite.';
comment on column platform.tenant_onboarding_operation_requests.status is 'Trang thai xu ly operation-intent.';
comment on column platform.tenant_onboarding_operation_requests.template_id is 'Template can ap dung neu operation la template apply.';
comment on column platform.tenant_onboarding_operation_requests.logo_file_name is 'Ten file logo intake neu operation la logo upload metadata.';
comment on column platform.tenant_onboarding_operation_requests.custom_domain_name is 'Domain rieng can dang ky neu operation la custom domain.';
comment on column platform.tenant_onboarding_operation_requests.invite_email is 'Email Clinic Admin can moi neu operation la admin invite.';
comment on column platform.tenant_onboarding_operation_requests.requested_by is 'Actor Owner Admin tao operation-intent.';
comment on column platform.tenant_onboarding_operation_requests.reason is 'Ly do nghiep vu dung cho audit.';
comment on column platform.tenant_onboarding_operation_requests.metadata_json is 'Metadata mo rong cho worker tuong lai, khong chua secret.';
comment on index platform.idx_tenant_onboarding_operation_requests_tenant_created_at is 'Tang toc doc operation onboarding moi nhat theo tenant.';
comment on index platform.idx_tenant_onboarding_operation_requests_tenant_type_status is 'Tang toc loc operation onboarding theo tenant, loai va trang thai.';
