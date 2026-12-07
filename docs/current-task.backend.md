# Current Task Backend/DevOps - Active Dashboard

Ngày cập nhật: 2026-12-07 (PHONGKHAMDEMO-STANDALONE-VPS-24x7 · 13/13 DOCKER + STATIC NGINX LIVE 24/7)

File này chỉ giữ trạng thái Backend/DevOps hiện tại để resume nhanh. Chi tiết plan active nằm trong `temp/plan.backend.md`. History cũ nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Active State

- **PHONGKHAMDEMO-DOMAIN-CUTOVER-01 — Chuyển sang `phongkhamdemo.online` (`/`, `/admin/`, `/management/`) & Hoàn trả `thucphamthuytrang.site`**: **100% DONE / LIVE PUBLIC HTTPS VERIFIED**.
  - Thay toàn bộ tham chiếu `thucphamthuytrang.site` → `phongkhamdemo.online` trong `bootstrap-eye-clinic.sql`, `bootstrap-eye-clinic-mongo.js`, `normalize-vietnamese-*.{sql,js}`, `domain-service`, `tenant-service`, `report-service` và `scripts/runtime/control-server.mjs` (`clinic-admin` `/admin/`, `owner-admin` `/management/`).
  - Chạy `seed-dev-data.ps1` cập nhật live PostgreSQL + MongoDB CMS + Redis `FLUSHDB` sang `phongkhamdemo.online` (`Active`/`issued`).
  - Trên Spaceship: tắt **Auto-renew** cho `phongkhamdemo.online` và trỏ 2 bản ghi `A` (`@`, `*`, TTL 5 phút) về server (giữ nguyên 100% `thucphamthuytrang.site`).
  - Trên server từ xa: vô hiệu hóa `clinic-preview-temp.conf` (đóng hẳn cổng `39173..39175`, trả nguyên trạng `https://thucphamthuytrang.site/` WordPress **HTTP 200**), cấp chứng chỉ Let's Encrypt qua `certbot` (`phongkhamdemo.online`, `www.phongkhamdemo.online`, hết hạn `2027-03-07`), nâng `/www/server/panel/vhost/nginx/phongkhamdemo.online.conf` lên HTTPS `:443 ssl` (HTTP `:80` → `301 https`) định tuyến 3 phân hệ + `/tong-quan` + `/super-admin` + `/api/` + `/api/control/` + `/hubs/`.
  - Khởi chạy độc lập 24/7 trên VPS: publish Release cả 13 `.NET 9` microservices lên `/opt/clinic-saas/services/*`, chạy bằng `/opt/clinic-saas/docker-compose.yml` (`mcr.microsoft.com/dotnet/aspnet:9.0`, `restart: unless-stopped`, `DOTNET_gcServer=0`, gắn mạng Docker `shared-infra-net` nối trực tiếp `clinic-saas-postgres`/`clinic-saas-mongodb`/`clinic-saas-redis`, chỉ bind loopback `127.0.0.1:15018` & `127.0.0.1:15035`), phục vụ 3 bản build tĩnh Vue SPA trực tiếp từ Nginx VPS (`/www/wwwroot/phongkhamdemo.online/{public-web,admin,management}`), và tắt sạch `0` task nền trên máy Windows. Smoke công khai HTTPS **15/15 HTTP 200** (`13/13` services `healthy` `1–34 ms`).

