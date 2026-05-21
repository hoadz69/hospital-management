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

comment on table identity.clinic_admin_invites is 'Lưu lời mời Clinic Admin thuộc tenant để Identity Service xử lý onboarding.';
comment on table identity.users is 'Lưu user tenant-scoped tối thiểu của Identity Service.';
comment on table identity.user_roles is 'Lưu role tenant-scoped của user Identity.';
comment on column identity.clinic_admin_invites.tenant_id is 'Tenant nhận lời mời Clinic Admin.';
comment on column identity.clinic_admin_invites.normalized_email is 'Email Clinic Admin đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.clinic_admin_invites.status is 'Trạng thái lời mời: queued, sent, accepted, expired hoặc failed.';
comment on column identity.clinic_admin_invites.provisioned_user_id is 'User pending đã được provision cho lời mời Clinic Admin.';
comment on column identity.users.normalized_email is 'Email user đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.user_roles.role_name is 'Role chuẩn gán cho user, ví dụ clinic.admin.';
comment on index identity.ux_clinic_admin_invites_tenant_email is 'Đảm bảo một email chỉ có một lời mời Clinic Admin trong cùng tenant ở MVP.';
comment on index identity.ux_identity_users_tenant_email is 'Đảm bảo một email chỉ có một user Identity trong cùng tenant.';
comment on index identity.ux_identity_user_roles_user_role is 'Đảm bảo mỗi user chỉ nhận một role cùng tên một lần.';
