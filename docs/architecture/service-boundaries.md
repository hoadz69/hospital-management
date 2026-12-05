# Service Boundaries

Backend services live under `backend/services/`. Shared backend building blocks, contracts, and observability helpers live under `backend/shared/`.

- `api-gateway`: Gateway/BFF.
- `identity-service`: Auth, RBAC, tenant claims.
- `tenant-service`: Tenant lifecycle, plans, modules.
- `website-cms-service`: CMS settings, menu, slider, page content.
- `template-service`: Template library and apply modes.
- `domain-service`: Subdomain, custom domain, DNS, SSL, publish status.
- `booking-service`: Appointments and slots.
- `catalog-service`: Services, pricing, staff, schedules.
- `customer-service`: Customers and record metadata.
- `billing-service`: Subscriptions, invoices, payments.
- `report-service`: KPI and analytics.
- `notification-service`: Email, SMS, Zalo-ready pipeline.
- `realtime-gateway`: SignalR Hub `/hubs/clinic-events` (Clean Architecture 4 tầng + tests). Mỗi kết nối chỉ vào group của đúng tenant đã resolve từ `X-Tenant-Id`/JWT `tenant_id`; client không tự chọn tenant khác. Chỉ `owner.super_admin` và `clinic.admin` được subscribe (`public.tenant` bị chặn vì kênh chứa lịch hẹn/thông báo/KPI nội bộ). Publisher hiện là in-memory; scale nhiều instance cần Redis backplane/Kafka consumer (Phase 8).

## Lưu ý tích hợp realtime

- Trình duyệt không gửi được custom header (`X-Tenant-Id`) qua WebSocket. Trước khi nối frontend thật cần chốt cách truyền tenant: JWT `tenant_id` qua `accessTokenFactory` (SignalR gửi `access_token` query) và mở rộng `TenantContextMiddleware`/auth thật để đọc token đó cho route hub.
- Role hiện vẫn đọc từ header placeholder (`AuthRbacPlaceholderMiddleware`) giống các service khác; khi bật JWT validation thật phải bỏ fallback header.