- **EYE-CLINIC-REAL-DB-CUTOVER-01 — Dapper `DateTimeOffset` HTTP 500 Fixes, Public Domain `:port` Resolve & Single Real Eye Clinic DB Cutover**: **DONE / LIVE VERIFIED**.
  - Sửa triệt để lỗi Dapper materialization `DateTime -> DateTimeOffset` trên positional records tại `report-service` (`DapperReportExportRepository`), `notification-service` (`DapperTenantNotificationRepository`), và `billing-service` (`DapperTenantBillingOperationRequestRepository`) bằng private parameterless Row DTOs + bổ sung unit test cho cả 3 service.
  - Chuẩn hóa public domain resolve hỗ trợ hậu tố `:port` hợp lệ (`1..65535`) và so sánh trạng thái `Active` case-insensitive tại `domain-service` (`DomainContractStubHandler`) và `tenant-service` (`TenantDomainOperationsHandler`) để `thucphamthuytrang.site` và `thucphamthuytrang.site:39173` resolve chính xác về `e1e00001-2026-4000-8000-000000000001`.
  - Tạo & thực thi bộ bootstrap thực tế `infrastructure/scripts/bootstrap-eye-clinic.sql`, `infrastructure/scripts/bootstrap-eye-clinic-mongo.js`, `infrastructure/scripts/seed-dev-data.ps1` (+ cập nhật `normalize-vietnamese-db.sql` / `normalize-vietnamese-mongo.js`): dọn sạch toàn bộ 27 tenant thử nghiệm, seed duy nhất **Phòng Khám Chuyên Khoa Mắt Ánh Sáng** (`e1e00001-2026-4000-8000-000000000001`, domain chính `thucphamthuytrang.site` `Active`/`issued`, domain phụ `mat-anh-sang.clinicos.vn`), 8 dịch vụ Nhãn khoa, 6 bác sĩ/chuyên viên khúc xạ, 8 bệnh nhân, 6 lịch hẹn (`3` lịch hẹn hôm nay), 5 bệnh án APSO Nhãn khoa, 5 hóa đơn phòng khám, MongoDB CMS (`1` settings, `6` sliders, `8` pages, `v1` publish history) và `FLUSHDB` Redis.

- **WAVE-1 — Real DB Verification, Gateway CORS & Local Control Center (`REAL-DB-AND-LAUNCHER-01`)**: **DONE / VERIFIED**.
  - Remote shared DB stack (`PostgreSQL 16`, `MongoDB 7`, `Redis 7`, bind loopback + `ssh-db-tunnel.ps1`) verified live: `9` PostgreSQL schemas, `27` tenants, `5` MongoDB CMS collections, Redis `:6379`.
  - API Gateway CORS policy (`5173`–`5175` + `null` Dev) và miễn preflight `OPTIONS` trong `TenantContextMiddleware` & `AuthRbacPlaceholderMiddleware`.
  - Local Control Center (`scripts/runtime/control-server.mjs` `:5199`, `scripts/runtime/start-control-center.ps1`, `scripts/runtime/stop-all.ps1`) điều phối `db-tunnel` + 13 BE + 3 FE, redact secret triệt để trên mọi log/API.

- **WAVE-2 — 5 Clinic Admin Features Real DB (`CLINIC-ADMIN-REAL-DB-01`)**: **DONE / VERIFIED**.
  - Bổ sung `TenantContextMiddleware` cho `ReportService`, `BillingService`, `NotificationService`; đồng bộ đầy đủ bảng nền vào `infrastructure/postgres/init.sql`; chuyển tiếp chuẩn `X-Tenant-Id`, `X-Correlation-Id`, `Authorization` trên Gateway HTTP clients.
  - EMR APSO & e-Prescribe (`customer-service` migration `0010`: `patient_clinical_records`, `patient_prescriptions`, `patient_record_attachments` + 7 endpoints + Gateway).
  - Clinic Billing & Cashier (`billing-service` migration `0006`: `clinic_patient_invoices`, `clinic_patient_payments` + transactional collect/refund/revenue + Gateway).
  - Clinic Dashboard Real KPI (`report-service` `GET /api/tenants/{tenantId}/dashboard/overview` + Gateway) & Tenant System Settings (`tenant-service` migration `0008`: `platform.tenant_system_settings` + audit + Gateway) & Website Builder MongoDB defaults/publish (`website-cms-service`).

- **WAVE-3 — Patient Auth/OTP, RBAC Isolation & Anonymous Public APIs (`PUBLIC-WEB-COMPLETE-01`)**: **DONE / VERIFIED**.
  - Thêm `RoleNames.Patient = "patient"` (`RoleNames.All`), chặn `403 Forbidden` trên mọi route `clinic-admin`, `owner-admin` và `RealtimeGateway` (`/hubs/*`).
  - `identity-service` migration `0002` (`patient_accounts`, `patient_otp_challenges`) + `ICustomerPatientLinker` gọi `customer-service` `resolve-for-account` bảo đảm luôn có `patient_id` trước khi cấp JWT.
  - `PublicIdentityGatewayEndpoints`, `PatientPortalGatewayEndpoints` (`RequireClinicAdminOrMatchingPatientAsync`), và anonymous public routes (`GET /api/public/tenants/{id}/status`, `/website/snapshot`, `/services`, `/staff`, `POST /appointments`) chấm dứt việc rò rỉ header `X-Clinic-Role` từ `public-web`.

