# Kế Hoạch Backend/DevOps - Active Plan

Ngày cập nhật: 2026-12-06 (review vòng 2)

File này là active plan cho lane Backend/DevOps. Lịch sử dài và audit token nằm ở `temp/codex-token-workflow-audit.md`; history lạnh nằm ở `docs/archive/backend-history-2026-05.md` và `temp/archive/plan.backend.history.md`.

## Current Active Slice

**Completed Slice: `REVIEW-ROUND-2-BACKEND` — realtime chặn `public.tenant` + join khớp tenant; `apply-migrations.ps1` restore `pg_dumpall` (`-ResetDatabase`) + Mongo; 655/655 Unit Tests PASS.**
**Next Active Candidate (cần owner duyệt): `OWNER-OPS-API-01` — `GET /api/owner/templates`, `GET /api/owner/audit-logs`, `GET /api/owner/monitoring/health`, `GET/PUT /api/owner/platform-settings` (qua API Gateway, platform scope `owner.super_admin`) để mở khóa 4 trang Owner preview. Song song: `PHASE-8-RUNTIME-MIGRATION-AND-LIVE-PROVIDERS-01` khi Docker/`SSH_PORT` sẵn sàng; realtime JWT cho browser (`accessTokenFactory`).**

Last stopping point: review vòng 2 xong, đã chạm `backend/services/realtime-gateway/**`, `infrastructure/scripts/apply-migrations.ps1`.

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Phases 0–6 Core Platform, CMS, Catalog, Booking, Customer | ✅ Done | Build PASS, unit tests 100% PASS |
| Phase 7 Billing/Notification/Report Outbox + Filters | ✅ Done | `Billing` 59/59, `Notification` 8/8, `Report` 9/9 PASS |
| `RealtimeGateway` Clean Architecture + SignalR Hub | ✅ Done | 5 projects `.NET 9`, `RealtimeGateway.Tests` 11/11 PASS |
| `ApiGateway.Tests` + `Catalog`/`Billing` Regression Fixes | ✅ Done | `ApiGateway.Tests` 175/175, `Catalog` 26/26 PASS |
| Ordered 36-SQL Migration Runner + `SSH_PORT` Support | ✅ Done | `apply-migrations.ps1 -DryRun` PASS 36/36 SQL |
| Phase 8 Runtime DB Apply + External Providers (VNPay/Stripe, SMTP/SMS/Zalo) | 🔜 Next | Chờ Docker local hoặc SSH server sẵn sàng + API keys |

## Implementation Rules

- Mọi tenant-owned query/write/event phải bắt buộc có `tenantId != Guid.Empty`.
- API Gateway giữ nguyên forward-only, không truy vấn DB trực tiếp.
- Raw SQL dùng Dapper có tham số hóa và transaction boundary rõ ràng cho multi-write.
- Không ghi secret, IP server thật, SSH key path hoặc connection string thật vào repo/docs/log.
- Public types/methods mới có XML doc tiếng Việt đủ `summary`, `param`, `returns`.

## Acceptance & Verify Plan

- Build: `& "C:\Program Files\dotnet\dotnet.exe" build backend/ClinicSaaS.Backend.sln` -> 0 warnings, 0 errors.
- Test: `& "C:\Program Files\dotnet\dotnet.exe" test backend/ClinicSaaS.Backend.sln --no-build` -> 100% PASS (653/653).
- Migration runner: `powershell -NoProfile -ExecutionPolicy Bypass -File infrastructure/scripts/apply-migrations.ps1 -Mode LocalDocker -DryRun` -> 36/36 SQL files ordered.

## Blockers / Caveats

- Docker Desktop trên máy đang tắt; SSH cổng 22 của server test trả `Connection refused` (đã thêm hỗ trợ `$env:SSH_PORT` trong `preflight.ps1`, `bootstrap-databases.ps1`, `apply-migrations.ps1`).
- Không tự bật SMTP/SMS/Zalo/Payment providers nếu chưa có credential thật.

## Archive Index

- `docs/archive/backend-history-2026-05.md`
- `temp/archive/plan.backend.history.md`
- `temp/codex-token-workflow-audit.md`
