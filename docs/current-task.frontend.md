# Current Task Frontend - Active Dashboard

Ngày cập nhật: 2026-12-06 (UI-VN-TEAL-OVERHAUL-01 · Medical Teal & 100% Vietnamese Overhaul)

File này chỉ giữ trạng thái frontend hiện tại để resume nhanh. Chi tiết active plan nằm trong `temp/plan.frontend.md`. History cũ nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Active State

- **WAVE-1 — Vite Proxy & Relative SignalR Alignment (`REAL-DB-AND-LAUNCHER-01`)**: **DONE / VERIFIED**.
  - Cập nhật `owner-admin/vite.config.ts` trỏ mặc định `:5018`, thêm `/hubs` WebSocket proxy (`ws: true` -> `:5035`) vào `clinic-admin/vite.config.ts`, và chuẩn hóa `clinicRealtimeClient.ts` resolve URL tương đối theo `window.location.origin`.

- **WAVE-2 — 5 Clinic Admin Real-DB Pages & Home Sync (`CLINIC-ADMIN-REAL-DB-01`)**: **DONE / VERIFIED**.
  - Bổ sung types/clients trong `@clinic-saas/shared-types` & `@clinic-saas/api-client`; nối API thật (giữ ranh giới rõ `"Nguồn: API"` vs `"Dữ liệu mẫu offline"`) cho `RecordsPage.vue` (EMR APSO + ký số + e-Prescribe + attachments), `BillingPage.vue` (hóa đơn + thu tiền + hoàn tiền + biểu đồ doanh thu), `DashboardPage.vue` (KPI thật + SignalR `dashboard.kpi_refreshed`), `SystemSettingsPage.vue` (9 mục cấu hình lưu PostgreSQL), và `WebsiteBuilderShellPage.vue` (cho phép sửa/publish MongoDB).
  - Đồng bộ `public-web/src/pages/HomePage.vue` render thứ tự & trạng thái bật/tắt module động từ MongoDB `website_settings.homepageModules` + `website_pages("home")`.

- **WAVE-3 — Public Website V3 Complete, Patient Auth/Portal & Blog Hi-Fi (`PUBLIC-WEB-COMPLETE-01`)**: **DONE / VERIFIED**.
  - **Figma V3 (`1nbJ5XkrlDgQ3BmzpXzhCC` · Page `65:2`)**: Nâng cấp 2 wireframe `109:2` (Blog List) và `109:70` (Blog Detail) lên Hi-Fi V3 chuẩn token `Calm Clinical Premium` (95 frames, screenshot-verified).
  - **Patient Auth & Portal Guard**: Tạo `patientSession.ts`, bỏ phụ thuộc session admin trên `/patient/*`, nối thật `AuthLoginPage.vue` (2 tab Bệnh nhân / Quản trị), `AuthRegisterPage.vue`, `AuthForgotPasswordPage.vue`, `AuthVerifyOtpPage.vue` (banner `devSandboxOtp`), và 4 trang `PatientDashboardPage`, `PatientAppointmentsPage`, `PatientLabResultsPage`, `PatientMessagesPage`.
  - **Anonymous Public APIs & 6 Public Pages mới**: Cập nhật `publicWebsiteClient.ts` gọi `/api/public/tenants/{id}/...` (ngừng gửi `X-Clinic-Role: clinic.admin`), bổ sung `AboutPage.vue`, `PricingPage.vue`, `FaqPage.vue`, `BlogListPage.vue`, `BlogDetailPage.vue`, `ErrorStatusPage.vue` (tự nhận diện tenant `Suspended`/`Archived` qua `/status`) cùng điều hướng header/footer đầy đủ.

- **UI-VN-TEAL-OVERHAUL-01 — Medical Teal Design System, 100% Accented Vietnamese & Navigation Fixes**: **DONE / VERIFIED**.
  - Ban hành `rules/ui-ux-design-system-rules.md`, audit 58 trang tại `docs/ux-audit-and-user-flows.md`, chuẩn bị bản đồ & script gom 3 phân hệ Figma `65:2` (`docs/figma-3-groups-map.md`, `scripts/figma/reorganize-figma-3-groups.js`).
  - Cài `lucide-vue-next`, nạp font `Be Vietnam Pro` + `<html lang="vi">` + `<meta name="viewport">` vào 3 `index.html`; chuyển `@clinic-saas/design-tokens` và `@clinic-saas/ui` sang bảng màu **Medical Teal (`#0D9488`/`#0F766E`)** khớp Figma gốc `0:1`.
  - Việt hóa 100% có dấu cả 3 cổng: `public-web` (23 trang, `PublicPageBreadcrumb.vue`, sửa fallback logo header, rút gọn `/booking` 3 bước không cần tài khoản, tách bạch Sổ khám bệnh 4 tiện ích), `clinic-admin` (21 trang, thêm topbar `← Quay lại Quản trị Phòng khám` + `Menu Quản trị` cho `/website/builder`, tách `router/paths.ts` sửa circular import TDZ), `owner-admin` (14 trang, badge số phòng khám động, thêm `OwnerNotFoundPage.vue`, đồng bộ `hospital_management_overview.html`).
  - Đã áp dụng live script chuẩn hóa 100% dữ liệu tiếng Việt có dấu trên PostgreSQL (`infrastructure/scripts/normalize-vietnamese-db.sql`) & MongoDB (`infrastructure/scripts/normalize-vietnamese-mongo.js`).

- **WAVE-4 — Bearer JWT & Refresh Token Rotation (`PHASE-8-HARDENING-01`)**: **DONE / VERIFIED**.
  - `@clinic-saas/api-client` + `clinic-admin` + `owner-admin` tự động đính kèm `Authorization: Bearer <accessToken>` và hỗ trợ single-flight refresh token rotation (`POST /api/identity/token/refresh`) + login gate sạch khi bị `401`.

## Latest Verify Snapshot

- `npm --prefix frontend run typecheck`: **PASS — 0 Errors** (3 apps + 5 shared packages).
- `npm --prefix frontend run build`: **PASS — 0 Errors** (`public-web` **23** trang, `clinic-admin` **21** trang, `owner-admin` **14** trang = **58 trang** + 5 packages).
- Figma V3 Page `65:2`: **95 Frames** (bao gồm `109:2` & `109:70` Hi-Fi V3 screenshot-verified); tracker `docs/project-progress.md` đạt **61 / 61 = 100%** (`Remaining: 0`).

## Active Blockers / Caveats

- Khi backend chưa bật ở chế độ local, fallback offline chỉ đóng vai trò preview có nhãn rõ và không bao giờ trộn vào response API thật.

## Next

- Chạy tuần tự 6 slice `FE-OVERNIGHT-SLICE-1..6` trong `temp/plan.frontend.md`: khởi động Control Center (`:5199`) + thực thi gom 3 phân hệ Figma `65:2` (`scripts/figma/reorganize-figma-3-groups.js`) + soi visual QA/polish từng cổng trên trình duyệt thật (`:5173` → `:5174` → `:5175`), commit & push ngay sau mỗi slice.
