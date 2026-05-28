# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-28

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**Current active FE slice: `FE-CAD-NOTIFICATION-DELIVERY-OUTBOX-CANCEL-FILTER-WIRE-01` implemented/no-test in current loop with paired backend/docs.**

Goal:
- Wire the new Notification delivery outbox `cancelState` query into Clinic Admin Notification Preferences without layout/Figma change.

Scope:
- `frontend/packages/shared-types/src/notification.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/NotificationPreferencesPage.vue`
- Docs/handoff sau khi source-local xong.

Out of scope:
- Không tạo thêm FE-only local draft cards mặc định.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke khi no-test override còn hiệu lực.

## Last Completed Slice Summary

### Current Slice - Notification Delivery Outbox Cancel Filter

- Shared Clinic Operations delivery outbox query exposes `cancelState`.
- Clinic Admin Notification Preferences provider queue panel adds a cancel select beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation/actor-id/delivery-error/claim-state/completion/provider-reference/retry and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; source-shape `rg cancelState|cancelRequestedAtUtc` confirms query/forward/FE/docs wiring; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Retry Filter

- Shared Clinic Operations delivery outbox query exposes `retryState`.
- Clinic Admin Notification Preferences provider queue panel adds a retry select beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation/actor-id/delivery-error/claim-state/completion/provider-reference and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; source-shape `rg retryState|retryRequestedAtUtc` confirms query/forward/FE/docs wiring; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Provider-Reference Filter

- Shared Clinic Operations delivery outbox query exposes `providerReferenceState`.
- Clinic Admin Notification Preferences provider queue panel adds a provider reference select beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation/actor-id/delivery-error/claim-state/completion and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Completion Filter

- Shared Clinic Operations delivery outbox query exposes `completionState`.
- Clinic Admin Notification Preferences provider queue panel adds a completion select beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation/actor-id/delivery-error/claim-state and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Claim Filter

- Shared Clinic Operations delivery outbox query exposes `claimState`.
- Clinic Admin Notification Preferences provider queue panel adds a claim-state select beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation/actor-id/delivery-error and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Last-Error Filter

- Shared Clinic Operations delivery outbox query exposes `lastErrorState`.
- Clinic Admin Notification Preferences provider queue panel adds a delivery-error select beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation/actor-id and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Actor Filter

- Shared Clinic Operations delivery outbox query exposes `deliveryActorId`.
- Clinic Admin Notification Preferences provider queue panel adds an actor-id input beside status/channel/digest/queued-date/event/quiet-hours/source/source-id/correlation and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Correlation Filter

- Shared Clinic Operations delivery outbox query exposes `deliveryCorrelationId`.
- Clinic Admin Notification Preferences provider queue panel adds a correlation input beside status/channel/digest/queued-date/event/quiet-hours/source/source-id and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Source-ID Filter

- Shared Clinic Operations delivery outbox query exposes `sourceId`.
- Clinic Admin Notification Preferences provider queue panel adds a source-id input beside status/channel/digest/queued-date/event/quiet-hours/source and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Source-Type Filter

- Shared Clinic Operations delivery outbox query exposes `sourceType`.
- Clinic Admin Notification Preferences provider queue panel adds a source select beside status/channel/digest/queued-date/event/quiet-hours and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` CRITICAL expected from Notification/Gateway route/client/read-model flow plus dirty `AGENTS.md`/`CLAUDE.md` metadata; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Quiet-Hours Filter

- Shared Clinic Operations delivery outbox query exposes `quietHoursState`.
- Clinic Admin Notification Preferences provider queue panel adds a quiet-hours select beside status/channel/digest/queued-date/event and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Event Filter

- Shared Clinic Operations delivery outbox query exposes `eventId`.
- Clinic Admin Notification Preferences provider queue panel adds an event select beside status/channel/digest/queued-date and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Created-Window Filter

- Shared Clinic Operations delivery outbox query exposes `createdWindow`.
- Clinic Admin Notification Preferences provider queue panel adds a queued-date select beside status/channel/digest and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Digest Filter

- Shared Clinic Operations delivery outbox query exposes `digestMode`.
- Clinic Admin Notification Preferences provider queue panel adds a digest select beside status/channel and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest preference behavior stay unchanged.
- Verify under owner no-test: FE typecheck/build/browser/runtime smoke skipped.

### Current Slice - Notification Delivery Outbox Channel Filter

- Shared Clinic Operations delivery outbox query exposes `channel`.
- Clinic Admin Notification Preferences provider queue panel adds a channel select beside status and refreshes API-backed.
- Existing summary, payload inspect, retry/cancel, test-probe, preference matrix, quiet-hours and digest behavior stay unchanged.
- Verify under owner no-test: `git diff --check` PASS with LF/CRLF warnings only; FE typecheck/build/browser/runtime smoke skipped.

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

Notification Preferences giữ provider queue panel hiện có. Queue controls có channel select và empty state khi filter không có row.

### Slide 2 - API Client Boundary

Shared Clinic Operations API adapter chuyển `channel` thành query string; app-level client chuyển request xuống API adapter.

### Slide 3 - Frontend Acceptance

- Channel filter API mode hiển thị provider queue đúng tenant/channel khi API trả về.
- Error fallback không phá Notification Preferences, delivery summary, provider payload inspect, retry/cancel, test probe history, preference matrix, quiet-hours hoặc digest behavior.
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
- Notification delivery outbox channel filter wiring implemented/no-test in current loop.
- Notification delivery outbox digest filter wiring committed at `ee681a1`/no-test.
- Notification delivery outbox created-window filter wiring committed at `e45ffb5`/no-test.
- Notification delivery outbox event filter wiring committed at `1154a45`/no-test.
- Notification delivery outbox quiet-hours filter wiring committed at `f1dc0cc`/no-test.
- Notification delivery outbox source-type filter wiring committed at `0495833`/no-test.
- Notification delivery outbox source-id filter wiring committed at `8787fc6`/no-test.
- Notification delivery outbox correlation filter wiring committed at `1589e1f`/no-test.
- Notification delivery outbox actor filter wiring committed at `59b8d10`/no-test.
- Notification delivery outbox last-error filter wiring committed at `f4f90e3`/no-test.
- Notification delivery outbox claim-state filter wiring committed at `c068403`/no-test.
- Notification delivery outbox completion-state filter wiring committed at `d726552`/no-test.
- Notification delivery outbox provider-reference-state filter wiring committed at `c5cbd26`/no-test.
- Notification delivery outbox retry-state filter wiring committed at `c7f80ff`/no-test.
- Notification delivery outbox cancel-state filter wiring implemented/no-test in current loop.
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
