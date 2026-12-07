# Current Task Frontend - Active Dashboard

Ngày cập nhật: 2026-12-07 (PHONGKHAMDEMO-STANDALONE-VPS-24x7 · STATIC SPA ON NGINX VPS, 0 LOCAL TASKS)

File này chỉ giữ trạng thái frontend hiện tại để resume nhanh. Chi tiết active plan nằm trong `temp/plan.frontend.md`. History cũ nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Active State

- **PHONGKHAMDEMO-DOMAIN-CUTOVER-01 — Single-Domain Subpath Routing (`/`, `/admin/`, `/management/`) & Domain Cutover (`phongkhamdemo.online`)**: **100% DONE / LIVE PUBLIC HTTPS VERIFIED**.
  - Cấu hình Vite `base` và Vue Router `createWebHistory(import.meta.env.BASE_URL)` cho `clinic-admin` (`/admin/`) và `owner-admin` (`/management/`), cập nhật `PlatformPanoramaPage.vue` dùng `${import.meta.env.BASE_URL}hospital_management_overview.html`.
  - Thay toàn bộ tham chiếu `thucphamthuytrang.site` sang `phongkhamdemo.online` trên 3 cổng FE & `docs/overview/hospital_management_overview.html` (đã đồng bộ sang `frontend/apps/owner-admin/public/hospital_management_overview.html`, `0` chuỗi cũ còn sót).
- **EYE-CLINIC-REAL-DB-CUTOVER-01 — Chuyển đổi Thương hiệu & Nội dung Nhãn khoa (`Phòng Khám Chuyên Khoa Mắt Ánh Sáng`)**: **100% DONE / LIVE VERIFIED**.
  - Bảo toàn 100% layout & CSS V3 Medical Teal trên cả 3 cổng (`public-web`, `clinic-admin`, `owner-admin`) và `docs/overview/hospital_management_overview.html` (synced sang `frontend/apps/owner-admin/public/hospital_management_overview.html`).
  - Thay thế toàn bộ dữ liệu fallback/editorial phòng khám đa khoa cũ bằng **Phòng Khám Chuyên Khoa Mắt Ánh Sáng** (`e1e00001-2026-4000-8000-000000000001`, `thucphamthuytrang.site`, hotline `1900 8668`, `lienhe@thucphamthuytrang.site`, `268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh`), ưu tiên API/CMS trước và fallback chuẩn Nhãn khoa (0 chuỗi `An Tâm`/`Đa khoa Sài Gòn`/`27+` còn sót).
