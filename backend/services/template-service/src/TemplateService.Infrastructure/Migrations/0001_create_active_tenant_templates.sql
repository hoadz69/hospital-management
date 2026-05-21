-- Migration 0001: Tao bang active template theo tenant cho Template Service.
-- Rollback thu cong neu can: drop bang template.active_tenant_templates sau khi da backup trang thai template active.

create schema if not exists template;

-- Luu template active hien tai cua tung tenant sau khi Clinic Admin hoac Owner apply thanh cong.
create table if not exists template.active_tenant_templates (
    -- Tenant so huu trang thai template active.
    tenant_id uuid not null,
    -- Template key dang active trong registry Template Service.
    template_key text not null,
    -- Mode apply gan nhat: full, style-only hoac content-only.
    mode text not null,
    -- Actor thuc hien apply neu runtime co thong tin.
    applied_by text null,
    -- Ly do audit khi Owner Super Admin apply template cho tenant.
    reason text null,
    -- Thoi diem apply gan nhat theo UTC.
    applied_at_utc timestamptz not null,
    -- Thoi diem tao row theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thoi diem cap nhat row theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_active_tenant_templates primary key (tenant_id),
    -- Chi chap nhan cac mode apply da public qua contract.
    constraint ck_active_tenant_templates_mode check (mode in ('full', 'style-only', 'content-only'))
);

-- Query path Template Service: doc template active theo tenant id.
create index if not exists idx_template_active_tenant_templates_tenant
    on template.active_tenant_templates (tenant_id);

comment on table template.active_tenant_templates is 'Trang thai template active hien tai cua tung tenant trong Template Service.';
comment on column template.active_tenant_templates.tenant_id is 'Tenant so huu template active.';
comment on column template.active_tenant_templates.template_key is 'Template key dang active trong registry Template Service.';
comment on column template.active_tenant_templates.mode is 'Mode apply gan nhat cua template active.';
comment on column template.active_tenant_templates.applied_by is 'Actor thuc hien apply template neu co.';
comment on column template.active_tenant_templates.reason is 'Ly do audit khi Owner Super Admin apply template.';
comment on column template.active_tenant_templates.applied_at_utc is 'Thoi diem apply template gan nhat theo UTC.';
comment on constraint ck_active_tenant_templates_mode on template.active_tenant_templates is 'Dam bao mode apply nam trong contract da ho tro.';
comment on index template.idx_template_active_tenant_templates_tenant is 'Tang toc doc active template theo tenant.';
