# Kế Hoạch Backend/DevOps - Active Plan

Ngày cập nhật: 2026-12-06 (Phase D · DOCS-OVERVIEW-QC-SYNC-01)

File này là active plan cho lane Backend/DevOps. Lịch sử dài và audit token nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**Completed Slices: `OWNER-OPS-API-01` (4 Owner Operations APIs + migration `0007` + `/health` Booking/Catalog/Customer) & `REALTIME-JWT-FE-01` (`?access_token=` scoped `/hubs*`, `MapClinicRealtimeHubs()`, CORS, DI-scope `ClinicEventsHub`) — 780/780 Unit/Endpoint Tests PASS, 37/37 SQL Dry-Run PASS.**
**Next Active Slice: `PHASE-8-LIVE-JWT-AND-PROVIDERS-01` — bật full cryptographic JWT validation + full E2E gateway smoke + Redis/Kafka backplane cho `realtime-gateway` + external providers khi owner cấp credentials.**

Last stopping point: hoàn tất Phases A & C, đã chạm `backend/shared/contracts/**`, `backend/shared/building-blocks/**`, `backend/services/tenant-service/**`, `backend/services/template-service/**`, `backend/services/api-gateway/**`, `backend/services/realtime-gateway/**`, `backend/services/{booking,catalog,customer}-service/**`, `infrastructure/postgres/init.sql`.

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Phases 0–6 Core Platform, CMS, Catalog, Booking, Customer | ✅ Done | Build PASS, unit tests 100% PASS |
| Phase 7 Billing/Notification/Report Outbox + Filters | ✅ Done | `Billing` 59/59, `Notification` 8/8, `Report` 9/9 PASS |
| `OWNER-OPS-API-01`: Owner Templates, Audit Logs (`AuditPayloadSanitizer`), Monitoring Health (13/13 `/health`), Platform Settings + SQL `0007` | ✅ Done | `ApiGateway` 214/214, `Tenant` 176/176, `Template` 19/19 PASS; `init.sql` synced |
| `REALTIME-JWT-FE-01`: Browser `?access_token=` trên `/hubs*`, `MapClinicRealtimeHubs()`, CORS & DI-scope `ClinicEventsHub` | ✅ Done | `RealtimeGateway.Tests` 31/31 PASS (chặn `public.tenant`, anti-spoofing RBAC) |
| Ordered 37-SQL Migration Runner + `SSH_PORT` + `pg_dumpall`/Mongo Restore (Local & RemoteSsh) | ✅ Done | Đã restore backup PostgreSQL + MongoDB và chạy thật **37/37 SQL migrations** (9 schemas, 51 bảng) lên shared DB server + runtime smoke local qua `ssh-db-tunnel.ps1` PASS |
| Phase 8 Full Cryptographic JWT + Full E2E Gateway Smoke + External Providers (VNPay/Stripe, SMTP/SMS/Zalo) | 🔜 Next | Chờ owner duyệt signing keys / API keys provider thật |

## Implementation Rules

- Mọi tenant-owned query/write/event phải bắt buộc có `tenantId != Guid.Empty`.
- API Gateway giữ nguyên forward-only, không truy vấn DB trực tiếp.
- Raw SQL dùng Dapper có tham số hóa và transaction boundary rõ ràng cho multi-write.
- Không ghi secret, IP server thật, SSH key path hoặc connection string thật vào repo/docs/log.
- Public types/methods mới có XML doc tiếng Việt đủ `summary`, `param`, `returns`.

## Acceptance & Verify Plan

- Build: `& "C:\Program Files\dotnet\dotnet.exe" build backend/ClinicSaaS.Backend.sln` -> 0 warnings, 0 errors (68 projects).
- Test: `& "C:\Program Files\dotnet\dotnet.exe" test backend/ClinicSaaS.Backend.sln --no-build` -> 100% PASS (**780/780** across 13 suites).
- Migration runner: `powershell -NoProfile -ExecutionPolicy Bypass -File infrastructure/scripts/apply-migrations.ps1 -Mode LocalDocker -DryRun` -> **37/37 SQL files** ordered.

## Blockers / Caveats

- Xác thực chữ ký JWT đầy đủ (full cryptographic JWT signature validation), Redis/Kafka backplane và các external providers (Stripe/VNPay, SMTP/SMS/Zalo) vẫn thuộc Phase 8.
- Khi chạy backend local nối vào shared DB trên server đích, cần mở SSH tunnel trước bằng `infrastructure/scripts/ssh-db-tunnel.ps1 -Action Start` rồi nạp `. .\deploy.local.ps1`.

## Archive Index

- `docs/archive/backend-history-2026-05.md`
- `temp/archive/plan.backend.history.md`
- `temp/codex-token-workflow-audit.md`
