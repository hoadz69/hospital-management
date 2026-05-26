# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-CAD-REPORTS-EXPORT-AUDIT-WIRE-01 - Implemented/source-local/no-test.**

Goal:
- Clinic Admin Reports gọi Report export audit API trước khi tải CSV local, giữ nguyên layout Reports hiện tại và fallback local khi API/env không khả dụng.

Scope:
- `frontend/packages/shared-types/src/reports.ts`
- `frontend/packages/shared-types/src/index.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/ReportsPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không tạo dashboard aggregation API thật.
- Không đổi layout/Figma.
- Không tạo chart thật.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

`Export CSV` tiếp tục tải `clinic-reports-{tab}-{range}.csv` từ snapshot KPI hiện có. Trước download, UI gọi `registerReportExportRequest` với tab/range/format/fileName/metricCount/auditReason/requestedBy. Nếu request thành công, status nói audit API-backed. Nếu API fail hoặc thiếu env, status nói local fallback nhưng download vẫn xảy ra.

### Slide 2 - API Client Boundary

Tenant context nằm ở shared Clinic Operations API client. App-level client chỉ quyết định real/mock fallback. ReportsPage không tự đọc env và không hardcode tenant id.

### Slide 3 - Types

Shared types thêm:
- `ReportExportFormat = "csv"`
- `ReportExportRequest`
- `ReportExportResponse`
- `ReportExportListResponse`

### Slide 4 - Frontend Acceptance

- ReportsPage không còn báo “reporting export API chưa được gọi” khi real client ghi audit thành công.
- Mock fallback vẫn cho phép local CSV trong dev/offline.
- UI card hiện `API-backed reports export audit` hoặc `Local reports export fallback`.
- Không thay metrics/charts/tabs/range layout.

### Slide 5 - Verify Under No-Test Override

Run allowed:
- `git diff --check`
- GitNexus impact for `recordExportAction` and shared client symbol before edit.
- GitNexus detect before commit.

Skipped:
- FE typecheck/build.
- Browser smoke.
- Runtime API smoke.
- Backend tests/build.

## Current State

- Staff schedule audit FE wiring committed at `1c51bcf`.
- Reports export audit FE wiring is source-local in the current loop and pending one-loop commit with backend Report Service.
- FE local-draft cleanup remains paused.
- Next FE work is allowed because backend contract slice is being implemented in the same loop.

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
