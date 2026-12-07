# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-12-07 (PHONGKHAMDEMO-STANDALONE-VPS-24x7 · 100% LIVE ON VPS, 0 LOCAL TASKS)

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
| Backend/DevOps | **100% GREEN (`PHONGKHAMDEMO-STANDALONE-VPS-24x7`)** — 13/13 `.NET 9` microservices (`dotnet build` **0 warnings / 0 errors**, **1,036/1,036 PASS**) đã **triển khai độc lập 24/7 trên VPS** (`/opt/clinic-saas/docker-compose.yml`, `restart: unless-stopped`, mạng Docker `shared-infra-net`, `13/13` `healthy` `1–34 ms`, còn `4.9 GiB` RAM trống), chuyển toàn bộ DB PostgreSQL + MongoDB CMS + Redis sang **`phongkhamdemo.online`** (`Active`/`issued`), cấu hình Spaceship (`Auto-renew OFF`, DNS `A` `@` & `*`), cấp SSL Let's Encrypt (`certbot`, hết hạn `2027-03-07`), và **trả nguyên trạng `thucphamthuytrang.site`** (đóng cổng tạm `39173..39175`, giữ nguyên WordPress *Thực phẩm Thủy Trang* HTTP 200). | Không có blocker runtime (provider thanh toán/nhắn tin giữ chế độ sandbox an toàn). | Đã sẵn sàng vận hành 24/7 độc lập trên VPS, chia commit & push lên GitHub. |
| Frontend & Figma | **14/14 SLICES + SINGLE-DOMAIN STATIC SPA (`https://phongkhamdemo.online`) DONE (`61/61 = 100%`)** — Đã cấu hình Vite `base` & Vue Router `BASE_URL` cho `clinic-admin` (`/admin/`) và `owner-admin` (`/management/`), build production tĩnh `dist/` phục vụ trực tiếp từ Nginx VPS (`/www/wwwroot/phongkhamdemo.online/{public-web,admin,management}`), `0` chuỗi `thucphamthuytrang.site` còn sót. | Không có blocker Frontend/Figma. | Chia commit & push lên GitHub. |
| Control Center / Overview / Docs | **0 task nền local** (đã tắt hoàn toàn Control Center & Reverse SSH Tunnel dưới máy Windows); `https://phongkhamdemo.online/`, `/booking`, `/admin/`, `/admin/appointments`, `/management/`, `/management/clinics`, `/super-admin`, `/tong-quan`, `/health`, `/api/public/tenants/resolve`, `/catalog/services` (`8`), `/website/snapshot`, `/api/owner/monitoring/health` (`13/13 healthy`), `/api/tenants` (`1`) & `https://thucphamthuytrang.site/` đều **HTTP 200** (TLS strict); `sync-overview.ps1 -Check` PASS. | Không có blocker docs. | Sẵn sàng bàn giao owner. |

## Verify Gần Nhất

- **2026-12-07 `PHONGKHAMDEMO-DOMAIN-CUTOVER-01`**:
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (0 warnings, 0 errors)**; `dotnet test backend/ClinicSaaS.Backend.sln --no-build` **PASS (13/13 suites, 1,036/1,036 PASS)**.
  - **Frontend & Runtime**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors)**; `node --test scripts/runtime/control-server.test.mjs` **PASS (5/5)**; `.\scripts\docs\sync-overview.ps1 -Check` **PASS (`OVERVIEW IN SYNC (3F4213B45C29)`)**.
  - **Standalone 24/7 VPS Deployment (`PHONGKHAMDEMO-STANDALONE-VPS-24x7`)**: Triển khai 13 `.NET 9` containers (`/opt/clinic-saas/docker-compose.yml`, `restart: unless-stopped`, mạng `shared-infra-net`, `DOTNET_gcServer=0`, `13/13 healthy` `1–34 ms`, VPS còn `4.9 GiB` RAM trống) + 3 bản build tĩnh Vue SPA trên Nginx VPS (`/www/wwwroot/phongkhamdemo.online/{public-web,admin,management}`), tắt sạch **0** task nền dưới máy Windows. Smoke HTTPS công khai (TLS strict) **15/15 HTTP 200 PASS**: `https://phongkhamdemo.online/`, `/booking`, `/admin/`, `/admin/appointments`, `/management/`, `/management/clinics`, `/super-admin` (→ `/management/`), `/tong-quan`, `/health`, `/api/public/tenants/resolve?domain=phongkhamdemo.online` (`Active`), `/catalog/services` (`8`), `/website/snapshot` (`phongkhamdemo.online`), `/api/owner/monitoring/health` (`13/13 healthy`), `/api/tenants` (`1`), và `https://thucphamthuytrang.site/` (*Thực phẩm Thủy Trang*).
