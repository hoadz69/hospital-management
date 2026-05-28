# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-28

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Current active FE slice: `FE-OA-BILLING-USAGE-UNIT-FILTER-WIRE-01` implemented/no-test in current loop with paired backend/docs.**

Goal:
- Wire the new Billing tenant detail `usageUnit` query into Owner Admin Tenant Billing Detail without layout/Figma change.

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

### Current Slice - Billing Usage Unit Filter

- Shared/app Owner Billing clients expose tenant billing detail query `usageUnit`.
- Tenant Billing Detail usage tab adds a unit select and refreshes detail API-backed.
- Existing usage metric/limit-state filters/detail, plan-change filters/detail, invoice/payment filters/detail, operation intent, refund ledger, and provider queue behavior stay unchanged.
- Verify under owner no-test: FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Billing Invoice Issued-Window Filter

- Shared/app Owner Billing clients expose tenant billing detail query `invoiceIssuedWindow`.
- Tenant Billing Detail invoice tab adds an invoice issued-date select and refreshes detail API-backed.
- Existing invoice status/due-state/amount/detail, payment status/method/date/amount/receipt, plan-change source/target/reason/direction filters/detail, usage filters/detail, operation intent, refund ledger, and provider queue behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus detect HIGH expected Billing/Gateway/Owner FE/docs slice plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Billing Plan-Change Changed-Window Filter

- Shared/app Owner Billing clients expose tenant billing detail query `planChangeWindow`.
- Tenant Billing Detail plan-change tab adds a changed-date select and refreshes detail API-backed.
- Existing plan-change source/target/reason/direction filters/detail, invoice filters/detail, payment filters/receipt, usage filters/detail, operation intent, refund ledger, and provider queue behavior stay unchanged.
- Verify under owner no-test: `git diff --check` scoped PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Billing Invoice Amount-Band Filter

- Shared/app Owner Billing clients expose tenant billing detail query `invoiceAmountBand`.
- Tenant Billing Detail invoice tab adds an invoice amount select and refreshes detail API-backed.
- Existing invoice status/due-state/detail, payment status/method/date/amount/receipt, plan-change source/target/reason/direction filters/detail, usage filters/detail, operation intent, refund ledger, and provider queue behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; GitNexus detect HIGH expected Billing/Gateway/Owner FE/docs slice plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Billing Payment Amount-Band Filter

- Shared/app Owner Billing clients expose tenant billing detail query `paymentAmountBand`.
- Tenant Billing Detail payment tab adds a payment amount select and refreshes detail API-backed.
- Existing payment status/method/date/receipt, invoice status/due-state/detail, plan-change source/target/reason/direction filters/detail, usage filters/detail, operation intent, refund ledger, and provider queue behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS; FE typecheck/build/browser/runtime smoke skipped.

### Slide 1 - UI Behavior

Tenant Billing Detail giữ usage grid hiện có. Usage tab có unit select và empty state khi filter không có row.

### Slide 2 - API Client Boundary

Shared Owner Billing API adapter chuyển `usageUnit` thành query string; app-level client chuyển request xuống API adapter.

### Slide 3 - Frontend Acceptance

- Usage unit filter API mode hiển thị danh sách đúng tenant/unit khi API trả về.
- Error fallback không phá Tenant Billing Detail, usage metric/limit-state filter/detail, plan-change source/target/reason/direction/window filter/detail, invoice status/due-state/issued-date/amount filter/detail, payment status/method/date/amount filter/receipt, operation list/detail/metadata, refund ledger summary/detail, provider payload inspect, retry hoặc cancel behavior.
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
- Billing invoice detail wiring committed/no-test.
- Billing plan change detail wiring committed/no-test.
- Billing usage detail wiring committed/no-test.
- Billing refund ledger status filter wiring committed/no-test.
- Billing refund provider outbox status filter wiring committed/no-test.
- Notification delivery outbox status filter wiring committed/no-test.
- Billing payment history status filter wiring committed/no-test.
- Billing invoice history status filter wiring committed/no-test.
- Billing plan-change target-plan filter wiring committed/no-test.
- Billing usage metric filter wiring committed/no-test.
- Billing usage limit-state filter wiring committed/no-test.
- Billing plan-change source-plan filter wiring committed at `42c7e95`/no-test.
- Billing payment method filter wiring committed at `1b0ec22`/no-test.
- Billing plan-change reason filter wiring committed at `18bff7c`/no-test.
- Billing plan-change direction filter wiring implemented/committed/no-test in current loop.
- Billing invoice due-state filter wiring implemented/committed/no-test in current loop.
- Billing payment window filter wiring implemented/committed/no-test in current loop.
- Billing payment amount-band filter wiring implemented/committed/no-test in current loop.
- Billing invoice amount-band filter wiring implemented/committed/no-test in current loop.
- Billing invoice issued-window filter wiring implemented/committed/no-test in current loop.
- Billing plan-change changed-window filter wiring implemented/no-test in current loop.
- Billing usage unit filter wiring implemented/no-test in current loop.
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
