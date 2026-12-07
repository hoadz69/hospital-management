# Kế Hoạch Backend/DevOps - Active Plan

Ngày cập nhật: 2026-12-07 (PHONGKHAMDEMO-STANDALONE-VPS-24x7 · 100% LIVE 24/7 ON VPS)

File này là active plan cho lane Backend/DevOps. Lịch sử dài và audit token nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**Completed `PHONGKHAMDEMO-STANDALONE-VPS-24x7`: Toàn bộ 13 `.NET 9` microservices (`/opt/clinic-saas/docker-compose.yml`, `restart: unless-stopped`, mạng `shared-infra-net`, `13/13 healthy`) + 3 bản build tĩnh Vue SPA (`/`, `/admin/`, `/management/`, `/tong-quan`) đã triển khai độc lập 24/7 trên VPS `https://phongkhamdemo.online` (SSL Let's Encrypt `2027-03-07`, Spaceship `Auto-renew OFF` + DNS `A` `@`/`*`, 0 task nền local), và đã hoàn trả nguyên trạng `https://thucphamthuytrang.site/`.**
**Next Active Slice: Chia commit sạch theo lane & push lên `origin/agentv3` + `origin/main` theo yêu cầu owner.**

Last stopping point: hoàn tất triển khai 24/7 trên VPS, tắt sạch 2 task nền local, verify 15/15 public HTTPS endpoints HTTP 200 (`13/13` services `healthy`).

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Waves 0–7 Core Platform, Owner Ops APIs (`0007`), Browser `/hubs*` SignalR | ✅ Done | Đã gộp nền 780 tests + 37 migrations |
| Wave 1 (`REAL-DB-AND-LAUNCHER-01`): Live DB verify, Gateway CORS + `OPTIONS` bypass, Local Control Center (`:5199`) + `start-control-center.ps1` / `stop-all.ps1` | ✅ Done | 9 schemas, `27` tenants, 5 Mongo collections, Redis `:6379` verified; secret redaction verified |
| Wave 2 (`CLINIC-ADMIN-REAL-DB-01`): `init.sql` full parity, `TenantContextMiddleware` cho Report/Billing/Notification, EMR `0010`, Clinic Billing `0006`, Dashboard KPI (`report-service`), System Settings `0008`, Website Builder MongoDB publish | ✅ Done | Gateway forwarding `X-Tenant-Id`/`Authorization`/`X-Correlation-Id`; DB migrations applied live |
| Wave 3 (`PUBLIC-WEB-COMPLETE-01`): `RoleNames.Patient`, Patient Auth/OTP `0002` + `ICustomerPatientLinker` (`resolve-for-account`), Patient Portal isolation, anonymous `/api/public/*` routes | ✅ Done | Chặn `403` `patient` trên clinic/owner/SignalR; ngừng `X-Clinic-Role` trên public |
| Wave 4 (`PHASE-8-HARDENING-01`): HMAC-SHA256 JWT validation, Prod header lockdown, Refresh token rotation `0003`, Redis SignalR Backplane + internal publish fan-out, Gateway Rate Limiting + Security Headers, `Dockerfile.service`/`Dockerfile.app` + 17-service `docker-compose.prod.yml` + `.github/workflows/ci.yml` | ✅ Done | `dotnet build` 0/0; **1,007/1,007 PASS** across 13 suites; `docker compose config` PASS |
| Wave 5 (`LIVE-CONTROL-AND-REPORT-01`): Docs/Progress/Roadmap/Plans sync (`M5.1B`) & Live Daemon Boot (`M5.2`) | ✅ Done | Control Center `:5199` `17/17` running + public HTTPS `:39173..39175` HTTP `200 OK` |
| `EYE-CLINIC-REAL-DB-CUTOVER-01`: Dapper `DateTimeOffset` fixes (`report`/`notification`/`billing`), public domain `:port` resolve (`domain`/`tenant`), Eye Clinic PG+Mongo+Redis bootstrap (`seed-dev-data.ps1`) & full E2E smoke | ✅ Done | `dotnet build` 0/0; **1,036/1,036 PASS** (13 suites); `1` tenant thật (`0` smoke/test), mọi endpoint HTTP `200 OK` |
| `PHONGKHAMDEMO-DOMAIN-CUTOVER-01` & `STANDALONE-VPS-24x7`: Cutover `phongkhamdemo.online` (`/`, `/admin/`, `/management/`), trả `thucphamthuytrang.site` nguyên trạng, Spaceship DNS + Auto-renew OFF, Let's Encrypt SSL, 13 Docker BE + 3 Static SPA 24/7 trên VPS | ✅ Done | Build/1,036 tests/DB seed/Spaceship/Certbot SSL/13 Docker `healthy`/Public HTTPS smoke **15/15 HTTP 200 PASS** (0 local tasks) |

## Implementation Rules

- Mọi tenant-owned query/write/event phải bắt buộc có `tenantId != Guid.Empty` và kiểm tra khớp context/route.
- API Gateway giữ nguyên forward-only, không truy vấn DB trực tiếp; luôn chuyển tiếp `Authorization`, `X-Tenant-Id`, `X-Correlation-Id`.
- Raw SQL dùng Dapper có tham số hóa, transaction boundary rõ ràng cho multi-write, và mirror đầy đủ vào `infrastructure/postgres/init.sql`.
- Production mode (`IsProduction()` hoặc `AllowPlaceholderHeaderFallback=false`) tuyệt đối không tin header `X-Owner-Role` / `X-Clinic-Role`.
- Không ghi secret, IP server thật, SSH port/key path hoặc connection string thật vào repo/docs/log.

## Acceptance & Verify Plan

- Build: `dotnet build backend/ClinicSaaS.Backend.sln` -> **0 warnings, 0 errors** (13/13 microservices).
- Test: `dotnet test backend/ClinicSaaS.Backend.sln` -> **1,036/1,036 PASS** across 13 suites (`ApiGateway` 299, `TenantService` 204, `BillingService` 87, `WebsiteCmsService` 85, `IdentityService` 83, `CustomerService` 78, `RealtimeGateway` 49, `BookingService` 47, `CatalogService` 26, `ReportService` 23, `NotificationService` 21, `TemplateService` 19, `DomainService` 15).
- Seed / Cutover: `infrastructure/scripts/seed-dev-data.ps1` -> **PASS** (`bootstrap-eye-clinic.sql`, `bootstrap-eye-clinic-mongo.js`, Redis `FLUSHDB`) cho `Phòng Khám Chuyên Khoa Mắt Ánh Sáng` (`e1e00001-2026-4000-8000-000000000001`, `phongkhamdemo.online`).

## Blockers / Caveats

- External payment/messaging providers (Stripe/VNPay, SMTP/SMS/Zalo) giữ chế độ sandbox provider-free an toàn mặc định.
- Khi chạy backend local nối DB thật, mở SSH tunnel bằng `infrastructure/scripts/ssh-db-tunnel.ps1 -Action Start` và nạp `. .\deploy.local.ps1` (hoặc bật qua Control Center `:5199`).

## Archive Index

- `docs/archive/backend-history-2026-05.md`
- `temp/archive/plan.backend.history.md`
- `temp/codex-token-workflow-audit.md`
