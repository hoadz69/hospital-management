-- Migration 0003: Tạo bảng lưu trữ và xoay vòng refresh token cho Identity Service.
-- Idempotent: dùng IF NOT EXISTS cho schema, table và index.

create schema if not exists identity;

-- Bảng lưu SHA-256 hash của refresh token để xoay vòng (rotation) và thu hồi an toàn theo từng tenant/chủ thể.
create table if not exists identity.refresh_tokens (
    id uuid not null,
    tenant_id uuid not null,
    subject_id uuid not null,
    subject_type text not null,
    role text not null,
    token_hash text not null,
    expires_at_utc timestamptz not null,
    revoked_at_utc timestamptz null,
    created_at_utc timestamptz not null default now(),
    constraint pk_identity_refresh_tokens primary key (id),
    constraint uq_identity_refresh_tokens_token_hash unique (token_hash),
    constraint ck_identity_refresh_tokens_subject_type check (subject_type in ('clinic_admin', 'owner_admin', 'patient'))
);

create index if not exists idx_refresh_tokens_subject_lookup
    on identity.refresh_tokens (tenant_id, subject_id, subject_type, created_at_utc desc);

create index if not exists idx_refresh_tokens_expires_at
    on identity.refresh_tokens (expires_at_utc);

comment on table identity.refresh_tokens is 'Lưu SHA-256 hash của refresh token để cấp mới và thu hồi theo cơ chế rotation.';
comment on column identity.refresh_tokens.tenant_id is 'Tenant sở hữu phiên đăng nhập.';
comment on column identity.refresh_tokens.subject_id is 'ID người dùng hoặc tài khoản bệnh nhân sở hữu token.';
comment on column identity.refresh_tokens.subject_type is 'Loại chủ thể: clinic_admin, owner_admin hoặc patient.';
comment on column identity.refresh_tokens.token_hash is 'Hash SHA-256 dạng hex của refresh token; không lưu plaintext.';
comment on column identity.refresh_tokens.revoked_at_utc is 'Thời điểm token bị thu hồi sau khi xoay vòng hoặc đăng xuất.';
