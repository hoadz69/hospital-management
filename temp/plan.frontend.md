# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-OA-BILLING-REFUND-PROVIDER-OUTBOX-DETAIL-WIRE-01 - Implemented/committed/no-test.**

Goal:
- Owner Admin tenant Billing Detail cho phép inspect payload JSON an toàn của từng refund provider outbox row từ Billing Service detail API, giữ fallback/error state và layout hiện tại.

Scope:
- `frontend/packages/shared-types/src/ownerBilling.ts`
- `frontend/packages/api-client/src/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/services/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không đổi layout/Figma.
- Không gọi payment provider thật.
- Không đổi refund operation/refund ledger mutation behavior.
- Không tạo provider queue detail drawer mới; dùng panel inline trong card hiện có.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

Tenant Billing Detail vẫn tải billing detail, operation intents, refund ledger và provider queue như hiện tại. Mỗi provider queue row có nút `Xem payload`; click sẽ tải detail và render JSON payload provider-free trong card.

### Slide 2 - API Client Boundary

Shared Owner Billing API adapter thêm `getRefundProviderOutboxDetail`; app-level client bọc API/error fallback giống refund ledger/provider queue.

### Slide 3 - Frontend Acceptance

- Detail API mode render được `providerPayloadJson` khi runtime trả row.
- Error state không phá provider queue list khi API/env không khả dụng.
- Sau provider queue refresh, detail đang chọn được clear nếu row không còn trong danh sách.
- Không đổi layout/Figma.

### Slide 4 - Verify Under No-Test Override

Run allowed:
- `git diff --check`
- GitNexus impact for Owner Billing client/page symbols before edit.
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
