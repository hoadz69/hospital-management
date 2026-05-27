-- Migration 0005: Cho phep Clinic Admin huy delivery outbox provider-free truoc khi provider worker xu ly.
-- Rollback thu cong neu can: chuyen cac row cancelled sang failed/queued phu hop roi doi constraint ve danh sach status cu.

alter table notification.tenant_notification_delivery_outbox
    drop constraint if exists ck_tenant_notification_delivery_outbox_status;

alter table notification.tenant_notification_delivery_outbox
    add constraint ck_tenant_notification_delivery_outbox_status
    check (status in ('queued-provider-free', 'claimed', 'sent', 'failed', 'cancelled'));

comment on constraint ck_tenant_notification_delivery_outbox_status
    on notification.tenant_notification_delivery_outbox
    is 'Gioi han trang thai delivery intent, bao gom cancelled cho thao tac huy provider-free truoc khi worker claim.';
