-- Tạo bảng preference notification tenant-scoped để Clinic Admin lưu cấu hình kênh, digest và quiet hours.
create schema if not exists notification;

-- Lưu cấu hình notification theo từng sự kiện trong tenant; provider delivery đọc bảng này ở worker/provider slice sau.
create table if not exists notification.tenant_notification_preferences (
    -- Định danh dòng preference dùng cho audit và truy vết.
    id uuid not null,
    -- Tenant sở hữu preference; mọi route đọc/ghi phải filter theo cột này.
    tenant_id uuid not null,
    -- Mã sự kiện nghiệp vụ được UI và handler whitelist.
    event_id text not null,
    -- Nhãn hiển thị sự kiện tại Clinic Admin.
    event_label text not null,
    -- Mô tả ngắn giúp người vận hành hiểu khi nào sự kiện phát notification.
    event_description text not null,
    -- Danh sách kênh đang bật cho sự kiện.
    enabled_channels text[] not null default '{}'::text[],
    -- Cho biết quiet hours chung của tenant có đang bật hay không.
    quiet_hours_enabled boolean not null default true,
    -- Giờ bắt đầu quiet hours dạng HH:mm, lưu text để tránh hiểu sai timezone ở DB.
    quiet_hours_start text not null default '22:00',
    -- Giờ kết thúc quiet hours dạng HH:mm, lưu text để tránh hiểu sai timezone ở DB.
    quiet_hours_end text not null default '07:00',
    -- Cadence gom notification theo tenant.
    digest_mode text not null default 'realtime',
    -- Thời điểm tạo preference theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm cập nhật preference gần nhất theo UTC.
    updated_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_preferences primary key (id),
    -- Mỗi tenant chỉ có một preference cho mỗi sự kiện.
    constraint ux_tenant_notification_preferences_tenant_event unique (tenant_id, event_id),
    -- Sự kiện giới hạn theo ma trận notification hiện có của Clinic Admin.
    constraint ck_tenant_notification_preferences_event check (event_id in (
        'booking-created',
        'booking-cancelled',
        'payment-received',
        'no-show',
        'reschedule',
        'lab-result-ready',
        'system-alert'
    )),
    -- Kênh giới hạn để provider worker không nhận giá trị tùy tiện từ client.
    constraint ck_tenant_notification_preferences_channels check (
        enabled_channels <@ array['in-app', 'email', 'sms', 'zalo-oa']::text[]
    ),
    -- Digest mode giới hạn theo các cadence UI đang hỗ trợ.
    constraint ck_tenant_notification_preferences_digest check (digest_mode in ('realtime', 'hourly', 'daily-summary')),
    -- Quiet hours dùng định dạng HH:mm để handler và provider worker diễn giải nhất quán.
    constraint ck_tenant_notification_preferences_quiet_start check (quiet_hours_start ~ '^([01][0-9]|2[0-3]):[0-5][0-9]$'),
    constraint ck_tenant_notification_preferences_quiet_end check (quiet_hours_end ~ '^([01][0-9]|2[0-3]):[0-5][0-9]$')
);

-- Query chính: đọc preference theo tenant để hydrate trang cài đặt.
create index if not exists idx_tenant_notification_preferences_tenant_event
    on notification.tenant_notification_preferences (tenant_id, event_id);

-- Lưu audit mỗi lần Clinic Admin cập nhật preference notification.
create table if not exists notification.tenant_notification_preference_audit_logs (
    -- Định danh audit event.
    id uuid not null,
    -- Tenant sở hữu preference được thao tác.
    tenant_id uuid not null,
    -- Snapshot preference thay đổi, chỉ chứa event/channel/digest/quiet-hours an toàn.
    preferences_json jsonb not null,
    -- Số dòng preference được upsert trong request.
    updated_count integer not null,
    -- Lý do audit bắt buộc khi thay đổi cấu hình delivery.
    audit_reason text not null,
    -- Actor thao tác nếu auth context có thể resolve.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway/Notification Service.
    correlation_id text null,
    -- Thời điểm tạo audit theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_preference_audit_logs primary key (id),
    -- Audit không được ghi số âm.
    constraint ck_tenant_notification_preference_audit_logs_updated_count check (updated_count >= 0),
    -- preferences_json phải là object để provider/debug tooling đọc được cấu trúc snapshot.
    constraint ck_tenant_notification_preference_audit_logs_payload_object check (jsonb_typeof(preferences_json) = 'object')
);

-- Query audit theo tenant và thời gian gần nhất.
create index if not exists idx_tenant_notification_preference_audit_logs_tenant_created
    on notification.tenant_notification_preference_audit_logs (tenant_id, created_at_utc desc);

comment on table notification.tenant_notification_preferences is 'Lưu cấu hình kênh nhận notification theo sự kiện cho từng tenant.';
comment on column notification.tenant_notification_preferences.tenant_id is 'Tenant sở hữu preference; mọi truy vấn phải filter theo cột này.';
comment on column notification.tenant_notification_preferences.enabled_channels is 'Danh sách kênh delivery đang bật cho sự kiện: in-app, email, sms hoặc zalo-oa.';
comment on column notification.tenant_notification_preferences.digest_mode is 'Cadence gom notification của tenant: realtime, hourly hoặc daily-summary.';
comment on table notification.tenant_notification_preference_audit_logs is 'Lưu audit khi Clinic Admin thay đổi cấu hình notification preference.';
comment on column notification.tenant_notification_preference_audit_logs.preferences_json is 'Snapshot preference an toàn để audit, không chứa token/provider payload thô.';
