-- Migration 0002: Tạo bảng tài khoản bệnh nhân và thử thách OTP cho Identity Service.
-- Idempotent: dùng IF NOT EXISTS cho schema, table và index.

create schema if not exists identity;

-- Bảng tài khoản bệnh nhân thuộc từng tenant, liên kết tới customer.patients.id qua patient_id.
create table if not exists identity.patient_accounts (
    id uuid not null,
    tenant_id uuid not null,
    patient_id uuid null,
    full_name text not null,
    email text not null,
    phone text not null default '',
    password_hash text not null,
    is_verified boolean not null default false,
    status text not null default 'active',
    last_login_at_utc timestamptz null,
    created_at_utc timestamptz not null default now(),
    updated_at_utc timestamptz not null default now(),
    constraint pk_identity_patient_accounts primary key (id),
    constraint uq_identity_patient_accounts_tenant_email unique (tenant_id, email),
    constraint ck_identity_patient_accounts_status check (status in ('active', 'locked', 'pending_verification'))
);

create index if not exists idx_patient_accounts_tenant_email
    on identity.patient_accounts (tenant_id, email);

-- Bảng thử thách OTP 6 chữ số (lưu SHA-256 hash, không lưu mã plaintext) cho đăng ký và đặt lại mật khẩu.
create table if not exists identity.patient_otp_challenges (
    id uuid not null,
    tenant_id uuid not null,
    account_id uuid null references identity.patient_accounts (id) on delete cascade,
    recipient text not null,
    purpose text not null,
    otp_hash text not null,
    expires_at_utc timestamptz not null,
    consumed_at_utc timestamptz null,
    attempt_count integer not null default 0,
    delivery_channel text not null default 'dev-sandbox',
    outbox_status text not null default 'queued_provider_free',
    created_at_utc timestamptz not null default now(),
    constraint pk_identity_patient_otp_challenges primary key (id),
    constraint ck_identity_patient_otp_challenges_purpose check (purpose in ('register_verify', 'password_reset', 'login_otp'))
);

create index if not exists idx_patient_otp_challenges_lookup
    on identity.patient_otp_challenges (tenant_id, recipient, purpose, created_at_utc desc);

comment on table identity.patient_accounts is 'Lưu tài khoản đăng nhập của bệnh nhân theo từng tenant.';
comment on column identity.patient_accounts.tenant_id is 'Tenant sở hữu tài khoản bệnh nhân.';
comment on column identity.patient_accounts.patient_id is 'ID hồ sơ bệnh nhân liên kết trong customer.patients.';
comment on column identity.patient_accounts.password_hash is 'Hash mật khẩu PBKDF2-SHA256 của bệnh nhân.';
comment on table identity.patient_otp_challenges is 'Lưu hash OTP 6 chữ số và trạng thái xác thực/thử lại cho bệnh nhân.';
comment on column identity.patient_otp_challenges.otp_hash is 'Hash SHA-256 của mã OTP 6 chữ số; không lưu plaintext.';
