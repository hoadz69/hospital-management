-- Tạo bảng lưu lời mời Clinic Admin để Identity Service xử lý onboarding theo tenant.
-- Rollback thủ công: drop table identity.clinic_admin_invites nếu chắc chắn không còn dữ liệu lời mời cần giữ.

create schema if not exists identity;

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
    -- Actor Owner Super Admin tạo lời mời.
    requested_by text not null,
    -- Lý do audit khi tạo lời mời.
    reason text not null,
    -- Thời điểm tạo lời mời theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_clinic_admin_invites primary key (id),
    constraint ck_clinic_admin_invites_status check (status in ('queued', 'sent', 'accepted', 'expired', 'failed'))
);

-- Một email Clinic Admin chỉ có một lời mời active trong cùng tenant ở MVP.
create unique index if not exists ux_clinic_admin_invites_tenant_email
    on identity.clinic_admin_invites (tenant_id, normalized_email);

-- Query path chính: liệt kê lời mời theo tenant mới nhất trước cho vận hành Owner/Admin sau này.
create index if not exists idx_clinic_admin_invites_tenant_created_at
    on identity.clinic_admin_invites (tenant_id, created_at_utc desc);

comment on table identity.clinic_admin_invites is 'Lưu lời mời Clinic Admin thuộc tenant để Identity Service xử lý onboarding.';
comment on column identity.clinic_admin_invites.tenant_id is 'Tenant nhận lời mời Clinic Admin.';
comment on column identity.clinic_admin_invites.normalized_email is 'Email Clinic Admin đã chuẩn hóa lower-case để enforce unique trong tenant.';
comment on column identity.clinic_admin_invites.status is 'Trạng thái lời mời: queued, sent, accepted, expired hoặc failed.';
comment on index identity.ux_clinic_admin_invites_tenant_email is 'Đảm bảo một email chỉ có một lời mời Clinic Admin trong cùng tenant ở MVP.';
