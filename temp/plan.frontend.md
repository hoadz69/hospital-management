# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-WCMS-PUBLISH-AUDIT-HISTORY-WIRE-01 - Implemented/source-local/no-test.**

Goal:
- Clinic Admin Publish History hiển thị export/rollback audit gần nhất từ Website CMS read-model API, giữ fallback/mock và layout hiện tại.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsClient.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không đổi layout/Figma.
- Không đổi export/rollback/restore mutation behavior.
- Không tạo confirm modal hoặc audit detail drawer.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

Publish History vẫn tải list/diff/export/rollback như hiện tại. Panel `Recent audit` hiển thị tối đa 4 dòng export/rollback mới nhất, gồm status, thời gian, actor/reason ngắn.

### Slide 2 - API Client Boundary

Shared Website CMS API adapter thêm `listPublishHistoryExports` và `listPublishRollbackRequests`; app-level client bọc API/mock fallback giống các Website CMS actions khác.

### Slide 3 - Frontend Acceptance

- Export/rollback history API mode render được khi runtime trả `items`.
- Mock fallback render cùng shape khi API/env không khả dụng.
- Existing export/rollback/restore actions không đổi route/body.
- Không đổi layout/Figma.

### Slide 4 - Verify Under No-Test Override

Run allowed:
- `git diff --check`
- GitNexus impact for Website CMS client/page symbols before edit.
- GitNexus detect before commit.

Skipped:
- FE typecheck/build.
- Browser smoke.
- Runtime API smoke.
- Backend tests/build.

## Current State

- Reports export audit FE/BE loop committed at `b51dd81`.
- WCMS restore eligibility FE wiring committed at `74a992a`.
- WCMS publish audit history wiring is source-local in the current loop and pending one-loop commit with backend read-model.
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
