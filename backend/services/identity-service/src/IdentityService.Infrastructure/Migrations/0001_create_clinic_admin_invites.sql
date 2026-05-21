-- Tạo bảng lưu lời mời Clinic Admin để Identity Service xử lý onboarding theo tenant.
-- Rollback thủ công: drop table identity.clinic_admin_invites nếu chắc chắn không còn dữ liệu lời mời cần giữ.

create schema if not exists identity;

-- Bảng user tenant-scoped tối thiểu để provision Clinic Admin trong luồng invite.
create table if not exists identity.users (
    -- Định danh user nội bộ Identity Service.
    id uuid not null,
    -- Tenant mà user thuộc về.
    tenant_id uuid not null,
    -- Email hiển thị của user.
    email text not null,
    -- Email chuẩn hóa lower-case để enforce unique trong tenant.
    normalized_email text not null,
    -- Hash mật khẩu đã thiết lập; null khi user còn pending invite.
    password_hash text null,
    -- Trạng thái user: pending_invite, active, disabled.
    status text not null,
    -- Thời điểm tạo user theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_identity_users primary key (id),
    constraint ck_identity_users_status check (status in ('pending_invite', 'active', 'disabled'))
);

-- Một email chỉ có một user Identity trong cùng tenant.
create unique index if not exists ux_identity_users_tenant_email
    on identity.users (tenant_id, normalized_email);

-- Bổ sung cột password_hash khi migration cũ đã từng tạo bảng users trước đó.
alter table if exists identity.users
    add column if not exists password_hash text;

-- Bảng role tenant-scoped của user để gán Clinic Admin ngay khi provision.
create table if not exists identity.user_roles (
    -- User được gán role.
    user_id uuid not null,
    -- Tenant scope của role.
    tenant_id uuid not null,
    -- Role chuẩn theo shared authorization contract.
    role_name text not null,
    -- Thời điểm gán role theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_identity_user_roles primary key (user_id, role_name),
    constraint fk_identity_user_roles_user_id foreign key (user_id) references identity.users (id)
);

-- Một user chỉ nhận một role cùng tên một lần.
create unique index if not exists ux_identity_user_roles_user_role
    on identity.user_roles (user_id, role_name);

-- Bảng token đặt mật khẩu một lần cho user pending.
create table if not exists identity.password_setup_tokens (
    -- Định danh token dùng trong link setup sau này.
    id uuid not null,
    -- Tenant scope của token.
    tenant_id uuid not null,
    -- User pending được phép dùng token.
    user_id uuid not null,
    -- Hash SHA-256 của raw token; raw token không được lưu trong DB.
    token_hash text not null,
    -- Trạng thái token: active, used, expired, revoked.
    status text not null,
    -- Thời điểm token hết hạn theo UTC.
    expires_at_utc timestamptz not null,
    -- Thời điểm tạo token theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_password_setup_tokens primary key (id),
    constraint fk_password_setup_tokens_user_id foreign key (user_id) references identity.users (id),
    constraint ck_password_setup_tokens_status check (status in ('active', 'used', 'expired', 'revoked'))
);

-- Query path chính: tìm token active theo user hoặc dọn token hết hạn theo tenant.
create index if not exists idx_password_setup_tokens_user_status
    on identity.password_setup_tokens (user_id, status, expires_at_utc);

-- Query path chính: redeem token theo hash và trạng thái active.
create index if not exists idx_password_setup_tokens_hash_status
    on identity.password_setup_tokens (token_hash, status, expires_at_utc);

-- Bảng lưu lời mời Clinic Admin do Owner Super Admin tạo trong luồng onboarding.
create table if not exists identity.clinic_admin_invites (
    -- Định danh lời mời dùng cho audit và worker gửi email sau này.
    id uuid not null,
    -- Tenant nhận lời mời; mọi truy vấn nghiệp vụ phải lọc theo tenant_id.
    tenant_id uuid not null,
    -- Email hiển thị đã chuẩn hóa nhẹ ở Application boundary.
    email text not null,
    -- Email chuẩn hóa lower-case để enforce unique trong tenant.
    normalized_email text not null,
    -- Trạng thái lời mời: queued, sent, accepted, expired, failed.
    status text not null,
    -- User pending đã được provision cho lời mời này.
    provisioned_user_id uuid not null,
    -- Actor Owner Super Admin tạo lời mời.
    requested_by text not null,
    -- Lý do audit khi tạo lời mời.
    reason text not null,
    -- Thời điểm tạo lời mời theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_clinic_admin_invites primary key (id),
    constraint fk_clinic_admin_invites_provisioned_user_id foreign key (provisioned_user_id) references identity.users (id),
    constraint ck_clinic_admin_invites_status check (status in ('queued', 'sent', 'accepted', 'expired', 'failed'))
);

-- Một email Clinic Admin chỉ có một lời mời active trong cùng tenant ở MVP.
create unique index if not exists ux_clinic_admin_invites_tenant_email
    on identity.clinic_admin_invites (tenant_id, normalized_email);

-- Query path chính: liệt kê lời mời theo tenant mới nhất trước cho vận hành Owner/Admin sau này.
create index if not exists idx_clinic_admin_invites_tenant_created_at
    on identity.clinic_admin_invites (tenant_id, created_at_utc desc);

