-- Tạo delivery outbox provider-free để worker Email/SMS/Zalo/In-app có hàng chờ tenant-scoped ở slice sau.
create schema if not exists notification;

-- Lưu từng delivery intent theo channel; migration này chưa gọi provider thật và chưa claim hàng.
create table if not exists notification.tenant_notification_delivery_outbox (
    -- Định danh outbox row dùng cho worker claim và audit.
    id uuid not null,
    -- Tenant sở hữu notification; mọi query/worker phải filter theo tenant.
    tenant_id uuid not null,
    -- Loại nguồn tạo delivery intent, hiện dùng test-probe để không trộn với event thật.
    source_type text not null,
    -- ID nguồn tạo delivery intent, ví dụ probe id.
    source_id uuid not null,
    -- Mã sự kiện nghiệp vụ được delivery.
    event_id text not null,
    -- Nhãn sự kiện tại thời điểm queue để provider payload không phụ thuộc UI tương lai.
    event_label text not null,
    -- Channel cần delivery: in-app, email, sms hoặc zalo-oa.
    channel text not null,
    -- Digest mode tại thời điểm queue để worker sau này quyết định realtime/digest.
    digest_mode text not null,
    -- Quiet hours đang bật hay tắt tại thời điểm queue.
    quiet_hours_enabled boolean not null,
    -- Payload an toàn cho worker/provider; không chứa token/secret/provider raw body.
    provider_payload_json jsonb not null,
    -- Trạng thái provider-free ban đầu; worker/provider thật sẽ cập nhật ở slice riêng.
    status text not null,
    -- Actor thao tác nếu auth context resolve được.
    actor_id text null,
    -- Correlation id để nối trace qua Gateway và Notification Service.
    correlation_id text null,
    -- Thời điểm queue theo UTC.
    created_at_utc timestamptz not null default now(),
    -- Thời điểm worker claim row; null nghĩa là chưa có worker xử lý.
    claimed_at_utc timestamptz null,
    -- Thời điểm worker hoàn tất hoặc đánh dấu failed; null nghĩa là chưa kết thúc.
    completed_at_utc timestamptz null,
    -- Lỗi an toàn nếu worker/provider sau này đánh dấu failed.
    last_error text null,
    constraint pk_tenant_notification_delivery_outbox primary key (id),
    -- Mỗi source chỉ queue một row cho mỗi channel để tránh gửi lặp khi retry ghi probe.
    constraint ux_tenant_notification_delivery_outbox_source_channel unique (tenant_id, source_type, source_id, channel),
    -- Source hiện tại là test probe nên outbox row phải trỏ được về probe gốc.
    constraint fk_tenant_notification_delivery_outbox_test_probe
        foreign key (source_id) references notification.tenant_notification_test_probes (id),
    -- Source type đang được hỗ trợ rõ ràng trong slice này.
    constraint ck_tenant_notification_delivery_outbox_source check (source_type in ('test-probe')),
    -- Event giới hạn theo ma trận notification hiện có.
    constraint ck_tenant_notification_delivery_outbox_event check (event_id in (
        'booking-created',
        'booking-cancelled',
        'payment-received',
        'no-show',
        'reschedule',
        'lab-result-ready',
        'system-alert'
    )),
    -- Channel giới hạn để worker không nhận giá trị ngoài contract.
    constraint ck_tenant_notification_delivery_outbox_channel check (channel in ('in-app', 'email', 'sms', 'zalo-oa')),
    -- Digest mode giới hạn theo các cadence UI đang hỗ trợ.
    constraint ck_tenant_notification_delivery_outbox_digest check (digest_mode in ('realtime', 'hourly', 'daily-summary')),
    -- Trạng thái ban đầu thể hiện row mới chỉ được queue, chưa gọi provider thật.
    constraint ck_tenant_notification_delivery_outbox_status check (status in ('queued-provider-free', 'claimed', 'sent', 'failed')),
    -- Payload phải là JSON object để worker/provider đọc được cấu trúc an toàn.
    constraint ck_tenant_notification_delivery_outbox_payload_object check (jsonb_typeof(provider_payload_json) = 'object')
);

-- Query worker chính: tìm hàng chưa claim theo tenant/channel và thời gian queue.
create index if not exists idx_tenant_notification_delivery_outbox_claim
    on notification.tenant_notification_delivery_outbox (tenant_id, channel, status, created_at_utc)
    where status = 'queued-provider-free';

-- Query vận hành: đọc lịch sử delivery intent gần nhất theo tenant.
create index if not exists idx_tenant_notification_delivery_outbox_tenant_created
    on notification.tenant_notification_delivery_outbox (tenant_id, created_at_utc desc);

-- Query truy vết từ probe/event nguồn sang các channel đã queue.
create index if not exists idx_tenant_notification_delivery_outbox_source
    on notification.tenant_notification_delivery_outbox (tenant_id, source_type, source_id);

comment on table notification.tenant_notification_delivery_outbox is 'Lưu delivery intent provider-free theo tenant để worker Email/SMS/Zalo/In-app xử lý ở slice sau.';
comment on column notification.tenant_notification_delivery_outbox.tenant_id is 'Tenant sở hữu delivery intent; worker và query vận hành phải filter theo cột này.';
comment on column notification.tenant_notification_delivery_outbox.source_id is 'ID nguồn tạo outbox row, hiện là ID test notification probe.';
comment on column notification.tenant_notification_delivery_outbox.channel is 'Channel cần delivery: in-app, email, sms hoặc zalo-oa.';
comment on column notification.tenant_notification_delivery_outbox.provider_payload_json is 'Payload an toàn cho provider worker, không chứa secret/token/provider raw body.';
comment on column notification.tenant_notification_delivery_outbox.status is 'Trạng thái delivery intent; queued-provider-free nghĩa là chưa có provider thật xử lý.';
