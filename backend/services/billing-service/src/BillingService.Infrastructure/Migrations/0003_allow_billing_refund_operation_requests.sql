-- Mo rong operation-intent billing de Owner Admin co the ghi nhan refund request provider-free.
-- Rollback thu cong neu can: xoa/cancel cac operation_type='refund' roi doi lai check constraint cu.

-- Check constraint cu khong cho refund; drop/add lai idempotent de runtime da apply 0002 van cap nhat duoc.
alter table if exists billing.operation_requests
    drop constraint if exists ck_billing_operation_requests_type;

alter table if exists billing.operation_requests
    add constraint ck_billing_operation_requests_type
        check (operation_type in ('export', 'reminder', 'refund', 'plan-change', 'suspension-review'));

comment on constraint ck_billing_operation_requests_type on billing.operation_requests
    is 'Gioi han operation billing provider-free: export, reminder, refund, plan-change, suspension-review.';

comment on column billing.operation_requests.operation_type
    is 'Loai thao tac billing: export, reminder, refund, plan-change, suspension-review.';
