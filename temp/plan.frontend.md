# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-12-06 (review vòng 2)

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Completed Slice: `FULL-TEAM-FRONTEND-SYNC-01` — Typecheck/Build 0 Errors + Owner Admin V3 Operations Suite + Platform Panorama Hub (`/overview`).**
**Review vòng 2 (2026-12-06): `OwnerDomainsPage`/`OwnerBillingOverviewPage` gọi API thật, không trộn mock; 4 trang `/templates`, `/monitoring`, `/audit-logs`, `/settings` gắn pill "Bản xem trước" (không tính Done). Figma bổ sung frame "V3 - Owner Admin · Global Template Library" + "Annotation - Owner Ops Data Source States".**
**Next Active Candidate: `OWNER-OPS-FE-WIRE-01` (nối 4 trang preview khi backend `OWNER-OPS-API-01` xong, nâng 4 frame wireframe `126:300`, `126:458`, `126:710` lên hi-fi) và `PHASE-8-FE-E2E-REAL-API-SMOKE-01` khi DB runtime online.**

## Progress Checklist

| Milestone / Slice | Trạng thái | Ghi chú kiểm chứng |
|---|---|---|
| Vá 3 lỗi TypeScript (`websiteCmsClient` & 2 type-tests) | ✅ Done | `npm --prefix frontend run typecheck` PASS (0 errors) |
| 15 Frames Figma V3 mới (`347:2` .. `350:166`) trên Page `65:2` | ✅ Done | 93 frames tổng cộng, screenshot verified |
| Mở khóa 7 trang Owner Admin mới (`/overview`, `/domains`, `/templates`, `/billing`, `/monitoring`, `/audit-logs`, `/settings`) | ✅ Done | `owner-admin` 14 trang, tổng FE **52 trang** |
| Nhúng Visual Dashboard Preview (`hospital_management_overview.html`) | ✅ Done | Có sẵn ở `docs/overview/` & `owner-admin/public/` |
| Production Build toàn Workspace (3 Apps + 5 Packages) | ✅ Done | `npm --prefix frontend run build` PASS (0 errors) |
| Phase 8 E2E Browser Smoke kết nối API Gateway thật | 🔜 Next | Chờ Docker local hoặc SSH server chạy DB |

## Implementation Rules

- Mọi giao diện mới bám đúng V3 Design Tokens (`--color-*`, `--space-*`, `--radius-*`), không tạo UI tạm thay thế frame Figma.
- Giữ Dual-Mode (Real API + Mock Fallback) để demo/review luôn mượt mà khi tắt Backend.
- Cập nhật `docs/project-progress.md` khi thêm hoặc hoàn tất UI tracked slice.

## Acceptance & Verify Plan

- Typecheck: `npm --prefix frontend run typecheck` -> 0 errors.
- Build: `npm --prefix frontend run build` -> 0 errors trên cả 3 apps.

## Archive Index

- `docs/archive/frontend-history-2026-05.md`
- `temp/archive/plan.frontend.history.md`
- `temp/codex-token-workflow-audit.md`