-- Bảng outbox delivery để provider email xử lý lời mời sau này.
create table if not exists identity.invite_delivery_outbox (
    -- Định danh outbox message.
    id uuid not null,
    -- Tenant scope của message.
    tenant_id uuid not null,
    -- Lời mời gốc cần gửi.
    invite_id uuid not null,
    -- User pending nhận lời mời.
    user_id uuid not null,
    -- Email nhận lời mời.
    recipient_email text not null,
    -- Kênh delivery, hiện chuẩn bị email.
    delivery_channel text not null,
    -- Template email cần dùng.
    template_key text not null,
    -- Payload an toàn cho worker; không chứa raw password setup token.
    payload_json jsonb not null default '{}'::jsonb,
    -- Trạng thái outbox: queued, processing, sent, failed, cancelled.
    status text not null,
    -- Số lần worker đã claim message để gửi.
    delivery_attempts integer not null default 0,
    -- Thời điểm provider đã nhận email để gửi.
    sent_at_utc timestamptz null,
    -- Mã lỗi an toàn gần nhất nếu gửi thất bại.
    last_error_code text null,
    -- Thông điệp lỗi an toàn gần nhất nếu gửi thất bại.
    last_error_message text null,
    -- Thời điểm tạo message theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_invite_delivery_outbox primary key (id),
    constraint fk_invite_delivery_outbox_invite_id foreign key (invite_id) references identity.clinic_admin_invites (id),
    constraint fk_invite_delivery_outbox_user_id foreign key (user_id) references identity.users (id),
    constraint ck_invite_delivery_outbox_status check (status in ('queued', 'processing', 'sent', 'failed', 'cancelled')),
    constraint ck_invite_delivery_outbox_channel check (delivery_channel in ('email'))
);

alter table if exists identity.invite_delivery_outbox
    add column if not exists delivery_attempts integer not null default 0,
    add column if not exists sent_at_utc timestamptz null,
    add column if not exists last_error_code text null,
    add column if not exists last_error_message text null;

do $$
begin
    alter table if exists identity.invite_delivery_outbox
        drop constraint if exists ck_invite_delivery_outbox_status;

    alter table if exists identity.invite_delivery_outbox
        add constraint ck_invite_delivery_outbox_status
        check (status in ('queued', 'processing', 'sent', 'failed', 'cancelled'));
end $$;

-- Query path chính: worker lấy outbox queued cũ nhất trước theo tenant.
create index if not exists idx_invite_delivery_outbox_status_created_at
    on identity.invite_delivery_outbox (status, created_at_utc, tenant_id);

-- Query path chính: worker claim lại message processing quá lease.
create index if not exists idx_invite_delivery_outbox_status_updated_at
    on identity.invite_delivery_outbox (status, updated_at_utc, created_at_utc);

comment on table identity.clinic_admin_invites is 'Lưu lời mời Clinic Admin thuộc tenant để Identity Service xử lý onboarding.';
comment on table identity.users is 'Lưu user tenant-scoped tối thiểu của Identity Service.';
comment on table identity.user_roles is 'Lưu role tenant-scoped của user Identity.';
comment on table identity.password_setup_tokens is 'Lưu hash token đặt mật khẩu một lần cho user pending.';
comment on table identity.invite_delivery_outbox is 'Lưu outbox email invite để provider delivery xử lý bất đồng bộ.';
comment on column identity.clinic_admin_invites.tenant_id is 'Tenant nhận lời mời Clinic Admin.';
comment on column identity.clinic_admin_invites.normalized_email is 'Email Clinic Admin đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.clinic_admin_invites.status is 'Trạng thái lời mời: queued, sent, accepted, expired hoặc failed.';
comment on column identity.clinic_admin_invites.provisioned_user_id is 'User pending đã được provision cho lời mời Clinic Admin.';
comment on column identity.users.normalized_email is 'Email user đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.users.password_hash is 'Hash mật khẩu của user sau khi hoàn tất setup; không lưu plaintext password.';
comment on column identity.user_roles.role_name is 'Role chuẩn gán cho user, ví dụ clinic.admin.';
comment on column identity.password_setup_tokens.token_hash is 'Hash SHA-256 của raw token đặt mật khẩu; không lưu raw token trong DB.';
comment on column identity.password_setup_tokens.expires_at_utc is 'Thời điểm token đặt mật khẩu hết hạn theo UTC.';
comment on column identity.invite_delivery_outbox.payload_json is 'Payload an toàn cho worker gửi email, không chứa raw password setup token.';
comment on column identity.invite_delivery_outbox.delivery_attempts is 'Số lần worker đã claim message email invite để gửi.';
comment on column identity.invite_delivery_outbox.sent_at_utc is 'Thời điểm provider đã nhận email invite để gửi.';
comment on column identity.invite_delivery_outbox.last_error_code is 'Mã lỗi an toàn gần nhất khi gửi email invite thất bại.';
comment on column identity.invite_delivery_outbox.last_error_message is 'Thông điệp lỗi an toàn gần nhất khi gửi email invite thất bại.';
comment on index identity.ux_clinic_admin_invites_tenant_email is 'Đảm bảo một email chỉ có một lời mời Clinic Admin trong cùng tenant ở MVP.';
comment on index identity.ux_identity_users_tenant_email is 'Đảm bảo một email chỉ có một user Identity trong cùng tenant.';
comment on index identity.ux_identity_user_roles_user_role is 'Đảm bảo mỗi user chỉ nhận một role cùng tên một lần.';
comment on index identity.idx_invite_delivery_outbox_status_created_at is 'Hỗ trợ worker claim outbox queued cũ nhất theo tenant.';
comment on index identity.idx_invite_delivery_outbox_status_updated_at is 'Hỗ trợ worker claim lại outbox processing quá lease.';
comment on index identity.idx_password_setup_tokens_hash_status is 'Hỗ trợ redeem token đặt mật khẩu theo hash và trạng thái active.';
