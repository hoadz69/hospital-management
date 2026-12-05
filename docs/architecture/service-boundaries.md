# Service Boundaries

Backend services live under `backend/services/`. Shared backend building blocks, contracts, and observability helpers live under `backend/shared/`.

- `api-gateway`: Gateway/BFF (forward-only, không truy vấn DB trực tiếp). Tổng hợp health/readiness của 13 microservices tại `GET /api/owner/monitoring/health` bằng probe `/health` song song (mặc định an toàn trả `offline`/`degraded` khi downstream tắt).
- `identity-service`: Auth, RBAC, tenant claims.
- `tenant-service`: Tenant lifecycle, plans, modules, platform audit logs (`platform.platform_audit_logs` + `AuditPayloadSanitizer` lọc đệ quy PII/secret) và cấu hình nền tảng (`platform.platform_settings` via migration `0007`).
- `website-cms-service`: CMS settings, menu, slider, page content.
- `template-service`: Template library (`GET /api/owner/templates` + thống kê active tenant) and apply modes.
- `domain-service`: Subdomain, custom domain, DNS, SSL, publish status.
- `booking-service`: Appointments and slots (đã có `/health` `.AllowPlatformScope()`).
- `catalog-service`: Services, pricing, staff, schedules (đã có `/health` `.AllowPlatformScope()`).
- `customer-service`: Customers and record metadata (đã có `/health` `.AllowPlatformScope()`).
- `billing-service`: Subscriptions, invoices, payments.
- `report-service`: KPI and analytics.
- `notification-service`: Email, SMS, Zalo-ready pipeline.
- `realtime-gateway`: SignalR Hub `/hubs/clinic-events` (Clean Architecture 4 tầng + `RealtimeHubEndpointExtensions.MapClinicRealtimeHubs()` + tests). Mỗi kết nối chỉ vào group của đúng tenant đã resolve từ `X-Tenant-Id`/JWT `tenant_id`; client không tự chọn tenant khác. Chỉ `owner.super_admin` và `clinic.admin` được subscribe (`public.tenant` bị chặn cả ở `/negotiate` lẫn Hub). Publisher hiện là in-memory; scale nhiều instance cần Redis backplane/Kafka consumer (Phase 8).

## Lưu ý tích hợp realtime

- Đã hoàn tất Phase C (`REALTIME-JWT-FE-01`): `TenantContextMiddleware` & `AuthRbacPlaceholderMiddleware` hỗ trợ đọc `?access_token=` giới hạn chặt chỉ trên route `/hubs*` (route non-hub bỏ qua query `access_token`), chặn xung đột `Bearer` / `?access_token=` / `X-Tenant-Id` (`400`) và xung đột role (`403`), đồng thời bật CORS an toàn cho trình duyệt gọi SignalR negotiate + WebSocket (`@clinic-saas/api-client/clinicRealtimeClient`).
- Xác thực chữ ký JWT đầy đủ (full cryptographic JWT signature validation) và bỏ fallback header placeholder vẫn thuộc Phase 8 khi nối signing key / identity issuer thật.
