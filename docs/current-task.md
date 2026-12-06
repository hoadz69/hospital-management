# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-12-06 (Waves 1–5 · LIVE-CONTROL-AND-REPORT-01)

Dashboard tổng ngắn để resume. Chi tiết active:
- Backend/DevOps: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Progress UI/Figma tracked: `docs/project-progress.md`
- Visual Project Overview Dashboard: `docs/overview/hospital_management_overview.html` (nhúng trực tiếp tại `owner-admin /overview`)
- Roadmap dài hạn: `docs/roadmap/clinic-saas-roadmap.md`
- Cold archive: `docs/archive/**`, `temp/archive/**`

Không đọc archive trong task thường ngày, trừ khi owner yêu cầu rõ, active file trỏ tới section archive cụ thể, hoặc cần bằng chứng debug cũ.

## Snapshot

| Lane | Trạng thái ngắn | Blocker chính | Next |
|---|---|---|---|
| Backend/DevOps | **100% GREEN (Waves 1–5)** — 13/13 `.NET 9` microservices, `dotnet build` **0 warnings / 0 errors**, **1,007/1,007 PASS** (13/13 suites). **42** idempotent SQL migrations across 9 services đã apply thật lên PostgreSQL shared (`27` tenants), kèm MongoDB CMS (`5` collections) & Redis (`6379`) qua `ssh-db-tunnel.ps1`. Hoàn tất Wave 2 DB handlers, Wave 3 Patient Auth/OTP & anonymous public routes, Wave 4 HMAC-SHA256 JWT validation + refresh token rotation + Redis SignalR backplane + Gateway rate limiting/security headers + `Dockerfile.service`/`Dockerfile.app` + 17-service `docker-compose.prod.yml` + `.github/workflows/ci.yml`. | External payment/messaging providers (VNPay/Stripe, SMTP/SMS/Zalo) giữ chế độ provider-free sandbox mặc định an toàn. | Chạy live daemon verification qua Local Control Center (`:5199`) & push nhánh `agentv3` / `main` (M5.2). |
| Frontend & Figma V3 | **100% GREEN (`61/61 = 100%`)** — 3 Vue 3 apps (`public-web` 23, `clinic-admin` 21, `owner-admin` 14 = **58 trang**) + 5 packages đạt `typecheck` & `build` **0 lỗi**. Hoàn tất 5 trang `clinic-admin` nối DB thật + đồng bộ `HomePage.vue`, Patient Auth/OTP + Portal guard (`patientSession.ts`), anonymous `/api/public/*`, 6 trang public mới (`About`, `Pricing`, `FAQ`, `BlogList`, `BlogDetail`, `ErrorStatus`), Bearer JWT + single-flight refresh rotation (`clinic-admin`/`owner-admin`). Figma Page `65:2` **95 frames** (nâng cấp Hi-Fi V3 `109:2`, `109:70`, screenshot-verified). | Không có blocker kỹ thuật frontend. | Verify live UI + Control Center (`:5199`) trên 3 apps (`:5173`–`:5175`) ở M5.2. |
| Control Center / Overview / Docs | Local Control Center (`scripts/runtime/control-server.mjs` `:5199`, `start-control-center.ps1`, `stop-all.ps1`), Overview Showcase (`hospital_management_overview.html` ↔ `owner-admin/public`, `sync-overview.ps1 -Check` PASS), và bộ docs/roadmap/plans đã đồng bộ Waves 1–5. | Không có blocker docs. | Hoàn tất M5.2 live daemon boot, QC gate & git sync `main == agentv3`. |

## Verify Gần Nhất

- **2026-12-06 `WAVES-1-5-FULL-SYNC`**:
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (0 warnings, 0 errors)**; `dotnet test backend/ClinicSaaS.Backend.sln` **PASS (13/13 suites, 1,007/1,007 PASS)**: ApiGateway `299`, Tenant `197`, WebsiteCms `85`, Identity `83`, Billing `81`, Customer `78`, RealtimeGateway `49`, Booking `47`, Catalog `26`, Template `19`, Report `21`, Notification `15`, Domain `7`.
  - **Database**: **42** SQL migrations idempotent across 9 services (`tenant-service` 8, `identity-service` 3, `template-service` 1, `catalog-service` 3, `booking-service` 5, `customer-service` 10, `billing-service` 6, `notification-service` 5, `report-service` 1) + parity `infrastructure/postgres/init.sql`, đã apply live lên shared PostgreSQL (`27` tenants), MongoDB CMS (`5` collections) & Redis (`6379`) qua `infrastructure/scripts/ssh-db-tunnel.ps1`.
  - **Frontend**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors)** trên 3 apps (`58` trang: `public-web` 23, `clinic-admin` 21, `owner-admin` 14) + 5 packages.
  - **Runtime & DevOps**: Local Control Center (`:5199`), multi-stage `backend/Dockerfile.service` & `frontend/Dockerfile.app`, 17-service `infrastructure/docker/docker-compose.prod.yml`, `.github/workflows/ci.yml`, Gateway rate limiting + security headers + HMAC-SHA256 JWT + refresh rotation + Redis SignalR backplane.
  - **Figma V3**: File `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` **95 frames** (nâng cấp Hi-Fi V3 `109:2` Blog List & `109:70` Blog Detail, screenshot-verified); `docs/project-progress.md` đạt **61 / 61 = 100%** (`0 remaining`).
