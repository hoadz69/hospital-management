# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-NOTIFICATION-DELIVERY-OUTBOX-WIRE-01 - Implemented/source-local/no-test.**

Goal:
- Clinic Admin Notification Preferences hiển thị delivery outbox provider-free gần nhất từ Notification Service read-model API, giữ fallback/mock và layout hiện tại.

Scope:
- `frontend/packages/shared-types/src/notification.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không đổi layout/Figma.
- Không gọi provider delivery thật.
- Không đổi preference/test-probe mutation behavior.
- Không tạo delivery detail drawer.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

Notification Preferences vẫn tải preferences và test-probe history như hiện tại. Panel `Provider queue gần nhất` hiển thị tối đa 5 delivery intent gồm event, status, channel, digest và thời điểm.

### Slide 2 - API Client Boundary

Shared Clinic Operations API adapter thêm `listTenantNotificationDeliveryOutbox`; app-level client bọc API/mock fallback giống test-probe history.

### Slide 3 - Frontend Acceptance

- Delivery outbox API mode render được khi runtime trả `items`.
- Mock fallback empty-state không phá UI khi API/env không khả dụng.
- Sau test probe API success, panel delivery outbox refresh lại.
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
- WCMS publish audit history wiring committed at `0a58d81`.
- Notification delivery outbox wiring is source-local in the current loop and pending one-loop commit with backend read-model.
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