- **DEEP-UI-UX-FIGMA-OVERHAUL (14/14 Slices — `SLICE-01..14`)**: **100% DONE / QC-VERIFIED / PUSHED (`agentv3 == main`)**.
  - **Figma Page `65:2` (`1nbJ5XkrlDgQ3BmzpXzhCC`)**: Gom gọn **95/95 frames** thành đúng 3 Phân hệ sản phẩm + 1 Design System (`373:4/11/18/25`, 0 chồng lấn), đồng bộ 7 frame chủ đạo & nâng cấp toàn bộ **23/23 frame `(wireframe)`** lên **Hi-Fi Medical Teal 100% editable auto-layout/vector** (0 wireframe còn sót, 100% `Be Vietnam Pro`, bảo toàn tuyệt đối Page `0:1` & `36:2`).
  - **Cổng 1 — Website & Cổng Bệnh nhân (`:5173` · 23/23 trang · Slices 2–5 + 14)**: Nâng cấp toàn diện Header/Footer/Mobile Drawer, Trang chủ `/` (Hero SVG sạch, 0 đè chữ), Dịch vụ (`/services`, `/services/:slug`), Bác sĩ (`/doctors`, `/doctors/:id` + chọn nhanh giờ trống), Đặt lịch khám nhanh 3 bước 60 giây không cần tài khoản (`/booking`, E2E HTTP 201 + E-Ticket QR + Đổi/Hủy), Sổ khám bệnh điện tử tách bạch (`/auth/*`, `/patient/*`, Mobile Shell `390px`), và 8 trang Thông tin (`/about`, `/pricing`, `/blog`, `/faq`, `/contact`, `/search`, `/status/404`). QC `9.1–9.3/10`.
  - **Cổng 2 — Quản trị Phòng khám (`:5174` · 21/21 trang · Slices 6–10)**: Shell Sidebar ưu tiên Vận hành & Topbar gọn, Dashboard 6 KPI drill-down, Lịch hẹn + Modal & Drawer 3 vùng, `/website/builder` 4 neo chống kẹt + Auto-Mobile 3-tab editor, `/website/brand` alias + `/website/sliders` + `/website/menu-content` 2 tầng, `/services` form 2 cột + Live Preview 1:1 `:5173`, `/website/templates` (0 lỗi 404 `/template/active`), `/website/domain` alias, `/website/publish-history`, Bệnh nhân + Banner Dị ứng + EMR APSO sinh hiệu trung thực + Modal Kê đơn Sáng/Trưa/Chiều/Tối, Bác sĩ (avatar 2 chữ cái tên thật, lịch tuần động, Live Preview), Thu ngân biểu đồ SVG trục Y chẵn + Phiếu thu in được, Báo cáo Donut & Area SVG, Thông báo & Cài đặt hệ thống. QC `9.0–9.3/10`.
  - **Cổng 3 — Quản trị viên Nền tảng (`:5175` · 14/14 trang + `hospital_management_overview.html` · Slices 11–12)**: Sửa `/clinics/new` redirect mượt, Sidebar active chính xác 1 mục & 1 CTA chính Topbar, triệt tiêu 100% lỗi `403 /api/tenants/:id/domains` trên `/clinics/:id` & `/domains`, đồng bộ 100% Bảng `/clinics` ↔ Drawer ↔ Dashboard qua `hydrateTenantSummaries`, Việt hóa 100% Gói dịch vụ / Tính năng / Mẫu / Thanh toán VNĐ `₫` / Giám sát / Nhật ký / Cài đặt, nâng cấp `docs/overview/hospital_management_overview.html` (Sticky Header 2 tầng, inline SVG favicon, Control Center `:5199` & 4-Tab Live Showcase, `sync-overview.ps1 -Check` PASS). QC `9.1–9.3/10`.
- **Waves 1–4 Baseline (`REAL-DB-AND-LAUNCHER-01`, `CLINIC-ADMIN-REAL-DB-01`, `PUBLIC-WEB-COMPLETE-01`, `PHASE-8-HARDENING-01`, `UI-VN-TEAL-OVERHAUL-01`)**: **DONE / VERIFIED**.

## Latest Verify Snapshot

- `npm --prefix frontend run typecheck`: **PASS — 0 Errors** (3 apps + 5 shared packages + toàn bộ `type-tests`).
- `npm --prefix frontend run build`: **PASS — 0 Errors** (`public-web` **23** trang, `clinic-admin` **21** trang, `owner-admin` **14** trang = **58 trang** + 5 packages).
- `.\scripts\docs\sync-overview.ps1 -Check`: **PASS (`OVERVIEW IN SYNC (9B42A36C049E)`)**.
- Live Standalone Public HTTPS Smoke (`https://phongkhamdemo.online/`, `/booking`, `/admin/`, `/admin/appointments`, `/management/`, `/management/clinics`, `/super-admin`, `/tong-quan`, 0 local tasks): **HTTP 200 (TLS strict)**, **13/13** backend Docker services `healthy` trên VPS.
- Cross-Portal Live QA & Independent QC Final Audit (Slice 14 — Desktop `1440×900` & Mobile `390×844`): **20/20 DOM PASS** (`0` FE console/page/img/overflow errors, `100%` `Be Vietnam Pro`, `17/17` Control Center live) — **QC Tổng duyệt: (A) Thẩm mỹ `9.1/10` · (B) Dễ dùng `9.2/10` → PASS**.
- Figma Page `65:2`: **95 / 95 Hi-Fi Medical Teal Frames** (`0` `(wireframe)`, `0` chồng lấn, `docs/figma-3-groups-map.md` đã đồng bộ); tracker `docs/project-progress.md` đạt **61 / 61 = 100%**.

## Active Blockers / Caveats

- Không còn blocker HTTP 500 từ backend: các endpoint `/reports/export-requests`, `/notifications`, `/notifications/delivery-outbox`, và nhóm Owner Billing summary đã được khắc phục và trả **HTTP 200 OK** live trên DB thật.

## Next

- Chia commit theo nhóm tri thức & push lên GitHub theo yêu cầu owner.
