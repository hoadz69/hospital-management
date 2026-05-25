-- Tạo read-model test notification provider-free để Clinic Admin bấm thử cấu hình mà chưa gọi Email/SMS/Zalo.
create schema if not exists notification;

-- Lưu từng test probe tenant-scoped để provider worker hoặc vận hành có thể xử lý sau.
create table if not exists notification.tenant_notification_test_probes (
    -- Định danh probe dùng trong API Location và audit.
    id uuid not null,
    -- Tenant sở hữu probe; mọi query/worker sau này phải filter theo tenant.
    tenant_id uuid not null,
    -- Mã sự kiện được test, dùng cùng whitelist với notification preferences.
    event_id text not null,
    -- Nhãn sự kiện tại thời điểm ghi nhận để audit không phụ thuộc label UI tương lai.
    event_label text not null,
    -- Danh sách kênh người vận hành muốn test.
    channels text[] not null,
    -- Digest mode đang chọn khi test notification.
    digest_mode text not null,
    -- Quiet hours đang bật hay tắt tại thời điểm test.
    quiet_hours_enabled boolean not null,
    -- Trạng thái provider-free; chưa đồng nghĩa notification thật đã được gửi.
    status text not null,
    -- Lý do audit bắt buộc khi Clinic Admin bấm test notification.
    audit_reason text not null,
    -- Actor thao tác nếu auth context resolve được.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway và Notification Service.
    correlation_id text null,
    -- Thời điểm ghi nhận probe theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_test_probes primary key (id),
    -- Sự kiện giới hạn theo ma trận notification hiện có.
    constraint ck_tenant_notification_test_probes_event check (event_id in (
        'booking-created',
        'booking-cancelled',
        'payment-received',
        'no-show',
        'reschedule',
        'lab-result-ready',
        'system-alert'
    )),
    -- Kênh giới hạn để provider worker không nhận giá trị ngoài contract.
    constraint ck_tenant_notification_test_probes_channels check (
        cardinality(channels) > 0
        and channels <@ array['in-app', 'email', 'sms', 'zalo-oa']::text[]
    ),
    -- Digest mode giới hạn theo các cadence UI đang hỗ trợ.
    constraint ck_tenant_notification_test_probes_digest check (digest_mode in ('realtime', 'hourly', 'daily-summary')),
    -- Trạng thái ban đầu thể hiện đây là hàng chờ provider-free.
    constraint ck_tenant_notification_test_probes_status check (status in ('queued-provider-free'))
);

-- Query chính: đọc probe gần nhất theo tenant khi cần vận hành hoặc worker scan.
create index if not exists idx_tenant_notification_test_probes_tenant_created
    on notification.tenant_notification_test_probes (tenant_id, created_at_utc desc);

-- Query phụ: truy vết probe theo event trong một tenant.
create index if not exists idx_tenant_notification_test_probes_tenant_event
    on notification.tenant_notification_test_probes (tenant_id, event_id, created_at_utc desc);

-- Lưu audit chi tiết cho mỗi probe để tách payload audit khỏi hàng probe chính.
create table if not exists notification.tenant_notification_test_probe_audit_logs (
    -- Định danh audit event.
    id uuid not null,
    -- Tenant sở hữu probe được audit.
    tenant_id uuid not null,
    -- Probe mà audit event này ghi nhận.
    probe_id uuid not null,
    -- Snapshot an toàn của event/channel/digest/quiet-hours/status.
    payload_json jsonb not null,
    -- Lý do audit bắt buộc khi bấm test.
    audit_reason text not null,
    -- Actor thao tác nếu auth context resolve được.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway và Notification Service.
    correlation_id text null,
    -- Thời điểm tạo audit theo UTC.
    created_at_utc timestamptz not null default now(),
    constraint pk_tenant_notification_test_probe_audit_logs primary key (id),
    -- Audit phải trỏ tới probe cùng bounded context Notification.
    constraint fk_tenant_notification_test_probe_audit_logs_probe
        foreign key (probe_id) references notification.tenant_notification_test_probes (id),
    -- payload_json phải là object để tooling đọc được cấu trúc snapshot.
    constraint ck_tenant_notification_test_probe_audit_logs_payload_object check (jsonb_typeof(payload_json) = 'object')
);

-- Query audit theo tenant và thời gian gần nhất.
create index if not exists idx_tenant_notification_test_probe_audit_logs_tenant_created
    on notification.tenant_notification_test_probe_audit_logs (tenant_id, created_at_utc desc);

-- Query audit theo probe khi điều tra một lần test cụ thể.
create index if not exists idx_tenant_notification_test_probe_audit_logs_probe
    on notification.tenant_notification_test_probe_audit_logs (probe_id);

comment on table notification.tenant_notification_test_probes is 'Lưu test notification probe provider-free theo tenant để kiểm tra cấu hình trước khi có delivery provider.';
comment on column notification.tenant_notification_test_probes.tenant_id is 'Tenant sở hữu probe; mọi truy vấn phải filter theo cột này.';
comment on column notification.tenant_notification_test_probes.channels is 'Danh sách kênh muốn test: in-app, email, sms hoặc zalo-oa.';
comment on column notification.tenant_notification_test_probes.status is 'Trạng thái provider-free của probe, chưa phải trạng thái gửi notification thật.';
comment on table notification.tenant_notification_test_probe_audit_logs is 'Lưu audit khi Clinic Admin ghi nhận test notification probe.';
comment on column notification.tenant_notification_test_probe_audit_logs.payload_json is 'Snapshot probe an toàn để audit, không chứa token/provider payload thô.';
