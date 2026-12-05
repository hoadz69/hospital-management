# Current Task Frontend - Active Dashboard

Ngay cap nhat: 2026-12-06 (review vong 2)

File nay chi giu trang thai frontend hien tai de resume nhanh. Chi tiet active plan nam trong `temp/plan.frontend.md`. History cu nam trong `docs/archive/frontend-history-2026-05.md` va `temp/archive/plan.frontend.history.md`.

## Active State

- **FULL-TEAM-FRONTEND-SYNC-01 (2026-12-05)**: **DONE / VERIFIED 100% GREEN** (dỡ bỏ trạng thái *no-test override* cũ).
  - Đã vá dứt điểm 3 lỗi TypeScript (`websiteCmsClient.ts`, `websiteBuilderContentModel.type-test.ts`, `clinicOperationsClient.type-test.ts`).
  - Đã mở khóa 100% menu `owner-admin` (`AdminSidebar.vue`, `OwnerCommandPalette.vue`, `router/index.ts`) với **7 trang Vue 3 mới** theo Figma V3 (tổng Frontend nâng từ `45` lên **`52` trang**):
    - `PlatformPanoramaPage.vue` (`/overview`) — Dashboard Preview trực quan tích hợp `/hospital_management_overview.html` ngay trong project.
    - `OwnerDomainsPage.vue` (`/domains` — bám `125:2`, `125:122`).
    - `OwnerTemplatesPage.vue` (`/templates` — Global Template Library 6 mẫu).
    - `OwnerBillingOverviewPage.vue` (`/billing` — bám `126:612`).
    - `OwnerMonitoringPage.vue` (`/monitoring` — giám sát 13 microservices, bám `126:458`).
    - `OwnerAuditLogsPage.vue` (`/audit-logs` — bám `126:300`).
    - `OwnerPlatformSettingsPage.vue` (`/settings` — bám `126:710`).
  - Đã bổ sung script `"dev:overview"` vào `frontend/package.json` và `ownerPlatformRoutes.type-test.ts`.
  - Đã nhúng bản đồng bộ `hospital_management_overview.html` tại `frontend/apps/owner-admin/public/hospital_management_overview.html` và `docs/overview/hospital_management_overview.html`.

## Latest Verify Snapshot

- `npm --prefix frontend run typecheck`: **PASS — 0 Errors** (`clinic-admin`, `owner-admin`, `public-web` và 5 shared packages).
- `npm --prefix frontend run build`: **PASS — 0 Errors** (build `dist/` thành công cả 3 apps).
- Figma V3 Page `65:2`: **95 Frames** sau review vòng 2; tracker **49 / 53 = 92.5%** (4 trang Owner preview chờ API).
- Review vòng 2 (2026-12-06): `OwnerDomainsPage` gọi API domain thật (`listTenantDomainDnsSslStates`, `retryTenantDomainDns`, `getTenantDomainSslStatus`), `OwnerBillingOverviewPage` đọc `getTenantBillingDetail` từng tenant (trạng thái `unavailable` khi thiếu); không còn trộn mock vào dữ liệu thật. 4 trang `/templates`, `/monitoring`, `/audit-logs`, `/settings` gắn pill "Bản xem trước · dữ liệu mẫu, chưa nối API owner". `typecheck` + `build` PASS.

## Active Blockers / Caveats

- Các màn hình mới hỗ trợ Dual-Mode (API client hiện có + Mock Fallback) để hoạt động mượt kể cả khi Backend/DB local đang tắt.

## Next

- Chuyển sang Phase 8: chạy E2E Real API smoke trên trình duyệt khi PostgreSQL/MongoDB & API Gateway online.