- **2026-12-07 `EYE-CLINIC-REAL-DB-CUTOVER-01`**:
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (0 warnings, 0 errors)**; `dotnet test backend/ClinicSaaS.Backend.sln` **PASS (13/13 suites, 1,036/1,036 PASS)**. Fix Dapper `DateTime -> DateTimeOffset` (`report-service`, `notification-service`, `billing-service`) & public domain `:port` resolve (`domain-service`, `tenant-service`).
  - **Live DB Cutover (`seed-dev-data.ps1`)**: PostgreSQL + MongoDB CMS + Redis `FLUSHDB` thành công — còn duy nhất **1** tenant `Phòng Khám Chuyên Khoa Mắt Ánh Sáng` (`e1e00001-2026-4000-8000-000000000001`, `thucphamthuytrang.site` `Active`/`issued`), **8** dịch vụ Nhãn khoa, **6** bác sĩ/chuyên viên khúc xạ, **8** bệnh nhân, **6** lịch hẹn (`3` hôm nay), **5** hồ sơ APSO, **5** hóa đơn phòng khám, MongoDB CMS (`1` settings, `6` sliders, `8` pages, `v1` publish history).
  - **Frontend & Overview**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors)**; `.\scripts\docs\sync-overview.ps1 -Check` **PASS (`OVERVIEW IN SYNC`)**.
  - **Live E2E Smoke (Local `:5018`/`:5199` + Public HTTPS `thucphamthuytrang.site:39173..39175`)**: **17/17** units running, toàn bộ API tenants / domains / public resolve (plain + `:39173`) / services / staff / CMS snapshot / reports export-requests / notifications + delivery-outbox / owner billing (7 endpoints) và 4 cổng HTTPS (`:39173/`, `:39174/`, `:39175/`, `:39175/tong-quan`) đều **HTTP 200**.
- **2026-12-07 `DEEP-UI-UX-FIGMA-OVERHAUL-SLICE-1..14`**:
  - **Frontend**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors)** trên 3 apps (`58` trang) + 5 packages; `.\scripts\docs\sync-overview.ps1 -Check` **PASS (`OVERVIEW IN SYNC`)**.
  - **Cross-Portal Live QA & Independent QC (Desktop `1440×900` & Mobile `390×844`)**: 14/14 Slices đạt QC `>= 8.9–9.3/10`; Tổng duyệt cuối Slice 14 đạt **20/20 DOM PASS** (`0` FE console/page/img/overflow errors, `17/17` Control Center live) — **QC Tổng duyệt: (A) Thẩm mỹ `9.1/10` · (B) Dễ dùng `9.2/10` → PASS**.
  - **Figma Page `65:2`**: File `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` **95/95 Hi-Fi Medical Teal Frames** (`373:4/11/18/25`, `0` `(wireframe)`, `0` chồng lấn, `get_screenshot` verified); `docs/project-progress.md` đạt **61 / 61 = 100%** (`0 remaining`).
- **2026-12-06 `WAVES-1-5-FULL-SYNC`**:
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (0 warnings, 0 errors)**; `dotnet test backend/ClinicSaaS.Backend.sln` **PASS (13/13 suites, 1,007/1,007 PASS)**; **42** SQL migrations + MongoDB 5 collections + Redis `6379` live.
