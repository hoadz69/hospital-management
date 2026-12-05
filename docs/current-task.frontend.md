# Current Task Frontend - Active Dashboard

Ngay cap nhat: 2026-12-06 (Phase D · DOCS-OVERVIEW-QC-SYNC-01)

File nay chi giu trang thai frontend hien tai de resume nhanh. Chi tiet active plan nam trong `temp/plan.frontend.md`. History cu nam trong `docs/archive/frontend-history-2026-05.md` va `temp/archive/plan.frontend.history.md`.

## Active State

- **REALTIME-JWT-FE-01 (Phase C · 2026-12-06)**: **DONE / VERIFIED**.
  - Thêm shared types (`frontend/packages/shared-types/src/realtime.ts`) và zero-dependency SignalR JSON Hub client (`frontend/packages/api-client/src/clinicRealtimeClient.ts`) hỗ trợ `accessTokenFactory`, negotiate v1, heartbeat ping, reconnect có backoff & graceful `offline`/`degraded` khi chưa bật hub hoặc chưa đăng nhập.
  - Tích hợp vào `clinic-admin`: `clinicRealtimeService.ts`, status badge gọn trong `ClinicAdminLayout.vue` (giữ nguyên layout Figma V3), và hook tự động refresh dữ liệu thật ở `NotificationsPage.vue` (`notification.created`) & `AppointmentsPage.vue` (`appointment.updated`).
  - Thêm `clinicRealtimeClient.type-test.ts`.

- **OWNER-OPS-FE-WIRE-01 (Phase B · 2026-12-06)**: **DONE / VERIFIED**.
  - **Figma V3 (`1nbJ5XkrlDgQ3BmzpXzhCC` · Page `65:2`)**: Nâng cấp wireframe lên Hi-Fi V3 chuẩn token (`126:300` Audit Log, `126:458` Monitoring & Support, `126:612` Billing Tổng, `126:710` System Settings Platform) và đồng bộ `354:2`, `350:166`, `104:2`, `357:41`, `357:2` (95 frames, screenshot-verified).
  - **Shared + Owner Admin Wiring**: Thêm `@clinic-saas/shared-types/ownerOperations` + `@clinic-saas/api-client/ownerOperationsClient` + `owner-admin/src/services/ownerOperationsClient.ts` + `ownerOperationsClient.type-test.ts`.
  - Nối API thật cho 4 trang `OwnerTemplatesPage.vue`, `OwnerAuditLogsPage.vue`, `OwnerMonitoringPage.vue`, `OwnerPlatformSettingsPage.vue`: tách biệt nghiêm ngặt `"Nguồn: API"` và `"Dữ liệu mẫu offline"` (zero mock mixing, `items: []` từ API giữ `EmptyState` với `"Nguồn: API"`), validation client-side (`auditReason`, `linearAuditDays`, `hipaaArchiveYears`) và lưu cài đặt thật lên server.

- **FULL-TEAM-FRONTEND-SYNC-01 (2026-12-05)**: **DONE / VERIFIED**.
  - 3 Vue 3 apps (`public-web` 17, `clinic-admin` 21, `owner-admin` 14 = **52 trang**) + 5 packages dùng chung; tích hợp `/overview` (`PlatformPanoramaPage.vue` + `hospital_management_overview.html`).

## Latest Verify Snapshot

- `npm --prefix frontend run typecheck`: **PASS — 0 Errors** (`clinic-admin`, `owner-admin`, `public-web` và 5 shared packages).
- `npm --prefix frontend run build`: **PASS — 0 Errors** (build `dist/` thành công cả 3 apps).
- Figma V3 Page `65:2`: **95 Frames** (nâng cấp Hi-Fi V3 `126:300`, `126:458`, `126:612`, `126:710`; đồng bộ `354:2`, `350:166`, `104:2`, `357:41`, `357:2`); tracker `docs/project-progress.md` đạt **53 / 53 = 100%** (`Remaining: 0`).

## Active Blockers / Caveats

- Khi API Gateway / RealtimeGateway chưa chạy hoặc Docker/SSH đang offline, các trang hỗ trợ fallback offline hiển thị rõ `"Dữ liệu mẫu offline"` / `"Offline"` thay vì trộn dữ liệu giả vào API thật.

## Next

- Chuyển sang Phase 8: chạy E2E Real API + SignalR browser smoke trên trình duyệt khi PostgreSQL/MongoDB, `api-gateway` và `realtime-gateway` online.
