# Current Task Backend/DevOps - Active Dashboard

Ngay cap nhat: 2026-12-06 (review vong 2)

File nay chi giu trang thai Backend/DevOps hien tai de resume nhanh. Chi tiet plan active nam trong `temp/plan.backend.md`. History cu nam trong `docs/archive/backend-history-2026-05.md` va `temp/archive/plan.backend.history.md`.

## Active State

- **REVIEW-ROUND-2-BACKEND (2026-12-06)**: DONE / VERIFIED.
  - `realtime-gateway`: chỉ `owner.super_admin` + `clinic.admin` được subscribe; `ClinicRealtimeSubscriptionValidator.ValidateJoin` bắt buộc tenant yêu cầu trùng tenant context kết nối (+2 test, 13/13). Caveat: WebSocket trình duyệt không gửi được `X-Tenant-Id` → cần JWT `accessTokenFactory` trước khi nối FE.
  - `apply-migrations.ps1`: backup `d:\project\database\backup_postgres.sql` là `pg_dumpall` → restore cần `-ResetDatabase` (lọc role/meta); thêm restore Mongo `-RestoreMongoArchivePath` (LocalDocker); phát hiện service có migration chưa khai báo thứ tự.
  - Verify: `dotnet build` 0/0, `dotnet test --no-build` 655/655 PASS; dry-run runner PASS.
  - Backlog Owner API cho 4 trang preview: `GET /api/owner/templates`, `GET /api/owner/audit-logs`, `GET /api/owner/monitoring/health`, `GET/PUT /api/owner/platform-settings`.

- **FULL-TEAM-BACKEND-SYNC-01 (2026-12-05)**: **DONE / VERIFIED 100% GREEN** (dỡ bỏ trạng thái *no-test override* cũ).
  - Đã vá `ApiGateway.Tests` (`RecordingCustomerServiceClient` bổ sung `ListPatientProfileAccessesAsync` + `RegisterPatientProfileAccessAsync` + 2 endpoint tests mới), `CatalogService.Tests` (`StaffScheduleAuditEntry` assertion), và `BillingService.Tests` (`PlanChangeWindow` test assertions).
  - Đã tạo mới bộ unit tests cho `NotificationService.Tests` (8 passed) và `ReportService.Tests` (9 passed).
  - Đã hoàn thiện Clean Architecture `.NET 9` cho service thứ 13 `backend/services/realtime-gateway` (`Domain`, `Application`, `Infrastructure`, `Api` SignalR Hub `/hubs/clinic-events` enforce `TenantId`, `RealtimeGateway.Tests` 11 passed).
  - Đã tạo `infrastructure/scripts/apply-migrations.ps1` chạy đủ 36/36 file SQL migrations của 9 services theo đúng thứ tự phụ thuộc (`-Mode LocalDocker | RemoteSsh`, hỗ trợ `-RestoreBackupPath` và `-DryRun`), đồng thời hỗ trợ biến tùy chọn `SSH_PORT` trong `scripts/runtime/preflight.ps1` và `scripts/runtime/bootstrap-databases.ps1`.

## Latest Verify Snapshot

- `dotnet restore backend/ClinicSaaS.Backend.sln`: **PASS** (68 projects).
- `dotnet build backend/ClinicSaaS.Backend.sln --no-restore`: **PASS — 0 Warning(s), 0 Error(s)**.
- `dotnet test backend/ClinicSaaS.Backend.sln --no-build`: **PASS — 13/13 test projects, 653/653 tests Passed, 0 Failed, 0 Skipped**.
- `infrastructure/scripts/apply-migrations.ps1 -Mode LocalDocker -DryRun`: **PASS** (36/36 SQL files ordered).

## Active Blockers / Caveats

- Docker Desktop local hiện tắt và server SSH cổng 22 đang bị `Connection refused` (cần mở cổng SSH / cấu hình `$env:SSH_PORT` trong `deploy.local.ps1` hoặc bật Docker Desktop để chạy `apply-migrations.ps1` lên DB runtime).
- Các external provider thật (Stripe/VNPay webhook, SMTP/SMS/Zalo HTTP workers) giữ chế độ **disabled by default** an toàn cho tới Phase 8 khi owner cấp API keys.

## Next

- Chạy `infrastructure/scripts/apply-migrations.ps1` lên PostgreSQL (local Docker hoặc server SSH sau khi xác nhận `SSH_PORT`) để đồng bộ ~14 migrations mới so với bản backup `d:\project\database\backup_postgres.sql`.
- Chuyển sang Phase 8: live E2E runtime smoke qua `api-gateway` và kích hoạt provider thật khi owner duyệt.
