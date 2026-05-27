# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-27

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**No active FE implementation slice. Last completed: `FE-OA-BILLING-PAYMENT-RECEIPT-DETAIL-WIRE-01` committed/no-test.**

Goal:
- Pause FE unless a backend contract, visual request, or UI bug needs wiring.

Scope:
- `frontend/packages/shared-types/src/ownerBilling.ts`
- `frontend/packages/api-client/src/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/services/ownerBillingClient.ts`
- `frontend/apps/owner-admin/src/pages/TenantBillingDetailPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không tạo thêm FE-only local draft cards mặc định.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke khi no-test override còn hiệu lực.

## Last Completed Slice Summary

### Current Slice - Payment Receipt Detail

- Shared/app Owner Billing clients expose `getTenantBillingPaymentDetail`.
- Tenant Billing Detail `Payment history` tab calls receipt detail API for UUID payment rows.
- UI renders receipt reference, payment id, paid time, amount, method, status, and source inline.
- Existing summary, operation intent, refund ledger, and provider queue behavior stay unchanged.
- Verify under owner no-test: `git diff --check`; FE typecheck/build/browser/runtime smoke skipped.

### Slide 1 - UI Behavior

Tenant Billing Detail giữ billing summary card hiện có. Operation intent rows có `Retry intent` cho non-refund `failed/cancelled`; retry cập nhật row/selected detail, clear metadata cũ và refresh list/summary.

### Slide 2 - API Client Boundary

Shared Owner Billing API adapter thêm retry operation; app-level client chuyển request xuống API adapter giống cancel operation.

### Slide 3 - Frontend Acceptance

- Retry API mode cập nhật operation row/selected detail và refresh operation list/summary.
- Error fallback không phá Tenant Billing Detail, operation list/detail/metadata, operation cancel, refund ledger list/summary, provider payload inspect, retry hoặc cancel behavior.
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
- Billing refund ledger detail wiring committed at `1db72cb`.
- Billing operation intent detail wiring committed/no-test.
- Billing operation intent summary wiring committed/no-test.
- Billing operation intent list filter wiring committed/no-test.
- Billing operation intent cancel wiring committed/no-test.
- Billing operation intent metadata wiring committed at `9f5606c`.
- Billing operation intent retry wiring committed/no-test.
- Billing payment receipt detail wiring committed/no-test.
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
