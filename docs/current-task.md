# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-12-07 (DEEP-UI-UX-FIGMA-OVERHAUL · 14/14 SLICES DONE & VERIFIED)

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
| Backend/DevOps | **100% GREEN (Waves 1–5)** — 13/13 `.NET 9` microservices, `dotnet build` **0 warnings / 0 errors**, **1,007/1,007 PASS** (13/13 suites). **42** idempotent SQL migrations across 9 services đã apply thật lên PostgreSQL shared (`27` tenants), kèm MongoDB CMS (`5` collections) & Redis (`6379`) qua `ssh-db-tunnel.ps1`. | Một số endpoint phụ trợ (`/reports/export-requests`, `/notifications`, `/notifications/delivery-outbox/*`, `/owner/tenants/:id/billing/*/summary`) trả HTTP 500 ở backend (FE đã bọc fallback lịch sự). | Khắc phục các endpoint phụ trợ HTTP 500 khi mở đợt Backend tiếp theo. |
| Frontend & Figma | **14/14 SLICES DEEP UI/UX & FIGMA OVERHAUL DONE / QC-VERIFIED (`61/61 = 100%`)** — Hoàn tất đại tu thương mại toàn bộ **58/58 trang** (`public-web :5173` 23 trang, `clinic-admin :5174` 21 trang, `owner-admin :5175` 14 trang + `hospital_management_overview.html`) theo chuẩn **Medical Teal (`#0D9488`/`#0F766E`)**, `Be Vietnam Pro`, `lucide-vue-next`, 100% tiếng Việt có dấu, Desktop `1440×900` & Mobile `390×844` (0 tràn ngang, 0 lỗi FE console). **Figma Page `65:2`** gom gọn **95/95 frames** thành 3 Phân hệ + 1 Design System và nâng cấp **23/23 frame `(wireframe)` → 95/95 Hi-Fi Medical Teal** (`get_screenshot` verified, Page `0:1` & `36:2` nguyên vẹn). | Không có blocker Frontend/Figma. | Sẵn sàng bàn giao owner & đồng bộ nhánh `main == agentv3`. |
| Control Center / Overview / Docs | Local Control Center (`scripts/runtime/control-server.mjs` `:5199` live `17/17 Đang chạy`), Overview Showcase (`hospital_management_overview.html` ↔ `owner-admin/public`, `sync-overview.ps1 -Check` PASS), `docs/figma-3-groups-map.md`, `temp/plan.frontend.md`, `docs/current-task.*.md` & `docs/project-progress.md` đã đồng bộ hoàn toàn. | Không có blocker docs. | Sẵn sàng bàn giao. |

## Verify Gần Nhất

- **2026-12-07 `DEEP-UI-UX-FIGMA-OVERHAUL-SLICE-1..14`**:
  - **Frontend**: `npm --prefix frontend run typecheck` **PASS (0 errors)**; `npm --prefix frontend run build` **PASS (0 errors)** trên 3 apps (`58` trang) + 5 packages; `.\scripts\docs\sync-overview.ps1 -Check` **PASS (`OVERVIEW IN SYNC`)**.
  - **Cross-Portal Live QA & Independent QC (Desktop `1440×900` & Mobile `390×844`)**: 14/14 Slices đạt QC `>= 8.9–9.3/10`; Tổng duyệt cuối Slice 14 đạt **20/20 DOM PASS** (`0` FE console/page/img/overflow errors, `17/17` Control Center live) — **QC Tổng duyệt: (A) Thẩm mỹ `9.1/10` · (B) Dễ dùng `9.2/10` → PASS**.
  - **Figma Page `65:2`**: File `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2` **95/95 Hi-Fi Medical Teal Frames** (`373:4/11/18/25`, `0` `(wireframe)`, `0` chồng lấn, `get_screenshot` verified); `docs/project-progress.md` đạt **61 / 61 = 100%** (`0 remaining`).
- **2026-12-06 `WAVES-1-5-FULL-SYNC`**:
  - **Backend**: `dotnet build backend/ClinicSaaS.Backend.sln` **PASS (0 warnings, 0 errors)**; `dotnet test backend/ClinicSaaS.Backend.sln` **PASS (13/13 suites, 1,007/1,007 PASS)**; **42** SQL migrations + MongoDB 5 collections + Redis `6379` live.
