# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-12-06 (Phase D · DOCS-OVERVIEW-QC-SYNC-01)

Dashboard tong ngan de resume. Chi tiet active:
- Backend/DevOps: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Progress UI/Figma tracked: `docs/project-progress.md`
- Visual Project Overview Dashboard: `docs/overview/hospital_management_overview.html` (nhúng trực tiếp tại `owner-admin /overview`)
- Roadmap dài hạn: `docs/roadmap/clinic-saas-roadmap.md`
- Cold archive: `docs/archive/**`, `temp/archive/**`

Khong doc archive trong task thuong ngay, tru khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.

## Snapshot

| Lane | Trang thai ngan | Blocker chinh | Next |
|---|---|---|---|
| Backend/DevOps | **100% GREEN** — 13/13 `.NET 9` Microservices Clean Architecture (68 projects), `dotnet build` 0 warning/0 error, **780/780 PASS** (13/13 test suites). Đã dựng cụm shared DB (`PostgreSQL 16`, `MongoDB 7`, `Redis 7`, bind `127.0.0.1` + network `shared-infra-net`) trên server đích, restore backup PostgreSQL + MongoDB, chạy thật **37/37 SQL migrations** qua `apply-migrations.ps1 -Mode RemoteSsh`, và verify runtime smoke local (`TenantService` + `WebsiteCmsService`) qua `ssh-db-tunnel.ps1` + `deploy.local.ps1`. | Full cryptographic JWT validation & external providers (Stripe/VNPay, SMTP/SMS/Zalo) thuộc Phase 8. | Triển khai Phase 8 (JWT signing thật + external providers + full E2E browser smoke qua `api-gateway`). |
| Frontend & Figma V3 | **100% GREEN (`53/53 = 100%`)** — 3 Apps (`52` trang Vue 3) + 5 packages đạt `typecheck` & `build` **0 lỗi**. Phase B (`OWNER-OPS-FE-WIRE-01`: nối API thật `/templates`, `/audit-logs`, `/monitoring`, `/settings` tách biệt `"Nguồn: API"` vs `"Dữ liệu mẫu offline"`, nâng Hi-Fi V3 Figma `126:300`, `126:458`, `126:612`, `126:710`, đồng bộ `354:2`, `350:166`, `104:2`, `357:41`, `357:2`) & Phase C (`clinicRealtimeClient` SignalR JSON Hub + `clinic-admin` topbar badge & live refresh `NotificationsPage`/`AppointmentsPage`) Done. Figma Page `65:2` **95 frames**. | Chưa chạy live E2E browser smoke với API Gateway + DB thật do Docker/SSH offline (UI chạy ngay bằng Fallback offline khi backend chưa bật). | Chạy E2E browser smoke khi API Gateway + DB online (Phase 8). |
| Docs / Git / Overview | Đã đồng bộ `project-progress.md` (`53/53 = 100%`), lane dashboards/plans, `clinic-saas-roadmap.md`, `service-boundaries.md`, và `docs/overview/hospital_management_overview.html` ↔ `frontend/apps/owner-admin/public/hospital_management_overview.html` (`sync-overview.ps1 -Check` PASS). | Không có blocker docs/git. | Commit sạch Phase D + chạy final QC gate + đồng bộ `main == agentv3`. |

## Verify Gan Nhat

- **2026-12-06 `PHASE-A-B-C-D-FULL-SYNC`** (Owner Ops APIs + Figma Hi-Fi + FE Wiring + SignalR Browser JWT + Docs/Overview):
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (68 projects, 0 warnings, 0 errors)**; `dotnet test backend/ClinicSaaS.Backend.sln` **PASS (13/13 suites, 780/780 PASS)**: ApiGateway `214`, Tenant `176`, WebsiteCms `79`, Identity `64`, Billing `59`, Customer `53`, Booking `35`, RealtimeGateway `31`, Catalog `26`, Template `19`, Report `9`, Notification `8`, Domain `7`.
  - **Database**: **37** SQL migrations idempotent across 9 services (thêm `tenant-service/0007_create_platform_audit_logs_and_settings.sql` + mirror `infrastructure/postgres/init.sql`); đã restore backup PostgreSQL (`27` tenants) + MongoDB CMS và chạy thật **37/37 PASS** qua `infrastructure/scripts/apply-migrations.ps1 -Mode RemoteSsh` lên shared DB server, verify runtime smoke qua `infrastructure/scripts/ssh-db-tunnel.ps1`.
  - **Frontend**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors)** trên 3 apps (`52` trang) + 5 packages.
  - **Figma V3**: File `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` giữ **95 frames**; nâng cấp Hi-Fi V3 `126:300`, `126:458`, `126:612`, `126:710` và đồng bộ `354:2`, `350:166`, `104:2`, `357:41`, `357:2` (screenshot-verified). Tracker `docs/project-progress.md` đạt **53 / 53 = 100%** (`0 remaining`).
  - **Overview Sync**: `scripts/docs/sync-overview.ps1` & `scripts/docs/sync-overview.ps1 -Check` **PASS**; `git diff --check` **PASS**.

- **2026-12-06 `REVIEW-ROUND-2`** (sửa lỗi thật + ghi trung thực):
  - **DB runner**: `apply-migrations.ps1` sửa lỗi restore cluster dump (`-ResetDatabase`, lọc `CREATE/ALTER ROLE` + `\restrict`), thêm `-RestoreMongoArchivePath`, bỏ hard-check 36 file; dry-run 3 kịch bản PASS.
  - **Realtime**: chặn `public.tenant` subscribe kênh nội bộ, `JoinTenantChannelAsync` bắt buộc trùng tenant kết nối; `dotnet test` **655/655 PASS** (RealtimeGateway 13).
  - **Owner Admin**: `/domains` + `/billing` bỏ dữ liệu giả trộn vào API thật, gọi API domain/billing thật; 4 trang `/templates`, `/monitoring`, `/audit-logs`, `/settings` gắn nhãn "Bản xem trước" trước khi nối API ở Phase B.
