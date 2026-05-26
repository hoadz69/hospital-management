# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-WCMS-PUBLISH-RESTORE-ELIGIBILITY-WIRE-01 - Implemented/source-local/no-test.**

Goal:
- Clinic Admin Publish History dùng `canRestore` từ Website CMS publish-history API để chỉ cho rollback những snapshot restorable, giữ fallback/mock và layout hiện tại.

Scope:
- `frontend/packages/shared-types/src/websiteCms.ts`
- `frontend/packages/api-client/src/websiteCmsClient.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `frontend/apps/clinic-admin/src/components/websiteBuilderContentModel.ts`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không đổi layout/Figma.
- Không chạy restore runtime smoke/browser smoke.
- Không tạo confirm modal hoặc restore cleanup tool.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

Publish History vẫn tải list/diff/export như hiện tại. Nút Rollback disabled khi row `canRestore=false`; status copy nói LIVE hoặc snapshot thiếu dữ liệu restore chỉ được xem diff/export.

### Slide 2 - API Client Boundary

Shared Website CMS API adapter nhận `canRestore`/`CanRestore` từ backend và đưa vào `WebsitePublishHistoryItem`. App-level mock cũng có cùng field để fallback không lệch behavior.

### Slide 3 - Frontend Acceptance

- LIVE row không gọi `restorePublishSnapshot`.
- Snapshot restorable vẫn gọi restore API như trước.
- Mock fallback hiển thị cùng eligibility.
- Không đổi layout/Figma.

### Slide 4 - Verify Under No-Test Override

Run allowed:
- `git diff --check`
- GitNexus impact for `adaptPublishHistoryItem`, `toHistoryRow`, and `selectHistoryAction` before edit.
- GitNexus detect before commit.

Skipped:
- FE typecheck/build.
- Browser smoke.
- Runtime API smoke.
- Backend tests/build.

## Current State

- Reports export audit FE/BE loop committed at `b51dd81`.
- WCMS restore eligibility FE wiring is source-local in the current loop and pending one-loop commit with backend contract.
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
