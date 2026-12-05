# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-06 (Phase D · DOCS-OVERVIEW-QC-SYNC-01)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Completed Slices: `OWNER-OPS-FE-WIRE-01` (Figma V3 Hi-Fi upgrade `126:300`, `126:458`, `126:612`, `126:710` + sync `354:2`, `350:166`, `104:2`, `357:41`, `357:2` + nối API thật 4 trang Owner Ops) & `REALTIME-JWT-FE-01` (SignalR JSON Hub client trong `@clinic-saas/api-client` + `clinic-admin` topbar badge & live refresh `NotificationsPage`/`AppointmentsPage`). Tracker `docs/project-progress.md`: 53/53 = 100%.**
**Next Active Slice: `PHASE-8-FE-E2E-REAL-API-SMOKE-01` khi PostgreSQL/MongoDB, `api-gateway` và `realtime-gateway` runtime online.**

Last stopping point: hoàn tất Phases B & C, đã chạm `frontend/packages/shared-types/**`, `frontend/packages/api-client/**`, `frontend/apps/owner-admin/**`, `frontend/apps/clinic-admin/**`, và Figma `1nbJ5XkrlDgQ3BmzpXzhCC` Page `65:2`.

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Vá 3 lỗi TypeScript (`websiteCmsClient` & 2 type-tests) | ✅ Done | `npm --prefix frontend run typecheck` PASS (0 errors) |
| Figma V3 Page `65:2`: 95 Frames + Hi-Fi V3 Upgrade (`126:300`, `126:458`, `126:612`, `126:710`) | ✅ Done | 95 frames tổng cộng, đồng bộ `354:2`, `350:166`, `104:2`, `357:41`, `357:2` screenshot-verified |
| `OWNER-OPS-FE-WIRE-01`: `@clinic-saas/shared-types` + `@clinic-saas/api-client` + 4 trang Owner (`/templates`, `/audit-logs`, `/monitoring`, `/settings`) nối API thật | ✅ Done | Tách biệt `"Nguồn: API"` vs `"Dữ liệu mẫu offline"`, validation + server save, `ownerOperationsClient.type-test.ts` PASS |
| `REALTIME-JWT-FE-01`: Zero-dependency SignalR JSON Hub client + `clinic-admin` topbar badge & live refresh (`NotificationsPage`, `AppointmentsPage`) | ✅ Done | `clinicRealtimeClient.type-test.ts` + `typecheck` + `build` PASS 0 lỗi |
| Nhúng & Đồng bộ Visual Dashboard (`hospital_management_overview.html`) | ✅ Done | `scripts/docs/sync-overview.ps1 -Check` PASS |
| Production Build toàn Workspace (3 Apps · 52 Trang + 5 Packages) | ✅ Done | `npm --prefix frontend run build` PASS (0 errors) |
| Phase 8 E2E Browser Smoke kết nối API Gateway & RealtimeGateway thật | 🔜 Next | Chờ Docker local hoặc SSH server chạy DB |

## Implementation Rules

- Mọi giao diện mới bám đúng V3 Design Tokens (`--color-*`, `--space-*`, `--radius-*`), không tạo UI tạm thay thế frame Figma.
- Không bao giờ trộn dữ liệu mẫu vào phản hồi API thật; hiển thị rõ `"Nguồn: API"` vs `"Dữ liệu mẫu offline"` (API trả `items: []` giữ `EmptyState` với `"Nguồn: API"`).
- Cập nhật `docs/project-progress.md` khi thêm hoặc hoàn tất UI tracked slice.

## Acceptance & Verify Plan

- Typecheck: `npm --prefix frontend run typecheck` -> 0 errors.
- Build: `npm --prefix frontend run build` -> 0 errors trên cả 3 apps (`52` trang).
- Tracker: `docs/project-progress.md` -> **53 / 53 = 100%**.

## Archive Index

- `docs/archive/frontend-history-2026-05.md`
- `temp/archive/plan.frontend.history.md`
- `temp/codex-token-workflow-audit.md`
