-- Tạo read-model notification tenant-scoped và audit mark-read cho Clinic Admin inbox.
create schema if not exists notification;

-- Lưu notification inbox theo tenant; delivery provider/realtime fan-out nằm ngoài migration này.
create table if not exists notification.tenant_notifications (
    -- Định danh notification dùng trong API mark-read.
    id uuid not null,
    -- Tenant sở hữu notification và là điều kiện bắt buộc trong mọi query.
    tenant_id uuid not null,
    -- Tiêu đề ngắn hiển thị trong inbox Clinic Admin.
    title text not null,
    -- Nội dung preview an toàn, không chứa secret/provider payload thô.
    message text not null,
    -- Nhóm notification để UI filter nhanh.
    type text not null,
    -- Tone UI gợi ý cho frontend.
    tone text not null default 'info',
    -- Nhãn icon ngắn để UI có fallback khi chưa có icon provider.
    icon text not null default 'i',
    -- Thời điểm tạo notification theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm đã đọc; null nghĩa là chưa đọc.
    read_at_utc timestamptz null,
    -- Thời điểm cập nhật read-state gần nhất.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_notifications primary key (id),
    -- Chỉ cho phép các nhóm notification đang được UI/handler hỗ trợ.
    constraint ck_tenant_notifications_type check (type in ('booking', 'payment', 'alert')),
    -- Tone giới hạn để frontend không phải xử lý giá trị tùy tiện từ provider.
    constraint ck_tenant_notifications_tone check (tone in ('success', 'payment', 'danger', 'warning', 'info'))
);

-- Query chính: tenant + unread/filter + sort theo thời gian mới nhất.
create index if not exists idx_tenant_notifications_tenant_unread_created
    on notification.tenant_notifications (tenant_id, read_at_utc, created_at_utc desc);

-- Query filter theo nhóm notification trong inbox.
create index if not exists idx_tenant_notifications_tenant_type_created
    on notification.tenant_notifications (tenant_id, type, created_at_utc desc);

-- Lưu audit mỗi lần Clinic Admin đánh dấu notification đã đọc.
create table if not exists notification.tenant_notification_read_audit_logs (
    -- Định danh audit event.
    id uuid not null,
    -- Tenant sở hữu notification được thao tác.
    tenant_id uuid not null,
    -- Danh sách notification id đã được client chọn; mảng rỗng nghĩa là mark all unread.
    notification_ids_json jsonb not null default '[]'::jsonb,
    -- Số notification thực sự chuyển trạng thái từ unread sang read.
    marked_read integer not null,
    -- Lý do audit do client/handler bắt buộc truyền.
    audit_reason text not null,
    -- Actor thao tác nếu auth context có thể resolve.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway/Notification Service.
    correlation_id text null,
    -- Thời điểm tạo audit theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_read_audit_logs primary key (id),
    -- Audit không được ghi số âm dù không có notification nào cần cập nhật.
    constraint ck_tenant_notification_read_audit_logs_marked_read check (marked_read >= 0),
    -- notification_ids_json phải là JSON array để dễ đối chiếu thao tác hàng loạt.
    constraint ck_tenant_notification_read_audit_logs_ids_array check (jsonb_typeof(notification_ids_json) = 'array')
);

-- Query audit theo tenant và thời gian gần nhất.
create index if not exists idx_tenant_notification_read_audit_logs_tenant_created
    on notification.tenant_notification_read_audit_logs (tenant_id, created_at_utc desc);

comment on schema notification is 'Schema sở hữu read-model notification và read-state audit của Notification Service.';
comment on table notification.tenant_notifications is 'Lưu notification inbox tenant-scoped cho Clinic Admin.';
comment on column notification.tenant_notifications.tenant_id is 'Tenant sở hữu notification; mọi query đọc/ghi phải filter theo cột này.';
comment on column notification.tenant_notifications.read_at_utc is 'Thời điểm notification được đánh dấu đã đọc; null là chưa đọc.';
comment on table notification.tenant_notification_read_audit_logs is 'Lưu audit mark-read notification để truy vết thao tác Clinic Admin.';
comment on column notification.tenant_notification_read_audit_logs.audit_reason is 'Lý do nghiệp vụ bắt buộc khi thay đổi read-state notification.';
