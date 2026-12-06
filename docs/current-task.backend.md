# Current Task Backend/DevOps - Active Dashboard

Ngày cập nhật: 2026-12-06 (Waves 1–5 · LIVE-CONTROL-AND-REPORT-01)

File này chỉ giữ trạng thái Backend/DevOps hiện tại để resume nhanh. Chi tiết plan active nằm trong `temp/plan.backend.md`. History cũ nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Active State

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
- `dotnet test backend/ClinicSaaS.Backend.sln`: **PASS — 13/13 suites, 1,007/1,007 tests Passed, 0 Failed, 0 Skipped**:
  - `ApiGateway` `299`, `TenantService` `197`, `WebsiteCmsService` `85`, `IdentityService` `83`, `BillingService` `81`, `CustomerService` `78`, `RealtimeGateway` `49`, `BookingService` `47`, `CatalogService` `26`, `TemplateService` `19`, `ReportService` `21`, `NotificationService` `15`, `DomainService` `7`.
- **Database**: **42** idempotent SQL migrations across 9 services (`tenant-service` 8, `identity-service` 3, `template-service` 1, `catalog-service` 3, `booking-service` 5, `customer-service` 10, `billing-service` 6, `notification-service` 5, `report-service` 1) applied live lên shared remote PostgreSQL (`27` tenants), kèm MongoDB CMS (`5` collections) & Redis (`6379`) qua `ssh-db-tunnel.ps1`.

## Active Blockers / Caveats

- External payment/messaging providers (VNPay/Stripe webhook, SMTP/SMS/Zalo HTTP workers) vẫn giữ chế độ sandbox provider-free an toàn cho tới khi cấp credentials production.

## Next

- Chạy live daemon verification toàn hệ thống (Control Center `:5199` + DB tunnel + 13 BE + 3 FE) và hoàn tất git commit/push (M5.2).
