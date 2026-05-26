# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-CAD-REPORTS-EXPORT-AUDIT-DETAIL-WIRE-01 - Implemented/committed/no-test.**

Goal:
- Clinic Admin Reports hiển thị recent report export audit rows và cho phép xem detail một export request, giữ fallback/error state và layout hiện tại.

Scope:
- `frontend/packages/shared-types/src/reports.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/ReportsPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không đổi layout/Figma.
- Không tạo report export provider/PDF/XLSX thật.
- Không đổi CSV download hiện có.
- Không tạo drawer mới; render detail inline trong reports page hiện có.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

Reports vẫn export CSV như hiện tại. Page tải recent export audit rows qua API khi khả dụng, row có `Xem chi tiết`; click gọi API detail và render audit fields inline.

### Slide 2 - API Client Boundary

Shared Clinic Operations API adapter thêm `getReportExportRequest`; app-level client bọc API/error fallback giống report export list/register.

### Slide 3 - Frontend Acceptance

- Detail API mode render được report key/range/file/status/actor/reason/time.
- Error state không phá metrics/charts/export CSV khi API/env không khả dụng.
- CSV export behavior hiện có không đổi.
- Không đổi layout/Figma.

### Slide 4 - Verify Under No-Test Override

Run allowed:
- `git diff --check`
- GitNexus impact for Reports client/page symbols before edit.
- GitNexus detect before commit.

Skipped:
- FE typecheck/build.
- Browser smoke.
- Runtime API smoke.
- Backend tests/build.

## Current State

- Reports export audit FE/BE loop committed at `b51dd81`.
- WCMS restore eligibility FE wiring committed at `74a992a`.
- WCMS publish audit history wiring committed at `0a58d81`.
- Notification delivery outbox wiring committed at `08ae315`.
- Refund provider outbox wiring committed at `72cc3dc` with backend read-model.
- Provider outbox detail payload inspect committed in latest loop on the same Billing Detail page.
- Provider-free retry action for failed/cancelled provider outbox rows committed in latest loop.
- Notification delivery outbox retry action committed in current loop.
- Notification delivery outbox payload inspect committed in current loop.
- Reports export audit detail inspect committed in current loop.
- FE local-draft cleanup remains paused.
- Next FE work is allowed only when backend contract slice needs wiring or owner asks for visual/UI fix.

## Frontend Rules For Current Goal

- Không tạo thêm FE-only local draft cards mặc định; local card ở Reports được chuyển thành fallback/status cho API audit.
- Khi có API wiring mới, giữ fallback/mock hiện có.
- Tenant context ở API client layer.
- Không thay layout Figma bằng harness tạm.

## Blockers / Caveats

- FE typecheck/build/browser smoke đang bị skip theo owner no-test instruction.
- Runtime smoke cần Report Service migration/runtime env, đang skip trong loop này.
- Không push. Owner đã yêu cầu commit sau một lượt Full Team.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
