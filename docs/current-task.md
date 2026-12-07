# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-12-07 (EYE-CLINIC-REAL-DB-CUTOVER-01 · 100% GREEN & LIVE VERIFIED)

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
| Backend/DevOps | **100% GREEN (`EYE-CLINIC-REAL-DB-CUTOVER-01`)** — 13/13 `.NET 9` microservices, `dotnet build` **0 warnings / 0 errors**, **1,036/1,036 PASS** (13/13 suites). Đã khắc phục triệt để các lỗi Dapper HTTP 500 (`report-service`, `notification-service`, `billing-service`) & hỗ trợ `:port` cho public domain resolve (`domain-service`, `tenant-service`). Đã cutover live PostgreSQL + MongoDB CMS + Redis (`seed-dev-data.ps1`): xóa sạch 27 tenant thử nghiệm, còn duy nhất 1 phòng khám thật **Phòng Khám Chuyên Khoa Mắt Ánh Sáng** (`e1e00001-2026-4000-8000-000000000001`, domain `thucphamthuytrang.site` `Active`/`issued`). | Không có blocker runtime (provider thanh toán/nhắn tin giữ chế độ sandbox an toàn). | Sẵn sàng review diff & commit theo yêu cầu owner. |
| Frontend & Figma | **14/14 SLICES DEEP UI/UX & FIGMA OVERHAUL + EYE CLINIC BRAND CUTOVER DONE (`61/61 = 100%`)** — Giữ nguyên 100% layout/CSS V3 Medical Teal trên **58/58 trang**, chuyển đổi toàn bộ thương hiệu, copy fallback, bảng giá, bài viết & overview sang **Phòng Khám Chuyên Khoa Mắt Ánh Sáng** (`thucphamthuytrang.site` · `1900 8668` · `lienhe@thucphamthuytrang.site`), `0` chuỗi phòng khám đa khoa cũ còn sót. | Không có blocker Frontend/Figma. | Sẵn sàng review diff & commit theo yêu cầu owner. |
| Control Center / Overview / Docs | Local Control Center (`:5199` live **17/17 Đang chạy**, `activeTenantId = e1e00001-2026-4000-8000-000000000001`), HTTPS preview (`https://thucphamthuytrang.site:39173/`, `:39174/`, `:39175/`, `:39175/tong-quan`, `:39175/api/control/status`) đều **HTTP 200**, Overview Showcase (`sync-overview.ps1 -Check` PASS) & lane docs đã đồng bộ. | Không có blocker docs. | Sẵn sàng bàn giao owner. |

## Verify Gần Nhất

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
