-- Tạo bảng audit cho thao tác export báo cáo của Clinic Admin trong từng tenant.
create schema if not exists report;

-- Bảng lưu từng request export provider-free để truy vết trước khi có worker/PDF/BI provider thật.
create table if not exists report.report_export_requests (
    -- Định danh export request dùng trong audit và response API.
    id uuid not null,

    -- Tenant sở hữu thao tác export; mọi query phải filter theo tenant này.
    tenant_id uuid not null,

    -- Tab report được export như overview, appointments, services, doctors, revenue hoặc customers.
    report_key text not null,

    -- Khoảng thời gian report được export như week, month, quarter hoặc custom.
    range_key text not null,

    -- Định dạng export đã ghi nhận; MVP chỉ hỗ trợ csv.
    format text not null,

    -- Tên file UI tạo cho thao tác export.
    file_name text not null,

    -- Số metric/KPI trong snapshot local được export.
    metric_count integer not null,

    -- Trạng thái provider-free của request, chưa đồng nghĩa đã chạy provider export thật.
    status text not null,

    -- Actor hiển thị từ UI hoặc user context nếu có.
    requested_by text null,

    -- Lý do audit bắt buộc khi export report.
    audit_reason text not null,

    -- Correlation id nhận từ Gateway để nối log request.
    correlation_id text null,

    -- Thời điểm ghi nhận request theo UTC.
    created_at_utc timestamptz not null,

    -- Primary key ổn định cho export request.
    constraint pk_report_export_requests primary key (id),

    -- Chặn metric count âm vì đây là snapshot count.
    constraint ck_report_export_requests_metric_count check (metric_count >= 0),

    -- MVP chỉ nhận định dạng CSV provider-free.
    constraint ck_report_export_requests_format check (format in ('csv'))
);

-- Query path chính: đọc lịch sử export gần nhất của một tenant.
create index if not exists idx_report_export_requests_tenant_created_at
    on report.report_export_requests (tenant_id, created_at_utc desc);

-- Query path phụ: đọc audit theo tab/range để debug hoặc dashboard sau này.
create index if not exists idx_report_export_requests_tenant_report_range_created_at
    on report.report_export_requests (tenant_id, report_key, range_key, created_at_utc desc);

comment on table report.report_export_requests is 'Lưu audit request khi Clinic Admin export báo cáo trong phạm vi tenant.';
comment on column report.report_export_requests.tenant_id is 'Tenant sở hữu thao tác export report.';
comment on column report.report_export_requests.report_key is 'Tab report được export như overview hoặc appointments.';
comment on column report.report_export_requests.range_key is 'Khoảng thời gian report được export.';
comment on column report.report_export_requests.format is 'Định dạng export, MVP chỉ hỗ trợ csv.';
comment on column report.report_export_requests.file_name is 'Tên file UI tạo cho thao tác export.';
comment on column report.report_export_requests.metric_count is 'Số metric/KPI trong snapshot export.';
comment on column report.report_export_requests.status is 'Trạng thái provider-free của request export.';
comment on column report.report_export_requests.requested_by is 'Actor yêu cầu export nếu xác định được.';
comment on column report.report_export_requests.audit_reason is 'Lý do audit bắt buộc khi export report.';
comment on column report.report_export_requests.correlation_id is 'Correlation id nối log Gateway và Report Service.';
comment on column report.report_export_requests.created_at_utc is 'Thời điểm ghi nhận request theo UTC.';
comment on index report.idx_report_export_requests_tenant_created_at is 'Tối ưu đọc lịch sử export gần nhất theo tenant.';
comment on index report.idx_report_export_requests_tenant_report_range_created_at is 'Tối ưu tra cứu export audit theo tenant, tab report và range.';