- **WAVE-4 — Phase 8 Security Hardening, Redis SignalR Backplane & DevOps (`PHASE-8-HARDENING-01`)**: **DONE / VERIFIED**.
  - `ClinicJwtValidationOptions` + `JwtSecurityTokenHandler.ValidateToken` (HMAC-SHA256, `iss`/`aud`/`exp`/`nbf`), production header lockdown (`AllowPlaceholderHeaderFallback == false` hoặc `IsProduction()` bỏ qua `X-Owner-Role`/`X-Clinic-Role`), refresh token rotation (`identity-service` migration `0003` + `POST /api/identity/token/refresh`).
  - `realtime-gateway`: `POST /api/internal/realtime/publish` (`X-Internal-Realtime-Key`) + Redis SignalR Backplane (`StackExchangeRedis`) khi có `REDIS_CONNECTION_STRING`; fan-out non-blocking từ `booking-service`, `billing-service`, `notification-service`.
  - API Gateway `AddRateLimiter` (`FixedWindowLimiter`) + Security Headers (`X-Content-Type-Options`, `Referrer-Policy`, `X-Frame-Options`, `Permissions-Policy`).
  - Multi-stage `backend/Dockerfile.service`, `frontend/Dockerfile.app`, 17-service `infrastructure/docker/docker-compose.prod.yml` (`${ENV_VAR}` only), `.github/workflows/ci.yml`.

## Latest Verify Snapshot

- `dotnet build backend/ClinicSaaS.Backend.sln`: **PASS — 0 Warning(s), 0 Error(s)** (13/13 `.NET 9` microservices).
- `dotnet test backend/ClinicSaaS.Backend.sln`: **PASS — 13/13 suites, 1,036/1,036 tests Passed, 0 Failed, 0 Skipped**:
  - `ApiGateway` `299`, `TenantService` `204`, `BillingService` `87`, `WebsiteCmsService` `85`, `IdentityService` `83`, `CustomerService` `78`, `RealtimeGateway` `49`, `BookingService` `47`, `CatalogService` `26`, `ReportService` `23`, `NotificationService` `21`, `TemplateService` `19`, `DomainService` `15`.
- **Live DB Cutover (`seed-dev-data.ps1`)**: **PASS** — PostgreSQL (`clinic_saas_dev`: `1` tenant thật `e1e00001-2026-4000-8000-000000000001`, `0` tenant smoke/test; `8` services, `6` staff, `8` patients, `6` appointments / `3` hôm nay, `5` clinical records, `5` clinic invoices), MongoDB (`clinic_saas_cms_dev`: `1` settings, `6` sliders, `8` pages, `1` publish history `v1`), Redis (`FLUSHDB OK`).
- **Standalone 24/7 VPS & Public HTTPS Smoke (`https://phongkhamdemo.online` + `https://thucphamthuytrang.site`, 0 local tasks)**: **PASS (15/15 HTTP 200, TLS strict)** — **13/13** Docker containers `Up` & `healthy` (`1–34 ms`), VPS còn `4.9 GiB` RAM trống; `/`, `/booking`, `/admin/`, `/admin/appointments`, `/management/`, `/management/clinics`, `/super-admin` (→ `/management/`), `/tong-quan`, `/health`, `/api/public/tenants/resolve?domain=phongkhamdemo.online` (`Active`), `/catalog/services` (`8`), `/website/snapshot`, `/api/owner/monitoring/health` (`13/13 healthy`), `/api/tenants` (`1`) đều **HTTP 200**; cổng `39173..39175` đã đóng và `https://thucphamthuytrang.site/` giữ nguyên WordPress *Thực phẩm Thủy Trang* **HTTP 200**.

## Active Blockers / Caveats

- External payment/messaging providers (VNPay/Stripe webhook, SMTP/SMS/Zalo HTTP workers) vẫn giữ chế độ sandbox provider-free an toàn cho tới khi cấp credentials production.

## Next

- Chia commit theo nhóm tri thức & push đồng bộ lên `origin/agentv3` + `origin/main` theo yêu cầu owner.
