# Kế Hoạch Backend/DevOps - Active Plan

Ngày cập nhật: 2026-12-06 (Waves 1–5 · LIVE-CONTROL-AND-REPORT-01)

File này là active plan cho lane Backend/DevOps. Lịch sử dài và audit token nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**Completed Waves 1–4 & M5.1: 13/13 `.NET 9` microservices, 1,007/1,007 unit/endpoint tests PASS, 42 idempotent SQL migrations across 9 services applied live lên shared remote PostgreSQL (`27` tenants) + MongoDB (`5` collections) + Redis (`6379`) qua `ssh-db-tunnel.ps1`, Local Control Center (`:5199`), HMAC-SHA256 JWT + refresh rotation + Redis SignalR backplane + Gateway rate limiting/security headers + Dockerfiles/17-service `docker-compose.prod.yml`/CI.**
**Next Active Slice: `M5.2` — Live Daemon Boot (`:5199` + `start-all`), kiểm chứng HTTP `200 OK` toàn stack với DB thật, full QC gate & push `agentv3` / `main`.**

Last stopping point: hoàn tất Waves 1–4 backend/DB/DevOps và đồng bộ docs Wave 5 (`M5.1B`).

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Waves 0–7 Core Platform, Owner Ops APIs (`0007`), Browser `/hubs*` SignalR | ✅ Done | Đã gộp nền 780 tests + 37 migrations |
| Wave 1 (`REAL-DB-AND-LAUNCHER-01`): Live DB verify, Gateway CORS + `OPTIONS` bypass, Local Control Center (`:5199`) + `start-control-center.ps1` / `stop-all.ps1` | ✅ Done | 9 schemas, `27` tenants, 5 Mongo collections, Redis `:6379` verified; secret redaction verified |
| Wave 2 (`CLINIC-ADMIN-REAL-DB-01`): `init.sql` full parity, `TenantContextMiddleware` cho Report/Billing/Notification, EMR `0010`, Clinic Billing `0006`, Dashboard KPI (`report-service`), System Settings `0008`, Website Builder MongoDB publish | ✅ Done | Gateway forwarding `X-Tenant-Id`/`Authorization`/`X-Correlation-Id`; DB migrations applied live |
| Wave 3 (`PUBLIC-WEB-COMPLETE-01`): `RoleNames.Patient`, Patient Auth/OTP `0002` + `ICustomerPatientLinker` (`resolve-for-account`), Patient Portal isolation, anonymous `/api/public/*` routes | ✅ Done | Chặn `403` `patient` trên clinic/owner/SignalR; ngừng `X-Clinic-Role` trên public |
| Wave 4 (`PHASE-8-HARDENING-01`): HMAC-SHA256 JWT validation, Prod header lockdown, Refresh token rotation `0003`, Redis SignalR Backplane + internal publish fan-out, Gateway Rate Limiting + Security Headers, `Dockerfile.service`/`Dockerfile.app` + 17-service `docker-compose.prod.yml` + `.github/workflows/ci.yml` | ✅ Done | `dotnet build` 0/0; **1,007/1,007 PASS** across 13 suites; `docker compose config` PASS |
| Wave 5 (`LIVE-CONTROL-AND-REPORT-01`): Docs/Progress/Roadmap/Plans sync (`M5.1B`) & Live Daemon Boot + Push (`M5.2`) | 🟡 In Progress | Docs M5.1B Done; còn M5.2 live boot & git push |

## Implementation Rules

- Mọi tenant-owned query/write/event phải bắt buộc có `tenantId != Guid.Empty` và kiểm tra khớp context/route.
- API Gateway giữ nguyên forward-only, không truy vấn DB trực tiếp; luôn chuyển tiếp `Authorization`, `X-Tenant-Id`, `X-Correlation-Id`.
- Raw SQL dùng Dapper có tham số hóa, transaction boundary rõ ràng cho multi-write, và mirror đầy đủ vào `infrastructure/postgres/init.sql`.
- Production mode (`IsProduction()` hoặc `AllowPlaceholderHeaderFallback=false`) tuyệt đối không tin header `X-Owner-Role` / `X-Clinic-Role`.
- Không ghi secret, IP server thật, SSH port/key path hoặc connection string thật vào repo/docs/log.

## Acceptance & Verify Plan

- Build: `dotnet build backend/ClinicSaaS.Backend.sln` -> **0 warnings, 0 errors** (13/13 microservices).
- Test: `dotnet test backend/ClinicSaaS.Backend.sln` -> **1,007/1,007 PASS** across 13 suites (`ApiGateway` 299, `TenantService` 197, `WebsiteCmsService` 85, `IdentityService` 83, `BillingService` 81, `CustomerService` 78, `RealtimeGateway` 49, `BookingService` 47, `CatalogService` 26, `TemplateService` 19, `ReportService` 21, `NotificationService` 15, `DomainService` 7).
- Migrations: **42** idempotent SQL files across 9 services (`tenant-service` 8, `identity-service` 3, `template-service` 1, `catalog-service` 3, `booking-service` 5, `customer-service` 10, `billing-service` 6, `notification-service` 5, `report-service` 1) applied live via `apply-migrations.ps1 -Mode RemoteSsh`.

## Blockers / Caveats

- External payment/messaging providers (Stripe/VNPay, SMTP/SMS/Zalo) giữ chế độ sandbox provider-free an toàn mặc định.
- Khi chạy backend local nối DB thật, mở SSH tunnel bằng `infrastructure/scripts/ssh-db-tunnel.ps1 -Action Start` và nạp `. .\deploy.local.ps1` (hoặc bật qua Control Center `:5199`).

## Archive Index

- `docs/archive/backend-history-2026-05.md`
- `temp/archive/plan.backend.history.md`
- `temp/codex-token-workflow-audit.md`
