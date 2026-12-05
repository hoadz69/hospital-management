# Current Task Backend/DevOps - Active Dashboard

Ngay cap nhat: 2026-12-06 (Phase D · DOCS-OVERVIEW-QC-SYNC-01)

File nay chi giu trang thai Backend/DevOps hien tai de resume nhanh. Chi tiet plan active nam trong `temp/plan.backend.md`. History cu nam trong `docs/archive/backend-history-2026-05.md` va `temp/archive/plan.backend.history.md`.

## Active State

- **REALTIME-JWT-FE-01 (Phase C · 2026-12-06)**: **DONE / VERIFIED**.
  - Hỗ trợ browser `?access_token=` giới hạn chặt trên route `/hubs*` trong `TenantContextMiddleware` & `AuthRbacPlaceholderMiddleware` (route non-hub bỏ qua query `access_token`, xung đột `Bearer`/`?access_token=`/`X-Tenant-Id` trả `400`, xung đột role trả `403`).
  - Tách `RealtimeHubEndpointExtensions.MapClinicRealtimeHubs()` dùng chung giữa `RealtimeGateway.Api/Program.cs` và test, kiểm tra role trên `/negotiate`, chặn `public.tenant`, bật CORS an toàn, `ClinicEventsHub` resolve qua DI scope (`IUserContextAccessor`).
  - `RealtimeGateway.Tests`: **31/31 PASS** (tổng solution đạt **780/780 PASS**).
  - *Ghi chú trung thực*: xác thực chữ ký JWT đầy đủ (full cryptographic signature validation) và Redis/Kafka backplane vẫn thuộc Phase 8.

- **OWNER-OPS-API-01 (Phase A · 2026-12-06)**: **DONE / VERIFIED**.
  - Triển khai đầy đủ 4 nhóm API Owner platform scope (`owner.super_admin`, anti-spoofing RBAC, forward-only qua `api-gateway`):
    - `GET /api/owner/templates` (`template-service` + `api-gateway`)
    - `GET /api/owner/audit-logs` (`tenant-service` + `api-gateway`, `AuditPayloadSanitizer` lọc đệ quy PII/secret trước ghi và khi đọc)
    - `GET /api/owner/monitoring/health` (`api-gateway` BFF tổng hợp `/health` của 13 microservices, thêm `/health` `.AllowPlatformScope()` cho `booking-service`, `catalog-service`, `customer-service`; downstream offline trả `offline`/`degraded`, không crash 500)
    - `GET /api/owner/platform-settings` & `PUT /api/owner/platform-settings` (`tenant-service` + `api-gateway`, transaction lưu `platform.platform_settings` + ghi audit vào `platform.platform_audit_logs`)
  - SQL migration idempotent `tenant-service/0007_create_platform_audit_logs_and_settings.sql` + mirror sang `infrastructure/postgres/init.sql` (nâng tổng migrations lên **37 SQL** across 9 services).

- **REVIEW-ROUND-2-BACKEND (2026-12-06)**: **DONE / VERIFIED**.
  - `apply-migrations.ps1` hỗ trợ `-ResetDatabase` (lọc `CREATE/ALTER ROLE` + `\restrict` cho `pg_dumpall`), `-RestoreMongoArchivePath`, phát hiện thứ tự migration.

## Latest Verify Snapshot

- `dotnet restore backend/ClinicSaaS.Backend.sln`: **PASS** (68 projects).
- `dotnet build backend/ClinicSaaS.Backend.sln`: **PASS — 0 Warning(s), 0 Error(s)**.
- `dotnet test backend/ClinicSaaS.Backend.sln`: **PASS — 13/13 test suites, 780/780 tests Passed, 0 Failed, 0 Skipped**:
  - `ApiGateway.Tests` `214`, `TenantService.Tests` `176`, `WebsiteCmsService.Tests` `79`, `IdentityService.Tests` `64`, `BillingService.Tests` `59`, `CustomerService.Tests` `53`, `BookingService.Tests` `35`, `RealtimeGateway.Tests` `31`, `CatalogService.Tests` `26`, `TemplateService.Tests` `19`, `ReportService.Tests` `9`, `NotificationService.Tests` `8`, `DomainService.Tests` `7`.
- `infrastructure/scripts/apply-migrations.ps1 -Mode LocalDocker -DryRun`: **PASS** (**37/37 SQL files** ordered across 9 services).

## Active Blockers / Caveats

- Docker Desktop local hiện tắt và server SSH cổng 22 đang bị `Connection refused`, nên SQL migration `0007` và toàn bộ 37 migrations chưa thể thực thi lên DB runtime (chỉ mới verify bằng `-DryRun`, SQL shape tests và TestServer/unit tests).
- Full cryptographic JWT signature validation và các external provider thật (Stripe/VNPay webhook, SMTP/SMS/Zalo HTTP workers) giữ chế độ **Phase 8** / disabled by default an toàn.

## Next

- Khi có Docker Desktop local hoặc mở cổng SSH (`$env:SSH_PORT` trong `deploy.local.ps1`), chạy `infrastructure/scripts/apply-migrations.ps1` lên PostgreSQL runtime.
- Chuyển sang Phase 8: bật full cryptographic JWT validation, live E2E runtime smoke qua `api-gateway`, Redis/Kafka backplane cho `realtime-gateway` và kích hoạt provider thật khi owner duyệt.
