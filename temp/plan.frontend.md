# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-27

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-OA-BILLING-REFUND-LEDGER-DETAIL-WIRE-01 - Implemented/source-local/no-test.**

Goal:
- Owner Admin Tenant Billing Detail inspect chi tiết một refund ledger row từ Billing Service/Gateway, giữ ledger list/summary và provider queue behavior hiện tại.

Scope:
- `frontend/packages/shared-types/src/ownerBilling.ts`
- `frontend/packages/api-client/src/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/services/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không đổi layout/Figma lớn; chỉ thêm inline selected ledger detail trong billing summary card hiện có.
- Không tạo payment provider worker/webhook/settlement UI.
- Không tạo drawer mới; giữ inline refund ledger/provider queue actions hiện có.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke theo owner no-test instruction.

## Long Plan Slides

### Slide 1 - UI Behavior

Tenant Billing Detail giữ billing summary card hiện có. Refund ledger rows có `Xem ledger` để tải detail theo tenant/refundLedgerId và render invoice/operation/amount/actor/reason/provider metadata inline.

### Slide 2 - API Client Boundary

Shared Owner Billing API adapter thêm `getRefundLedgerDetail`; app-level client bọc API/error fallback giống list refund ledger/provider queue.

### Slide 3 - Frontend Acceptance

- Detail API mode render selected ledger metadata.
- Error fallback không phá Tenant Billing Detail, refund ledger list/summary, provider payload inspect, retry hoặc cancel behavior.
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
- Provider-free retry action for failed/cancelled provider outbox rows committed in latest loop.
- Notification delivery outbox retry action committed in current loop.
- Notification delivery outbox payload inspect committed in current loop.
- Reports export audit detail inspect committed in current loop.
- Billing refund provider outbox cancel action committed in current loop.
- Notification delivery outbox cancel action committed in current loop.
- Notification delivery outbox summary wiring implemented source-local/no-test in current loop.
- Billing refund provider outbox summary wiring implemented/committed/no-test in current loop.
- Billing refund ledger summary wiring committed at `d61b35b`.
- Billing refund ledger detail wiring implemented source-local/no-test in current loop.
- FE local-draft cleanup remains paused.
- Next FE work is allowed only when backend contract slice needs wiring or owner asks for visual/UI fix.

## Frontend Rules For Current Goal

- Không tạo thêm FE-only local draft cards mặc định; local card ở Reports được chuyển thành fallback/status cho API audit.
- Khi có API wiring mới, giữ fallback/mock hiện có.
- Tenant context ở API client layer.
- Không thay layout Figma bằng harness tạm.

## Blockers / Caveats

- FE typecheck/build/browser smoke đang bị skip theo owner no-test instruction.
- Runtime smoke cần Notification Service migration/runtime env, đang skip trong loop này.
- Không push. Owner đã yêu cầu commit sau một lượt Full Team.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
